using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    
    public class TimeLogRepo : ITimeLogRepo
    {
        private BorumBygDBContext _context;

        public TimeLogRepo()
        {
            _context = new BorumBygDBContext();
        }

        public TimeLog Add(TimeLog entity)
        {
            entity.Validate();
            _context.TimeLogs.Add(entity);
            _context.SaveChanges();
            return entity;

        }

        public TimeLog Delete(int id)
        {
            var timeLog = GetById(id);
            _context.TimeLogs.Remove(timeLog);
            _context.SaveChanges();
            return timeLog;
        }

        public List<TimeLog> GetAll()
        {
            return _context.TimeLogs.ToList();
        }

        public TimeLog? GetById(int id)
        {
            var timeLog = _context.TimeLogs.Find(id);
            if (timeLog == null)
            {
                throw new InvalidOperationException("Tidsregistrering ikke fundet.");
            }
            return timeLog;
        }

        public TimeLog? GetByUserId(int userId)
        {
            return _context.TimeLogs.FirstOrDefault(t => t.UserId == userId);
        }

        public List<TimeLog> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive)
        {
            return _context.TimeLogs
                .Where(t => t.UserId == userId && t.Date >= from && t.Date < toExclusive)
                .ToList();
        }

        public TimeLog? GetForUserTaskDateAndType(int userId, int taskId, DateTime date, string type)
        {
            var day = date.Date;

            return _context.TimeLogs.FirstOrDefault(t =>
                t.UserId == userId &&
                t.TaskId == taskId &&
                t.Date == day &&
                t.Type == type);
        }
        public List<VwTimeLogWithTaskAndNote> GetViewForUserAndDateRange(int userId, DateTime from, DateTime toExclusive)
        {
            return _context.VwTimeLogWithTaskAndNotes
                .Where(t => t.UserId == userId && t.Date >= from
                && t.Date < toExclusive)
                .ToList();
        }
        // Upsert method: If a TimeLog entry exists for the given userId, taskId, date, and type, it updates the hours.
        // If it doesn't exist, it creates a new TimeLog entry with the provided details.
        public TimeLog Upsert(int userId, int taskId, DateTime date, string type, decimal hours)
        {
            var day = date.Date;
            var isOverTime = string.Equals(type, "Extra", StringComparison.OrdinalIgnoreCase);
            var timeLog = GetForUserTaskDateAndType(userId, taskId, day, type);

            // If the timeLog is null, it means we need to create a new entry; otherwise, we update the existing one.
            var isNew = timeLog == null;

            if (isNew)
            {
                timeLog = new TimeLog
                {
                    UserId = userId,
                    TaskId = taskId,
                    Date = day,
                    Type = type,
                    IsOverTime = isOverTime,
                    Hours = hours
                };
            }
            else
            {
                timeLog.Hours = hours;
                timeLog.IsOverTime = isOverTime;
            }

            timeLog.Validate();

            // if the timeLog is new, we add it to the context which will insert it into the database; otherwise, we just save the changes.
            if (isNew)
            {
                _context.TimeLogs.Add(timeLog);
            }
               
            _context.SaveChanges();
            return timeLog;
        }

 
        public TimeLog Update(TimeLog entity, int id)
        {
            entity.Validate();
            var timeLog = GetById(id);
            if (timeLog != null)
            {
                _context.Entry(timeLog).CurrentValues.SetValues(entity);
                _context.SaveChanges();
            }
            return entity;
        }

        public List<TimeLog> GetTimeLogsByProjectId(int projectId)
        {
            return _context.TimeLogs
                .Include(t => t.User)
                .Include(t => t.Task)
                    .ThenInclude(task => task.Location)
                .Where(t => t.Task.ProjectId == projectId)
                .ToList();
        }

        public ClassLib.Model.Task GetTaskByTimeLogId(int timeLogId)
        {
            var timeLog = _context.TimeLogs.Find(timeLogId);
            if (timeLog == null)
            {
                throw new InvalidOperationException("Tidsregistrering ikke fundet.");
            }
            return timeLog.Task;
        }

        public List<TimeLog> GetTimeLogsByUserId(int userId)
        {
            return _context.TimeLogs
                .Include(t => t.User)
                .Include(t => t.Task)
                .ThenInclude(task => task.Location)
                .Where(t => t.UserId == userId)
                .ToList();
        }
    }
}

