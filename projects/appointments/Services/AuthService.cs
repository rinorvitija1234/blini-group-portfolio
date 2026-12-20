using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class AuthService
    {
        public UserAccount Login(string username, string password)
        {
            const string sql = @"
SELECT TOP 1 UserID, Username, FullName, Role, Status, StaffID, DoctorID, NurseID
FROM dbo.Users
WHERE Username = @Username AND PasswordHash = @PasswordHash AND Status = N'Active'";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(
                sql,
                connection,
                null,
                Database.Parameter("@Username", username),
                Database.Parameter("@PasswordHash", PasswordHasher.Hash(password))))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                if (!reader.Read())
                {
                    return null;
                }

                UserAccount account = new UserAccount
                {
                    UserID = reader.GetInt32Value("UserID"),
                    Username = reader.GetStringValue("Username"),
                    FullName = reader.GetStringValue("FullName"),
                    Role = reader.GetStringValue("Role"),
                    Status = reader.GetStringValue("Status"),
                    StaffID = reader.GetNullableInt32("StaffID"),
                    DoctorID = reader.GetNullableInt32("DoctorID"),
                    NurseID = reader.GetNullableInt32("NurseID")
                };

                reader.Close();
                Database.ExecuteNonQuery("UPDATE dbo.Users SET LastLoginAt = GETDATE() WHERE UserID = @UserID", Database.Parameter("@UserID", account.UserID));
                return account;
            }
        }

        public IList<Role> GetRoles()
        {
            return new List<Role>
            {
                new Role { RoleName = "Admin" },
                new Role { RoleName = "Doctor" },
                new Role { RoleName = "Receptionist" },
                new Role { RoleName = "Nurse" }
            };
        }
    }
}
