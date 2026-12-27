namespace BorumProjektstyring.Pages.Inputs;

public sealed class TaskNoteInput
{
    public int TaskId { get; set; }

    public DateTime Date { get; set; }

    public string? Description { get; set; }
}
