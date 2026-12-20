using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using RestaurantManagementSystem.DataAccess;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services
{
    public class TableService
    {
        public IList<RestaurantTable> GetTables(bool onlyActive)
        {
            List<RestaurantTable> tables = new List<RestaurantTable>();
            string sql = @"
SELECT TableId, TableNumber, Capacity, Status, Notes, IsActive
FROM dbo.RestaurantTables
WHERE (@OnlyActive = 0 OR IsActive = 1)
ORDER BY TableNumber";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@OnlyActive", onlyActive)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    tables.Add(MapTable(reader));
                }
            }

            return tables;
        }

        public void SaveTable(RestaurantTable table)
        {
            if (table.TableId == 0)
            {
                const string insertSql = @"
INSERT INTO dbo.RestaurantTables (TableNumber, Capacity, Status, Notes, IsActive)
VALUES (@TableNumber, @Capacity, @Status, @Notes, @IsActive)";
                Database.ExecuteNonQuery(
                    insertSql,
                    Database.Parameter("@TableNumber", table.TableNumber),
                    Database.Parameter("@Capacity", table.Capacity),
                    Database.Parameter("@Status", table.Status.ToString()),
                    Database.Parameter("@Notes", table.Notes),
                    Database.Parameter("@IsActive", table.IsActive));
            }
            else
            {
                const string updateSql = @"
UPDATE dbo.RestaurantTables
SET TableNumber = @TableNumber,
    Capacity = @Capacity,
    Status = @Status,
    Notes = @Notes,
    IsActive = @IsActive
WHERE TableId = @TableId";
                Database.ExecuteNonQuery(
                    updateSql,
                    Database.Parameter("@TableNumber", table.TableNumber),
                    Database.Parameter("@Capacity", table.Capacity),
                    Database.Parameter("@Status", table.Status.ToString()),
                    Database.Parameter("@Notes", table.Notes),
                    Database.Parameter("@IsActive", table.IsActive),
                    Database.Parameter("@TableId", table.TableId));
            }
        }

        public void DeleteTable(int tableId)
        {
            object openOrders = Database.ExecuteScalar(
                "SELECT COUNT(1) FROM dbo.Orders WHERE TableId = @TableId AND Status = N'Open'",
                Database.Parameter("@TableId", tableId));

            if (Convert.ToInt32(openOrders) > 0)
            {
                throw new InvalidOperationException("Tavolina ka porosi aktive dhe nuk mund te fshihet.");
            }

            Database.ExecuteNonQuery(
                "UPDATE dbo.RestaurantTables SET IsActive = 0, Status = N'Free' WHERE TableId = @TableId",
                Database.Parameter("@TableId", tableId));
        }

        public void UpdateStatus(int tableId, TableStatus status)
        {
            Database.ExecuteNonQuery(
                "UPDATE dbo.RestaurantTables SET Status = @Status WHERE TableId = @TableId AND IsActive = 1",
                Database.Parameter("@Status", status.ToString()),
                Database.Parameter("@TableId", tableId));
        }

        private static RestaurantTable MapTable(SqlDataReader reader)
        {
            TableStatus status;
            if (!Enum.TryParse(reader.GetStringValue("Status"), out status))
            {
                status = TableStatus.Free;
            }

            return new RestaurantTable
            {
                TableId = reader.GetInt32Value("TableId"),
                TableNumber = reader.GetStringValue("TableNumber"),
                Capacity = reader.GetInt32Value("Capacity"),
                Status = status,
                Notes = reader.GetStringValue("Notes"),
                IsActive = reader.GetBooleanValue("IsActive")
            };
        }
    }
}
