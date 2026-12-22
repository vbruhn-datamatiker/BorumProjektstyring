using ClassLib.Model;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class NoteValidationTests
{
    [Fact]
    public void Validate_AllowsDailyExtraWorkNote()
    {
        var note = ValidNote();

        note.Validate();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsInvalidOwnerId(int ownerUserId)
    {
        var note = ValidNote();
        note.OwnerUserId = ownerUserId;

        Assert.Throws<ArgumentException>(() => note.Validate());
    }

    [Fact]
    public void Validate_RejectsMissingDescription()
    {
        var note = ValidNote();
        note.Description = " ";

        Assert.Throws<ArgumentException>(() => note.Validate());
    }

    [Fact]
    public void Validate_RejectsTitleLongerThanDatabaseLimit()
    {
        var note = ValidNote();
        note.Title = new string('x', 151);

        Assert.Throws<ArgumentException>(() => note.Validate());
    }

    private static Note ValidNote() => new()
    {
        OwnerUserId = 42,
        Title = Note.DailyExtraWorkTitle,
        Description = "Arbejde udført uden for normal arbejdstid."
    };
}
