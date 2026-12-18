using System.ComponentModel.DataAnnotations;

namespace LAGOON.Models;

public enum AnnouncementSourceType
{
    Admin,
    Vendor
}

public sealed class Announcement
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    public AnnouncementSourceType SourceType { get; set; }

    [Required, StringLength(450)]
    public string PublisherUserId { get; set; } = string.Empty;

    public int? StallId { get; set; }
    public Stall? Stall { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsPublished { get; set; } = true;
}
