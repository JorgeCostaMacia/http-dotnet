using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using JorgeCostaMacia.Http.ProblemDetails.Infrastructure.Helpers;

namespace JorgeCostaMacia.Http.ProblemDetails.Tests.Infrastructure.Helpers;

file sealed record Address(string StreetName);

file sealed record Line(string ProductName);

file sealed record Customer(
    string FirstName,
    Address Address,
    IReadOnlyList<Line> Lines
);

file sealed class AddressValidator : AbstractValidator<Address>
{
    public AddressValidator()
    {
        RuleFor(address => address.StreetName).NotEmpty();
    }
}

file sealed class LineValidator : AbstractValidator<Line>
{
    public LineValidator()
    {
        RuleFor(line => line.ProductName).NotEmpty();
    }
}

file sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(customer => customer.FirstName).NotEmpty();
        RuleFor(customer => customer.Address).SetValidator(new AddressValidator());
        RuleForEach(customer => customer.Lines).SetValidator(new LineValidator());
    }
}

public sealed class ValidationErrorsHelperTests
{
    private static Dictionary<string, string[]> Errors()
    {
        Customer customer = new Customer(
            string.Empty,
            new Address(string.Empty),
            new List<Line> { new Line("Book"), new Line(string.Empty) });
        ValidationResult result = new CustomerValidator().Validate(customer);

        return ValidationErrorsHelper.Build(result.Errors, JsonNamingPolicy.CamelCase);
    }

    [Fact]
    public void Build_WithAFluentValidationMessage_NamesTheJsonPathInPlaceOfTheDisplayName()
    {
        Dictionary<string, string[]> errors = Errors();

        string message = Assert.Single(errors["firstName"]);
        Assert.StartsWith("'firstName' ", message, StringComparison.Ordinal);
        Assert.DoesNotContain("First Name", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithANestedProperty_ConvertsEachSegmentOfThePath()
    {
        Dictionary<string, string[]> errors = Errors();

        Assert.StartsWith(
            "'address.streetName' ",
            Assert.Single(errors["address.streetName"]),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithACollectionItem_KeepsTheIndexInThePath()
    {
        Dictionary<string, string[]> errors = Errors();

        Assert.StartsWith(
            "'lines[1].productName' ",
            Assert.Single(errors["lines[1].productName"]),
            StringComparison.Ordinal);
        Assert.Equal(
            new string[] { "address.streetName", "firstName", "lines[1].productName" },
            errors.Keys.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Build_WithAMessageThatQuotesThePropertyName_NamesTheJsonPath()
    {
        Dictionary<string, string[]> errors = ValidationErrorsHelper.Build(
            new ValidationFailure[]
            {
                new ValidationFailure("Address.StreetName", "'Address.StreetName' is required.")
            },
            JsonNamingPolicy.CamelCase);

        Assert.Equal("'address.streetName' is required.", Assert.Single(errors["address.streetName"]));
    }

    [Fact]
    public void Build_WithAMessageThatQuotesNoName_KeepsTheMessage()
    {
        Dictionary<string, string[]> errors = ValidationErrorsHelper.Build(
            new ValidationFailure[] { new ValidationFailure("Email", "The domain is not allowed.") },
            JsonNamingPolicy.CamelCase);

        Assert.Equal("The domain is not allowed.", Assert.Single(errors["email"]));
    }

    [Fact]
    public void Build_WithARuleOnTheWholeModel_UsesAnEmptyKey()
    {
        Dictionary<string, string[]> errors = ValidationErrorsHelper.Build(
            new ValidationFailure[] { new ValidationFailure(string.Empty, "The order is closed.") },
            JsonNamingPolicy.CamelCase);

        Assert.Equal("The order is closed.", Assert.Single(errors[string.Empty]));
    }

    [Fact]
    public void Build_WithTheSnakeCasePolicy_ConvertsEachSegment()
    {
        Dictionary<string, string[]> errors = ValidationErrorsHelper.Build(
            new ValidationFailure[]
            {
                new ValidationFailure("Lines[0].ProductName", "'Lines[0].ProductName' is required.")
            },
            JsonNamingPolicy.SnakeCaseLower);

        Assert.Equal("'lines[0].product_name' is required.", Assert.Single(errors["lines[0].product_name"]));
    }
}
