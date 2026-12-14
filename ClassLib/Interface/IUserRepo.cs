using System;
using System.Collections.Generic;
using System.Text;
using ClassLib.Model;

namespace ClassLib.Interface
{
    public interface IUserRepo : IRepo<User>
    {       
        User? UpdateImagePath(int id, string? imagePath);
        List<User> GetAllWithAuth();
        User? SoftDelete(int id);
        User? Restore(int id);
        List<User> GetInactiveWithAuth();
    }
}
