using BorumProjektstyring.Pages.Inputs;
using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages
{

    // Notes are loaded for the selected project and managed through the note repository.
    public class CustomerDetailsPageModel : PageModel
    {
        private readonly CustomerRepo _customerRepo = new CustomerRepo();
        private readonly ProjectRepo _projectRepo = new ProjectRepo();
        private readonly StatusRepo _statusRepo = new StatusRepo();
        private readonly UserRepo _userRepo = new UserRepo();

        private readonly NoteRepo _noteRepo = new NoteRepo();

        public CustomerDetailsPageModel(CustomerRepo customerRepo, ProjectRepo projectRepo, StatusRepo statusRepo, UserRepo userRepo, NoteRepo noteRepo)
        {
            _customerRepo = customerRepo;
            _projectRepo = projectRepo;
            _statusRepo = statusRepo;
            _userRepo = userRepo;
            _noteRepo = noteRepo;
        }



        public Customer Customer { get; private set; }

        public List<Project> AllProjects { get; private set; } = new();
        public List<Project> Projects { get; private set; } = new();


        // Bind properties for creating or editing a project, using the ProjektInput class from the Inputs folder.

        [BindProperty]
        public ProjektInput ProjektInput { get; set; } = new();

        public Project? SelectedProject { get; private set; }

        // Properties for Status and User lists to populate dropdowns in the create/edit forms
        public List<Status> Statuses { get; private set; } = new();
        public List<User> Users { get; private set; } = new();
        public bool ShowCreateForm { get; private set; }
        public bool ShowEditForm { get; private set; }


        // Properties for filtering
        public string TypeFilter { get; private set; } = string.Empty;
        public string AssigneeFilter { get; private set; } = string.Empty;
        public string CustomerFilter { get; private set; } = string.Empty;

        // Properties for creating and editing notes
        // NoteTitel and NoteDesc. may need to be converted into input class (see folder Inputs) to avoid conflicts with the ProjectTitle.
        // Note Id, titel and description are moved to the NoteInput class in the Inputs folder to avoid conflicts with ProjectTitle and other properties.

        [BindProperty]
        public NoteInput NoteInput { get; set; } = new();
        public bool ShowCreateNoteForm { get; private set; }
        public bool ShowNotes { get; private set; }
        public List<Note> SelectedProjectNotes { get; private set; } = new();


        #region OnPostCreateProjectToCustomer()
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

            ModelState.Clear();
            ProjektInput.CustomerId = id;
            if (!TryValidateModel(ProjektInput, nameof(ProjektInput)))
            {
                return Page();
            }

            var project = new Project
            {
                ProjectTitle = ProjektInput.ProjectTitle,
                Type = ProjektInput.Type,
                StartDate = ProjektInput.StartDate,
                History = ProjektInput.History ?? string.Empty,
                CustomerId = id,
                OwnerUserId = ProjektInput.OwnerUserId,
                StatusId = ProjektInput.StatusId
            };

            try
            {
                // Validate the submitted project before calling the repository.
                project.Validate();
                _projectRepo.Add(project);

                return RedirectToPage("/Kundedetaljer", new { id = customer.CustomerId });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
                return Page();
            }
        }
        #endregion

        #region OnGet()
        // id comes from the URL: /CustomerDetailsPage/3
        public IActionResult OnGet(
            int id,
            string? typeFilter = null,
            string? assigneeFilter = null,
            string? customerFilter = null,
            bool showCreateForm = false,
            bool showEditForm = false,
            int? selectedProjectId = null,
            bool showCreateNoteForm = false,
            bool showNotes = false)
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
            // Note actions are available only after choosing a project and opening its notes.
            ShowNotes = showNotes && SelectedProject is not null;
            // Edit mode is available only for a project selected from this customer's project list.
            ShowEditForm = showEditForm && SelectedProject is not null;


            if (ShowCreateForm)
            {
                ProjektInput.CustomerId = Customer.CustomerId;
            }


            // Looks if there is notes for the selected project and gets them from the NoteRepo
            // might convert to service class later if needed, but for now it is fine to keep it here.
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

            // Pre-fill the edit form with the selected project's current values.

            ShowEditForm = showEditForm && SelectedProject is not null;
            if (ShowEditForm)
            {
                ProjektInput.ProjectId = SelectedProject!.ProjectId;
                ProjektInput.ProjectTitle = SelectedProject.ProjectTitle;
                ProjektInput.Type = SelectedProject.Type;
                ProjektInput.StartDate = SelectedProject.StartDate;
                ProjektInput.History = SelectedProject.History ?? string.Empty;
                ProjektInput.CustomerId = SelectedProject.CustomerId;
                ProjektInput.OwnerUserId = SelectedProject.OwnerUserId;
                ProjektInput.StatusId = SelectedProject.StatusId;
            }


            return Page();
        }
        #endregion

        #region OnPostUpdateOnCustomer() Projekt.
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
            SelectedProject = Projects.FirstOrDefault(project => project.ProjectId == ProjektInput.ProjectId);
            if (SelectedProject == null)
            {
                return NotFound();
            }

            Statuses = _statusRepo.GetAll();
            Users = _userRepo.GetAll();
            // Rebuild the edit view if validation fails so the form and dropdowns remain available.
            ShowEditForm = true;

            // Validate only this form's model; NoteInput is also bound on the page but is not posted here.
            ModelState.Clear();
            if (!TryValidateModel(ProjektInput, nameof(ProjektInput)))
            {
                return Page();
            }

            if (ProjektInput.CustomerId != id)
            {
                ModelState.AddModelError(string.Empty, "Projektet skal være knyttet til den valgte kunde.");
                return Page();
            }

            // Keep the project associated with the customer in the page URL.
            var updatedProject = new Project
            {
                ProjectId = ProjektInput.ProjectId,
                ProjectTitle = ProjektInput.ProjectTitle,
                Type = ProjektInput.Type,
                StartDate = ProjektInput.StartDate, // Assuming StartDate is not null since it is required in ProjektInput
                History = ProjektInput.History,
                CustomerId = id,
                OwnerUserId = ProjektInput.OwnerUserId,
                StatusId = ProjektInput.StatusId
            };

            try
            {
                // Validate the submitted update before the repository mutates or saves it.
                updatedProject.Validate();

                var result = _projectRepo.Update(updatedProject, ProjektInput.ProjectId);
                if (result == null)
                {
                    return NotFound();
                }

                // Return to the customer page with the updated project still selected.
                return RedirectToPage("/Kundedetaljer", new { id = Customer.CustomerId, selectedProjectId = ProjektInput.ProjectId });
            }
            catch (ArgumentException ex)
            {
                // Show the Project validation error in the existing edit form.
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }

            return Page();
        }
        #endregion
        
        #region OnPostCreateNote()
        public IActionResult OnPostCreateNote(
            int id,
            int selectedProjectId,
            string? typeFilter,
            string? assigneeFilter,
            string? customerFilter)
        {
            var customer = _customerRepo.GetById(id);
            if (customer == null)
            {
                return NotFound();
            }

            var selectedProject = _projectRepo.GetProjectsByCustomerId(id)
                .FirstOrDefault(project => project.ProjectId == selectedProjectId);
            if (selectedProject == null)
            {
                return NotFound();
            }

            var hasNoteValidationErrors = false;
            if (string.IsNullOrWhiteSpace(NoteInput.Title))
            {
                ModelState.AddModelError(nameof(NoteInput.Title), "Skriv en titel til noten.");
                hasNoteValidationErrors = true;
            }
            else if (NoteInput.Title.Length > 150)
            {
                ModelState.AddModelError(nameof(NoteInput.Title), "Titlen må højst være 150 tegn.");
                hasNoteValidationErrors = true;
            }

            if (string.IsNullOrWhiteSpace(NoteInput.Description))
            {
                ModelState.AddModelError(nameof(NoteInput.Description), "Skriv en beskrivelse til noten.");
                hasNoteValidationErrors = true;
            }

            if (hasNoteValidationErrors)
            {
                OnGet(id, typeFilter, assigneeFilter, customerFilter,
                    selectedProjectId: selectedProjectId, showCreateNoteForm: true);
                return Page();
            }

            var note = new Note
            {
                Title = NoteInput.Title.Trim(),
                Description = NoteInput.Description.Trim(),
                ProjectId = selectedProject.ProjectId,
                OwnerUserId = selectedProject.OwnerUserId
            };

            try
            {
                _noteRepo.Add(note);
                return RedirectToPage("/Kundedetaljer", new
                {
                    id = customer.CustomerId,
                    selectedProjectId,
                    typeFilter,
                    assigneeFilter,
                    customerFilter
                });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Noten kunne ikke gemmes. Prøv igen.");
            }

            OnGet(id, typeFilter, assigneeFilter, customerFilter,
                selectedProjectId: selectedProjectId, showCreateNoteForm: true);
            return Page();
        }
        #endregion

        #region OnPostDeleteNote() - For Note
        // Delete a note only when it belongs to the project selected for this customer.
        public IActionResult OnPostDeleteNote(
            int id,
            int selectedProjectId,
            int noteId,
            string? typeFilter = null,
            string? assigneeFilter = null,
            string? customerFilter = null)
        {
            var customer = _customerRepo.GetById(id);
            if (customer == null)
            {
                return NotFound();
            }
            var selectedProject = _projectRepo.GetProjectsByCustomerId(id)
                .FirstOrDefault(project => project.ProjectId == selectedProjectId);
            if (selectedProject == null)
            {
                return NotFound();
            }
            var note = _noteRepo.GetNotesByProjectId(selectedProject.ProjectId)
                .FirstOrDefault(item => item.NoteId == noteId);
            if (note == null)
            {
                return NotFound();
            }

            _noteRepo.Delete(note.NoteId);
            // Reopen the notes list after the POST redirect and preserve the current project filters.
            return RedirectToPage("/Kundedetaljer", new
            {
                id = customer.CustomerId,
                selectedProjectId,
                typeFilter,
                assigneeFilter,
                customerFilter,
                showNotes = true
            });
        }
        #endregion

        #region OnPostDelete() - For Project
        // Delete a project only after confirming it belongs to the customer in the current route.
        public IActionResult OnPostDelete(int id)
        {
            var customer = _customerRepo.GetById(id);
            if (customer == null || ProjektInput.ProjectId <= 0)
            {
                return NotFound();
            }

            // Confirm the selected project belongs to this customer before deleting it.
            var project = _projectRepo.GetProjectsByCustomerId(id)
                .FirstOrDefault(item => item.ProjectId == ProjektInput.ProjectId);
            if (project == null)
            {
                return NotFound();
            }

            // Delete only the project; its assigned user is not deleted.
            _projectRepo.Delete(project.ProjectId);
            return RedirectToPage("/Kundedetaljer", new { id = customer.CustomerId });
        }
        #endregion

        #region OnPostUpdateNote() - For Note

        public IActionResult OnPostUpdateNote(int id,
                int selectedProjectId,
                int noteId, NoteInput noteInput)  // NoteInput is bound to the form data for updating a note
        {
            var customer = _customerRepo.GetById(id);
            if (customer == null)
            {
                return NotFound();
            }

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
            if (!TryValidateModel(noteInput, nameof(noteInput))) // Validate the NoteInput model
            {
                OnGet(id, selectedProjectId: selectedProjectId, showNotes: true);
                var displayedNote = SelectedProjectNotes.FirstOrDefault(item => item.NoteId == noteId); // Find the note in the displayed list to keep it visible in the UI
                if (displayedNote != null)
                {
                    displayedNote.Title = noteInput.Title;
                    displayedNote.Description = noteInput.Description;
                }
                return Page();
            }

            noteToUpdate.Title = noteInput.Title.Trim();
            noteToUpdate.Description = noteInput.Description.Trim();

            try
            {
                _noteRepo.Update(noteToUpdate, noteId);
                return RedirectToPage("/Kundedetaljer", new
                {
                    id = customer.CustomerId,
                    selectedProjectId,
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

            return Page();
        }
        #endregion
    }
}