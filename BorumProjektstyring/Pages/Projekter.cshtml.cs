using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using BorumProjektstyring.Pages.Inputs;

namespace BorumProjektstyring.Pages;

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
    public ProjektInput projektInput { get; set; } = new();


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

    // Properties for sorting

    public string SortDirection { get; private set; } = "desc";
    public string NextSortDirection => SortDirection == "asc" ? "desc" : "asc";
    public bool ShowCreateForm { get; private set; }
    public bool ShowEditForm { get; private set; }

    // Properties used to create a note for the selected project
    [BindProperty]
    public NoteInput noteInput { get; set; } = new();

    public bool ShowCreateNoteForm { get; private set; }
    public bool ShowNotes { get; private set; }
    public int? EditingNoteId { get; private set; }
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
        bool showCreateNoteForm = false,
        bool showNotes = false)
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
            ShowNotes = showNotes;
        }
        else
        {
            SelectedProjectNotes = new List<Note>();
            ShowCreateNoteForm = false;
            ShowNotes = false;
        }


        ShowEditForm = showEditForm && SelectedProject is not null;
        if (ShowEditForm)
        {
            projektInput.ProjectId = SelectedProject!.ProjectId;
            projektInput.ProjectTitle = SelectedProject.ProjectTitle;
            projektInput.Type = SelectedProject.Type;
            projektInput.StartDate = SelectedProject.StartDate;
            projektInput.History = SelectedProject.History ?? string.Empty;
            projektInput.CustomerId = SelectedProject.CustomerId;
            projektInput.OwnerUserId = SelectedProject.OwnerUserId;
            projektInput.StatusId = SelectedProject.StatusId;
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
            ProjectTitle = projektInput.ProjectTitle,
            Type = projektInput.Type,
            StartDate = projektInput.StartDate!.Value,
            History = projektInput.History,
            CustomerId = projektInput.CustomerId,
            OwnerUserId = projektInput.OwnerUserId,
            StatusId = projektInput.StatusId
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
        if (projektInput.ProjectId <= 0)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return ShowEditFormAgain();
        }
        var updatedProject = new Project
        {
            ProjectId = projektInput.ProjectId, // Important so EF Core matches the primary key in SetValues()
            ProjectTitle = projektInput.ProjectTitle,
            Type = projektInput.Type,
            StartDate = projektInput.StartDate!.Value,
            History = projektInput.History,
            CustomerId = projektInput.CustomerId,
            OwnerUserId = projektInput.OwnerUserId,
            StatusId = projektInput.StatusId
        };

        try
        {
            var result = _projectRepo.Update(updatedProject, projektInput.ProjectId);
            if (result == null)
            {
                return NotFound();
            }

            return RedirectToPage("/Projekter", new { selectedProjectId = projektInput.ProjectId });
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
        SelectedProject = AllProjects.FirstOrDefault(p => p.ProjectId == projektInput.ProjectId);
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
        if (string.IsNullOrWhiteSpace(noteInput.Title))
        {
            ModelState.AddModelError(nameof(noteInput.Title), "Skriv en titel til noten.");
            hasNoteValidationErrors = true;
        }
        else if (noteInput.Title.Length > 150)
        {
            ModelState.AddModelError(nameof(noteInput.Title), "Titlen må højst være 150 tegn.");
            hasNoteValidationErrors = true;
        }

        if (string.IsNullOrWhiteSpace(noteInput.Description))
        {
            ModelState.AddModelError(nameof(noteInput.Description), "Skriv en beskrivelse til noten.");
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
            Title = noteInput.Title.Trim(),
            Description = noteInput.Description.Trim(),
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
        catch (ArgumentException ex)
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
        if (projektInput.ProjectId <= 0 || _projectRepo.GetById(projektInput.ProjectId) == null)
        {
            return NotFound();
        }

        _projectRepo.Delete(projektInput.ProjectId);
        return RedirectToPage("/Projekter");
    }
    #endregion



    #region OnPostDeleteNote Method
    public IActionResult OnPostDeleteNote(
        int selectedProjectId,
        int noteId,
        string? typeFilter = null,
        string? assigneeFilter = null,
        string? customerFilter = null,
        string? sortDirection = null)
    {
        var selectedProject = _projectRepo.GetById(selectedProjectId);
        if (selectedProject is null)
        {
            return NotFound();
        }

        // Only delete a note that belongs to the selected project.
        var note = _noteRepo.GetNotesByProjectId(selectedProject.ProjectId)
            .FirstOrDefault(item => item.NoteId == noteId);
        if (note is null)
        {
            return NotFound();
        }

        _noteRepo.Delete(note.NoteId);
        return RedirectToPage("/Projekter", new
        {
            selectedProjectId,
            typeFilter,
            assigneeFilter,
            customerFilter,
            sortDirection,
            showNotes = true
        });
    }
    #endregion


    #region OnPostUpdateNote() - For Note

    public IActionResult OnPostUpdateNote(int id,
            int selectedProjectId,
            int noteId,
            NoteInput noteInput,
            string? typeFilter = null,
            string? assigneeFilter = null,
            string? customerFilter = null,
            string? sortDirection = null)  // NoteInput is bound to the form data for updating a note
    {

        var project = _projectRepo.GetProjectsByCustomerId(id)
            .FirstOrDefault(project => project.ProjectId == selectedProjectId);
        if (project == null)
        {
            return NotFound();
        }

        var noteToUpdate = _noteRepo.GetNotesByProjectId(project.ProjectId)
            .FirstOrDefault(NoteToUpdate => NoteToUpdate.NoteId == noteId);

        if (noteToUpdate == null)
        {
            return NotFound();
        }

        ModelState.Clear(); // Clear previous model state to avoid conflicts with the bound NoteInput
        if (TryValidateModel(noteInput, nameof(noteInput))) // Validate the NoteInput model
        {
            noteToUpdate.Title = noteInput.Title.Trim();
            noteToUpdate.Description = noteInput.Description.Trim();

            try
            {
                _noteRepo.Update(noteToUpdate, noteId);
                return RedirectToPage("/Projekter", new
                {
                    selectedProjectId,
                    typeFilter,
                    assigneeFilter,
                    customerFilter,
                    sortDirection,
                    showNotes = true
                });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Noten kunne ikke opdateres. Prøv igen.");
            }
        }

        OnGet(typeFilter, assigneeFilter, customerFilter, sortDirection,
            selectedProjectId: selectedProjectId, showNotes: true);
        EditingNoteId = noteId;
        var displayedNote = SelectedProjectNotes.FirstOrDefault(item => item.NoteId == noteId);
        if (displayedNote != null)
        {
            displayedNote.Title = noteInput.Title;
            displayedNote.Description = noteInput.Description;
        }

        return Page();
    }
    #endregion



}
