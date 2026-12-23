using System;
using System.Configuration;
using System.Data.SqlClient;

namespace TrainingDepartment.Data
{
    /// <summary>Small ADO.NET helper shared by the repositories.</summary>
    public static class Database
    {
        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings["TrainingDepartmentConnection"];
                if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
                {
                    throw new ConfigurationErrorsException(
                        "The TrainingDepartmentConnection string is missing from Web.config.");
                }

                return setting.ConnectionString;
            }
        }

        public static SqlConnection OpenConnection()
        {
            SqlConnection connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>Converts empty optional text to DBNull so SQL Server stores NULL.</summary>
        public static object NullIfEmpty(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return DBNull.Value;
            }

            return value.Trim();
        }
    }
}
