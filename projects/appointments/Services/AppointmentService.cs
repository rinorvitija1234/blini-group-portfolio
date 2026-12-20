using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class AppointmentService
    {
        public IList<Appointment> GetAll(DateTime? date, int? doctorId)
        {
            List<Appointment> items = new List<Appointment>();
            const string sql = @"
SELECT a.AppointmentID, a.PatientID, a.DoctorID, a.AppointmentDate, a.AppointmentTime, a.Reason, a.Status, a.CheckInTime,
       a.Diagnosis, a.Therapy, a.Recommendation, a.Prescription,
       p.FirstName + N' ' + p.LastName AS PatientName,
       d.FirstName + N' ' + d.LastName AS DoctorName
FROM dbo.Appointments a
INNER JOIN dbo.Patients p ON p.PatientID = a.PatientID
INNER JOIN dbo.Doctors d ON d.DoctorID = a.DoctorID
WHERE (@Date IS NULL OR a.AppointmentDate = @Date)
  AND (@DoctorID IS NULL OR a.DoctorID = @DoctorID)
ORDER BY a.AppointmentDate DESC, a.AppointmentTime DESC";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null,
                Database.Parameter("@Date", date.HasValue ? (object)date.Value.Date : DBNull.Value),
                Database.Parameter("@DoctorID", doctorId.HasValue ? (object)doctorId.Value : DBNull.Value)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(Map(reader));
                }
            }

            return items;
        }

        public void Save(Appointment appointment)
        {
            try
            {
                if (appointment.AppointmentID == 0)
                {
                    Database.ExecuteNonQuery(@"
INSERT INTO dbo.Appointments (PatientID, DoctorID, AppointmentDate, AppointmentTime, Reason, Status)
VALUES (@PatientID, @DoctorID, @AppointmentDate, @AppointmentTime, @Reason, @Status)",
                        Database.Parameter("@PatientID", appointment.PatientID),
                        Database.Parameter("@DoctorID", appointment.DoctorID),
                        Database.Parameter("@AppointmentDate", appointment.AppointmentDate.Date),
                        Database.Parameter("@AppointmentTime", appointment.AppointmentTime),
                        Database.Parameter("@Reason", appointment.Reason),
                        Database.Parameter("@Status", appointment.Status));
                }
                else
                {
                    Database.ExecuteNonQuery(@"
UPDATE dbo.Appointments
SET PatientID=@PatientID, DoctorID=@DoctorID, AppointmentDate=@AppointmentDate, AppointmentTime=@AppointmentTime, Reason=@Reason, Status=@Status
WHERE AppointmentID=@AppointmentID",
                        Database.Parameter("@AppointmentID", appointment.AppointmentID),
                        Database.Parameter("@PatientID", appointment.PatientID),
                        Database.Parameter("@DoctorID", appointment.DoctorID),
                        Database.Parameter("@AppointmentDate", appointment.AppointmentDate.Date),
                        Database.Parameter("@AppointmentTime", appointment.AppointmentTime),
                        Database.Parameter("@Reason", appointment.Reason),
                        Database.Parameter("@Status", appointment.Status));
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    throw new InvalidOperationException("Ky doktor tashme ka termin ne kete kohe.");
                }

                throw;
            }
        }

        public void CheckIn(int appointmentId)
        {
            Database.ExecuteNonQuery("UPDATE dbo.Appointments SET CheckInTime=GETDATE() WHERE AppointmentID=@AppointmentID", Database.Parameter("@AppointmentID", appointmentId));
        }

        public void Delete(int appointmentId)
        {
            Database.ExecuteNonQuery("DELETE FROM dbo.Appointments WHERE AppointmentID=@AppointmentID", Database.Parameter("@AppointmentID", appointmentId));
        }

        public void UpdateClinicalNotes(Appointment appointment)
        {
            Database.ExecuteNonQuery(@"
UPDATE dbo.Appointments
SET Status=@Status, Diagnosis=@Diagnosis, Therapy=@Therapy, Recommendation=@Recommendation, Prescription=@Prescription
WHERE AppointmentID=@AppointmentID;
INSERT INTO dbo.MedicalRecords (PatientID, DoctorID, AppointmentID, Diagnosis, Therapy, Recommendation)
VALUES (@PatientID, @DoctorID, @AppointmentID, @Diagnosis, @Therapy, @Recommendation);
INSERT INTO dbo.Prescriptions (PatientID, DoctorID, AppointmentID, PrescriptionText)
VALUES (@PatientID, @DoctorID, @AppointmentID, @Prescription)",
                Database.Parameter("@AppointmentID", appointment.AppointmentID),
                Database.Parameter("@PatientID", appointment.PatientID),
                Database.Parameter("@DoctorID", appointment.DoctorID),
                Database.Parameter("@Status", appointment.Status),
                Database.Parameter("@Diagnosis", appointment.Diagnosis),
                Database.Parameter("@Therapy", appointment.Therapy),
                Database.Parameter("@Recommendation", appointment.Recommendation),
                Database.Parameter("@Prescription", appointment.Prescription));
        }

        private static Appointment Map(SqlDataReader reader)
        {
            return new Appointment
            {
                AppointmentID = reader.GetInt32Value("AppointmentID"),
                PatientID = reader.GetInt32Value("PatientID"),
                DoctorID = reader.GetInt32Value("DoctorID"),
                AppointmentDate = reader.GetDateTimeValue("AppointmentDate"),
                AppointmentTime = (TimeSpan)reader["AppointmentTime"],
                Reason = reader.GetStringValue("Reason"),
                Status = reader.GetStringValue("Status"),
                CheckInTime = reader.GetNullableDateTime("CheckInTime"),
                Diagnosis = reader.GetStringValue("Diagnosis"),
                Therapy = reader.GetStringValue("Therapy"),
                Recommendation = reader.GetStringValue("Recommendation"),
                Prescription = reader.GetStringValue("Prescription"),
                PatientName = reader.GetStringValue("PatientName"),
                DoctorName = reader.GetStringValue("DoctorName")
            };
        }
    }
}
