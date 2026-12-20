using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class PatientService
    {
        public IList<Patient> Search(string term)
        {
            List<Patient> patients = new List<Patient>();
            const string sql = @"
SELECT PatientID, FirstName, LastName, DateOfBirth, Gender, PhoneNumber, Address, BloodType, EmergencyContact, MedicalHistory, Allergies, RegistrationDate
FROM dbo.Patients
WHERE @Term = N'' OR FirstName LIKE @LikeTerm OR LastName LIKE @LikeTerm OR PhoneNumber LIKE @LikeTerm OR CAST(PatientID AS NVARCHAR(20)) LIKE @LikeTerm
ORDER BY PatientID DESC";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null,
                Database.Parameter("@Term", term ?? string.Empty),
                Database.Parameter("@LikeTerm", "%" + (term ?? string.Empty) + "%")))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    patients.Add(Map(reader));
                }
            }

            return patients;
        }

        public void Save(Patient patient)
        {
            if (patient.PatientID == 0)
            {
                Database.ExecuteNonQuery(@"
INSERT INTO dbo.Patients
(FirstName, LastName, DateOfBirth, Gender, PhoneNumber, Address, BloodType, EmergencyContact, MedicalHistory, Allergies)
VALUES
(@FirstName, @LastName, @DateOfBirth, @Gender, @PhoneNumber, @Address, @BloodType, @EmergencyContact, @MedicalHistory, @Allergies)",
                    Database.Parameter("@FirstName", patient.FirstName),
                    Database.Parameter("@LastName", patient.LastName),
                    Database.Parameter("@DateOfBirth", patient.DateOfBirth),
                    Database.Parameter("@Gender", patient.Gender),
                    Database.Parameter("@PhoneNumber", patient.PhoneNumber),
                    Database.Parameter("@Address", patient.Address),
                    Database.Parameter("@BloodType", patient.BloodType),
                    Database.Parameter("@EmergencyContact", patient.EmergencyContact),
                    Database.Parameter("@MedicalHistory", patient.MedicalHistory),
                    Database.Parameter("@Allergies", patient.Allergies));
            }
            else
            {
                Database.ExecuteNonQuery(@"
UPDATE dbo.Patients
SET FirstName=@FirstName, LastName=@LastName, DateOfBirth=@DateOfBirth, Gender=@Gender, PhoneNumber=@PhoneNumber,
    Address=@Address, BloodType=@BloodType, EmergencyContact=@EmergencyContact, MedicalHistory=@MedicalHistory, Allergies=@Allergies
WHERE PatientID=@PatientID",
                    Database.Parameter("@PatientID", patient.PatientID),
                    Database.Parameter("@FirstName", patient.FirstName),
                    Database.Parameter("@LastName", patient.LastName),
                    Database.Parameter("@DateOfBirth", patient.DateOfBirth),
                    Database.Parameter("@Gender", patient.Gender),
                    Database.Parameter("@PhoneNumber", patient.PhoneNumber),
                    Database.Parameter("@Address", patient.Address),
                    Database.Parameter("@BloodType", patient.BloodType),
                    Database.Parameter("@EmergencyContact", patient.EmergencyContact),
                    Database.Parameter("@MedicalHistory", patient.MedicalHistory),
                    Database.Parameter("@Allergies", patient.Allergies));
            }
        }

        public void Delete(int patientId)
        {
            Database.ExecuteNonQuery("DELETE FROM dbo.Patients WHERE PatientID = @PatientID", Database.Parameter("@PatientID", patientId));
        }

        private static Patient Map(SqlDataReader reader)
        {
            return new Patient
            {
                PatientID = reader.GetInt32Value("PatientID"),
                FirstName = reader.GetStringValue("FirstName"),
                LastName = reader.GetStringValue("LastName"),
                DateOfBirth = reader.GetDateTimeValue("DateOfBirth"),
                Gender = reader.GetStringValue("Gender"),
                PhoneNumber = reader.GetStringValue("PhoneNumber"),
                Address = reader.GetStringValue("Address"),
                BloodType = reader.GetStringValue("BloodType"),
                EmergencyContact = reader.GetStringValue("EmergencyContact"),
                MedicalHistory = reader.GetStringValue("MedicalHistory"),
                Allergies = reader.GetStringValue("Allergies"),
                RegistrationDate = reader.GetDateTimeValue("RegistrationDate")
            };
        }
    }
}
