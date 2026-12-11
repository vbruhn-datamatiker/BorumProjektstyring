using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Service
{
    public class TimeLogFilter
    {

        private readonly IProjectRepo _projectRepo;
        private readonly ITimeLogRepo _timeLogRepo;
        private readonly IRepo<User> _userRepo;

        public TimeLogFilter()
            : this(new ProjectRepo(), new TimeLogRepo(), new UserRepo())
        {
        }

        public TimeLogFilter(IProjectRepo projectRepo, ITimeLogRepo timeLogRepo, IRepo<User> userRepo)
        {
            _projectRepo = projectRepo;
            _timeLogRepo = timeLogRepo;
            _userRepo = userRepo;
        }

        // Filter and sort projects, time logs, and users based on the provided search term, overtime filter, and sort order.
        public List<Project> GetFilteredAndSortedProjects(string? searchTerm)
        {
            var allProjects = _projectRepo.GetAll() ?? new List<Project>();
            // Clean the search term in case the user types "#" (e.g. "#12" -> "12")
            var cleanSearch = searchTerm?.Trim().TrimStart('#');
            // Filter by ProjectId, Project Name, or Customer Name
            var filteredProjects = allProjects
                .Where(p => string.IsNullOrWhiteSpace(cleanSearch) ||
                            p.ProjectId.ToString().Contains(cleanSearch, StringComparison.OrdinalIgnoreCase) ||
                            (p.ProjectTitle != null && p.ProjectTitle.Contains(cleanSearch, StringComparison.OrdinalIgnoreCase)) ||
                            (p.Customer?.Name != null && p.Customer.Name.Contains(cleanSearch, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(p => p.Customer?.Name)
                .ThenBy(p => p.ProjectId)
                .ToList();
            return filteredProjects;
        }

        // Filter and sort TimeLogs based on the provided projectId, overtime filter, and sort order.
        public List<TimeLog> GetFilteredAndSortedTimeLogs(int projectId, string? OverTimeFilter, string? SortOrder)
        {
            var rawTimeLogs = (_timeLogRepo.GetTimeLogsByProjectId(projectId) ?? new List<TimeLog>())
                .Where(t => t.Hours > 0);

            return ApplyTimeLogFiltersAndSorting(rawTimeLogs, OverTimeFilter, SortOrder);
        }

        public List<User> GetFilteredAndSortedUsers(string? searchTerm)
        {
            var allUsers = _userRepo.GetAll() ?? new List<User>();
            var cleanSearch = searchTerm?.Trim();

            return allUsers
                .Where(u => string.IsNullOrWhiteSpace(cleanSearch) ||
                            u.UserId.ToString().Contains(cleanSearch, StringComparison.OrdinalIgnoreCase) ||
                            (u.Name != null && u.Name.Contains(cleanSearch, StringComparison.OrdinalIgnoreCase)) ||
                            (u.Email != null && u.Email.Contains(cleanSearch, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(u => u.Name)
                .ThenBy(u => u.UserId)
                .ToList();
        }

        public List<TimeLog> GetFilteredAndSortedTimeLogsForUser(int userId, string? overTimeFilter, string? sortOrder)
        {
            var allProjectIds = (_projectRepo.GetAll() ?? new List<Project>())
                .Select(p => p.ProjectId)
                .Distinct()
                .ToList();

            var userTimeLogs = allProjectIds
                .SelectMany(projectId => _timeLogRepo.GetTimeLogsByProjectId(projectId) ?? new List<TimeLog>())
                .Where(t => t.UserId == userId && t.Hours > 0)
                .GroupBy(t => t.LogId)
                .Select(g => g.First())
                .ToList();

            return ApplyTimeLogFiltersAndSorting(userTimeLogs, overTimeFilter, sortOrder);
        }

        private List<TimeLog> ApplyTimeLogFiltersAndSorting(IEnumerable<TimeLog> rawTimeLogs, string? overTimeFilter, string? sortOrder)
        {
            var filteredLogs = rawTimeLogs;

            filteredLogs = overTimeFilter switch
            {
                "Ekstra" => filteredLogs.Where(t => t.IsOverTime), // Filter for overtime logs
                "Regulært" => filteredLogs.Where(t => !t.IsOverTime), // Filter for regular logs
                _ => filteredLogs
            };

            // Sort the filtered TimeLogs based on the SortOrder property
            // the last case "_" is the default case, which is to sort by date descending
            return sortOrder switch
            {
                "date_asc" => filteredLogs.OrderBy(t => t.Date).ToList(),
                "date_desc" => filteredLogs.OrderByDescending(t => t.Date).ToList(),
                "user_asc" => filteredLogs.OrderBy(t => t.User?.Name ?? t.UserId.ToString()).ToList(),
                "user_desc" => filteredLogs.OrderByDescending(t => t.User?.Name ?? t.UserId.ToString()).ToList(),
                "address_asc" => filteredLogs.OrderBy(t => t.Task?.Location?.Address ?? "").ToList(),
                "address_desc" => filteredLogs.OrderByDescending(t => t.Task?.Location?.Address ?? "").ToList(),
                "department_asc" => filteredLogs.OrderBy(t => t.Task?.DepartmentId.ToString()).ToList(),
                "department_desc" => filteredLogs.OrderByDescending(t => t.Task?.DepartmentId.ToString()).ToList(),
                "hours_asc" => filteredLogs.OrderBy(t => t.Hours).ToList(),
                "hours_desc" => filteredLogs.OrderByDescending(t => t.Hours).ToList(),
                _ => filteredLogs.OrderByDescending(t => t.Date).ToList()
            };
        }

    }
}
