using System.ComponentModel.DataAnnotations;

namespace LAGOON.Models;

public enum ActivityPostStatus
{
    PendingApproval,
    Approved,
    Rejected
}

public sealed class ActivityPost
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string PostedByName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string PostType { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime Date { get; set; }

    [Required]
    public TimeSpan Time { get; set; }

    [Required, StringLength(250)]
    public string Location { get; set; } = string.Empty;

    public bool IsSalesRelated { get; set; }

    [StringLength(500)]
    public string? ItemDescription { get; set; }

    [Required]
    public string SubmitterId { get; set; } = string.Empty;

    public ActivityPostStatus Status { get; set; } = ActivityPostStatus.PendingApproval;

    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
}
