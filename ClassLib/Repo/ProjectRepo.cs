using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class ProjectRepo : IProjectRepo
    {

        private BorumBygDBContext _context;
        public ProjectRepo()
        {
            _context = new BorumBygDBContext();
        }

        public Project Add(Project entity)
        {
            // Call the same Project validation rules before creating or saving a project.
            entity.Validate();

            _context.Projects.Add(entity);
            _context.SaveChanges();
            return entity;
        }

        public Project Delete(int id)
        {
            var project = _context.Projects.Find(id);
            if (project != null)
            {
                _context.Projects.Remove(project);
                _context.SaveChanges();
            }
            return project;
        }

        public List<Project> GetAll()
        {
            return _context.Projects
                .Include(project => project.Customer)
                .Include(project => project.OwnerUser)
                .Include(project => project.Notes) // Include the Notes to show note icon in the project list
                .ToList();
        }

        public Project? GetById(int id)
        {
            return _context.Projects
                .Include(project => project.Status)
                .Include(project => project.OwnerUser)
                .Include(project => project.Customer)
                .FirstOrDefault(project => project.ProjectId == id);
        }

        public Project Update(Project entity, int id)
        {
            // Validate the submitted entity before mutating the tracked database entity.
            // This prevents an invalid update from changing the entity in the DbContext.
            entity.Validate();

            var project = _context.Projects.Find(id);

            if (project != null)
            {
                project.ProjectTitle = entity.ProjectTitle;
                project.Type = entity.Type;
                project.StartDate = entity.StartDate;
                project.History = entity.History;
                project.CustomerId = entity.CustomerId;
                project.OwnerUserId = entity.OwnerUserId;
                project.StatusId = entity.StatusId;

                _context.SaveChanges();
            }
            return project;
        }

        /// <summary>
        /// Gets the projects associated with a customer.
        /// </summary>
        /// <param name="customerId">The ID of the customer.</param>
        /// <returns>A list of projects associated with the specified customer.</returns>
        public List<Project> GetProjectsByCustomerId(int customerId)
        {
            return _context.Projects
                .Where(project => project.CustomerId == customerId)
                .Include(project => project.Status)
                .Include(project => project.OwnerUser)
                .Include(project => project.Notes) // Include the Notes to show note icon in the project list
                .ToList();
        }

        /// <summary>
        /// Assigns an existing user to a project.
        /// </summary>
        public Project? AddUserToProject(int projectId, int userId)
        {
            var project = _context.Projects.Find(projectId);
            var user = _context.Users.Find(userId);

            if (project == null || user == null)
            {
                return null;
            }

            project.OwnerUserId = user.UserId;
            project.OwnerUser = user;
            _context.SaveChanges();
            return project;
        }

    }
}
