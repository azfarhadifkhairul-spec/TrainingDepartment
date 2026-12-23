using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using TrainingDepartment.Services;

namespace TrainingDepartment.Data
{
    public class StaffUser
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
    }

    /// <summary>Verifies staff login details against dbo.StaffUsers.</summary>
    public class StaffRepository
    {
        /// <summary>Returns the staff user when the credentials are valid, otherwise null.</summary>
        public StaffUser Authenticate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            const string sql = @"
                SELECT UserID, Username, PasswordHash, FullName, Role, IsActive
                FROM dbo.StaffUsers
                WHERE Username = @Username;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username.Trim();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    bool isActive = Convert.ToBoolean(reader["IsActive"], CultureInfo.InvariantCulture);
                    string storedHash = Convert.ToString(reader["PasswordHash"], CultureInfo.InvariantCulture);
                    if (!isActive || !PasswordHasher.Verify(password, storedHash))
                    {
                        return null;
                    }

                    StaffUser user = new StaffUser();
                    user.UserID = Convert.ToInt32(reader["UserID"], CultureInfo.InvariantCulture);
                    user.Username = Convert.ToString(reader["Username"], CultureInfo.InvariantCulture);
                    user.FullName = Convert.ToString(reader["FullName"], CultureInfo.InvariantCulture);
                    user.Role = Convert.ToString(reader["Role"], CultureInfo.InvariantCulture);
                    return user;
                }
            }
        }
    }
}
