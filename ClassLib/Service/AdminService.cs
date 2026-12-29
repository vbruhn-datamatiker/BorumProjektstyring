using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using ClassLib.Security;
using Microsoft.AspNetCore.Identity;
using System.Text;

namespace ClassLib.Service;

public class AdminService
{
    private readonly IUserRepo _userRepo;
    private readonly IUserAuthRepo _authRepo;
    private readonly PasswordHasher<UserAuthentication> _hasher = new();

    // Bools for soft delete, returns true/false so the page can return NotFound() when the user doesn't exist
    // Deactivate
    public bool DeactivateUser(int userId) => _userRepo.SoftDelete(userId) != null;

    // Restore
    public bool RestoreUser(int userId) => _userRepo.Restore(userId) != null;

    public AdminService(UserRepo userRepo, IUserAuthRepo authRepo)
    {
        _userRepo = userRepo;
        _authRepo = authRepo;
    }

    // CREATE: user + login with temporary password
    public User CreateUser(User user, string role, string tempPassword)
    {
        user.Validate();
        ValidateRole(role);
        if (!PasswordPolicy.IsValid(tempPassword, out var error))
            throw new ArgumentException(error, "TempPassword");

        _userRepo.Add(user); // gives the user a UserId

        var auth = new UserAuthentication
        {
            UserId = user.UserId,
            Role = role,
            MustChangePassword = true // must pick own password at first login
        };
        auth.Password = Hash(auth, tempPassword);
        _authRepo.Add(auth);

        return user;
    }

    // UPDATE: name, email, phone and role
    public User? UpdateUser(int userId, User changes, string role)
    {
        changes.Validate();
        ValidateRole(role);

        var user = _userRepo.GetById(userId);
        var auth = _authRepo.GetById(userId);
        if (user == null || auth == null) return null;

        changes.UserId = userId; // so SetValues doesn't change the key
        changes.ImagePath = user.ImagePath; // keep the profile picture
        changes.IsNotActive = user.IsNotActive; // keep the active/inactive status

        _userRepo.Update(changes, userId);

        auth.Role = role;
        _authRepo.Update(auth, userId);
        return user;
    }

    // RESET PASSWORD: admin sets a new temporary password
    public bool ResetPassword(int userId, string tempPassword)
    {
        if (!PasswordPolicy.IsValid(tempPassword, out var error))
            throw new ArgumentException(error, "TempPassword");

        var auth = _authRepo.GetById(userId);
        if (auth == null) return false;

        auth.Password = Hash(auth, tempPassword);
        auth.MustChangePassword = true;
        _authRepo.Update(auth, userId);
        return true;
    }

    // Brugere skal arkiveres - Permanent Delete burde ligge i arkiv
    // DELETE: login first, then user (FK UserAuthentications -> Users)
    public bool DeleteUser(int userId)
    {
        if (_userRepo.GetById(userId) == null) return false;
        if (_authRepo.GetById(userId) != null) _authRepo.Delete(userId);
        _userRepo.Delete(userId);
        return true;
    }


    private static void ValidateRole(string role)
    {
        if (!User.AllowedRoles.Contains(role))
            throw new ArgumentException("Ugyldig rolle.", "Role");
    }

    private byte[] Hash(UserAuthentication auth, string password)
        => Encoding.UTF8.GetBytes(_hasher.HashPassword(auth, password));

}