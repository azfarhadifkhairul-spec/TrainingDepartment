using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Hosting;

namespace TrainingDepartment.Data
{
    /// <summary>
    /// Creates the LocalDB / SQL Server database on first start and runs the
    /// schema + sample data script from App_Data\TrainingDepartment.sql.
    /// </summary>
    public static class DbInitializer
    {
        private static readonly object SyncRoot = new object();
        private static readonly Regex BatchSeparator = new Regex(
            @"^\s*GO\s*(?:--.*)?$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string LastError { get; private set; }

        public static void RecordError(Exception ex)
        {
            LastError = ex == null ? null : ex.Message;
        }

        public static void EnsureCreated()
        {
            lock (SyncRoot)
            {
                LastError = null;
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(Database.ConnectionString);
                string databaseName = builder.InitialCatalog;

                if (string.IsNullOrWhiteSpace(databaseName))
                {
                    throw new InvalidOperationException(
                        "The TrainingDepartmentConnection string must include an Initial Catalog (database name).");
                }

                // Fast path: the database and all tables already exist, so no
                // master-database permissions are needed on later starts.
                if (SchemaIsReady(builder.ConnectionString))
                {
                    return;
                }

                EnsureDatabaseExists(builder, databaseName);

                using (SqlConnection connection = Database.OpenConnection())
                {
                    if (AllTablesExist(connection))
                    {
                        return;
                    }

                    string scriptPath = FindScriptPath();
                    string script = File.ReadAllText(scriptPath);
                    string[] batches = BatchSeparator.Split(script);

                    foreach (string batch in batches)
                    {
                        if (string.IsNullOrWhiteSpace(batch))
                        {
                            continue;
                        }

                        using (SqlCommand command = new SqlCommand(batch, connection))
                        {
                            command.CommandTimeout = 120;
                            command.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private static void EnsureDatabaseExists(SqlConnectionStringBuilder builder, string databaseName)
        {
            SqlConnectionStringBuilder masterBuilder = new SqlConnectionStringBuilder(builder.ConnectionString);
            masterBuilder.InitialCatalog = "master";

            using (SqlConnection master = new SqlConnection(masterBuilder.ConnectionString))
            {
                master.Open();

                using (SqlCommand check = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @Name;", master))
                {
                    check.Parameters.AddWithValue("@Name", databaseName);
                    int count = Convert.ToInt32(check.ExecuteScalar());
                    if (count > 0)
                    {
                        return;
                    }
                }

                // Initial Catalog comes from Web.config, not from user input.
                string escapedName = databaseName.Replace("]", "]]");
                using (SqlCommand create = new SqlCommand("CREATE DATABASE [" + escapedName + "];", master))
                {
                    create.CommandTimeout = 60;
                    create.ExecuteNonQuery();
                }
            }
        }

        private static bool SchemaIsReady(string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    return AllTablesExist(connection);
                }
            }
            catch (SqlException)
            {
                // Database missing or not reachable yet: fall through to creation.
                return false;
            }
        }

        private static bool AllTablesExist(SqlConnection connection)
        {
            return TableExists(connection, "dbo.StaffUsers")
                && TableExists(connection, "dbo.TrainingCourse")
                && TableExists(connection, "dbo.TrainingSession")
                && TableExists(connection, "dbo.Participant")
                && TableExists(connection, "dbo.AttendanceRecord");
        }

        private static bool TableExists(SqlConnection connection, string tableName)
        {
            using (SqlCommand command = new SqlCommand("SELECT OBJECT_ID(@Name, N'U');", connection))
            {
                command.Parameters.AddWithValue("@Name", tableName);
                object result = command.ExecuteScalar();
                return result != null && result != DBNull.Value;
            }
        }

        private static string FindScriptPath()
        {
            string path = null;
            try
            {
                path = HostingEnvironment.MapPath("~/App_Data/TrainingDepartment.sql");
            }
            catch (Exception)
            {
                // HostingEnvironment is unavailable in a few design-time scenarios.
            }

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "TrainingDepartment.sql");
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "The database script App_Data\\TrainingDepartment.sql could not be found.", path);
            }

            return path;
        }
    }
}
