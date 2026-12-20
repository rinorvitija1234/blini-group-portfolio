using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class UserService
    {
        public IList<UserAccount> GetAll()
        {
            List<UserAccount> items = new List<UserAccount>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand("SELECT UserID, Username, FullName, Role, Status, StaffID, DoctorID, NurseID FROM dbo.Users ORDER BY UserID DESC", connection, null))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new UserAccount
                    {
                        UserID = reader.GetInt32Value("UserID"),
                        Username = reader.GetStringValue("Username"),
                        FullName = reader.GetStringValue("FullName"),
                        Role = reader.GetStringValue("Role"),
                        Status = reader.GetStringValue("Status"),
                        StaffID = reader.GetNullableInt32("StaffID"),
                        DoctorID = reader.GetNullableInt32("DoctorID"),
                        NurseID = reader.GetNullableInt32("NurseID")
                    });
                }
            }

            return items;
        }

        public void Save(UserAccount user, string password)
        {
            if (user.UserID == 0)
            {
                Database.ExecuteNonQuery(@"
INSERT INTO dbo.Users (Username, PasswordHash, Role, FullName, Status)
VALUES (@Username, @PasswordHash, @Role, @FullName, @Status)",
                    Database.Parameter("@Username", user.Username),
                    Database.Parameter("@PasswordHash", PasswordHasher.Hash(password)),
                    Database.Parameter("@Role", user.Role),
                    Database.Parameter("@FullName", user.FullName),
                    Database.Parameter("@Status", user.Status));
            }
            else
            {
                string sql = "UPDATE dbo.Users SET Username=@Username, Role=@Role, FullName=@FullName, Status=@Status";
                if (!string.IsNullOrWhiteSpace(password))
                {
                    sql += ", PasswordHash=@PasswordHash";
                }

                sql += " WHERE UserID=@UserID";
                using (SqlConnection connection = Database.OpenConnection())
                using (SqlCommand command = Database.CreateCommand(sql, connection, null,
                    Database.Parameter("@UserID", user.UserID),
                    Database.Parameter("@Username", user.Username),
                    Database.Parameter("@Role", user.Role),
                    Database.Parameter("@FullName", user.FullName),
                    Database.Parameter("@Status", user.Status)))
                {
                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        command.Parameters.Add(Database.Parameter("@PasswordHash", PasswordHasher.Hash(password)));
                    }

                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
