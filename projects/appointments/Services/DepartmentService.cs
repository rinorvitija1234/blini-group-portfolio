using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class DepartmentService
    {
        public IList<Department> GetAll()
        {
            List<Department> items = new List<Department>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand("SELECT DepartmentID, DepartmentName, Description FROM dbo.Departments ORDER BY DepartmentName", connection, null))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new Department
                    {
                        DepartmentID = reader.GetInt32Value("DepartmentID"),
                        DepartmentName = reader.GetStringValue("DepartmentName"),
                        Description = reader.GetStringValue("Description")
                    });
                }
            }

            return items;
        }

        public void Save(Department department)
        {
            if (department.DepartmentID == 0)
            {
                Database.ExecuteNonQuery("INSERT INTO dbo.Departments (DepartmentName, Description) VALUES (@Name, @Description)",
                    Database.Parameter("@Name", department.DepartmentName),
                    Database.Parameter("@Description", department.Description));
            }
            else
            {
                Database.ExecuteNonQuery("UPDATE dbo.Departments SET DepartmentName=@Name, Description=@Description WHERE DepartmentID=@DepartmentID",
                    Database.Parameter("@DepartmentID", department.DepartmentID),
                    Database.Parameter("@Name", department.DepartmentName),
                    Database.Parameter("@Description", department.Description));
            }
        }

        public void Delete(int departmentId)
        {
            Database.ExecuteNonQuery("DELETE FROM dbo.Departments WHERE DepartmentID=@DepartmentID", Database.Parameter("@DepartmentID", departmentId));
        }
    }
}
