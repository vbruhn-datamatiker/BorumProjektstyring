using ClassLib.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Interface
{
    public interface IProjectRepo : IRepo<Project>
    {
        List<Project> GetProjectsByCustomerId(int customerId);
        Project? AddUserToProject(int projectId, int userId);

    }
}
