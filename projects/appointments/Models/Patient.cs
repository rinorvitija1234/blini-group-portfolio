using System;

namespace HospitalManagementSystem.Models
{
    public class Patient
    {
        public int PatientID { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string BloodType { get; set; }
        public string EmergencyContact { get; set; }
        public string MedicalHistory { get; set; }
        public string Allergies { get; set; }
        public DateTime RegistrationDate { get; set; }
        public string FullName { get { return (FirstName + " " + LastName).Trim(); } }
    }
}
