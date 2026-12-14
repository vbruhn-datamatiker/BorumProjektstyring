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
    }
}
