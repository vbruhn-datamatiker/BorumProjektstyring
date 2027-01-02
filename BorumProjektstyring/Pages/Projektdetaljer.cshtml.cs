using BorumProjektstyring.Pages.Inputs;
using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using TaskModel = ClassLib.Model.Task;

namespace BorumProjektstyring.Pages
{
    public class ProjektdetaljerModel : PageModel
    {

        //"Injecter" alle de repo'er, som denne PageModel-klasse anvender og er bygget på.

        private readonly ITaskRepo _taskRepo;
        private readonly IProjectRepo _projectRepo;
        private readonly ICustomerRepo _customerRepo;
        private readonly IStatusRepo _statusRepo;

        private readonly IUserRepo _userRepo;

        private readonly INoteRepo _noteRepo;


        //Konstruktøren for denne Razor Page.         

        public ProjektdetaljerModel(ITaskRepo taskRepo, IProjectRepo projectRepo, ICustomerRepo customerRepo, IStatusRepo statusRepo, IUserRepo userRepo, INoteRepo noteRepo)
        {
            _taskRepo = taskRepo;
            _projectRepo = projectRepo;
            _customerRepo = customerRepo;
            _statusRepo = statusRepo;
            _userRepo = userRepo;
            _noteRepo = noteRepo;
        }

        //Sat private setters på udvalgte properties, som kun må ændres internt her fra klassen - eller som hentes som data fra datasen og vises på siden.
        //Alle public setters er public, fordi de skal hentes fra URL'en eller sættes via model binding, når brugeren udfylder formularfelter. 
        

        [BindProperty(SupportsGet = true)] //binder ProjectId via URL'en som query string.
        public int ProjectId { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool ShowCreateTaskForm { get; set; } //Sørger for, at en bruger kan oprette og tilføje en ny opgave til det givne projekt via CreateTask-formularen.

        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateProjectForm { get; set; } //Sørger for, at brugeren kan opdatere projektets detaljer via denne formular.

        [BindProperty(SupportsGet = true)]
        public bool ShowCreateNoteForm { get; set; } //Sørger for, vi kan oprette og tilføje en ny note til projektet.

        [BindProperty(SupportsGet = true)]
        public bool ShowUpdateNoteForm { get; set; } //Sørger for, vi kan opdatere en note tilknyttet projektet.

        [BindProperty(SupportsGet = true)]
        public int? TaskId { get; set; }

        public Project? ProjectToView { get; private set; } = null; 

       
        //Til at hente alle opgver tilknyttet projektet
        public List<TaskModel> AllTasks { get; private set; } = new();

        
        //Customer-detaljer til OnGet
        public Customer Customer { get; private set; }

        public int CustomerId { get; private set; }

        public string CustomerName { get; private set; } = string.Empty;

        public string ContactPerson { get; private set; } = string.Empty;

        public string Email { get; private set; } = string.Empty;

        public string Phone { get; private set; } = string.Empty;

        
        public List<Status> TaskStatusOptions { get; private set; } = new(); 


        //Input-klasserne til at binde properties og få valdieret brugerens inputs:

        [BindProperty]
        public TaskInput TaskInput { get; set; } = new();

        [BindProperty]
        public ProjektInput ProjektInput { get; set; } = new();

        [BindProperty]
        public NoteInput NoteInput { get; set; } = new();

        public string CreatorName { get; set; } = string.Empty;


        //TODO mangler filtrering/søgning i OnGet-metoden!

        public IActionResult OnGet()
        {

            ProjektInput.ProjectId = ProjectId;

           
            //Tjekker om projektet eksisterer, før vi kan få vist det på /Projektdetaljer. 

            var projectToView = _projectRepo.GetById(ProjectId);

            if (projectToView == null || ProjectId <= 0)
            {
                return NotFound(); //Returnerer 404-fejlkode, hvis projektet ikke eksisterer. 
            }

            ProjectToView = projectToView;

            //Finder alle projektinformationerne:
            ProjektInput.ProjectId = projectToView.ProjectId;
            ProjektInput.ProjectTitle = projectToView.ProjectTitle;
            ProjektInput.Type = projectToView.Type;
            ProjektInput.StartDate = projectToView.StartDate; 
            ProjektInput.History = projectToView.History;
            ProjektInput.CustomerId = projectToView.CustomerId;
            ProjektInput.OwnerUserId = projectToView.OwnerUserId;
            ProjektInput.StatusId = projectToView.StatusId;
            ProjektInput.StatusName = projectToView.Status?.StatusName ?? string.Empty;


            //Finder alle info på kunden relateret til projektet enten ved projektets Customer-property eller via Customer-repo'ets GetById()-metode:

            Customer = projectToView.Customer ?? _customerRepo.GetById(projectToView.CustomerId);
            
            if(Customer == null)
            {
                return NotFound();
            }

            if (Customer != null)
            {
                CustomerId = Customer.CustomerId;
                CustomerName = Customer.Name;
                ContactPerson = Customer.ContactPerson;
                Email = Customer.Email;
                Phone = Customer.Phone;
            }

            //Henter alle opgaver, som er tilknyttet det valgte projekt:

            AllTasks = _taskRepo.GetByProjectId(projectToView.ProjectId); 


            //Til at få vist alle opgavers status:
            TaskStatusOptions = _statusRepo.GetAll();


            //Finder frem til den valgte opgave, brugeren klikker på:

            //Koden forklaret:
            //sker med if(TaskId is int selectedTaskID, som tjekker, om der eksisterer et gyldigt Task ID i URL'en.
            //HVis det er tilfældet, hentes den tilhørende opgave fra repo'et, og vi sikrer, den tilhører det rigtige projekt. 

            if (TaskId is int selectedTaskId)
            { 
            var selectedTask = _taskRepo.GetById(selectedTaskId);

            //For at få vist alle opgavedetaljerne for den valgte opgave - TaskId identificeret gennem URL - hvis opgaven ikke eksisterer, returneres NotFound:
            if (selectedTask == null || selectedTask.ProjectId != ProjectId)
                {
                                
                    return NotFound();
                }

                //Derefter kopierer vi dens detaljer over i en input-model, så de kan redigeres og valideres på Razor Pagen
                //Dvs. "kopierer" den valgte task (SelectedTask) ind i TaskInput-modellen:
                TaskInput.TaskId = selectedTask.TaskId;
                TaskInput.ProjectId = selectedTask.ProjectId;
                TaskInput.Type = selectedTask.Type;
                TaskInput.StatusId = selectedTask.StatusId;
                TaskInput.DepartmentId = selectedTask.DepartmentId;
                TaskInput.LocationId = selectedTask.LocationId;
                TaskInput.StartDate = selectedTask.StartDate;
                TaskInput.EndDate = selectedTask.EndDate?.ToString("dd/MM/yyyy");
                TaskInput.CreatorUserId = selectedTask.CreatorUserId;
                TaskInput.CreatorName = selectedTask.CreatorUser?.Name ?? string.Empty;
                TaskInput.Address = selectedTask.Location?.Address ?? string.Empty;
                TaskInput.PostalCode = selectedTask.Location?.PostalCode ?? string.Empty;
                TaskInput.StatusName = selectedTask.Status?.StatusName ?? string.Empty;

            
                //Til at få vist alle noter tilknyttet projektet:
                ProjektInput.Notes = _noteRepo.GetNotesByProjectId(ProjektInput.ProjectId); 

              

            }

            return Page();

        }


        public IActionResult OnPostUpdateProject()
        {
            if (ProjektInput.ProjectId <= 0)
            {
                return NotFound();
            }

           
            //Denne side indeholder flere input-klasser. Vi vil dog kun validere formularen, som er tilknyttet Projekt-modellen:

            //Derfor clearer vi først ModelStaten.
            ModelState.Clear();

            //Dernæst validerer vi ud fra ProjektInput og får vist fejlmeddelelser, hvis brugerinputs ikke opfylder vores valideringer og forretningsregler:

            if (!TryValidateModel(ProjektInput, nameof(ProjektInput)))
            {

                return ShowUpdateProjectFormAgain();
            }

            //Tjekker derefter om det projekt, vi ønsker at opdatere, eksisterer:
          
            var projectToUpdate = _projectRepo.GetById(ProjektInput.ProjectId);

            if (projectToUpdate == null)
            {
                return NotFound();
            }

            //Tjekker om projektets status er givet - og giver fejl, hvis brugeren ikke har valgt en status:

            var selectedStatus = _statusRepo.GetById(ProjektInput.StatusId);

            if (selectedStatus == null)
            {
                ModelState.AddModelError("ProjektInput.StatusId", "Den valgte status eksisterer ikke.");

                return ShowUpdateProjectFormAgain(); //Viser Update-formularen igen ved fejl på valg af status.

               
            }

            //Try and catch, når brugeren forsøger at opdatere projektet.
            //
            //Try: Opdaterer med de nye værdier, brugeren har indtastet i formularen.

            try
            {
                var updatedProject = new Project
                {
                    ProjectId = projectToUpdate.ProjectId,
                    ProjectTitle = ProjektInput.ProjectTitle,
                    Type = ProjektInput.Type,
                    StatusId = ProjektInput.StatusId,
                    StartDate = ProjektInput.StartDate,
                    History = ProjektInput.History,
                    CustomerId = projectToUpdate.CustomerId,
                    OwnerUserId = projectToUpdate.OwnerUserId
                };

                var result = _projectRepo.Update(
                    updatedProject,
                    ProjektInput.ProjectId);

                if (result == null)
                {
                    return NotFound();
                }

                return RedirectToPage("/Projektdetaljer", new { projectId = ProjektInput.ProjectId }); //Redirecter tilbage til Projektdetaljersiden med de nye informationer. Sætter ProjectId i url'en til ProjektInput.ProjectId
            }

            catch (ArgumentException ex)
            {
                //Ved fejl fanges exceptions og ModelState får tilføjet ModelError. Fejlmeddelelelserne vises for brugeren på inputfelterne med fejl - eller hvis de ikke er udfyldt overhovedet.
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);

                return ShowUpdateProjectFormAgain(); //Ved fejl vises Update-formularen igen med fejlmeddelelserne. 
            }
            catch (DbUpdateException)
            {
                //Ved fejl på databaseniveau fanges også en exception.

                ModelState.AddModelError(string.Empty, "Projektet kunne ikke opdateres. Kontrollér dine indtastninger, eller kontakt support for hjælp.");

                return ShowUpdateProjectFormAgain();
            }

            
        }

        //Til at få vist Update-formularen igen med fejlmeddelelser, når brugerens indtastninger har været ugyldige
        private IActionResult ShowUpdateProjectFormAgain()
        {
            ShowUpdateProjectForm = true;

            var projectId = ProjektInput.ProjectId > 0
                ? ProjektInput.ProjectId
                : ProjectId;

            if (projectId <= 0)
            {
                return NotFound();
            }

            var projectToView = _projectRepo.GetById(projectId);

            if (projectToView == null)
            {
                return NotFound();
            }

            // Sørger for at alle andre informationer om projektet og kunden vises igen - eller NotFound returneres.
            ProjectToView = projectToView;
            ProjectId = projectToView.ProjectId;
            ProjektInput.StatusName = projectToView.Status?.StatusName ?? string.Empty;

            Customer = projectToView.Customer ?? _customerRepo.GetById(projectToView.CustomerId);

            if (Customer == null)
            {
                return NotFound();
            }

            CustomerId = Customer.CustomerId;
            CustomerName = Customer.Name;
            ContactPerson = Customer.ContactPerson;
            Email = Customer.Email;
            Phone = Customer.Phone;

            // Sørger for at vise alle opgaver igen for dette projekt + statusser
            AllTasks = _taskRepo.GetByProjectId(projectToView.ProjectId);
            TaskStatusOptions = _statusRepo.GetAll();

            // Reloader siden med fejlmeddelelser nu.

            return Page();

        }


        public IActionResult OnPostCreateTask()
        {
            var project = _projectRepo.GetById(ProjectId);
            if (project == null)
            {
                return NotFound();
            }

            //Grundet flere formularer på samme side, skal vi først rydde ModelStaten.
            ModelState.Clear();

            //Dernæst validerer vi ud fra TaskInput og får vist fejlmeddelelser, hvis brugerinputs ikke opfylder vores valideringer og forretningsregler:

            if (!TryValidateModel(TaskInput, nameof(TaskInput)))
            {
                ShowCreateTaskForm = true;
                OnGet();
                return Page();
            }

            
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier); //Finder Id'et på den bruger, som er logget ind, og som vil oprette en ny opgave.

            //Omsætter userIdValuen til en int herunder:

            int.TryParse(userIdValue, out var userId);

            //Finder brugeren via GetById for at kunne indsætte brugeren ind i taskToCreate

            var creatorUser = _userRepo.GetById(userId);
            if (creatorUser == null)
            {
                return RedirectToPage("/Login");
            }
          
            //Til at oprette en ny opgave med en ny location mm.
            var taskToCreate = new TaskModel
            {
                DepartmentId = TaskInput.DepartmentId,
                Location = new Location
                {
                    Address = TaskInput.Address,
                    PostalCode = TaskInput.PostalCode
                },
                Type = TaskInput.Type,
                StartDate = TaskInput.StartDate!.Value,
                EndDate = null,
                ProjectId = project.ProjectId,
                CreatorUserId = creatorUser.UserId,
                StatusId = TaskInput.StatusId

            };

            //Try and catch til at forsøge at tilføje opgaven til databasen. Lykkes det, får vi vist /Projektdetaljer-siden igen med den nye opgave tilføjet listen over alle opgaver. 

            try
            {

                _taskRepo.Add(taskToCreate);

                return RedirectToPage("/Projektdetaljer", new { projectId = ProjectId });

            }

            
            catch (ArgumentException ex)
            {

                //Ved fejl/exceptions, får vi vist navnet på parameteren samt beskeden på den givne Argument Exception.

                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);

                ShowCreateTaskForm = true;
                OnGet();

                return Page();

            }

            catch (DbUpdateException)
            {

                //Ved fejl med databasen, får brugeren også besked om dette.

                ModelState.AddModelError(string.Empty, "Opgaven kunne ikke gemmes i databasen. Prøv igen, eller kontakt support.");

                ShowCreateTaskForm = true;
                OnGet();
                return Page();
            }

        }

        //TODO MANGLER AT LAVE FORMULARER FOR AT OPRETTE, REDIGERE OG SLETTE NOTER TILKNYTTET DETTE PROJEKT!


    }
}
