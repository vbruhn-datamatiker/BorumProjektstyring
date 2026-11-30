using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class TimeLogRepo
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

