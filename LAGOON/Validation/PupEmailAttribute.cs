using System.ComponentModel.DataAnnotations;
using LAGOON.Constants;

namespace LAGOON.Validation
{
    public class PupEmailAttribute : ValidationAttribute
    {
        public PupEmailAttribute()
        {
            ErrorMessage = "Please use your PUP webmail address (it must end with @" + AppConstants.PupEmailDomain + ").";
        }

        public override bool IsValid(object? value)
        {
            string? email = value as string;

            if (string.IsNullOrWhiteSpace(email))
            {
                return true;
            }

            return email.Trim().ToLower().EndsWith("@" + AppConstants.PupEmailDomain);
        }
    }
}
