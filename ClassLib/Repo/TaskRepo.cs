using ClassLib.Interface;
using System;
using System.Collections.Generic;
using System.Text;
using ClassLib.Model;
using TaskModel = ClassLib.Model.Task;
using LocationModel = ClassLib.Model.Location;
using Microsoft.EntityFrameworkCore;
using Microsoft.Graph;
using Microsoft.Graph.Models;

namespace ClassLib.Repo
{
    public class TaskRepo : IRepo<TaskModel>
    {

        private BorumBygDBContext _dbContext;

        public TaskRepo()
        {
            _dbContext = new BorumBygDBContext();
        }


        /// <summary>
        /// Adds a task to the database and saves the changes if the task's values/properties are valid.
        /// </summary>
        /// <param name="task">
        /// The task that are added to the database.
        /// </param>
        /// <returns>
        /// The method returns the added task object.
        /// </returns>
        public TaskModel Add(TaskModel task)
        {

            if(task == null)
            {
                throw new ArgumentNullException("Fejl. Opgaven eksisterer ikke");
            }

            task.Validate();

            _dbContext.Tasks.Add(task);

            _dbContext.SaveChanges();

            return task;
            
        }

        public bool PostalCodeExists(string postalCode)
        {
            return _dbContext.PostalCodes.Any(postal => postal.PostalCode1 == postalCode);
        }


        /// <summary>
        /// Deletes/removes a task from the database and saves the changes.
        /// </summary>
        /// <param name=id">
        /// The id of the task that are deleted from the database.
        /// </param>
        /// <returns>
        /// The method returns the deleted task object - or throws an exception.
        /// </returns>
        public TaskModel Delete(int id)
        {
            var taskToDelete = _dbContext.Tasks.Find(id);

            if (taskToDelete == null)
            {
                throw new KeyNotFoundException($"Error. A task with id {id} does not exist.");
            }


            _dbContext.Tasks.Remove(taskToDelete);
                _dbContext.SaveChanges();
                    

                return taskToDelete;
            
        }

        /// <summary>
        /// Retrieves all tasks from the database.
        /// </summary>
        /// <returns>
        /// A list containing all tasks in the database. It will return an empty list
        /// if no tasks have been added to the list.
        /// </returns>

        public List<TaskModel> GetAll()
        {
                return _dbContext.Tasks.ToList();
        }




        /// <summary>
        /// Retrieves a task from the database using its id.
        /// </summary>
        /// <param name="id">
        /// The id of the task to retrieve.
        /// </param>
        /// <returns>
        /// The task matching with the specified id. If no task
        /// with that id exists, null is returned.
        /// </returns>
        public TaskModel? GetById(int taskId)
        {
            //TODO skal jeg også inkludere Status nu hvor status i databasen er blevet til StatusId, der læser fra sin egen tabel?


            return _dbContext.Tasks
                .Include(task => task.Location) //Sørger for, at task'ens location også inkluderes til brug på selve hjemmesiden.
                .Include(task => task.Project) //Sørger for, at task'ens tilknyttede projekt også kan vises på hjemmesiden.
                .Include(task => task.CreatorUser) //Sørger for, at task'ens "skaber" også kan vises på hjemmesiden.
                .Include(task => task.Status) //Sørger for, at task'ens status også inkluderes til brug på hjemmesiden.
                .FirstOrDefault(task => task.TaskId == taskId);
        }


        /// <summary>
        /// Gets all tasks belonging to a specific project.
        /// </summary>
        public List<TaskModel> GetByProjectId(int projectId)
        {
            return _dbContext.Tasks
                .Where(task => task.ProjectId == projectId)
                .Include(task => task.Location)
                .Include(task => task.Status)
                .Include(task => task.CreatorUser)
                .OrderBy(task => task.StartDate)
                .ToList();
        }


        //TODO Tjek op, om Update-metoden er skrevet korrekt. Dette forslag, som CoPilot foreslår fremfor Entry(taskToUpdate).CurrentValues.SetValues(newTask);

        /// <summary>
        /// Updates an existing task in the database with updated values - if the updated values are valid - and saves the changes to the database.
        /// </summary>
        /// <param name="task">
        /// The task containing the updated values.
        /// </param>
        /// <param name="id">
        /// The id of the task to update.
        /// </param>
        /// <returns>
        /// The task that was found and updated. Returns null if no task with
        /// the specified id exists.
        /// </returns>
        public TaskModel Update(TaskModel newTask, int idOnTaskToUpdate)
        {

            if(newTask == null)
            {
                throw new ArgumentNullException("Fejl. Den nye opgave, du ønsker at opdatere den gamle opgave med, eksisterer ikke");
            }

            

            var taskToUpdate = GetById(idOnTaskToUpdate);

            if(taskToUpdate == null)
            {
                throw new KeyNotFoundException($"Fejl. En opgave med id: {idOnTaskToUpdate} eksisterer ikke.");
            }

            newTask.Validate();

            //TODO Skal alle properties kunne opdateres - eller kun et udvalg? fx giver det mening, hvis startdato, projectId og CreatorUserId ikke skal opdateres, for så er det bedre at slette pgaven fra projektet og lave en ny opgave til det korrekte projekt fx!

            //properties, der skal opdateres:
            taskToUpdate.Type = newTask.Type;
            taskToUpdate.StatusId = newTask.StatusId;
            taskToUpdate.Status = newTask.Status;
            taskToUpdate.DepartmentId = newTask.DepartmentId;
            taskToUpdate.Location.Address = newTask.Location.Address;
            taskToUpdate.Location.PostalCode = newTask.Location.PostalCode;
            taskToUpdate.StartDate = newTask.StartDate;
            taskToUpdate.EndDate = newTask.EndDate;
            taskToUpdate.ProjectId = newTask.ProjectId;
            taskToUpdate.CreatorUserId = newTask.CreatorUserId;

            //_dbContext.Entry(taskToUpdate).CurrentValues.SetValues(newTask);

                _dbContext.SaveChanges(); //Fortæller EF Core, at ændringerne skal gemmes i vores database.  


            return taskToUpdate;

        }


        //TODO Husk ToString-metoden skal være ens i alle repos


        /// <summary>
        /// ToString method that returns a string representation of our task repo.
        /// </summary>
        /// <returns>A string with information about all the task entities the task repo manages </returns>
        public override string ToString()
        {
            {
                string result = "[ ";
                foreach (TaskModel task in _dbContext.Tasks.ToList())
                {
                    result += task + " ";
                }

                return result + " ]";
            };


          }

       
    }
}
