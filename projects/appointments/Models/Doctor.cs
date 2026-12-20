namespace HospitalManagementSystem.Models
{
    public class Doctor
    {
        public int DoctorID { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Specialization { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public int DepartmentID { get; set; }
        public string DepartmentName { get; set; }
        public string WorkingSchedule { get; set; }
        public string Status { get; set; }
        public string FullName { get { return (FirstName + " " + LastName).Trim(); } }
    }
}
