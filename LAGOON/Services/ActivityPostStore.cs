using LAGOON.Data;
using LAGOON.Models;

namespace LAGOON.Services;

public interface IActivityPostStore
{
    ActivityPost Add(ActivityPost post);
    ActivityPost? Find(Guid id);
    IReadOnlyCollection<ActivityPost> GetPending();
    IReadOnlyCollection<ActivityPost> GetApproved();
    bool SetStatus(Guid id, ActivityPostStatus status);
}

public sealed class ActivityPostStore(ApplicationDbContext context) : IActivityPostStore
{
    public ActivityPost Add(ActivityPost post)
    {
        context.ActivityPosts.Add(post);
        context.SaveChanges();
        return post;
    }

    public ActivityPost? Find(Guid id)
    {
        return context.ActivityPosts.FirstOrDefault(post => post.Id == id);
    }

    public IReadOnlyCollection<ActivityPost> GetPending()
    {
        return context.ActivityPosts
            .Where(post => post.Status == ActivityPostStatus.PendingApproval)
            .OrderBy(post => post.Date)
            .ThenBy(post => post.Time)
            .ToArray();
    }

    public IReadOnlyCollection<ActivityPost> GetApproved()
    {
        return context.ActivityPosts
            .Where(post =>
                post.Status == ActivityPostStatus.Approved &&
                post.Date.Date >= DateTime.Today)
            .OrderBy(post => post.Date)
            .ThenBy(post => post.Time)
            .ToArray();
    }

    public bool SetStatus(Guid id, ActivityPostStatus status)
    {
        var post = context.ActivityPosts.FirstOrDefault(item => item.Id == id);

        if (post is null)
        {
            return false;
        }

        post.Status = status;
        context.SaveChanges();
        return true;
    }
}