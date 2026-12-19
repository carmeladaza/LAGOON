using LAGOON.Constants;
using LAGOON.Controllers;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Services;
using LAGOON.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Tests.Controllers;

[TestFixture]
public class ActivityControllerTests
{
    private ApplicationDbContext _context = null!;
    private ActivityPostStore _store = null!;
    private ApplicationUser _student = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _store = new ActivityPostStore(_context);
        _student = TestDb.AddUser(_context, "Juan Dela Cruz", AppConstants.StudentStaffRole);
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    private ActivityController ControllerFor(ApplicationUser? user, string? role = null)
    {
        return TestDb.SignIn(new ActivityController(_store), user, role);
    }

    private static ActivityPostInputModel Input()
    {
        return new ActivityPostInputModel
        {
            Title = "  Org Fair  ",
            PostedByName = "CS Society",
            PostType = "Event",
            Description = "Booths and games",
            Date = DateTime.Today.AddDays(3),
            Time = new TimeSpan(10, 0, 0),
            Location = "Lagoon area"
        };
    }

    private ActivityPost AddPost(DateTime date, ActivityPostStatus status, string submitterId = "someone")
    {
        var post = _store.Add(new ActivityPost
        {
            Title = "Post " + date.ToString("MMdd"), PostedByName = "CS Society", PostType = "Event", Description = "x",
            Date = date, Time = new TimeSpan(9, 0, 0), Location = "Lagoon", SubmitterId = submitterId
        });
        _store.SetStatus(post.Id, status);
        return post;
    }

    [Test]
    public void Create_Student_SavesPendingPost()
    {
        var result = ControllerFor(_student, AppConstants.StudentStaffRole).Create(Input());

        var post = _context.ActivityPosts.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(post.Title, Is.EqualTo("Org Fair"));
            Assert.That(post.SubmitterId, Is.EqualTo(_student.Id));
            Assert.That(post.Status, Is.EqualTo(ActivityPostStatus.PendingApproval));
        });
    }

    [Test]
    public void Create_NotSignedIn_RedirectsToLogin()
    {
        var result = ControllerFor(null).Create(Input()) as RedirectToActionResult;

        Assert.Multiple(() =>
        {
            Assert.That(result!.ActionName, Is.EqualTo("Login"));
            Assert.That(_context.ActivityPosts.Count(), Is.Zero);
        });
    }

    [TestCase(AppConstants.VendorRole)]
    [TestCase(AppConstants.AdminRole)]
    public void Create_NotAStudent_IsForbidden(string role)
    {
        var user = TestDb.AddUser(_context, "Nena Santos", role);

        var result = ControllerFor(user, role).Create(Input());

        Assert.That(result, Is.InstanceOf<ForbidResult>());
    }

    [Test]
    public void Confirmation_OwnPost_IsShown()
    {
        var post = AddPost(DateTime.Today.AddDays(1), ActivityPostStatus.PendingApproval, _student.Id);

        var result = ControllerFor(_student, AppConstants.StudentStaffRole).Confirmation(post.Id);

        Assert.That(result, Is.InstanceOf<ViewResult>());
    }

    [Test]
    public void Confirmation_SomeoneElsesPost_ReturnsNotFound()
    {
        var post = AddPost(DateTime.Today.AddDays(1), ActivityPostStatus.PendingApproval, "other-student");

        var result = ControllerFor(_student, AppConstants.StudentStaffRole).Confirmation(post.Id);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public void Approved_ShowsOnlyApprovedUpcomingPostsSoonestFirst()
    {
        var later = AddPost(DateTime.Today.AddDays(5), ActivityPostStatus.Approved);
        var sooner = AddPost(DateTime.Today.AddDays(1), ActivityPostStatus.Approved);
        AddPost(DateTime.Today.AddDays(-1), ActivityPostStatus.Approved);
        AddPost(DateTime.Today.AddDays(2), ActivityPostStatus.PendingApproval);
        AddPost(DateTime.Today.AddDays(2), ActivityPostStatus.Rejected);

        var result = ControllerFor(null).Approved() as ViewResult;

        var posts = (IReadOnlyCollection<ActivityPost>)result!.Model!;
        Assert.That(posts.Select(p => p.Id), Is.EqualTo(new[] { sooner.Id, later.Id }));
    }

    [Test]
    public void Store_GetPending_ReturnsOnlyPending()
    {
        var pending = AddPost(DateTime.Today.AddDays(1), ActivityPostStatus.PendingApproval);
        AddPost(DateTime.Today.AddDays(1), ActivityPostStatus.Approved);

        Assert.That(_store.GetPending().Select(p => p.Id), Is.EqualTo(new[] { pending.Id }));
    }

    [Test]
    public void Store_SetStatus_UnknownPost_ReturnsFalse()
    {
        Assert.That(_store.SetStatus(Guid.NewGuid(), ActivityPostStatus.Approved), Is.False);
    }
}
