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

    public ProjekterModel(ProjectRepo projectRepo, UserRepo userRepo, StatusRepo statusRepo)
    {
        _projectRepo = projectRepo;
        _userRepo = userRepo;
        _statusRepo = statusRepo;
    }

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

    public List<Project> AllProjects { get; private set; } = new();
    public List<Project> Projects { get; private set; } = new();
    public List<User> Users { get; private set; } = new();
    public List<Status> Statuses { get; private set; } = new();
    public Project? SelectedProject { get; private set; }
    public int TotalProjectCount => AllProjects.Count;
    public string TypeFilter { get; private set; } = string.Empty;
    public string AssigneeFilter { get; private set; } = string.Empty;
    public string CustomerFilter { get; private set; } = string.Empty;

    // Properties for filtering

    public string SortDirection { get; private set; } = "desc";
    public string NextSortDirection => SortDirection == "asc" ? "desc" : "asc";
    public bool ShowCreateForm { get; private set; }
    public bool ShowEditForm { get; private set; }

    public void OnGet(
        string? typeFilter,
        string? assigneeFilter,
        string? customerFilter,
        string? sortDirection,
        int? selectedProjectId,
        bool showCreateForm = false,
        bool showEditForm = false)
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

    public IActionResult OnPostDelete()
    {
        if (ProjectId <= 0 || _projectRepo.GetById(ProjectId) == null)
        {
            return NotFound();
        }

        _projectRepo.Delete(ProjectId);
        return RedirectToPage("/Projekter");
    }
}
