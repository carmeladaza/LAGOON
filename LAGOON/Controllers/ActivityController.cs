using System.Security.Claims;
using LAGOON.Models;
using LAGOON.Services;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers;

public sealed class ActivityController(IActivityPostStore postStore) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new ActivityPostInputModel { Date = DateTime.Today, Time = DateTime.Now.AddHours(1).TimeOfDay });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ActivityPostInputModel model)
    {
        if (User.Identity?.IsAuthenticated != true) return RedirectToAction("Login", "Account");
        if (!User.IsInRole("Student/Staff") && !User.IsInRole("Customer")) return Forbid();
        var submitterId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity.Name;
        if (string.IsNullOrWhiteSpace(submitterId)) ModelState.AddModelError(string.Empty, "Your account could not be identified.");
        if (!ModelState.IsValid) return View(model);

        var post = new ActivityPost
        {
            Title = model.Title.Trim(), PostedByName = model.PostedByName.Trim(), PostType = model.PostType,
            Description = model.Description.Trim(), Date = model.Date!.Value.Date, Time = model.Time!.Value,
            Location = model.Location.Trim(), IsSalesRelated = model.IsSalesRelated,
            ItemDescription = string.IsNullOrWhiteSpace(model.ItemDescription) ? null : model.ItemDescription.Trim(),
            SubmitterId = submitterId!
        };
        postStore.Add(post);
        return RedirectToAction(nameof(Confirmation), new { id = post.Id });
    }

    public IActionResult Confirmation(Guid id)
    {
        var post = postStore.Find(id);
        var currentId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name;
        return post is null || string.IsNullOrWhiteSpace(currentId) || post.SubmitterId != currentId ? NotFound() : View(post);
    }

    public IActionResult Approved() => View(postStore.GetApproved());
}
