using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Interface
{
    public interface ITimeLogRepo : IRepo<TimeLog>
    {

        TimeLog? GetByUserId(int userId);
        List<TimeLog> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive);
        List<VwTimeLogWithTaskAndNote> GetViewForUserAndDateRange(int userId, DateTime from, DateTime toExclusive);
        TimeLog? GetForUserTaskDateAndType(int userId, int taskId, DateTime date, string type);
        // Upsert method: If a TimeLog entry exists for the given userId, taskId, date, and type, it updates the hours. If it doesn't exist, it creates a new TimeLog entry with the provided details.
        TimeLog Upsert(int userId, int taskId, DateTime date, string type, decimal hours);

        List<TimeLog> GetTimeLogsByProjectId(int projectId);

        ClassLib.Model.Task GetTaskByTimeLogId(int timeLogId);

        List<TimeLog> GetTimeLogsByUserId(int userId);

    }

}
