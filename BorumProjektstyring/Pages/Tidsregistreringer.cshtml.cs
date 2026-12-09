using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Graph.Models;
using System.Runtime.InteropServices;

namespace BorumProjektstyring.Pages
{
    // set authorization for the entire repository, so only Admin and Koordinator can access it
    [Authorize(Roles = "Admin, Koordinator")]
    public class TidsregistreringerModel : PageModel
    {
        private readonly ITimeLogRepo _timeLogRepo;
        private readonly IAbsenceRepo _absenceRepo;
        private readonly ProjectRepo _projectRepo; // Changed to interface if available

        public TidsregistreringerModel(ITimeLogRepo timeLogRepo, IAbsenceRepo absenceRepo, ProjectRepo projectRepo)
        {
            _timeLogRepo = timeLogRepo;
            _absenceRepo = absenceRepo;
            _projectRepo = projectRepo;
        }

        [BindProperty(SupportsGet = true)]
        public int ProjectId { get; set; }


        public Project Project { get; set; } = new();
        public List<TimeLog> TimeLogs { get; set; } = new();
        public List<Absence> Absences { get; set; } = new();

        public decimal TotalLoggedHours { get; set; }
        public decimal AbsenceHours { get; set; }
        public int TotalTimeLogs { get; set; }
        public int TotalUsers { get; set; }
        public int TotalTasks { get; set; }



        public IActionResult OnGet()
        {
            if (ProjectId <= 0)
            {
                return NotFound();
            }

            Project = _projectRepo.GetById(ProjectId);

            if (Project == null)
            {
                return NotFound();
            }

            TimeLogs = (_timeLogRepo.GetTimeLogsByProjectId(Project.ProjectId) ?? new())
                .Where(t => t.Hours > 0)
                .ToList();

            Absences = _absenceRepo.GetAbsencesByProjectId(Project.ProjectId) ?? new();

      

            // Calculate summary metrics
            TotalLoggedHours = TimeLogs.Sum(t => t.Hours);
            AbsenceHours = Absences.Count(); // Assuming Absence has a property for hours, adjust accordingly
            TotalTimeLogs = TimeLogs.Count;
            TotalUsers = TimeLogs.Select(t => t.UserId).Distinct().Count();
            TotalTasks = TimeLogs.Select(t => t.TaskId).Distinct().Count();

            return Page();
        }
    }
}


