namespace HospitalManagementSystem.Models
{
    public class DashboardSummary
    {
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TodayAppointments { get; set; }
        public int AvailableRooms { get; set; }
        public decimal DailyIncome { get; set; }
    }
}
