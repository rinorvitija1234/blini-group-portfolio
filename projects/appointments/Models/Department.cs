namespace HospitalManagementSystem.Models
{
    public class Department
    {
        public int DepartmentID { get; set; }
        public string DepartmentName { get; set; }
        public string Description { get; set; }

        public override string ToString()
        {
            return DepartmentName;
        }
    }
}
