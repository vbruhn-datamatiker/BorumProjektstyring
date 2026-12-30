using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using ClassLib.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text;

namespace BorumProjektstyring.Pages
{
    // set authorization for the entire repository, so only Admin and Koordinator can access it
    [Authorize(Roles = "Admin,Koordinator")]
    public class TidsregistreringerModel : PageModel
    {
        private readonly ITimeLogRepo _timeLogRepo;
        private readonly IAbsenceRepo _absenceRepo;
        private readonly IProjectRepo _projectRepo; // Changed to interface if available
        private readonly TimeLogFilter _timeLogFilter;

        public TidsregistreringerModel(ITimeLogRepo timeLogRepo, IAbsenceRepo absenceRepo, IProjectRepo projectRepo, TimeLogFilter timelogFilter)
        {
            _timeLogRepo = timeLogRepo;
            _absenceRepo = absenceRepo;
            _projectRepo = projectRepo;
            _timeLogFilter = timelogFilter;
        }

        [BindProperty(SupportsGet = true)]
        public int ProjectId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty(SupportsGet = true)]
        public int UserId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? UserSearchTerm { get; set; }

        // Tracks current table sort order (defaults to newest date first)
        [BindProperty(SupportsGet = true)]
        public string? SortOrder { get; set; }

        // Filter values: "all" (default), "overtime", or "normal"
        [BindProperty(SupportsGet = true)]
        public string? OvertimeFilter { get; set; } = "all";



        public Project Project { get; set; } = new();
        public User? SelectedUser { get; set; }
        public List<TimeLog> TimeLogs { get; set; } = new();
        public List<Absence> Absences { get; set; } = new();

        // List used to populate the searchable project/customer selector
        public List<SelectListItem> ProjectOptions { get; set; } = new();
        public List<SelectListItem> UserOptions { get; set; } = new();


        public decimal TotalLoggedHours { get; set; }
        public decimal AbsenceHours { get; set; }
        public int TotalTimeLogs { get; set; }
        public int TotalUsers { get; set; }
        public int TotalTasks { get; set; }
        public int TotalProjectsForUser => TimeLogs.Select(t => t.Task?.ProjectId).Where(id => id.HasValue).Distinct().Count();

        public decimal RawTotalLoggedHours { get; set; }
        public bool IsUserFilterActive => UserId > 0;

    

        public IActionResult OnGet()
        {
            var isUserFilterRequested = UserId > 0 || !string.IsNullOrWhiteSpace(UserSearchTerm);

            // 1. Filter by ProjectId, Project Name, or Customer Name
            var filteredProjects = _timeLogFilter.GetFilteredAndSortedProjects(SearchTerm);

            // 2. Finalize ProjectId BEFORE creating SelectListItems
            if (filteredProjects.Any() && !filteredProjects.Any(p => p.ProjectId == ProjectId))
            {
                ProjectId = filteredProjects.First().ProjectId;
            }

            // 3. Build dropdown options (already sorted by ProjectId)
            ProjectOptions = filteredProjects
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = $"{p.Customer?.Name ?? "Ingen kunde"} - #{p.ProjectId} {p.ProjectTitle}",
                    Selected = p.ProjectId == ProjectId
                })
                .ToList();

            // 4. If no ProjectId was set, pick the first match
            if (ProjectId <= 0 && ProjectOptions.Any())
            {
                ProjectId = int.Parse(ProjectOptions.First().Value);
            }

            // 5. Filter by UserId, User Name, or email
            var filteredUsers = _timeLogFilter.GetFilteredAndSortedUsers(UserSearchTerm);
            if (isUserFilterRequested && filteredUsers.Any() && !filteredUsers.Any(u => u.UserId == UserId))
            {
                UserId = filteredUsers.First().UserId;
            }

            UserOptions = filteredUsers
                .Select(u => new SelectListItem
                {
                    Value = u.UserId.ToString(),
                    Text = $"#{u.UserId} {u.Name}",
                    Selected = u.UserId == UserId
                })
                .ToList();

            if (isUserFilterRequested && IsUserFilterActive)
            {
                SelectedUser = filteredUsers.FirstOrDefault(u => u.UserId == UserId)
                    ?? _timeLogFilter.GetFilteredAndSortedUsers(null).FirstOrDefault(u => u.UserId == UserId);

                if (SelectedUser == null)
                {
                    return NotFound();
                }

                var userRawTimeLogs = _timeLogFilter.GetFilteredAndSortedTimeLogsForUser(UserId, null, null);
                RawTotalLoggedHours = userRawTimeLogs.Sum(t => t.Hours);

                TimeLogs = _timeLogFilter.GetFilteredAndSortedTimeLogsForUser(UserId, OvertimeFilter, SortOrder);
                TotalLoggedHours = TimeLogs.Sum(t => t.Hours);
                TotalTimeLogs = TimeLogs.Count;
                TotalUsers = TimeLogs.Select(t => t.UserId).Distinct().Count();
                TotalTasks = TimeLogs.Select(t => t.TaskId).Distinct().Count();

                return Page();
            }

            Project = _projectRepo.GetById(ProjectId);

            if (Project == null)
            {
                return NotFound();
            }

            var rawTimeLogs = _timeLogFilter.GetFilteredAndSortedTimeLogs(Project.ProjectId, null, null);

            RawTotalLoggedHours = rawTimeLogs.Sum(t => t.Hours);

          

            // Filter by Sort the filtered TimeLogs
            TimeLogs = _timeLogFilter.GetFilteredAndSortedTimeLogs(Project.ProjectId, OvertimeFilter, SortOrder);

            // Summary metrics will automatically reflect the active filter

            TotalLoggedHours = TimeLogs.Sum(t => t.Hours);
            TotalTimeLogs = TimeLogs.Count;
            TotalUsers = TimeLogs.Select(t => t.UserId).Distinct().Count();
            TotalTasks = TimeLogs.Select(t => t.TaskId).Distinct().Count();

            return Page();
        }

        // Named GET handler triggered by asp-page-handler="ExportExcel"
        public IActionResult OnGetExportExcel()
        {
            List<TimeLog> logsToExport;
            string fileName;

            if (IsUserFilterActive)
            {
                if (UserId <= 0)
                {
                    return NotFound();
                }

                var user = _timeLogFilter.GetFilteredAndSortedUsers(null).FirstOrDefault(u => u.UserId == UserId);
                if (user == null)
                {
                    return NotFound();
                }

                
                logsToExport = _timeLogFilter.GetFilteredAndSortedTimeLogsForUser(user.UserId, OvertimeFilter, SortOrder);

                
                fileName = $"Tidsregistreringer_Bruger_{user.UserId}_{DateTime.Now:yyyyMMdd}.csv";
            }
            else
            {
                if (ProjectId <= 0)
                {
                    return NotFound();
                }

                // Fetch the project to ensure it exists
                // As we already have checked this in OnGet, this is just a safety check
                var project = _projectRepo.GetById(ProjectId);
                if (project == null)
                {
                    return NotFound();
                }

                logsToExport = _timeLogFilter.GetFilteredAndSortedTimeLogs(project.ProjectId, OvertimeFilter, SortOrder);
                fileName = $"Tidsregistreringer_Projekt_{project.ProjectId}_{DateTime.Now:yyyyMMdd}.csv";
            }

            // Build CSV using semicolons (standard for Danish Excel)
            var sb = new StringBuilder();
            sb.AppendLine("Dato;Medarbejder;Adresse;Timer;Type");

            // Export each log entry, ensuring that any semicolons in the data are replaced with commas to avoid breaking the CSV format
            foreach (var log in logsToExport)
            {
                var date = log.Date.ToString("dd-MM-yyyy");
                var user = (log.User?.Name ?? $"Bruger #{log.UserId}").Replace(";", ",");
                var address = (log.Task?.Location?.Address ?? "Ingen adresse").Replace(";", ",");
                var hours = log.Hours.ToString("0.##"); // Uses Danish comma decimal separator automatically
                var type = log.IsOverTime ? "Overtid" : "Normal";

                sb.AppendLine($"{date};{user};{address};{hours};{type}");
            }

            // Add UTF-8 BOM so Excel displays æ, ø, å properly
            var utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            var fileBytes = utf8WithBom.GetBytes(sb.ToString());

            return File(fileBytes, "text/csv; charset=utf-8", fileName);
        }

    }
}


