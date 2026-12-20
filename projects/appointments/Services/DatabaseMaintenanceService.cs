using System;
using System.Data.SqlClient;
using System.IO;
using RestaurantManagementSystem.DataAccess;

namespace RestaurantManagementSystem.Services
{
    public class DatabaseMaintenanceService
    {
        public bool TestConnection()
        {
            using (SqlConnection connection = Database.OpenConnection())
            {
                return connection.State == System.Data.ConnectionState.Open;
            }
        }

        public string BackupDatabase(string targetFolder)
        {
            if (string.IsNullOrWhiteSpace(targetFolder))
            {
                throw new InvalidOperationException("Zgjidh folderin per backup.");
            }

            if (!Directory.Exists(targetFolder))
            {
                Directory.CreateDirectory(targetFolder);
            }

            string fileName = "RestaurantManagementDb_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".bak";
            string backupPath = Path.Combine(targetFolder, fileName);

            string sql = "BACKUP DATABASE [RestaurantManagementDb] TO DISK = @BackupPath WITH INIT, NAME = N'RestaurantManagementDb Full Backup'";
            Database.ExecuteNonQuery(sql, Database.Parameter("@BackupPath", backupPath));
            return backupPath;
        }
    }
}
