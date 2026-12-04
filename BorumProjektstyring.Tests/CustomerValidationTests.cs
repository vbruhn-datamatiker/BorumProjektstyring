using ClassLib.Model;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class CustomerValidationTests
{
    [Fact]
    public void Validate_AllowsValidCustomer()
    {
        ValidCustomer().Validate();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RejectsMissingName(string? name)
    {
        // ARRANGE
        var customer = ValidCustomer();
        customer.Name = name!;

        // ACT & ASSERT
        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Fact]
    public void Validate_RejectsNameLongerThanMaximum()
    {
        var customer = ValidCustomer();
        customer.Name = new string('a', 151);

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Fact]
    public void Validate_RejectsContactPersonLongerThanMaximum()
    {
        var customer = ValidCustomer();
        customer.ContactPerson = new string('a', 151);

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("person@@example.com")]
    public void Validate_RejectsInvalidEmail(string email)
    {
        var customer = ValidCustomer();
        customer.Email = email;

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Fact]
    public void Validate_RejectsEmailLongerThanMaximum()
    {
        var customer = ValidCustomer();
        customer.Email = new string('a', 257);

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Fact]
    public void Validate_AllowsMissingOptionalContactInformation()
    {
        var customer = ValidCustomer();
        customer.ContactPerson = " ";
        customer.Email = " ";
        customer.Phone = " ";
        customer.Website = null;

        customer.Validate();
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("12345678a")]
    [InlineData("12345678/")]
    public void Validate_RejectsInvalidPhone(string phone)
    {
        var customer = ValidCustomer();
        customer.Phone = phone;

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Fact]
    public void Validate_RejectsPhoneLongerThanMaximum()
    {
        var customer = ValidCustomer();
        customer.Phone = new string('1', 21);

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Fact]
    public void Validate_RejectsWebsiteLongerThanMaximum()
    {
        var customer = ValidCustomer();
        customer.Website = new string('a', 256);

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsNonPositiveOwnerId(int ownerId)
    {
        var customer = ValidCustomer();
        customer.OwnerId = ownerId;

        Assert.Throws<ArgumentException>(() => customer.Validate());
    }

    private static Customer ValidCustomer() => new()
    {
        Name = "Borum",
        ContactPerson = "Jane Doe",
        Email = "jane@example.com",
        Phone = "+45 1234 5678",
        Website = "https://example.com",
        OwnerId = 42
    };
}
