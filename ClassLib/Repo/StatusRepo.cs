using ClassLib.Interface;
using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class StatusRepo : IRepo<Status>
    {
        private BorumBygDBContext _context;

        public StatusRepo()
        {
            _context = new BorumBygDBContext();
        }

        public Status Add(Status newStatus)
        {
            // Calls validation before customer is created
              _context.Statuses.Add(newStatus);
            _context.SaveChanges();
            return newStatus;

        }

        public Status Delete(int statusId)
        {
            var status = _context.Statuses.Find(statusId);
            _context.Statuses.Remove(status);
            _context.SaveChanges();
            return status;
        }

        public List<Status> GetAll()
        {
            return _context.Statuses.ToList();
        }

        public Status? GetById(int statusId)
        {
            return _context.Statuses.Find(statusId);
        }

        public Status Update(Status newStatus, int idOnOldStatus)
        {
            var status = GetById(idOnOldStatus);
            if (status != null)
            {
                _context.Entry(status).CurrentValues.SetValues(newStatus);
                _context.SaveChanges();
            }
            return newStatus;
        }
    }
    }
