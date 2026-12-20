using System;

namespace RestaurantManagementSystem.Models
{
    public class WorkSchedule
    {
        public int ScheduleId { get; set; }
        public int StaffId { get; set; }
        public string StaffName { get; set; }
        public DateTime WorkDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Notes { get; set; }
    }
}
