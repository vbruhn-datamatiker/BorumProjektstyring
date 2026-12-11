using System;
using System.Collections.Generic;
using System.Text;
using ClassLib.Model;

namespace ClassLib.Interface
{
    public interface ICustomerRepo : IRepo<Customer>
    {
        Customer SoftDelete(int id);
        Customer? Restore(int id);
        List<Customer> GetInactive();
    }
}
