using ClassLib.Model;
using ClassLib.Repo;
using BorumProjektstyring.Pages.Inputs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using TaskModel = ClassLib.Model.Task;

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

        private readonly UserRepo _userRepo;

        public ProjektdetaljerModel(TaskRepo taskRepo, ProjectRepo projectRepo, CustomerRepo customerRepo, StatusRepo statusRepo, UserRepo userRepo)
        {
            _taskRepo = taskRepo;
            _projectRepo = projectRepo;
            _customerRepo = customerRepo;
            _statusRepo = statusRepo;
            _userRepo = userRepo;
        }

        //TODO skal alle setter være private set?

        [BindProperty(SupportsGet = true)] //binder TaskId via URL'en.
        public int ProjectId { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool ShowCreateTaskForm { get; set; } //Sørger for, at en bruger kan lave en ny opgave.

        [BindProperty(SupportsGet = true)]
        public int? TaskId { get; set; }

        public Project? Project { get; private set; } = null;

        public Customer Customer { get; private set; }


        public TaskModel? SelectedTask { get; private set; }

        public List<TaskModel> AllTasks { get; set; } = new();

        //TODO lav UpdateProjectForm herunder, som også skal være SupportsGet? lig Opgavedetajler.cshtml.cs

        public string ProjectType { get; set; }


        public string TaskStartDate { get; set; } = string.Empty;

        public string TaskEndDate { get; set; } = string.Empty;

        public string History { get; set; } = string.Empty;


        public int CustomerId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string ContactPerson { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;



        public string TaskType { get; set; } = string.Empty;

        public int TaskStatusId { get; set; }

        public string TaskStatusName { get; set; } = string.Empty;

        
        public List<Status> TaskStatusOptions { get; set; } = new();

        public DateTime TaskCreateStartDate { get; set; }

        public DateTime TaskCreateEndDate { get; set; }

        public int DepartmentId { get; set; }

        public int LocationId { get; set; }

        public string LocationAddress { get; set; } = string.Empty;

        public string PostalCode { get; set; } = string.Empty;

        [BindProperty]
        public TaskInput TaskInput { get; set; } = new();

        public string CreatorName { get; set; } = string.Empty;

        //TODO mangler filtrering/søgning i OnGet-metoden!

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
            TaskStartDate = Project.StartDate.ToString("dd/MM/yyyy");
            History = Project.History ?? string.Empty; //Hvis projektet har en history, vises disse, ellers vises en tom tekststreng.


            //All the customer information:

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

                if (SelectedTask == null || SelectedTask.ProjectId != ProjectId)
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

                TaskStartDate = SelectedTask.StartDate.ToString("dd/MM/yyyy");
                TaskEndDate = SelectedTask.EndDate?.ToString("dd/MM/yyyy") ?? "--/--/----";


            }

            return Page();

        }



        //TODO Lav OnPostCreateTask og OnPostUpdateProject

        public IActionResult OnPostCreateTask()
        {
            var project = _projectRepo.GetById(ProjectId);
            if (project == null)
            {
                return NotFound();
            }

            ModelState.Clear();

            if (!TryValidateModel(TaskInput, nameof(TaskInput)))
            {
                ShowCreateTaskForm = true;
                OnGet();
                return Page();
            }

            if (!_taskRepo.PostalCodeExists(TaskInput.PostalCode))
            {
                ModelState.AddModelError("TaskInput.PostalCode", "Postnummeret findes ikke i systemet.");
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

                //Ved fejl med databasen, får brugeren også besked på dette.

                ModelState.AddModelError(string.Empty, "Opgaven kunne ikke gemmes i databasen. Prøv igen, eller kontakt support.");

                ShowCreateTaskForm = true;
                OnGet();
                return Page();
            }

        }

        //TODO Lav CreateNote, UpdateNote og DeleteNote derefter


    }
}
