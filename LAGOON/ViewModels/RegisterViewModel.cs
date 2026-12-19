using System.ComponentModel.DataAnnotations;
using LAGOON.Validation;

namespace LAGOON.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Your full name must be between 2 and 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Please enter your PUP webmail address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address, for example juan@iskolarngbayan.pup.edu.ph.")]
        [StringLength(256, ErrorMessage = "Your email address is too long.")]
        [PupEmail]
        [Display(Name = "PUP webmail address")]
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
    }
}
