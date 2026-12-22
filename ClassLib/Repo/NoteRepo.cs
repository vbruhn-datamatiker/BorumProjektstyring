using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class NoteRepo : INoteRepo
    {
        private BorumBygDBContext _context;

        public NoteRepo()
        {
            _context = new BorumBygDBContext();
        }

        #region CRUD Methods
        public Note Add(Note entity)
        {
            entity.Validate();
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
            entity.Validate();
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

        public Note? GetTaskDayExtraWorkNote(int userId, int taskId, DateTime date)
        {
            var day = date.Date;

            return _context.Notes
                .Include(note => note.TimeLog)
                .FirstOrDefault(note =>
                    note.OwnerUserId == userId &&
                    note.Title == Note.DailyExtraWorkTitle &&
                    note.TimeLog != null &&
                    note.TimeLog.TaskId == taskId &&
                    note.TimeLog.Date == day &&
                    note.TimeLog.Type == TimeLog.ExtraType);
        }

        // Upsert method: If a Note entry exists for the given userId, taskId, and date, it updates the description.
        // If it doesn't exist, it creates a new Note entry with the provided details.
        public Note UpsertTaskDayExtraWorkNote(int userId, int taskId, DateTime date, string description)
        {
            var day = date.Date;
            var timeLog = _context.TimeLogs
                .Where(log =>
                    log.UserId == userId &&
                    log.TaskId == taskId &&
                    log.Date == day &&
                    log.Type == TimeLog.ExtraType &&
                    log.Hours > 0)
                .FirstOrDefault();

            if (timeLog is null)
                throw new InvalidOperationException("Der skal være registreret ekstraarbejde, før en note kan gemmes.");

            var note = GetTaskDayExtraWorkNote(userId, taskId, day);
            if (note is null)
            {
                note = new Note
                {
                    OwnerUserId = userId,
                    TimeLogId = timeLog.LogId,
                    TaskId = taskId,
                    Title = Note.DailyExtraWorkTitle,
                    Description = description
                };

                Add(note);
            }
            else
            {
                note.TimeLogId = timeLog.LogId;
                note.TaskId = taskId;
                note.Description = description;
                Update(note, note.NoteId);
            }

            return note;
        }

        public void DeleteTaskDayExtraWorkNote(int userId, int taskId, DateTime date)
        {
            var note = GetTaskDayExtraWorkNote(userId, taskId, date);
            if (note is not null)
                Delete(note.NoteId);
        }
    }
}