using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ClassLib.Repo
{
    public class CustomerRepo : ICustomerRepo
    {
        private BorumBygDBContext _context;

        public CustomerRepo ()
        {
            _context = new BorumBygDBContext ();
        }

        public Customer Add(Customer entity)
        {
            // Calls validation before customer is created
            entity.Validate();
            _context.Customers.Add(entity);
            _context.SaveChanges();
            return entity;

        }

        // Permanent delete
        public Customer Delete(int id)
        {
            var customer = GetById(id);
            if (customer != null)
            {
                _context.Customers.Remove(customer);
                _context.SaveChanges();
            }
            return customer;
        }

        public List<Customer> GetAll()
        {
            // List updated to exclude deleted customers
            return _context.Customers.Where(c => c.IsNotActive != true).ToList();
            // return _context.Customers.ToList();
        }

        public Customer? GetById(int id)
        {
            // Updated so inactive customers counts as not found
            return _context.Customers.FirstOrDefault(c => c.CustomerId == id && c.IsNotActive != true);
            //return _context.Customers.Find(id);
        }

        public Customer Update(Customer entity, int id)
        {
            entity.Validate(); // Validation ruleset - same as .Add()

            var customer = GetById(id);
            if (customer != null)
            {
                // (Outcommented line below: Shortcut for writing e.g customer.Name = entity.Name; for all properties.
                // _context.Entry(customer).CurrentValues.SetValues(entity);

                // Fields to be edited
                // Writing fields by hand lets us decide exactly what Update is allowed to change
                customer.Name = entity.Name;
                customer.ContactPerson = entity.ContactPerson;
                customer.Email = entity.Email;
                customer.Phone = entity.Phone;
                customer.Website = entity.Website;
                customer.OwnerId = entity.OwnerId;
                _context.SaveChanges();
            }

            // Return the saved customer
            return customer;
        }

        // Archive: List of soft deleted customers
        public List<Customer> GetInactive()
        {
            return _context.Customers
                .Where(c => c.IsNotActive == true)
                .OrderBy(c => c.Name)
                .ToList();
        }

        // Restore() - undo a soft delete
        public Customer? Restore(int id)
        {
            // Find() and not GetById(), because GetById() skips inactive customers
            var customer = _context.Customers.Find(id);
            if (customer != null)
            {
                customer.IsNotActive = false;
                _context.SaveChanges();
            }
            return customer;
        }

        public Customer SoftDelete(int id)
        {
            var customer = GetById(id);
            if (customer != null)
            {
                customer.IsNotActive = true;
                _context.SaveChanges();
            }
            return customer;
        }
    }
}
