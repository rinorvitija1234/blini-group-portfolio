namespace HospitalManagementSystem.Models
{
    public class UserAccount
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Status { get; set; }
        public int? StaffID { get; set; }
        public int? DoctorID { get; set; }
        public int? NurseID { get; set; }

        public bool IsAdmin { get { return Role == "Admin"; } }
        public bool IsDoctor { get { return Role == "Doctor"; } }
        public bool IsReceptionist { get { return Role == "Receptionist"; } }
        public bool IsNurse { get { return Role == "Nurse"; } }
    }
}
