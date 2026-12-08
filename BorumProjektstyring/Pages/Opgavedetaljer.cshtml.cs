using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Reflection;



namespace BorumProjektstyring.Pages
{
    public class Opgavedetaljer : PageModel
    {

        //TODO skal jeg gøre brug af TaskRepo etc. eller IRepo<Task>?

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
        //TODO skal alle properties være binded eller ej? Også ift. validering?
        //TODO hvordan sørger jeg for, når en opgave opdateres, at den skriver de nuværende info for opgaven, som brugeren selv så kan slette/rette i? Ligesom Ulriks "opdater" bruger?

        [BindProperty(SupportsGet = true)] //binder TaskId via URL'en.
        public int TaskId { get; set; }


        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateTaskForm { get; set; } //Sørger for, at en bruger kan opdatere den viste Task.

        [BindProperty(SupportsGet = true)]
        public bool ShowCreateNoteForm { get; set; } //Sørger for, at en bruger kan oprette en note tilknyttet Task'en.

        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateNoteForm { get; set; } //Sørger for, at en bruger kan opdatere en allerede eksisterende note tilknyttet task'en.

        //TODO er Range korrekt?
        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage =("Indtast et gyldigt afdelings-id for denne opgave"))]
        //TODO REGEX? Er der en speciel formel, Afdelingsid skal stå på fx xx-xx?
        [Display(Name = "Afdelings-Id")]
        public int DepartmentId { get; set; }

        public int LocationId { get; set; }

        [BindProperty]
        [Required(ErrorMessage ="Indtast en gyldig adresse")]
        //TODO REGEX?
        [Display(Name = "Adresse")]
        public string LocationAddress { get; set; }

        [BindProperty]
        [Required(ErrorMessage ="Indtast et postnummer")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Postnummer skal bestå af præcis 4 tal")]
        [Display(Name = "Postnummer")]
        public string PostalCode { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Indtast opgavens type dvs. beskrivelse - max 100 tegn")]
        [StringLength(100, ErrorMessage="Opgavens beskrivelse må ikke overskride 100 tegn")]
        [Display(Name = "Opgavetype/-beskrivelse")]
        public string Type { get; set; } = string.Empty;

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "Vælg status på opgaven")] //TODO er denne nødvendig ved en dropdown-menu?
        [Display(Name = "Opgavens status")]
        public int StatusId { get; set; }

        public string StatusName { get; set; } = string.Empty;

        //TODO Er denne liste af status'er nødvendig?
        public List<Status> StatusOptions { get; set; } = new();


        public string StartDate { get; set; } = string.Empty;

        public string EndDate { get; set; } = string.Empty;

        public int ProjectId { get; set; }

        public int CreatorUserId { get; set; }

        public string CreatorName { get; set; }

        public Project? TaskProject { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Venligst udfyld notens titel.")]
        [StringLength(150, ErrorMessage = "Notens titel kan max fylde 150 tegn.")]
        public string NoteTitle { get; set; }

       
        [BindProperty]
        [Required(ErrorMessage = "Venligst udfyld notebeskrivelsen")]
        [StringLength(500, ErrorMessage = "Notebeskrivelsen må max fylde 500 tegn.")]
        public string NoteDescription { get; set; }

        public List<Note> Notes { get; set; } = new();

       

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

            //TODO Lav om til try-catch?
            

            //Opgaven vi ønsker at få vist på websitet ved /Opgavedetaljer/x - hvor x = TaskId
            var taskToView = _viewRepo.GetByTaskId(TaskId);

            if(taskToView == null)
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

            //Til at få vist alle noter tilknyttet den specifikke opgave
            Notes = _noteRepo.GetNotesByTaskId(TaskId);


            //Sætter alle yderligere properties.

            TaskProject = taskProject;

            TaskId = taskToView.TaskId;
            DepartmentId = taskToView.DepartmentId;
                        
            LocationId = taskToView.LocationId;
            LocationAddress = taskToView.LocationAddress;
            PostalCode = taskToView.PostalCode;
            
            Type = taskToView.TaskType;

            StatusId = taskEntity.StatusId;
            StatusName = taskToView.Status;

            StatusOptions = _statusRepo.GetAll();

            StartDate = taskToView.TaskStartDate.ToString("dd-MM-yyyy");

            //Viser kun en slutdato, hvis denne eksisterer - ellers vises "--:--:--"
            EndDate = taskToView.TaskEndDate?.ToString("dd-MM-yyyy") ?? "--:--:--";

            ProjectId = taskToView.ProjectId;

            CreatorUserId = taskToView.UserId;

            CreatorName = taskToView.CreatorName;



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

            //TODO Lav om til try-catch?

            var taskToDelete = _taskRepo.GetById(TaskId);

            if(taskToDelete == null)
            {
                return NotFound(); //Fejlkode 404, hvis tasken ikke eksisterer
            }

            _taskRepo.Delete(TaskId);


            return RedirectToPage("/Projektdetaljer", new {id = TaskProject?.ProjectId});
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
            //TODO skal laves til try-catch.

            //Sørger for at vise samme Razor Page med validation errors, hvis de indtastede værdier er invalide.
            //Sker ved, at ASP.NET Core validerer de værdier, brugeren indtaster i formen.
            //Hvis én eller flere værdier er invalide, sørger vi for, at databasen ikke opdateres med "forkerte" værdier.
            if(!ModelState.IsValid)
            {
                ShowUpdateTaskForm = true;
                StatusOptions = _statusRepo.GetAll();

                return Page();
            }


            var taskToUpdate = _taskRepo.GetById(TaskId);

            if (taskToUpdate == null)
            {
                return NotFound(); //Giver en fejl 404-statuskode, som betyder, at ressourcen ikke kan findes. Vises for brugeren i browseren.
            }

            
            //TODO Skal dette anvendes?
            if (taskToUpdate.Location == null)
            {
                return NotFound();
            }

            var selectedStatus = _statusRepo.GetById(StatusId);

            if(selectedStatus == null)
                {

                ModelState.AddModelError("Den valgte status eksisterer ikke.", nameof(StatusId));

                StatusOptions = _statusRepo.GetAll();
                ShowUpdateTaskForm = true;

                return Page();

            }

            //Properties, brugeren må ændre på 
            taskToUpdate.Type = Type;
            taskToUpdate.StatusId = StatusId; 
            taskToUpdate.Location.Address = LocationAddress;
            taskToUpdate.Location.PostalCode = PostalCode;
            taskToUpdate.DepartmentId = DepartmentId;


            _taskRepo.Update(taskToUpdate, TaskId);


            //TODO sørg for at den redirecter tilbage til den selvsamme task via URL'ens id på tasken.
            return RedirectToPage("/Opgavedetaljer",new { taskId = TaskId});
        }


        //TODO Lav OnPostCreateNote for Opgavedetaljer.

        public IActionResult OnPostCreateNote()
        {

            //Tjekker at opgaven først eksisterer, før vi kan oprette og tilføje en ny note tilknyttet opgaven.

            var selectedTask = _taskRepo.GetById(TaskId);

            if(selectedTask == null)
            {
                return NotFound();
            }

            //Validerer notens felter med kravene til dens properties.

            var hasNoteValidationErrors = false;
            if (string.IsNullOrWhiteSpace(NoteTitle))
            {
                ModelState.AddModelError(nameof(NoteTitle), "Skriv en titel til noten.");
                hasNoteValidationErrors = true;
            }
            else if (NoteTitle.Length > 150)
            {
                ModelState.AddModelError(nameof(NoteTitle), "Titlen må højst være på 150 tegn.");
                hasNoteValidationErrors = true;
            }

            if (string.IsNullOrWhiteSpace(NoteDescription))
            {
                ModelState.AddModelError(nameof(NoteDescription), "Udfyldt en beskrivelse af noten.");
                hasNoteValidationErrors = true;
            }
            else if (NoteDescription.Length > 500)
            {
                ModelState.AddModelError(nameof(NoteDescription), "Beskrivelsen må højst være på 500 tegn.");
                hasNoteValidationErrors = true;
            }

            if (hasNoteValidationErrors)
            {
                // Reloader den valgte opgave med dens noter, status og project, samtidig med valideringsbeskederne vises, hvis brugeren har indtastet "forkert". 
                               
                ShowCreateNoteForm = true;
                OnGet();

                return Page();
            }


            var newTaskNote = new Note
            {
                Title = NoteTitle.Trim(),
                Description = NoteDescription.Trim(),
                ProjectId = selectedTask.ProjectId,
                OwnerUserId = selectedTask.CreatorUserId,
                TaskId = TaskId,
            };

            try
            {
                _noteRepo.Add(newTaskNote);

                //Hvis noten tilføjes med success, genlæses siden via OnGet, hvor den nye note er tilføjet.

                return RedirectToPage("/Opgavedetaljer", new { taskId = TaskId }); 
            }

            catch (ArgumentException ex)
            {

                //Ved fejl/exceptions, får vi vist navnet på parameteren samt beskeden på den givne Argument Exception.

                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
                
                ShowCreateNoteForm = true;
                OnGet();

                return Page();

            }

            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Noten kunne ikke gemmes i databasen. Prøv igen, eller kontakt support.");

                ShowCreateNoteForm = true;
                OnGet();
                return Page();
            }

        }

        
        public IActionResult OnPostDeleteNote(int noteId)
        {

            //Tjekker at opgaven og noten tilknyttet opgaven først eksisterer, før vi kan oprette og tilføje en ny note tilknyttet opgaven.

            var selectedTask = _taskRepo.GetById(TaskId);

            if (selectedTask == null)
            {
                return NotFound();
            }

            var selectedNote = _noteRepo.GetById(noteId);

            if (selectedNote == null || selectedNote.TaskId != TaskId)
            {
                return NotFound();
            }

            try
            {
                _noteRepo.Delete(noteId);

                return RedirectToPage("/Opgavedetaljer", new { taskId = TaskId });
            }

          
            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Noten kunne ikke slettes i databasen. Prøv igen, eller kontakt support.");
                                
                OnGet();
                return Page();

            }


        }


        public IActionResult OnPostUpdateNote(int noteId)
        {
            //Tjekker at opgaven og noten tilknyttet opgaven først eksisterer, før vi kan oprette og tilføje en ny note tilknyttet opgaven.

            var selectedTask = _taskRepo.GetById(TaskId);

            if (selectedTask == null)
            {
                return NotFound();
            }

            var noteToUpdate = _noteRepo.GetById(noteId);

            if (noteToUpdate == null || noteToUpdate.TaskId != TaskId)
            {
                return NotFound();
            }

            var hasNoteValidationErrors = false;
            if (string.IsNullOrWhiteSpace(NoteTitle))
            {
                ModelState.AddModelError(nameof(NoteTitle), "Skriv en titel til noten.");
                hasNoteValidationErrors = true;
            }
            else if (NoteTitle.Length > 150)
            {
                ModelState.AddModelError(nameof(NoteTitle), "Titlen må højst være på 150 tegn.");
                hasNoteValidationErrors = true;
            }

            if (string.IsNullOrWhiteSpace(NoteDescription))
            {
                ModelState.AddModelError(nameof(NoteDescription), "Udfyldt en beskrivelse af noten.");
                hasNoteValidationErrors = true;
            }
            else if (NoteDescription.Length > 500)
            {
                ModelState.AddModelError(nameof(NoteDescription), "Beskrivelsen må højst være på 500 tegn.");
                hasNoteValidationErrors = true;
            }

            if (hasNoteValidationErrors)
            {
                // Reloader den valgte opgave med dens noter, status og project, samtidig med valideringsbeskederne vises, hvis brugeren har indtastet "forkert". 

                ShowUpdateNoteForm = true;
                OnGet();

                return Page();
            }

            //Opdaterer de properties, brugeren må ændre på:

            noteToUpdate.Title = NoteTitle.Trim();
            noteToUpdate.Description = NoteDescription.Trim();

            try
            {
                _noteRepo.Update(noteToUpdate, noteId);

                return RedirectToPage("/Opgavedetaljer", new { taskId = TaskId });
            }

            catch (ArgumentException ex)
            {

                //Ved fejl/exceptions, får vi vist navnet på parameteren samt beskeden på den givne Argument Exception.

                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);

                ShowCreateNoteForm = true;
                OnGet();

                return Page();

            }

            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Noten kunne ikke gemmes i databasen. Prøv igen, eller kontakt support.");

                ShowUpdateNoteForm = true;
                OnGet();
                return Page();
            }

        }

        //TODO evt. refaktorer, så alle valideringer på noter kommer i sin egen metode her - og ellers bedste alternativ er at oprette en partial class i Security-folderen, der indeholder al validering til note. Det er denne løsning, vi er gået med i alle andre henseender. 


    }
}
