using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using RestaurantManagementSystem.DataAccess;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services
{
    public class StaffService
    {
        public IList<StaffMember> GetStaff(bool onlyActive)
        {
            List<StaffMember> staff = new List<StaffMember>();
            const string sql = @"
SELECT StaffId, FullName, Phone, Email, Position, IsActive, CreatedAt
FROM dbo.Staff
WHERE (@OnlyActive = 0 OR IsActive = 1)
ORDER BY FullName";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@OnlyActive", onlyActive)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    staff.Add(MapStaff(reader));
                }
            }

            return staff;
        }

        public int SaveStaff(StaffMember staff)
        {
            if (staff.StaffId == 0)
            {
                const string insertSql = @"
INSERT INTO dbo.Staff (FullName, Phone, Email, Position, IsActive)
VALUES (@FullName, @Phone, @Email, @Position, @IsActive);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

                object id = Database.ExecuteScalar(
                    insertSql,
                    Database.Parameter("@FullName", staff.FullName),
                    Database.Parameter("@Phone", staff.Phone),
                    Database.Parameter("@Email", staff.Email),
                    Database.Parameter("@Position", staff.Position),
                    Database.Parameter("@IsActive", staff.IsActive));
                return Convert.ToInt32(id);
            }

            const string updateSql = @"
UPDATE dbo.Staff
SET FullName = @FullName,
    Phone = @Phone,
    Email = @Email,
    Position = @Position,
    IsActive = @IsActive
WHERE StaffId = @StaffId";

            Database.ExecuteNonQuery(
                updateSql,
                Database.Parameter("@FullName", staff.FullName),
                Database.Parameter("@Phone", staff.Phone),
                Database.Parameter("@Email", staff.Email),
                Database.Parameter("@Position", staff.Position),
                Database.Parameter("@IsActive", staff.IsActive),
                Database.Parameter("@StaffId", staff.StaffId));
            return staff.StaffId;
        }

        public void DeactivateStaff(int staffId)
        {
            Database.ExecuteNonQuery(
                "UPDATE dbo.Staff SET IsActive = 0 WHERE StaffId = @StaffId; UPDATE dbo.Users SET IsActive = 0 WHERE StaffId = @StaffId;",
                Database.Parameter("@StaffId", staffId));
        }

        public IList<WorkSchedule> GetSchedules(int? staffId)
        {
            List<WorkSchedule> schedules = new List<WorkSchedule>();
            const string sql = @"
SELECT ws.ScheduleId, ws.StaffId, s.FullName AS StaffName, ws.WorkDate, ws.StartTime, ws.EndTime, ws.Notes
FROM dbo.WorkSchedules ws
INNER JOIN dbo.Staff s ON s.StaffId = ws.StaffId
WHERE (@StaffId IS NULL OR ws.StaffId = @StaffId)
ORDER BY ws.WorkDate DESC, ws.StartTime";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@StaffId", (object)staffId ?? DBNull.Value)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    schedules.Add(new WorkSchedule
                    {
                        ScheduleId = reader.GetInt32Value("ScheduleId"),
                        StaffId = reader.GetInt32Value("StaffId"),
                        StaffName = reader.GetStringValue("StaffName"),
                        WorkDate = reader.GetDateTimeValue("WorkDate"),
                        StartTime = (TimeSpan)reader["StartTime"],
                        EndTime = (TimeSpan)reader["EndTime"],
                        Notes = reader.GetStringValue("Notes")
                    });
                }
            }

            return schedules;
        }

        public void SaveSchedule(WorkSchedule schedule)
        {
            if (schedule.ScheduleId == 0)
            {
                Database.ExecuteNonQuery(
                    "INSERT INTO dbo.WorkSchedules (StaffId, WorkDate, StartTime, EndTime, Notes) VALUES (@StaffId, @WorkDate, @StartTime, @EndTime, @Notes)",
                    Database.Parameter("@StaffId", schedule.StaffId),
                    Database.Parameter("@WorkDate", schedule.WorkDate.Date),
                    Database.Parameter("@StartTime", schedule.StartTime),
                    Database.Parameter("@EndTime", schedule.EndTime),
                    Database.Parameter("@Notes", schedule.Notes));
            }
            else
            {
                Database.ExecuteNonQuery(
                    "UPDATE dbo.WorkSchedules SET StaffId = @StaffId, WorkDate = @WorkDate, StartTime = @StartTime, EndTime = @EndTime, Notes = @Notes WHERE ScheduleId = @ScheduleId",
                    Database.Parameter("@StaffId", schedule.StaffId),
                    Database.Parameter("@WorkDate", schedule.WorkDate.Date),
                    Database.Parameter("@StartTime", schedule.StartTime),
                    Database.Parameter("@EndTime", schedule.EndTime),
                    Database.Parameter("@Notes", schedule.Notes),
                    Database.Parameter("@ScheduleId", schedule.ScheduleId));
            }
        }

        public void DeleteSchedule(int scheduleId)
        {
            Database.ExecuteNonQuery(
                "DELETE FROM dbo.WorkSchedules WHERE ScheduleId = @ScheduleId",
                Database.Parameter("@ScheduleId", scheduleId));
        }

        private static StaffMember MapStaff(SqlDataReader reader)
        {
            return new StaffMember
            {
                StaffId = reader.GetInt32Value("StaffId"),
                FullName = reader.GetStringValue("FullName"),
                Phone = reader.GetStringValue("Phone"),
                Email = reader.GetStringValue("Email"),
                Position = reader.GetStringValue("Position"),
                IsActive = reader.GetBooleanValue("IsActive"),
                CreatedAt = reader.GetDateTimeValue("CreatedAt")
            };
        }
    }
}
