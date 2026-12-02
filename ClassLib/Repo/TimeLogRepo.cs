using ClassLib.Interface;
using ClassLib.Model;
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
            // Calls validation before customer is created
            _context.TimeLogs.Add(entity);
            _context.SaveChanges();
            return entity;

        }

        public TimeLog Delete(int id)
        {
            var timeLog = _context.TimeLogs.Find(id);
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
            return _context.TimeLogs.Find(id);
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

        public TimeLog Upsert(int userId, int taskId, DateTime date, string type, decimal hours)
        {
            var day = date.Date;
            var isOverTime = string.Equals(type, "Extra", StringComparison.OrdinalIgnoreCase);
            var timeLog = GetForUserTaskDateAndType(userId, taskId, day, type);

            if (timeLog is null)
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

                _context.TimeLogs.Add(timeLog);
            }
            else
            {
                timeLog.Hours = hours;
                timeLog.IsOverTime = isOverTime;
            }

            _context.SaveChanges();
            return timeLog;
        }

        public TimeLog Update(TimeLog entity, int id)
        {
            var timeLog = GetById(id);
            if (timeLog != null)
            {
                _context.Entry(timeLog).CurrentValues.SetValues(entity);
                _context.SaveChanges();
            }
            return entity;
        }
    }
}

