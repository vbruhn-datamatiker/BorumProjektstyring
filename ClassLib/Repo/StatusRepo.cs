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

        public Status Add(Status entity)
        {
            // Calls validation before customer is created
              _context.Statuses.Add(entity);
            _context.SaveChanges();
            return entity;

        }

        public Status Delete(int id)
        {
            var status = _context.Statuses.Find(id);
            _context.Statuses.Remove(status);
            _context.SaveChanges();
            return status;
        }

        public List<Status> GetAll()
        {
            return _context.Statuses.ToList();
        }

        public Status? GetById(int id)
        {
            return _context.Statuses.Find(id);
        }

        public Status Update(Status entity, int id)
        {
            var status = GetById(id);
            if (status != null)
            {
                _context.Entry(status).CurrentValues.SetValues(entity);
                _context.SaveChanges();
            }
            return entity;
        }
    }
    }
