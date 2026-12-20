using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class DoctorService
    {
        public IList<Doctor> Search(string term)
        {
            List<Doctor> doctors = new List<Doctor>();
            const string sql = @"
SELECT d.DoctorID, d.FirstName, d.LastName, d.Specialization, d.PhoneNumber, d.Email, d.DepartmentID, dep.DepartmentName, d.WorkingSchedule, d.Status
FROM dbo.Doctors d
INNER JOIN dbo.Departments dep ON dep.DepartmentID = d.DepartmentID
WHERE @Term = N'' OR d.FirstName LIKE @LikeTerm OR d.LastName LIKE @LikeTerm OR d.Specialization LIKE @LikeTerm OR d.PhoneNumber LIKE @LikeTerm
ORDER BY d.LastName, d.FirstName";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null,
                Database.Parameter("@Term", term ?? string.Empty),
                Database.Parameter("@LikeTerm", "%" + (term ?? string.Empty) + "%")))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    doctors.Add(new Doctor
                    {
                        DoctorID = reader.GetInt32Value("DoctorID"),
                        FirstName = reader.GetStringValue("FirstName"),
                        LastName = reader.GetStringValue("LastName"),
                        Specialization = reader.GetStringValue("Specialization"),
                        PhoneNumber = reader.GetStringValue("PhoneNumber"),
                        Email = reader.GetStringValue("Email"),
                        DepartmentID = reader.GetInt32Value("DepartmentID"),
                        DepartmentName = reader.GetStringValue("DepartmentName"),
                        WorkingSchedule = reader.GetStringValue("WorkingSchedule"),
                        Status = reader.GetStringValue("Status")
                    });
                }
            }

            return doctors;
        }

        public void Save(Doctor doctor)
        {
            if (doctor.DoctorID == 0)
            {
                Database.ExecuteNonQuery(@"
INSERT INTO dbo.Doctors (FirstName, LastName, Specialization, PhoneNumber, Email, DepartmentID, WorkingSchedule, Status)
VALUES (@FirstName, @LastName, @Specialization, @PhoneNumber, @Email, @DepartmentID, @WorkingSchedule, @Status)",
                    Database.Parameter("@FirstName", doctor.FirstName),
                    Database.Parameter("@LastName", doctor.LastName),
                    Database.Parameter("@Specialization", doctor.Specialization),
                    Database.Parameter("@PhoneNumber", doctor.PhoneNumber),
                    Database.Parameter("@Email", doctor.Email),
                    Database.Parameter("@DepartmentID", doctor.DepartmentID),
                    Database.Parameter("@WorkingSchedule", doctor.WorkingSchedule),
                    Database.Parameter("@Status", doctor.Status));
            }
            else
            {
                Database.ExecuteNonQuery(@"
UPDATE dbo.Doctors
SET FirstName=@FirstName, LastName=@LastName, Specialization=@Specialization, PhoneNumber=@PhoneNumber, Email=@Email,
    DepartmentID=@DepartmentID, WorkingSchedule=@WorkingSchedule, Status=@Status
WHERE DoctorID=@DoctorID",
                    Database.Parameter("@DoctorID", doctor.DoctorID),
                    Database.Parameter("@FirstName", doctor.FirstName),
                    Database.Parameter("@LastName", doctor.LastName),
                    Database.Parameter("@Specialization", doctor.Specialization),
                    Database.Parameter("@PhoneNumber", doctor.PhoneNumber),
                    Database.Parameter("@Email", doctor.Email),
                    Database.Parameter("@DepartmentID", doctor.DepartmentID),
                    Database.Parameter("@WorkingSchedule", doctor.WorkingSchedule),
                    Database.Parameter("@Status", doctor.Status));
            }
        }

        public void Delete(int doctorId)
        {
            Database.ExecuteNonQuery("DELETE FROM dbo.Doctors WHERE DoctorID=@DoctorID", Database.Parameter("@DoctorID", doctorId));
        }
    }
}
