using System.Collections.Concurrent;
using LAGOON.Models;

namespace LAGOON.Services;

// Temporary repository until Issue 2 introduces the EF Core DbContext.
// Its interface keeps the controller ready to be replaced with a database-backed implementation.
public interface IActivityPostStore
{
    ActivityPost Add(ActivityPost post);
    IReadOnlyCollection<ActivityPost> GetAll();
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
}
