namespace BorumProjektstyring.Pages.Inputs;

public sealed class TimeEntryInput
{
    public int TaskId { get; set; }

    public DateTime Date { get; set; }

    public string? Type { get; set; }

    public decimal Hours { get; set; }
}
