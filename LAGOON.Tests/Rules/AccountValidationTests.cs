using System.ComponentModel.DataAnnotations;
using LAGOON.Validation;
using LAGOON.ViewModels;

namespace LAGOON.Tests.Rules;

[TestFixture]
public class AccountValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [TestCase("juan.delacruz@iskolarngbayan.pup.edu.ph")]
    [TestCase("JUAN@ISKOLARNGBAYAN.PUP.EDU.PH")]
    [TestCase("  juan@iskolarngbayan.pup.edu.ph  ")]
    public void PupEmail_PupWebmail_IsValid(string email)
    {
        var attribute = new PupEmailAttribute();

        Assert.That(attribute.IsValid(email), Is.True);
    }

    [TestCase("juan@gmail.com")]
    [TestCase("juan@pup.edu.ph")]
    [TestCase("juan@iskolarngbayan.pup.edu.ph.fake.com")]
    [TestCase("iskolarngbayan.pup.edu.ph")]
    public void PupEmail_OtherDomain_IsInvalid(string email)
    {
        var attribute = new PupEmailAttribute();

        Assert.That(attribute.IsValid(email), Is.False);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void PupEmail_Empty_LeftToRequiredAttribute(string? email)
    {
        var attribute = new PupEmailAttribute();

        Assert.That(attribute.IsValid(email), Is.True);
    }

    [Test]
    public void Register_ValidPupStudent_HasNoErrors()
    {
        var model = new RegisterViewModel
        {
            FullName = "Juan Dela Cruz",
            Email = "juan@iskolarngbayan.pup.edu.ph",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        Assert.That(Validate(model), Is.Empty);
    }

    [Test]
    public void Register_NonPupEmail_FailsOnEmail()
    {
        var model = new RegisterViewModel
        {
            FullName = "Juan Dela Cruz",
            Email = "juan@gmail.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(RegisterViewModel.Email)));
    }

    [Test]
    public void Register_PasswordsDoNotMatch_FailsOnConfirmPassword()
    {
        var model = new RegisterViewModel
        {
            FullName = "Juan Dela Cruz",
            Email = "juan@iskolarngbayan.pup.edu.ph",
            Password = "secret123",
            ConfirmPassword = "secret124"
        };

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(RegisterViewModel.ConfirmPassword)));
    }

    [Test]
    public void Register_ShortPassword_FailsOnPassword()
    {
        var model = new RegisterViewModel
        {
            FullName = "Juan Dela Cruz",
            Email = "juan@iskolarngbayan.pup.edu.ph",
            Password = "abc",
            ConfirmPassword = "abc"
        };

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(RegisterViewModel.Password)));
    }

    [Test]
    public void VendorApplication_NonPupEmail_IsAllowed()
    {
        var model = new VendorApplicationViewModel
        {
            FullName = "Nena Santos",
            Email = "nena@gmail.com",
            Password = "secret123",
            ConfirmPassword = "secret123",
            StallName = "Kusina ni Aling Nena",
            StallNumber = "12",
            Category = "Meals",
            Description = "Lutong bahay"
        };

        Assert.That(Validate(model), Is.Empty);
    }
}
