using ClassLib.Interface;
using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class NoteRepo : IRepo<Note>
    {
        private BorumBygDBContext _context;

        public NoteRepo()
        {
            _context = new BorumBygDBContext();
        }

        #region CRUD Methods
        public Note Add(Note entity)
        {
            // Calls validation before note is created
            //entity.Validate();
            _context.Notes.Add(entity);
            _context.SaveChanges();
            return entity;

        }

        public Note Delete(int id)
        {
            var note = _context.Notes.Find(id);
            _context.Notes.Remove(note);
            _context.SaveChanges();
            return note;
        }

        public List<Note> GetAll()
        {
            return _context.Notes.ToList();
        }

        public Note? GetById(int id)
        {
            return _context.Notes.Find(id);
        }

        public Note Update(Note entity, int id)
        {
            var note = GetById(id);
            if (note != null)
            {
                _context.Entry(note).CurrentValues.SetValues(entity);
                _context.SaveChanges();
            }
            return entity;
        }
        #endregion
        
        public List<Note> GetNotesByProjectId(int projectId)
        {
            return _context.Notes.Where(n => n.ProjectId == projectId).ToList();
        }

        public List<Note> GetNotesByTaskId(int taskId)
        {
            return _context.Notes
                .Where(n => n.TaskId == taskId)
                .ToList();
        }
    }
}