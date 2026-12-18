using System.ComponentModel.DataAnnotations;

namespace LAGOON.Models;

public sealed class ActivityPostInputModel : IValidatableObject
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(150, ErrorMessage = "The title cannot exceed 150 characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the person or organization posting this activity.")]
    [StringLength(150, ErrorMessage = "The posted-by name cannot exceed 150 characters.")]
    [Display(Name = "Posted by")]
    public string PostedByName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose whether this is an event or a latag.")]
    [Display(Name = "Post type")]
    public string PostType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a description.")]
    [StringLength(2000, ErrorMessage = "The description cannot exceed 2,000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date")]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Choose a time.")]
    [DataType(DataType.Time)]
    [Display(Name = "Time")]
    public TimeSpan? Time { get; set; }

    [Required(ErrorMessage = "Enter the text location.")]
    [StringLength(250, ErrorMessage = "The location cannot exceed 250 characters.")]
    [Display(Name = "Location")]
    public string Location { get; set; } = string.Empty;

    [Display(Name = "This latag involves selling an item")]
    public bool IsSalesRelated { get; set; }

    [StringLength(500, ErrorMessage = "The item description cannot exceed 500 characters.")]
    [Display(Name = "Item description")]
    public string? ItemDescription { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Date.HasValue && Date.Value.Date < DateTime.Today)
        {
            yield return new ValidationResult(
                "The activity date cannot be in the past.",
                new[] { nameof(Date) });
        }

        if (Date.HasValue && Time.HasValue &&
            Date.Value.Date == DateTime.Today &&
            DateTime.Today.Add(Time.Value) < DateTime.Now)
        {
            yield return new ValidationResult(
                "The activity time cannot be in the past.",
                new[] { nameof(Time) });
        }

        if (!string.Equals(PostType, "Latag", StringComparison.OrdinalIgnoreCase) && IsSalesRelated)
        {
            yield return new ValidationResult(
                "Only latag posts can be marked as sales-related.",
                new[] { nameof(IsSalesRelated) });
        }

        if (string.Equals(PostType, "Latag", StringComparison.OrdinalIgnoreCase) &&
            IsSalesRelated && string.IsNullOrWhiteSpace(ItemDescription))
        {
            yield return new ValidationResult(
                "Describe the item being sold for a sales-related latag post.",
                new[] { nameof(ItemDescription) });
        }
    }
}
