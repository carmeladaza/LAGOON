using System.Collections.Concurrent;
using LAGOON.Models;

namespace LAGOON.Services;

// Temporary repository until Issue 2 introduces the EF Core DbContext.
// Its interface keeps the controller ready to be replaced with a database-backed implementation.
public interface IActivityPostStore
{
    ActivityPost Add(ActivityPost post);
    IReadOnlyCollection<ActivityPost> GetAll();
    ActivityPost? Find(Guid id);
    IReadOnlyCollection<ActivityPost> GetPending();
    IReadOnlyCollection<ActivityPost> GetApproved();
    bool SetStatus(Guid id, ActivityPostStatus status);
}

public sealed class ActivityPostStore : IActivityPostStore
{
    private readonly ConcurrentDictionary<Guid, ActivityPost> posts = new();

    public ActivityPost Add(ActivityPost post)
    {
        posts[post.Id] = post;
        return post;
    }

    public IReadOnlyCollection<ActivityPost> GetAll() => posts.Values.ToArray();

    public ActivityPost? Find(Guid id) => posts.TryGetValue(id, out var post) ? post : null;

    public IReadOnlyCollection<ActivityPost> GetPending() => posts.Values
        .Where(post => post.Status == ActivityPostStatus.PendingApproval)
        .OrderBy(post => post.Date)
        .ThenBy(post => post.Time)
        .ToArray();

    public IReadOnlyCollection<ActivityPost> GetApproved() => posts.Values
        .Where(post => post.Status == ActivityPostStatus.Approved && post.Date.Date >= DateTime.Today)
        .OrderBy(post => post.Date)
        .ThenBy(post => post.Time)
        .ToArray();

    public bool SetStatus(Guid id, ActivityPostStatus status)
    {
        if (!posts.TryGetValue(id, out var post)) return false;
        post.Status = status;
        return true;
    }
}
