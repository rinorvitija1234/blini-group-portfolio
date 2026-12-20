using System;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class DashboardService
    {
        public DashboardSummary GetSummary()
        {
            return new DashboardSummary
            {
                TotalPatients = Convert.ToInt32(Database.ExecuteScalar("SELECT COUNT(*) FROM dbo.Patients")),
                TotalDoctors = Convert.ToInt32(Database.ExecuteScalar("SELECT COUNT(*) FROM dbo.Doctors")),
                TodayAppointments = Convert.ToInt32(Database.ExecuteScalar("SELECT COUNT(*) FROM dbo.Appointments WHERE AppointmentDate = CONVERT(date, GETDATE())")),
                AvailableRooms = Convert.ToInt32(Database.ExecuteScalar("SELECT COUNT(*) FROM dbo.Rooms WHERE Status = N'Available'")),
                DailyIncome = Convert.ToDecimal(Database.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM dbo.Payments WHERE CONVERT(date, PaymentDate) = CONVERT(date, GETDATE())"))
            };
        }
    }
}
