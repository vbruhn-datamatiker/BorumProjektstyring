using ClassLib.Security;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValid_RejectsMissingPassword(string? password)
    {
        AssertInvalid(password, "Adgangskoden skal udfyldes.");
    }

    [Fact]
    public void IsValid_RejectsPasswordShorterThanMinimum()
    {
        AssertInvalid(new string('a', PasswordPolicy.MinimumLength - 1),
            $"Adgangskoden skal være mindst {PasswordPolicy.MinimumLength} tegn.");
    }

    [Fact]
    public void IsValid_RejectsPasswordLongerThanMaximum()
    {
        AssertInvalid("A1!" + new string('a', PasswordPolicy.MaximumLength - 2),
            $"Adgangskoden må højst være {PasswordPolicy.MaximumLength} tegn.");
    }

    [Fact]
    public void IsValid_RejectsPasswordWithoutUppercaseLetter()
    {
        AssertInvalid("validpass1!", "Adgangskoden skal indeholde mindst ét stort bogstav.");
    }

    [Fact]
    public void IsValid_RejectsPasswordWithoutSpecialCharacter()
    {
        AssertInvalid("Validpass1", "Adgangskoden skal indeholde mindst ét specialtegn.");
    }

    [Fact]
    public void IsValid_RejectsPasswordWithoutNumber()
    {
        AssertInvalid("Validpass!", "Adgangskoden skal indeholde mindst ét tal.");
    }

    [Theory]
    [InlineData("Validpass1!")]
    public void IsValid_AcceptsPasswordAtMinimumLength(string password)
    {
        Assert.True(PasswordPolicy.IsValid(password, out var error));
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public void IsValid_AcceptsPasswordAtMaximumLength()
    {
        var password = "A1!" + new string('a', PasswordPolicy.MaximumLength - 3);

        Assert.True(PasswordPolicy.IsValid(password, out var error));
        Assert.Equal(string.Empty, error);
    }

    private static void AssertInvalid(string? password, string expectedError)
    {
        Assert.False(PasswordPolicy.IsValid(password, out var error));
        Assert.Equal(expectedError, error);
    }
}
