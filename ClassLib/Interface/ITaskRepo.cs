using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Interface
{
    public interface ITaskRepo : IRepo<ClassLib.Model.Task>
    {
        List<ClassLib.Model.Task> GetByProjectId(int projectId);
    }
}
