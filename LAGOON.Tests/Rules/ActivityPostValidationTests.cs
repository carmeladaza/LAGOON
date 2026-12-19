using System.ComponentModel.DataAnnotations;
using LAGOON.Models;

namespace LAGOON.Tests.Rules;

[TestFixture]
public class ActivityPostValidationTests
{
    private static ActivityPostInputModel ValidPost()
    {
        return new ActivityPostInputModel
        {
            Title = "Org Fair",
            PostedByName = "PUP CS Society",
            PostType = "Event",
            Description = "Booths and games",
            Date = DateTime.Today.AddDays(3),
            Time = new TimeSpan(10, 0, 0),
            Location = "Lagoon area"
        };
    }

    private static List<ValidationResult> Validate(ActivityPostInputModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Test]
    public void Validate_FutureEvent_HasNoErrors()
    {
        Assert.That(Validate(ValidPost()), Is.Empty);
    }

    [Test]
    public void Validate_PastDate_FailsOnDate()
    {
        var model = ValidPost();
        model.Date = DateTime.Today.AddDays(-1);

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(ActivityPostInputModel.Date)));
    }

    [Test]
    public void Validate_SalesRelatedEvent_FailsBecauseOnlyLatagCanSell()
    {
        var model = ValidPost();
        model.IsSalesRelated = true;
        model.ItemDescription = "Shirts";

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(ActivityPostInputModel.IsSalesRelated)));
    }

    [Test]
    public void Validate_SalesLatagWithoutItem_FailsOnItemDescription()
    {
        var model = ValidPost();
        model.PostType = "Latag";
        model.IsSalesRelated = true;

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(ActivityPostInputModel.ItemDescription)));
    }

    [TestCase("Latag")]
    [TestCase("latag")]
    public void Validate_SalesLatagWithItem_HasNoErrors(string postType)
    {
        var model = ValidPost();
        model.PostType = postType;
        model.IsSalesRelated = true;
        model.ItemDescription = "Handmade keychains";

        Assert.That(Validate(model), Is.Empty);
    }

    [Test]
    public void Validate_MissingTitle_FailsOnTitle()
    {
        var model = ValidPost();
        model.Title = "";

        var errors = Validate(model);

        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(ActivityPostInputModel.Title)));
    }
}
