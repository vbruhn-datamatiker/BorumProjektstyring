using ClassLib.Interface;
using System;
using System.Collections.Generic;
using System.Text;
using ClassLib.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Graph;

namespace ClassLib.Repo
{
    public class UserRepo : IRepo<User>
    {
        private BorumBygDBContext _context;

        public UserRepo()
        {
            _context = new BorumBygDBContext();
        }

        public User Add(User entity)
        {
            _context.Users.Add(entity);
            _context.SaveChanges();
            return entity;
        }

        public User Delete(int id)
        {
            var user = GetById(id);
            _context.Users.Remove(user);
            _context.SaveChanges();
            return user;
        }

        public List<User> GetAll()
        {
            return _context.Users.ToList();
        }

        public User? GetById(int id)
        {
            return _context.Users.Find(id);
        }



        // TODO: See if Update method for UserRepo actually works, as it is not tested yet. We have used entry.CurrentValues.SetValues(entity) to update the entity, but we need to check if it works as expected. Does .Update work instead?

        public User Update(User entity, int id)
        {
            var user = GetById(id);
            if (user != null)
            {
                _context.Entry(user).CurrentValues.SetValues(entity);
                _context.SaveChanges();
            }
            return entity;
        }

        // .GetAll() for active Users with their login info (role), for the admin list
        public User? UpdateImagePath(int id, string? imagePath)
        {
            var user = GetById(id);
            if (user is null)
            {
                return null;
            }

            user.ImagePath = imagePath;
            _context.SaveChanges();
            return user;
        }

        // .GetAll() for Users with their login info (role), for the admin list
        public List<User> GetAllWithAuth()
        {
            return _context.Users
                .Include(u => u.UserAuthentication)
                .Where(u => u.IsNotActive != true)
                .OrderBy(u => u.Name)
                .ToList();
        }

        // SoftDelete() 
        public User? SoftDelete(int id)
        {
            var user = GetById(id);
            if (user != null)
            {
                user.IsNotActive = true; // row stays, only marked as inactive
                _context.SaveChanges();
            }
            return user;
        }

        // Restore() - undo a soft delete
        public User? Restore(int id)
        {
            var user = GetById(id);
            if (user != null)
            {
                user.IsNotActive = false;
                _context.SaveChanges();
            }
            return user;
        }

        // Archive: only inactive users
        public List<User> GetInactiveWithAuth()
        {
            return _context.Users
                .Include(u => u.UserAuthentication)
                .Where(u => u.IsNotActive == true)
                .OrderBy(u => u.Name)
                .ToList();
        }

    }
}
