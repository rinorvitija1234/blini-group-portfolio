using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class RoomService
    {
        public IList<Room> GetAll()
        {
            List<Room> rooms = new List<Room>();
            const string sql = @"
SELECT r.RoomID, r.RoomNumber, r.RoomType, r.Status, r.PatientID, r.NurseNotes,
       ISNULL(p.FirstName + N' ' + p.LastName, N'') AS PatientName
FROM dbo.Rooms r
LEFT JOIN dbo.Patients p ON p.PatientID = r.PatientID
ORDER BY r.RoomNumber";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    rooms.Add(new Room
                    {
                        RoomID = reader.GetInt32Value("RoomID"),
                        RoomNumber = reader.GetStringValue("RoomNumber"),
                        RoomType = reader.GetStringValue("RoomType"),
                        Status = reader.GetStringValue("Status"),
                        PatientID = reader.GetNullableInt32("PatientID"),
                        PatientName = reader.GetStringValue("PatientName"),
                        NurseNotes = reader.GetStringValue("NurseNotes")
                    });
                }
            }

            return rooms;
        }

        public void Save(Room room)
        {
            if (room.RoomID == 0)
            {
                Database.ExecuteNonQuery("INSERT INTO dbo.Rooms (RoomNumber, RoomType, Status, PatientID, NurseNotes) VALUES (@RoomNumber, @RoomType, @Status, @PatientID, @NurseNotes)",
                    Database.Parameter("@RoomNumber", room.RoomNumber),
                    Database.Parameter("@RoomType", room.RoomType),
                    Database.Parameter("@Status", room.Status),
                    Database.Parameter("@PatientID", room.PatientID),
                    Database.Parameter("@NurseNotes", room.NurseNotes));
            }
            else
            {
                Database.ExecuteNonQuery("UPDATE dbo.Rooms SET RoomNumber=@RoomNumber, RoomType=@RoomType, Status=@Status, PatientID=@PatientID, NurseNotes=@NurseNotes WHERE RoomID=@RoomID",
                    Database.Parameter("@RoomID", room.RoomID),
                    Database.Parameter("@RoomNumber", room.RoomNumber),
                    Database.Parameter("@RoomType", room.RoomType),
                    Database.Parameter("@Status", room.Status),
                    Database.Parameter("@PatientID", room.PatientID),
                    Database.Parameter("@NurseNotes", room.NurseNotes));
            }
        }
    }
}
