using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;

namespace BorumProjektstyring.Pages;

//[Authorize(Roles = "Bruger")]
public class ProjekterModel : PageModel
{
 
    private readonly ProjectRepo _projectRepo;
    private readonly UserRepo _userRepo;
    private readonly StatusRepo _statusRepo;
    private readonly NoteRepo _noteRepo;

    public ProjekterModel(ProjectRepo projectRepo, UserRepo userRepo, StatusRepo statusRepo, NoteRepo noteRepo)
    {
        _projectRepo = projectRepo;
        _userRepo = userRepo;
        _statusRepo = statusRepo;
        _noteRepo = noteRepo;
    }


    // Properties for Project creation and editing
    [BindProperty]
    public int ProjectId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Projektnavnet skal udfyldes.")]
    [RegularExpression(@"^[\p{L}][\p{L}\s\-']*$", ErrorMessage ="Titel på projekt skal starte med et bokstav")]
    [StringLength(300, ErrorMessage ="Navnet må ikke fylde mere end 300 tegn.")]
    public string ProjectTitle { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Projekttype skal udfyldes.")]
    public string Type { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Startdato skal udfyldes.")]
    public DateTime? StartDate { get; set; }

    [BindProperty]
    public string History { get; set; } = string.Empty;

    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Projekt kan ikke oprettes uden en kunde tilvalgt.")]
    public int CustomerId { get; set; }

    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Der skal tilvælges en ansvarlig på projektet.")]
    public int OwnerUserId { get; set; }

    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Vælg en projektstatus.")]
    public int StatusId { get; set; }


    // Properties for displaying projects and filtering
    public List<Project> AllProjects { get; private set; } = new();
    public List<Project> Projects { get; private set; } = new();
    public List<User> Users { get; private set; } = new();
    public List<Status> Statuses { get; private set; } = new();
    public Project? SelectedProject { get; private set; }

    // Property to get the total count of projects
    public int TotalProjectCount => AllProjects.Count;

    // Properties for filtering
    public string TypeFilter { get; private set; } = string.Empty;
    public string AssigneeFilter { get; private set; } = string.Empty;
    public string CustomerFilter { get; private set; } = string.Empty;

    // Properties for filtering

    public string SortDirection { get; private set; } = "desc";
    public string NextSortDirection => SortDirection == "asc" ? "desc" : "asc";
    public bool ShowCreateForm { get; private set; }
    public bool ShowEditForm { get; private set; }

    // Properties used to create a note for the selected project
    [BindProperty]
    [Required(ErrorMessage = "Projektnavnet skal udfyldes.")]
    [RegularExpression(@"^[a-zA-ZæøåÆØÅ].{0,19}$", ErrorMessage = "Titel på projekt skal starte med et bokstav")]
    [StringLength(20, ErrorMessage = "Navnet må ikke fylde mere end 20 tegn.")]
    public string NoteTitle { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Beskrivelse skal udfyldes.")]
    [StringLength(250, ErrorMessage = "Beskrivelsen må ikke fylde mere end 250 tegn.")]
    public string NoteDescription { get; set; } = string.Empty;

    public bool ShowCreateNoteForm { get; private set; }
    public List<Note> SelectedProjectNotes { get; private set; } = new();

    #region OnGet Method
    public void OnGet(
        string? typeFilter,
        string? assigneeFilter,
        string? customerFilter,
        string? sortDirection,
        int? selectedProjectId,
        bool showCreateForm = false,
        bool showEditForm = false,
        bool showCreateNoteForm = false)
    {

        // Gets the data from the database / repos
        AllProjects = _projectRepo.GetAll();
        Users = _userRepo.GetAll();
        Statuses = _statusRepo.GetAll();

        // Stores incomming filtervalues in the page properties so UI can remember what was selected
        // if a filter is null, it defaults to an empty string to avoid null reference
        TypeFilter = typeFilter ?? string.Empty;
        AssigneeFilter = assigneeFilter ?? string.Empty;
        CustomerFilter = customerFilter ?? string.Empty;

        // Sets the Sort direction 
        SortDirection = string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";

        // Looks if the "CreateFrom" should be visible or hidden 
        ShowCreateForm = showCreateForm;
        SelectedProject = selectedProjectId.HasValue
            ? AllProjects.FirstOrDefault(project => project.ProjectId == selectedProjectId.Value)
            : null;

        // Looks if there is notes for the selected project and gets them from the NoteRepo
        if (SelectedProject is not null)
        {
            SelectedProjectNotes = _noteRepo.GetNotesByProjectId(SelectedProject.ProjectId);
            ShowCreateNoteForm = showCreateNoteForm;
        }
        else
        {
            SelectedProjectNotes = new List<Note>();
            ShowCreateNoteForm = false;
        }


            ShowEditForm = showEditForm && SelectedProject is not null;
        if (ShowEditForm)
        {
            ProjectId = SelectedProject!.ProjectId;
            ProjectTitle = SelectedProject.ProjectTitle;
            Type = SelectedProject.Type;
            StartDate = SelectedProject.StartDate;
            History = SelectedProject.History ?? string.Empty;
            CustomerId = SelectedProject.CustomerId;
            OwnerUserId = SelectedProject.OwnerUserId;
            StatusId = SelectedProject.StatusId;
        }

        // Starts building the filtered query from the full list of projects.
        var filteredProjects = AllProjects.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(TypeFilter))
        {
            filteredProjects = filteredProjects.Where(project => project.Type == TypeFilter);
        }

        if (!string.IsNullOrWhiteSpace(AssigneeFilter))
        {
            filteredProjects = filteredProjects.Where(project => project.OwnerUser?.Name == AssigneeFilter);
        }

        if (!string.IsNullOrWhiteSpace(CustomerFilter))
        {
            filteredProjects = filteredProjects.Where(project => project.Customer?.Name == CustomerFilter);
        }

        /// <summary>
        /// We use the StringComparer since danish langauge contains ÆØÅ, and we need to be able to reead this.
        /// </summary>
    
        var danishNameComparer = StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), ignoreCase: true);
        Projects = (SortDirection == "asc"
                ? filteredProjects.OrderBy(project => project.ProjectTitle, danishNameComparer)
                : filteredProjects.OrderByDescending(project => project.ProjectTitle, danishNameComparer))
            .ToList();
    }
    #endregion

    #region OnPostCreateProject Method
    public IActionResult OnPostCreateProject()
    {
        if (!ModelState.IsValid)
        {
            return ShowFormAgain();
        }

        var newProject = new Project
        {
            ProjectTitle = ProjectTitle,
            Type = Type,
            StartDate = StartDate!.Value,
            History = History,
            CustomerId = CustomerId,
            OwnerUserId = OwnerUserId,
            StatusId = StatusId
        };

        try
        {
            _projectRepo.Add(newProject);
            return RedirectToPage("/Projekter");
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Projektet kunne ikke oprettes. Kontrollér Kunde-ID, ansvarlig og projektstatus.");

        }
        return ShowFormAgain();
    }
    #endregion

    #region ShowFormAgain Method

    private IActionResult ShowFormAgain()
    {
        AllProjects = _projectRepo.GetAll();
        Projects = AllProjects
            .OrderByDescending(project => project.ProjectTitle, StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), ignoreCase: true))
            .ToList();
        Users = _userRepo.GetAll();
        Statuses = _statusRepo.GetAll();
        ShowCreateForm = true;
        return Page();
    }
    #endregion

    #region OnPostUpdate Method - For Projekt

    public IActionResult OnPostUpdate()
    {
        if(ProjectId <= 0)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return ShowEditFormAgain();
        }
        var updatedProject = new Project
        {
            ProjectId = ProjectId, // Important so EF Core matches the primary key in SetValues()
            ProjectTitle = ProjectTitle,
            Type = Type,
            StartDate = StartDate!.Value,
            History = History,
            CustomerId = CustomerId,
            OwnerUserId = OwnerUserId,
            StatusId = StatusId
        };

        try
        {
            var result = _projectRepo.Update(updatedProject, ProjectId);
            if (result == null)
            {
                return NotFound();
            }

            return RedirectToPage("/Projekter", new { selectedProjectId = ProjectId });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Projektet kunne ikke opdateres. Kontrollér Kunde-ID, ansvarlig og projektstatus.");
        }

        return ShowEditFormAgain();
    }
    #endregion

    #region ShowEditFormAgain Method
    private IActionResult ShowEditFormAgain()
    {
        AllProjects = _projectRepo.GetAll();
        Projects = AllProjects
            .OrderByDescending(project => project.ProjectTitle, StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), ignoreCase: true))
            .ToList();
        Users = _userRepo.GetAll();
        Statuses = _statusRepo.GetAll();
        SelectedProject = AllProjects.FirstOrDefault(p => p.ProjectId == ProjectId);
        ShowEditForm = SelectedProject is not null;
        return Page();
    }
    #endregion

    #region OnPostCreateNote Method
    public IActionResult OnPostCreateNote(
        int selectedProjectId,
        string? typeFilter,
        string? assigneeFilter,
        string? customerFilter,
        string? sortDirection)
    {
        // Confirm that the submitted project exists before associating the note with it.
        var selectedProject = _projectRepo.GetById(selectedProjectId);
        if (selectedProject is null)
        {
            return NotFound();
        }

        //Validate only the note fields against their requirements.
        var hasNoteValidationErrors = false;
        if (string.IsNullOrWhiteSpace(NoteTitle))
        {
            ModelState.AddModelError(nameof(NoteTitle), "Skriv en titel til noten.");
            hasNoteValidationErrors = true;
        }
        else if (NoteTitle.Length > 150)
        {
            ModelState.AddModelError(nameof(NoteTitle), "Titlen må højst være 150 tegn.");
            hasNoteValidationErrors = true;
        }

        if (string.IsNullOrWhiteSpace(NoteDescription))
        {
            ModelState.AddModelError(nameof(NoteDescription), "Skriv en beskrivelse til noten.");
            hasNoteValidationErrors = true;
        }

        if (hasNoteValidationErrors)
        {
            // Reload the selected project and its notes while keeping validation messages visible.
            OnGet(typeFilter, assigneeFilter, customerFilter, sortDirection, selectedProjectId, showCreateNoteForm: true);
            return Page();
        }

        var newNote = new Note
        {
            Title = NoteTitle.Trim(),
            Description = NoteDescription.Trim(),
            ProjectId = selectedProject.ProjectId,
            OwnerUserId = selectedProject.OwnerUserId
        };

        try
        {
            _noteRepo.Add(newNote);
            return RedirectToPage("/Projekter", new
            {
                selectedProjectId,
                typeFilter,
                assigneeFilter,
                customerFilter,
                sortDirection
            });
        }
        catch(ArgumentException ex)
        {
            ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            OnGet(typeFilter, assigneeFilter, customerFilter, sortDirection, selectedProjectId, showCreateNoteForm: true);
            return Page();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Noten kunne ikke gemmes. Prøv igen.");
            OnGet(typeFilter, assigneeFilter, customerFilter, sortDirection, selectedProjectId, showCreateNoteForm: true);
            return Page();
        }
    }
    #endregion

    #region OnPostDelete Method - For Projekt

    public IActionResult OnPostDelete()
    {
        if (ProjectId <= 0 || _projectRepo.GetById(ProjectId) == null)
        {
            return NotFound();
        }

        _projectRepo.Delete(ProjectId);
        return RedirectToPage("/Projekter");
    }
    #endregion
}
