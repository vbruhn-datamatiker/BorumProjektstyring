using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Interface
{
    public interface INoteRepo : IRepo<Note>
    {
        List<Note> GetNotesByProjectId(int projectId);
        List<Note> GetNotesByTaskId(int taskId);
        Note? GetTaskDayExtraWorkNote(int userId, int taskId, DateTime date);
        Note UpsertTaskDayExtraWorkNote(int userId, int taskId, DateTime date, string description);
        void DeleteTaskDayExtraWorkNote(int userId, int taskId, DateTime date);
    }
}
