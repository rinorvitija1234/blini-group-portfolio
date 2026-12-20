using System;

namespace RestaurantManagementSystem.Models
{
    public class StaffMember
    {
        public int StaffId { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Position { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        public override string ToString()
        {
            return FullName;
        }
    }
}
