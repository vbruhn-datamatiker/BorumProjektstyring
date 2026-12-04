using ClassLib.Model;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class AbsenceValidationTests
{
    [Theory]
    [InlineData(AbsenceTypes.Sickness)]
    [InlineData(AbsenceTypes.Vacation)]
    public void Validate_AllowsValidAbsence(string discriminator)
    {
        var absence = ValidAbsence();
        absence.Discriminator = discriminator;

        absence.Validate();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsNonPositiveUserId(int userId)
    {
        var absence = ValidAbsence();
        absence.UserId = userId;

        Assert.Throws<ArgumentException>(() => absence.Validate());
    }

    [Fact]
    public void Validate_RejectsDefaultDate()
    {
        var absence = ValidAbsence();
        absence.Date = default;

        Assert.Throws<ArgumentException>(() => absence.Validate());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Other")]
    public void Validate_RejectsInvalidDiscriminator(string? discriminator)
    {
        var absence = ValidAbsence();
        absence.Discriminator = discriminator!;

        Assert.Throws<ArgumentException>(() => absence.Validate());
    }

    private static Absence ValidAbsence() => new()
    {
        UserId = 42,
        Date = new DateTime(2025, 1, 2),
        Discriminator = AbsenceTypes.Sickness
    };
}
