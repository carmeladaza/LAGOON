using System.ComponentModel.DataAnnotations;

namespace LAGOON.ViewModels;

public sealed class AnnouncementInputViewModel
{
    [Required(ErrorMessage = "Enter an announcement title.")]
    [StringLength(150, ErrorMessage = "The title cannot exceed 150 characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter announcement content.")]
    [StringLength(2000, ErrorMessage = "The content cannot exceed 2,000 characters.")]
    [Display(Name = "Announcement")]
    public string Content { get; set; } = string.Empty;
}
