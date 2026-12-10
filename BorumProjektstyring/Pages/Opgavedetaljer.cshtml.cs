using ClassLib.Model;
using ClassLib.Repo;
using BorumProjektstyring.Pages.Inputs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Reflection;
using ClassLib.Interface;



namespace BorumProjektstyring.Pages
{
    public class Opgavedetaljer : PageModel
    {

        //TODO skal jeg gøre brug af TaskRepo etc. eller IRepo<Task>?
        //TODO husk at opdatere summary af hver metode.

        private readonly VwTaskWithInfoRepo _viewRepo;
               
        private readonly TaskRepo _taskRepo;

        private readonly StatusRepo _statusRepo;

        private readonly ProjectRepo _projectRepo;

        private readonly NoteRepo _noteRepo;

        public Opgavedetaljer(VwTaskWithInfoRepo viewRepo, TaskRepo taskRepo, StatusRepo statusRepo, ProjectRepo projectRepo, NoteRepo noteRepo)
        {
            _viewRepo = viewRepo;
            _taskRepo = taskRepo;
            _statusRepo = statusRepo;
            _projectRepo = projectRepo;
            _noteRepo = noteRepo;
        }


        //TODO skal alle setter være private set?

        [BindProperty(SupportsGet = true)] //binder TaskId via URL'en.
        public int TaskId { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? NoteId { get; set; }


        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateTaskForm { get; set; } //Sørger for, at en bruger kan opdatere den viste Task.

        [BindProperty(SupportsGet = true)]
        public bool ShowCreateNoteForm { get; set; } //Sørger for, at en bruger kan oprette en note tilknyttet Task'en.

        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateNoteForm { get; set; } // Sørger for, at en bruger kan opdatere en allerede eksisterende note tilknyttet task'en.

        public List<Status> StatusOptions { get; set; } = new();

        [BindProperty]
        public TaskInput TaskInput { get; set; } = new();

        [BindProperty]
        public NoteInput NoteInput { get; set; } = new();

        /// <summary>
        /// Retrieves the selected task using its id. Then it fills out the page properties with
        /// the task details, and displays the task details page.
        /// </summary>
        /// <returns>
        /// The task details page if the task exists; otherwise, a
        /// <see cref="NotFoundResult"/> response.
        /// </returns>
        public IActionResult OnGet()
        {
            TaskInput.TaskId = TaskId;

            //TODO Lav om til try-catch?


            //Opgaven vi ønsker at få vist på websitet ved /Opgavedetaljer/x - hvor x = TaskId
            var taskToView = _viewRepo.GetByTaskId(TaskId);

            if (taskToView == null)
            {
                return NotFound(); //Fejlkode 404, hvis Task'en er null/ikke eksisterer.
            }

            //Projektet, som opgaven er tilknyttet.

            var taskProject = _projectRepo.GetById(taskToView.ProjectId);

            if (taskProject == null)
            {
                return NotFound();
            }

            //Indhente StatusId på en task. Evt. refaktorer view-tabellen for en task.

            var taskEntity = _taskRepo.GetById(TaskId); //Bruges til at hente StatusId på en task, da denne ikke er inkluderet i vWTaskWithInfo i databasens view og ej heller som en property i klassen.
            //Kræver at refaktorere databasens view-tabel og regenerere modellen via EF Core.

            if (taskEntity == null)
            {
                return NotFound();
            }

            
            //Til at få vist den valgte note, som vi evt. ønsker at opdatere/redigere.
            if (ShowUpdateNoteForm && NoteId.HasValue)
            {
                var noteToEdit = _noteRepo.GetById(NoteId.Value);

                if (noteToEdit == null || noteToEdit.TaskId != taskToView.TaskId)
                {
                    return NotFound();
                }

                NoteInput.Title = noteToEdit.Title;
                NoteInput.Description = noteToEdit.Description;
            }


            TaskInput.TaskId = taskToView.TaskId;
            TaskInput.DepartmentId = taskToView.DepartmentId;
            TaskInput.LocationId = taskToView.LocationId;
            TaskInput.Address = taskToView.LocationAddress;
            TaskInput.PostalCode = taskToView.PostalCode;
            TaskInput.Type = taskToView.TaskType;
            TaskInput.StatusId = taskEntity.StatusId;
            TaskInput.StatusName = taskToView.Status;
            TaskInput.StartDate = taskToView.TaskStartDate;
            TaskInput.EndDate = taskToView.TaskEndDate?.ToString("dd-MM-yyyy") ?? "--:--:--";
            TaskInput.ProjectId = taskToView.ProjectId;
            TaskInput.CreatorUserId = taskToView.UserId;
            TaskInput.CreatorName = taskToView.CreatorName;
            TaskInput.TaskProject = taskProject;

            TaskInput.Notes = _noteRepo.GetNotesByTaskId(TaskInput.TaskId); //Til at få vist alle noter tilknyttet den specifikke opgave

            TaskId = TaskInput.TaskId;
            StatusOptions = _statusRepo.GetAll(); //Til at få vist alle status'er, der eksisterer, og som kan displayes.

            return Page();
        }


        /// <summary>
        /// Deletes the selected task from the database using its task ID.
        /// </summary>
        /// <returns>
        /// A redirect to the project page if the task was deleted successfully;
        /// otherwise, a <see cref="NotFoundResult"/> response if the task does not exist.
        /// </returns>

        public IActionResult OnPostDeleteTask()
        {

            //Finder tasken, brugeren ønsker at slette:
            var taskToDelete = _taskRepo.GetById(TaskInput.TaskId);

            
            //Hvis ikke opgaven eksisterer, returneres 404-fejlkode.
            if (taskToDelete == null)
            {
                return NotFound(); //Fejlkode 404, hvis tasken ikke eksisterer
            }

            //Sørger for, brugeren kommer tilbage til Projektdetaljesiden med samme projekt-id som den opgaves, vi ønsker at slette
            var projectId = taskToDelete.ProjectId;

            try
            {
                _taskRepo.Delete(TaskInput.TaskId);

                return RedirectToPage("/Projektdetaljer", new { projectId });
            }

            
            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Opgaven kunne ikke slettes i databasen. Prøv igen, eller kontakt support.");

                OnGet();
                return Page();

            }
        }


        /// <summary>
        /// Updates the selected task with the editable values submitted by the user.
        /// </summary>
        /// <returns>
        /// The current page with validation errors if the submitted values are invalid;
        /// otherwise, a <see cref="NotFoundResult"/> response if the task does not exist,
        /// or a redirect to the task details page after the update succeeds.
        /// </returns>

        public IActionResult OnPostUpdateTask()
        {

            TaskId = TaskInput.TaskId; 

            //TODO husk at tilføje try catch-sektion

            //Rydder ModelState, således vi sikrer, valideringerne foretages på den opdaterede page:
            ModelState.Clear();

            


            if (!TryValidateModel(TaskInput, nameof(TaskInput)))
            {
                //return ReloadTaskDetailsWithUpdateForm(); Gittes "løsning".

                return Page();
            }

            var taskToUpdate = _taskRepo.GetById(TaskInput.TaskId);

            if (taskToUpdate == null)
            {
                return NotFound();
            }

            if (taskToUpdate.Location == null)
            {
                return NotFound();
            }

            var selectedStatus = _statusRepo.GetById(TaskInput.StatusId);

            if (selectedStatus == null)
            {
                ModelState.AddModelError("TaskInput.StatusId", "Den valgte status eksisterer ikke.");
                return ReloadTaskDetailsWithUpdateForm();

                //TODO Kan return Page(); bruges?
            }

            try
            {

                //Opdaterer de properties, brugeren må ændre på:

                taskToUpdate.Type = TaskInput.Type;
                taskToUpdate.StatusId = TaskInput.StatusId;
                taskToUpdate.Location.Address = TaskInput.Address;
                taskToUpdate.Location.PostalCode = TaskInput.PostalCode;
                taskToUpdate.DepartmentId = TaskInput.DepartmentId;

                _taskRepo.Update(taskToUpdate, TaskInput.TaskId);

                ShowUpdateTaskForm = false;

                return RedirectToPage("/Opgavedetaljer", new { taskId = TaskInput.TaskId });

            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
                return ReloadTaskDetailsWithUpdateForm();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Opgaven kunne ikke opdateres i databasen. Prøv igen, eller kontakt support.");
                return ReloadTaskDetailsWithUpdateForm();
            }
        }

        private IActionResult ReloadTaskDetailsWithUpdateForm()
        {
            
            var type = TaskInput.Type;
            var statusId = TaskInput.StatusId;
            var departmentId = TaskInput.DepartmentId;
            var startDate = TaskInput.StartDate;
            var address = TaskInput.Address;
            var postalCode = TaskInput.PostalCode;

            TaskId = TaskInput.TaskId;

            var result = OnGet();

            if (result is not PageResult) //betyder: objektet 'result' er ikke af typen PageResult
            {
                return result;
            }

            TaskInput.Type = type;
            TaskInput.StatusId = statusId;
            TaskInput.DepartmentId = departmentId;
            TaskInput.StartDate = startDate;
            TaskInput.Address = address;
            TaskInput.PostalCode = postalCode;

            //TaskInput.ShowUpdateTaskForm = true;

            ShowUpdateTaskForm = true;

            return Page();
        }

        public IActionResult OnPostCreateNote(int taskId)
        {
            TaskId = taskId;

            //Tjekker at opgaven først eksisterer, før vi kan oprette og tilføje en ny note tilknyttet opgaven.

            var selectedTask = _taskRepo.GetById(taskId);

            if (selectedTask == null)
            {
                return NotFound();
            }

            //Sørger for, at formen validerer NoteInput, ikke TaskInput.
            ModelState.Clear();

            //Validerer notens felter med kravene til dens properties.
            if (!TryValidateModel(NoteInput, nameof(NoteInput)))
            {
                // Reloader den valgte opgave med dens noter, status og project, samtidig med valideringsbeskederne vises, hvis brugeren har indtastet "forkert". 

                ShowCreateNoteForm = true;
               
                var result = OnGet();

                if(result is not PageResult)
                {
                    return result;
                }

                return Page();
            }


            var newTaskNote = new Note
            {
                Title = NoteInput.Title.Trim(),
                Description = NoteInput.Description.Trim(),
                ProjectId = selectedTask.ProjectId,
                OwnerUserId = selectedTask.CreatorUserId, //TODO sæt evt. notens forfatter til at være den bruger, som er logget ind og opretter noten?
                TaskId = taskId,
            };

            try
            {
                _noteRepo.Add(newTaskNote);

                //Hvis noten tilføjes med success, genlæses siden, hvor den nye note er tilføjet.
                
                
                return RedirectToPage("/Opgavedetaljer", new { taskId });
            }

            catch (ArgumentException ex)
            {

                //Ved fejl/exceptions, får vi vist navnet på parameteren samt beskeden på den givne Argument Exception.

                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);

                ShowCreateNoteForm = true;

                var result = OnGet();

                if (result is not PageResult)
                {
                    return result;
                }

                return Page();

            }

            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Noten kunne ikke gemmes i databasen. Prøv igen, eller kontakt support.");

                ShowCreateNoteForm = true;

                var result = OnGet();

                if (result is not PageResult)
                {
                    return result;
                }

                return Page();
            }

        }


        public IActionResult OnPostDeleteNote(int taskId, int noteId)
        {
            TaskId = taskId;

            //Tjekker at opgaven og noten tilknyttet opgaven først eksisterer, før vi kan prøve at slette noten.

            var selectedTask = _taskRepo.GetById(taskId);

            if (selectedTask == null)
            {
                return NotFound();
            }

            var selectedNote = _noteRepo.GetById(noteId);

            if (selectedNote == null || selectedNote.TaskId != taskId)
            {
                return NotFound();
            }

            try
            {
                _noteRepo.Delete(noteId);

                return RedirectToPage("/Opgavedetaljer", new { taskId });
            }


            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Noten kunne ikke slettes i databasen. Prøv igen, eller kontakt support.");

                OnGet();
                return Page();

            }


        }


        public IActionResult OnPostUpdateNote(int taskId, int noteId)
        {
            TaskId = taskId;
            //Tjekker at opgaven og noten tilknyttet opgaven først eksisterer, før vi kan oprette og tilføje en ny note tilknyttet opgaven.

            var selectedTask = _taskRepo.GetById(taskId);

            if (selectedTask == null)
            {
                return NotFound();
            }

            var noteToUpdate = _noteRepo.GetById(noteId);

            if (noteToUpdate == null || noteToUpdate.TaskId != taskId)
            {
                return NotFound();
            }

            //Sørger for, at formen validerer NoteInput, ikke TaskInput.
            ModelState.Clear();

            //Validation af note-input - sikre at værdierne i noteInput er gyldige ifht. kravene. Kaldet til .NET's indbyggede validering.
            if (!TryValidateModel(NoteInput, nameof(NoteInput)))
            {
                //TODO VIS FEJLMEDDELELSE???
                ShowUpdateNoteForm = true;
                NoteId = noteId;
                OnGet();

                return Page();
            }

            //Opdaterer de properties, brugeren må ændre på:

            noteToUpdate.Title = NoteInput.Title.Trim();
            noteToUpdate.Description = NoteInput.Description.Trim();

            try
            {
                _noteRepo.Update(noteToUpdate, noteId);

                return RedirectToPage("/Opgavedetaljer", new { taskId });
            }

            catch (ArgumentException ex)
            {

                //Ved fejl/exceptions, får vi vist navnet på parameteren samt beskeden på den givne Argument Exception.

                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);

                ShowUpdateNoteForm = true;
                NoteId = noteId;
                OnGet();

                return Page();

            }

            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Noten kunne ikke gemmes i databasen. Prøv igen, eller kontakt support.");

                ShowUpdateNoteForm = true;
                NoteId = noteId;
                OnGet();
                return Page();
            }

        }
    }
}

        //TODO evt. refaktorer, så alle valideringer på noter kommer i sin egen metode her - og ellers bedste alternativ er at oprette en partial class i Security-folderen, der indeholder al validering til note. Det er denne løsning, vi er gået med i alle andre henseender.

