using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class UserAuthRepo : IUserAuthRepo
    {

        private readonly BorumBygDBContext _context;
        public UserAuthRepo()
        {
            _context = new BorumBygDBContext();
        }

        public UserAuthentication Add(UserAuthentication entity)
        {
            _context.UserAuthentications.Add(entity);
            _context.SaveChanges();
            return entity;
        }

        public UserAuthentication Delete(int id)
        {
            var user = GetById(id);
            _context.UserAuthentications.Remove(user);
            _context.SaveChanges();
            return user;
        }

        public List<UserAuthentication> GetAll()
        {
            return _context.UserAuthentications.ToList();
        }



        public UserAuthentication? GetById(int id)
        {
            return _context.UserAuthentications
                .Include(userAuth => userAuth.User)
                .FirstOrDefault(userAuth => userAuth.UserId == id);
        }
        

        public UserAuthentication Update(UserAuthentication entity, int id)
        {
            var user = GetById(id);
            if (user != null)
            {
                _context.Entry(user).CurrentValues.SetValues(entity);
                _context.SaveChanges();
            }
            return entity;
        }

        public UserAuthentication? UpdatePassword(UserAuthentication entity, int id)
        {
            var user = GetById(id);
            if (user == null)
            {
                return null;
            }

            user.Password = entity.Password;
            user.MustChangePassword = false;
            _context.Entry(user).Property(u => u.Password).IsModified = true;
            _context.Entry(user).Property(u => u.MustChangePassword).IsModified = true;
            _context.SaveChanges();
            return user;
        }

        public UserAuthentication? GetAuthByEmail(string email)
        {
            return _context.UserAuthentications
                .Include(userAuth => userAuth.User)

                // For SoftDeleted Users: deactivated users must not be able to log in
                .FirstOrDefault(userAuth => userAuth.User.Email == email && userAuth.User.IsNotActive != true);
                // .FirstOrDefault(userAuth => userAuth.User.Email == email);

        }


    }
}
