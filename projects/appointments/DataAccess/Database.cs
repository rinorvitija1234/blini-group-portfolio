using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace HospitalManagementSystem.DataAccess
{
    public static class Database
    {
        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["HospitalDb"];
                if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
                {
                    throw new InvalidOperationException("Connection string 'HospitalDb' nuk u gjet ne App.config.");
                }

                return settings.ConnectionString;
            }
        }

        public static SqlConnection OpenConnection()
        {
            SqlConnection connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        public static SqlParameter Parameter(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = CreateCommand(sql, connection, null, parameters))
            {
                return command.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = CreateCommand(sql, connection, null, parameters))
            {
                return command.ExecuteScalar();
            }
        }

        public static SqlCommand CreateCommand(string sql, SqlConnection connection, SqlTransaction transaction, params SqlParameter[] parameters)
        {
            SqlCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandType = CommandType.Text;
            command.Transaction = transaction;
            command.CommandTimeout = 30;

            if (parameters != null)
            {
                command.Parameters.AddRange(parameters);
            }

            return command;
        }
    }
}
