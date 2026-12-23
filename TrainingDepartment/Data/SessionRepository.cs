using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using TrainingDepartment.Models;

namespace TrainingDepartment.Data
{
    /// <summary>
    /// Read-only access to training sessions for placement, fee lookup and
    /// capacity checks. Session CRUD belongs to the Training Session module.
    /// </summary>
    public class SessionRepository
    {
        private const string SelectSql = @"
            SELECT
                s.SessionID, s.SessionCode, s.CourseID, c.CourseCode, c.CourseTitle,
                s.TrainerName, s.Venue, s.StartDate, s.EndDate, s.StartTime, s.EndTime,
                s.Capacity, s.Fee, s.EarlyBirdDeadline, s.Status,
                (SELECT COUNT(*) FROM dbo.Participant p
                 WHERE p.SessionID = s.SessionID AND p.RegistrationStatus = 'Active') AS ActiveParticipants
            FROM dbo.TrainingSession s
            INNER JOIN dbo.TrainingCourse c ON c.CourseID = s.CourseID";

        public List<TrainingSession> GetAll()
        {
            string sql = SelectSql + @"
                ORDER BY
                    CASE WHEN s.Status = 'Open' AND s.EndDate >= CAST(GETDATE() AS DATE) THEN 0 ELSE 1 END,
                    s.StartDate ASC, s.StartTime ASC;";

            List<TrainingSession> sessions = new List<TrainingSession>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    sessions.Add(MapSession(reader));
                }
            }

            return sessions;
        }

        public TrainingSession GetById(int sessionId)
        {
            string sql = SelectSql + " WHERE s.SessionID = @Id;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = sessionId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapSession(reader);
                    }
                }
            }

            return null;
        }

        public List<TrainingSession> GetUpcoming(int count)
        {
            if (count < 1)
            {
                count = 4;
            }

            string sql = "SELECT TOP (@Top) * FROM (" + SelectSql + @") AS SessionList
                WHERE Status = 'Open' AND EndDate >= CAST(GETDATE() AS DATE)
                ORDER BY StartDate ASC, StartTime ASC;";

            List<TrainingSession> sessions = new List<TrainingSession>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Top", SqlDbType.Int).Value = count;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        sessions.Add(MapSession(reader));
                    }
                }
            }

            return sessions;
        }

        /// <summary>Counts active seats, optionally ignoring one participant being edited.</summary>
        public int CountActiveParticipants(int sessionId, int excludeParticipantId)
        {
            const string sql = @"
                SELECT COUNT(*) FROM dbo.Participant
                WHERE SessionID = @SessionID AND RegistrationStatus = 'Active' AND ParticipantID <> @ExcludeID;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = sessionId;
                command.Parameters.Add("@ExcludeID", SqlDbType.Int).Value = excludeParticipantId;
                return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        private static TrainingSession MapSession(SqlDataReader reader)
        {
            TrainingSession session = new TrainingSession();
            session.SessionID = Convert.ToInt32(reader["SessionID"], CultureInfo.InvariantCulture);
            session.SessionCode = Convert.ToString(reader["SessionCode"], CultureInfo.InvariantCulture);
            session.CourseID = Convert.ToInt32(reader["CourseID"], CultureInfo.InvariantCulture);
            session.CourseCode = Convert.ToString(reader["CourseCode"], CultureInfo.InvariantCulture);
            session.CourseTitle = Convert.ToString(reader["CourseTitle"], CultureInfo.InvariantCulture);
            session.TrainerName = Convert.ToString(reader["TrainerName"], CultureInfo.InvariantCulture);
            session.Venue = Convert.ToString(reader["Venue"], CultureInfo.InvariantCulture);
            session.StartDate = Convert.ToDateTime(reader["StartDate"], CultureInfo.InvariantCulture);
            session.EndDate = Convert.ToDateTime(reader["EndDate"], CultureInfo.InvariantCulture);
            session.Capacity = Convert.ToInt32(reader["Capacity"], CultureInfo.InvariantCulture);
            session.Fee = Convert.ToDecimal(reader["Fee"], CultureInfo.InvariantCulture);
            session.EarlyBirdDeadline = reader["EarlyBirdDeadline"] == DBNull.Value
                ? (DateTime?)null
                : Convert.ToDateTime(reader["EarlyBirdDeadline"], CultureInfo.InvariantCulture);
            session.Status = Convert.ToString(reader["Status"], CultureInfo.InvariantCulture);
            session.ActiveParticipants = Convert.ToInt32(reader["ActiveParticipants"], CultureInfo.InvariantCulture);
            session.StartTime = ReadTime(reader["StartTime"]);
            session.EndTime = ReadTime(reader["EndTime"]);
            return session;
        }

        private static TimeSpan ReadTime(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return TimeSpan.Zero;
            }

            if (value is TimeSpan)
            {
                return (TimeSpan)value;
            }

            return TimeSpan.Parse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
    }
}
