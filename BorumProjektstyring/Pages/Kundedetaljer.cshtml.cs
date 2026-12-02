using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages
{

    //TODO : Missing a connection to notes for projects and customers. Need to create a new repo for notes and connect it here.
    public class CustomerDetailsPageModel : PageModel
    {
        private readonly CustomerRepo _customerRepo = new CustomerRepo();
        private readonly ProjectRepo _projectRepo = new ProjectRepo();
        private readonly StatusRepo _statusRepo = new StatusRepo();
        private readonly UserRepo _userRepo = new UserRepo();

        public CustomerDetailsPageModel(CustomerRepo customerRepo, ProjectRepo projectRepo, StatusRepo statusRepo, UserRepo userRepo)
        {
            _customerRepo = customerRepo;
            _projectRepo = projectRepo;
            _statusRepo = statusRepo;
            _userRepo = userRepo;
        }



        public Customer Customer { get; private set; }

        public List<Project> AllProjects { get; private set; } = new();
        public List<Project> Projects { get; private set; } = new();

        [BindProperty]
        public int ProjectId { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Projektnavnet skal udfyldes.")]
        [RegularExpression(@"^[\p{L}][\p{L}\s\-']*$", ErrorMessage = "Titel på projekt skal starte med et bokstav")]
        [StringLength(300, ErrorMessage = "Navnet må ikke fylde mere end 300 tegn.")]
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

        public Project? SelectedProject { get; private set; }
        public List<Status> Statuses { get; private set; } = new();
        public List<User> Users { get; private set; } = new();
        public bool ShowCreateForm { get; private set; }
        public bool ShowEditForm { get; private set; }


        // Properties for filtering
        public string TypeFilter { get; private set; } = string.Empty;
        public string AssigneeFilter { get; private set; } = string.Empty;
        public string CustomerFilter { get; private set; } = string.Empty;



        public IActionResult OnPostCreateProjectToCustomer(int id)
        {
            var customer = _customerRepo.GetById(id);
            if (customer == null)
            {
                return NotFound();
            }

            Customer = customer;
            AllProjects = _projectRepo.GetProjectsByCustomerId(id).ToList();
            Projects = AllProjects
                .OrderBy(project => project.ProjectTitle)
                .ToList();
            Statuses = new StatusRepo().GetAll();
            Users = new UserRepo().GetAll();
            ShowCreateForm = true;

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var project = new Project
            {
                ProjectTitle = ProjectTitle,
                Type = Type,
                StartDate = StartDate!.Value,
                History = History ?? string.Empty,
                CustomerId = id,
                OwnerUserId = OwnerUserId,
                StatusId = StatusId
            };
            _projectRepo.Add(project);

            return RedirectToPage("/Kundedetaljer", new { id = customer.CustomerId });
        }


        // id comes from the URL: /CustomerDetailsPage/3
        public IActionResult OnGet(
            int id,
            string? typeFilter = null,
            string? assigneeFilter = null,
            string? customerFilter = null,
            bool showCreateForm = false,
            bool showEditForm = false,
            int? selectedProjectId = null)
        {
            Customer = _customerRepo.GetById(id);
            if (Customer == null)
            {
                return NotFound();
            }

            AllProjects = _projectRepo.GetProjectsByCustomerId(id).ToList();
            TypeFilter = typeFilter ?? string.Empty;
            AssigneeFilter = assigneeFilter ?? string.Empty;
            CustomerFilter = customerFilter ?? string.Empty;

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

            Projects = filteredProjects
                .OrderBy(project => project.ProjectTitle)
                .ToList();
            // Resolve selections only from this customer's projects, independent of active list filters.
            SelectedProject = selectedProjectId.HasValue
                ? AllProjects.FirstOrDefault(project => project.ProjectId == selectedProjectId.Value)
                : null;
            Statuses = _statusRepo.GetAll();
            Users = _userRepo.GetAll();
            ShowCreateForm = showCreateForm;
            // Edit mode is available only for a project selected from this customer's project list.
            ShowEditForm = showEditForm && SelectedProject is not null;

            if (ShowCreateForm)
            {
                CustomerId = Customer.CustomerId;
            }

            // Pre-fill the edit form with the selected project's current values.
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

            return Page();
        }

        // Validate and save the edited project, keeping it scoped to the current customer.
        public IActionResult OnPostUpdateOnCustomer(int id)
        {
            Customer = _customerRepo.GetById(id);
            if (Customer == null)
            {
                return NotFound();
            }

            AllProjects = _projectRepo.GetProjectsByCustomerId(id).ToList();
            Projects = AllProjects
                .OrderBy(project => project.ProjectTitle)
                .ToList();
            SelectedProject = Projects.FirstOrDefault(project => project.ProjectId == ProjectId);
            if (SelectedProject == null)
            {
                return NotFound();
            }

            Statuses = _statusRepo.GetAll();
            Users = _userRepo.GetAll();
            // Rebuild the edit view if validation fails so the form and dropdowns remain available.
            ShowEditForm = true;

            if (CustomerId != id)
            {
                ModelState.AddModelError(string.Empty, "Projektet skal være knyttet til den valgte kunde.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Keep the project associated with the customer in the page URL.
            var updatedProject = new Project
            {
                ProjectId = ProjectId,
                ProjectTitle = ProjectTitle,
                Type = Type,
                StartDate = StartDate!.Value,
                History = History,
                CustomerId = id,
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

                // Return to the customer page with the updated project still selected.
                return RedirectToPage("/Kundedetaljer", new { id = Customer.CustomerId, selectedProjectId = ProjectId });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }

            return Page();
        }

        //Add a method to delete a project from the customer details page. This method should ensure that the project belongs to the customer before deleting it, and it should redirect back to the customer details page after deletion.

        public IActionResult OnPostDelete(int id)
        {
            var customer = _customerRepo.GetById(id);
            if (customer == null || ProjectId <= 0)
            {
                return NotFound();
            }

            // Confirm the selected project belongs to this customer before deleting it.
            var project = _projectRepo.GetProjectsByCustomerId(id)
                .FirstOrDefault(item => item.ProjectId == ProjectId);
            if (project == null)
            {
                return NotFound();
            }

            // Delete only the project; its assigned user is not deleted.
            _projectRepo.Delete(project.ProjectId);
            return RedirectToPage("/Kundedetaljer", new { id = customer.CustomerId });
        }

    }
}