using System.ComponentModel.DataAnnotations;

namespace LAGOON.ViewModels
{
    public class VendorApplicationViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Your full name must be between 2 and 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address, for example juan@gmail.com.")]
        [StringLength(256, ErrorMessage = "Your email address is too long.")]
        [Display(Name = "Email address")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Please enter a password.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Your password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Please type your password again.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The two passwords do not match. Please type them again.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";

        [Required(ErrorMessage = "Please enter your stall name.")]
        [StringLength(100, ErrorMessage = "Your stall name is too long.")]
        [Display(Name = "Stall name")]
        public string StallName { get; set; } = "";

        [Required(ErrorMessage = "Please enter your stall number.")]
        [StringLength(20, ErrorMessage = "Your stall number is too long.")]
        [Display(Name = "Stall number")]
        public string StallNumber { get; set; } = "";

        [Required(ErrorMessage = "Please choose a category.")]
        [Display(Name = "Category")]
        public string Category { get; set; } = "";

        [Required(ErrorMessage = "Please describe your stall.")]
        [StringLength(500, ErrorMessage = "Your description must be 500 characters or fewer.")]
        [Display(Name = "Description")]
        public string Description { get; set; } = "";
    }
}
