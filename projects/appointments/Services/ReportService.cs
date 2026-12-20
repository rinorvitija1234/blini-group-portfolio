using System;
using System.Data;
using HospitalManagementSystem.DataAccess;

namespace HospitalManagementSystem.Services
{
    public class ReportService
    {
        public DataTable GetAppointmentsReport(DateTime from, DateTime to)
        {
            DataTable table = new DataTable();
            using (var connection = Database.OpenConnection())
            using (var command = Database.CreateCommand(@"
SELECT AppointmentDate, Status, COUNT(*) AS Total
FROM dbo.Appointments
WHERE AppointmentDate BETWEEN @From AND @To
GROUP BY AppointmentDate, Status
ORDER BY AppointmentDate", connection, null,
                Database.Parameter("@From", from.Date),
                Database.Parameter("@To", to.Date)))
            using (var adapter = new System.Data.SqlClient.SqlDataAdapter(command))
            {
                adapter.Fill(table);
            }

            return table;
        }

        public DataTable GetPaymentsReport(DateTime from, DateTime to)
        {
            DataTable table = new DataTable();
            using (var connection = Database.OpenConnection())
            using (var command = Database.CreateCommand(@"
SELECT CONVERT(date, PaymentDate) AS PaymentDate, SUM(Amount) AS TotalPaid
FROM dbo.Payments
WHERE CONVERT(date, PaymentDate) BETWEEN @From AND @To
GROUP BY CONVERT(date, PaymentDate)
ORDER BY PaymentDate", connection, null,
                Database.Parameter("@From", from.Date),
                Database.Parameter("@To", to.Date)))
            using (var adapter = new System.Data.SqlClient.SqlDataAdapter(command))
            {
                adapter.Fill(table);
            }

            return table;
        }
    }
}
