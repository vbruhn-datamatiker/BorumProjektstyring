using ClassLib.Repo;
using ClassLib.Model;
using TaskModel = ClassLib.Model.Task;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages
{
    public class ProjektdetaljerModel : PageModel
    {

        //TODO skal jeg have lavet en TaskService til alle mine ekstra metoder?
        //TODO eller skal TaskRepo, ProjectRepo etc. laves om til ITaskRepo, IProjectRepo osv., som implementerer IRepo<Task>, etc.?

        private readonly TaskRepo _taskRepo;
        private readonly ProjectRepo _projectRepo;
        private readonly CustomerRepo _customerRepo;
        private readonly StatusRepo _statusRepo;

        public ProjektdetaljerModel(TaskRepo taskRepo, ProjectRepo projectRepo, CustomerRepo customerRepo, StatusRepo statusRepo)
        {
            _taskRepo = taskRepo;
            _projectRepo = projectRepo;
            _customerRepo = customerRepo;
            _statusRepo = statusRepo;
        }

        //TODO skal alle setter være private set?

        [BindProperty(SupportsGet = true)] //binder TaskId via URL'en.
        public int ProjectId { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool ShowCreateForm { get; set; } //Sørger for, at en bruger kan lave en ny opgave.

        [BindProperty(SupportsGet = true)]
        public int? TaskId { get; set; }

        public Project? Project { get; private set; } = null;

        public Customer Customer { get; private set; }


        public TaskModel? SelectedTask { get; private set; }

        public List<TaskModel> AllTasks { get; set; } = new();

        //TODO lav UpdateForm herunder, som også skal være SupportsGet? lig Opgavedetajler.cshtml.cs

        [BindProperty]
        [Required(ErrorMessage = "Projektets type (beskrivelse) skal være udfyldt")]
        [StringLength(100, ErrorMessage = "Projektets beskrivelse må ikke overskride 100 tegn")]
        public string ProjectType { get; set; }


        public string StartDate { get; set; } = string.Empty;

        public string EndDate { get; set; } = string.Empty;

        public string History { get; set; } = string.Empty;


        public int CustomerId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string ContactPerson { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;



        public string TaskType { get; set; } = string.Empty;

        public int TaskStatusId { get; set; }

        public string TaskStatusName { get; set; } = string.Empty;

        //TODO Er denne liste af status'er nødvendig?
        public List<Status> TaskStatusOptions { get; set; } = new();

        public int DepartmentId { get; set; }

        public int LocationId { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Indtast en gyldig adresse")]
        //TODO REGEX?
        public string LocationAddress { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Indtast et postnummer")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Postnummer skal bestå af præcis 4 tal")]
        public string PostalCode { get; set; } = string.Empty;

        public string CreatorName { get; set; } = string.Empty;

        //TODO mangler filtrering/søgning i OnGet-metoden!
        #region   OnGet-metode
        public IActionResult OnGet()
        {
            //Only able to show the page if the project exists
            if (ProjectId <= 0)
            {
                return NotFound();
            }

            //Gets the project, including its customer, owner of the project, and the project status

            Project = _projectRepo.GetById(ProjectId);

            if (Project == null)
            {
                return NotFound();
            }

            //All the project information:
            ProjectId = Project.ProjectId;
            ProjectType = Project.Type;
            StartDate = Project.StartDate.ToString("dd.MM.yyyy");
            History = Project.History ?? string.Empty; //Hvis projektet har en history, vises disse, ellers vises en tom tekststreng.

           
            //All the customer information:

            //TODO evt? lav det til to if-statements

            //Finds the Customer related to the project either by the Project's Customer property or by the CustomerRepo's GetById method:
            if (Project != null)
            {
                Customer = Project.Customer ?? _customerRepo.GetById(Project.CustomerId);
            }
            else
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

            //Only show the task that belongs to this specific "chosen" project

            AllTasks = _taskRepo.GetByProjectId(ProjectId);

            //Show every task's status

            TaskStatusOptions = _statusRepo.GetAll();


            //Show the chosen task in the right hand sidebar:
            if (TaskId.HasValue)
            {
                SelectedTask = _taskRepo.GetById(TaskId.Value);

                if (SelectedTask == null ||
                    SelectedTask.ProjectId != ProjectId)
                {
                    return NotFound();
                }

                TaskType = SelectedTask.Type;
                TaskStatusId = SelectedTask.StatusId;
                TaskStatusName = SelectedTask.Status?.StatusName ?? string.Empty; //TODO skal en status kunne være empty?

                DepartmentId = SelectedTask.DepartmentId;
                LocationId = SelectedTask.LocationId;

                LocationAddress = SelectedTask.Location?.Address ?? string.Empty;
                PostalCode = SelectedTask.Location?.PostalCode ?? string.Empty;

                CreatorName = SelectedTask.CreatorUser?.Name ?? string.Empty;

                StartDate = SelectedTask.StartDate.ToString("dd.MM.yyyy");
                EndDate = SelectedTask.EndDate?.ToString("dd.MM.yyyy") ?? "-";


            }


            return Page();

        }
        #endregion

        //#region OnPostCreateTask-metode

        //    public IActionResult OnPostCreateTask()
        //    {

        //        if(!ModelState.IsValid)
        //        {
        //            ShowCreateForm = true;
        //            return Page(); //Kontrollerer, at brugerens inputværdier er valide.
        //        }

        //        var taskToCreate = new TaskModel
        //        {
        //            DepartmentId = DepartmentId,
        //            LocationAddress = LocationAddress,
        //            PostalCode = PostalCode,
        //            Type = TaskType,
        //            TaskStatusOptions = TaskStatusOptions,
        //            StartDate = StartDate.ToString("dd-MM-yyyy"),
        //            ProjectId = Project.ProjectId,
        //            CreatorUser = CreatorName

        //        };

        //        try
        //        {

        //            _taskRepo.Add(taskToCreate);

        //            return RedirectToPage("/Projektdetaljer", new { projectId = ProjectId });

        //        }

        //        catch
        //        {

        //        }

        //    }

        //    #endregion
        //}
    } }
