using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;



namespace BorumProjektstyring.Pages
{
    public class Opgavedetaljer : PageModel
    {

        private readonly VwTaskWithInfoRepo _viewRepo;

        private readonly TaskRepo _taskRepo;

        public Opgavedetaljer(VwTaskWithInfoRepo viewRepo, TaskRepo taskRepo)
        {
            _viewRepo = viewRepo;
            _taskRepo = taskRepo;
        }

        

        //TODO skal alle properties være binded eller ej? Også ift. validering?
        //TODO hvordan sørger jeg for, når en opgave opdateres, at den skriver de nuværende info for opgaven, som brugeren selv så kan slette/rette i? Ligesom Ulriks "opdater" bruger?

        [BindProperty(SupportsGet = true)] //binder TaskId via URL'en.
        public int TaskId { get; set; }


        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateForm { get; set; } //Sørger for, at en bruger kan opdatere den viste Task.
                                         
       

        //TODO er Range korrekt?
        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage =("Indtast et gyldigt afdelings-id for denne opgave"))]
        //TODO REGEX?
        public int DepartmentId { get; set; }

        public int LocationId { get; set; }

        [BindProperty]
        [Required(ErrorMessage ="Indtast en gyldig adresse")]
        //TODO REGEX?
        public string LocationAddress { get; set; }

        [BindProperty]
        [Required(ErrorMessage ="Indtast et postnummer")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Postnummer skal bestå af præcis 4 tal")]
        public string PostalCode { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Indtast opgavens type eller beskrivelse")]
        [StringLength(255, ErrorMessage="Opgavens beskrivelse må ikke overskride 255 tegn")]
        public string Type { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Vælg status på opgaven")] //TODO er denne nødvendig ved en dropdown-menu?
        //TODO Lav denne som en dropdown menu inde i cshtml'en = Se Validering_opgave!
        public string Status { get; set; } = string.Empty;

        public string StartDate { get; set; } = string.Empty;

        public string EndDate { get; set; } = string.Empty;

        public int ProjectId { get; set; }

        public int CreatorUserId { get; set; }

        public string CreatorName { get; set; }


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
            
            var task = _viewRepo.GetByTaskId(TaskId);

            if(task == null)
            {
                return NotFound(); //Fejlkode 404, hvis Task'en er null/ikke eksisterer.
            }

            TaskId = task.TaskId;
            DepartmentId = task.DepartmentId;
                        
            LocationId = task.LocationId;

            LocationAddress = task.LocationAddress;

            PostalCode = task.PostalCode;
            
            Type = task.TaskType;


            Status = task.Status;

            StartDate = task.TaskStartDate.ToString("dd-MM-yyyy");

            //Viser kun en slutdato, hvis denne eksisterer - ellers vises "-"
            EndDate = task.TaskEndDate?.ToString("dd-MM-yyyy") ?? "-";

            ProjectId = task.ProjectId;

            CreatorUserId = task.UserId;

            CreatorName = task.CreatorName;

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
            var taskToDelete = _taskRepo.GetById(TaskId);

            if(taskToDelete == null)
            {
                return NotFound(); //Fejlkode 404, hvis tasken ikke eksisterer
            }


            _taskRepo.Delete(TaskId);


            //TODO HVILKEN PAGE SKAL BRUGEREN RETURNERES TIL?
            return RedirectToPage("/ProjectPage");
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

            //Sørger for at vise samme Razor Page med validation errors, hvis de indtastede værdier er invalide.
            //Sker ved, at ASP.NET Core validerer de værdier, brugeren indtaster i formen.
            //Hvis én eller flere værdier er invalide, sørger vo for, at databasen ikke opdateres med "forkerte" værdier.
            if(!ModelState.IsValid)
            {
                ShowUpdateForm = true;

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

            //Properties, brugeren må ændre på 
            taskToUpdate.Type = Type;
            taskToUpdate.Status.StatusName = Status; 
            taskToUpdate.Location.Address = LocationAddress;
            taskToUpdate.Location.PostalCode = PostalCode;
            taskToUpdate.DepartmentId = DepartmentId;


            _taskRepo.Update(taskToUpdate, TaskId);


            //TODO sørg for at den redirecter tilbage til den selvsamme task via URL'ens id på tasken.
            return RedirectToPage(
                "/TaskDetails", 
                new { taskId = TaskId});
        }


}
}
