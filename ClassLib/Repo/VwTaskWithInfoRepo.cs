using ClassLib.Interface;
using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class VwTaskWithInfoRepo : ITaskWithInfoRepo
    {

        private readonly BorumBygDBContext _context;

        public VwTaskWithInfoRepo()
        {
            _context = new BorumBygDBContext();
        }

        public VwTaskWithInfo? GetByTaskId(int taskId)
        {
           return _context.VwTaskWithInfos.FirstOrDefault(t => t.TaskId == taskId);
        }

        public List<VwTaskWithInfo> SearchAvailableForWeek(string? search, DateTime weekStart, DateTime weekEnd)
        {
            var query = _context.VwTaskWithInfos.Where(task =>
                task.TaskStartDate < weekEnd.AddDays(1) &&
                (task.TaskEndDate == null || task.TaskEndDate >= weekStart));

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(task =>
                    task.ProjectTitle.Contains(term) ||
                    task.TaskType.Contains(term) ||
                    task.LocationAddress.Contains(term) ||
                    task.PostalCode.Contains(term));
            }

            return query
                .OrderBy(task => task.ProjectTitle)
                .ThenBy(task => task.TaskType)
                .ThenBy(task => task.TaskStartDate)
                .ToList();
        }




    }
}
