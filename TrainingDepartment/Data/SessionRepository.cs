using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using TrainingDepartment.Models;

namespace TrainingDepartment.Data
{
    /// <summary>
    /// Database access for Training Session Management (Module 2): full CRUD,
    /// search/filter and fill-rate source data. Participant Records reads the
    /// same table through <see cref="GetAll"/> and <see cref="GetById"/>.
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

        // ---------- read ----------

        public List<TrainingSession> GetAll()
        {
            string sql = SelectSql + @"
                ORDER BY
                    CASE WHEN s.Status = 'Open' AND s.EndDate >= CAST(GETDATE() AS DATE) THEN 0 ELSE 1 END,
                    s.StartDate ASC, s.StartTime ASC, s.SessionCode ASC;";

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

        /// <summary>Search, filter and sort sessions for the Session list page.</summary>
        public List<TrainingSession> Search(SessionFilter filter)
        {
            if (filter == null)
            {
                filter = new SessionFilter();
            }

            string search = (filter.Search ?? string.Empty).Trim();
            string status = (filter.Status ?? string.Empty).Trim();
            string fill = (filter.Fill ?? string.Empty).Trim();
            string timeScope = (filter.TimeScope ?? string.Empty).Trim();
            string orderBy = ResolveOrderBy(filter.Sort);

            string sql = "SELECT * FROM (" + SelectSql + @") AS SessionList
                WHERE
                    (@Search = N'' OR SessionCode LIKE @Like OR TrainerName LIKE @Like OR Venue LIKE @Like
                     OR CourseTitle LIKE @Like OR CourseCode LIKE @Like)
                    AND (@CourseID = 0 OR CourseID = @CourseID)
                    AND (@Status = '' OR Status = @Status)
                    AND (@TimeScope = ''
                         OR (@TimeScope = 'upcoming' AND EndDate >= CAST(GETDATE() AS DATE))
                         OR (@TimeScope = 'past' AND EndDate < CAST(GETDATE() AS DATE)))
                    AND (@Fill = ''
                         OR (@Fill = 'available' AND ActiveParticipants < Capacity)
                         OR (@Fill = 'full' AND ActiveParticipants >= Capacity)
                         OR (@Fill = 'almost' AND ActiveParticipants < Capacity AND Capacity > 0
                             AND ROUND(CAST(ActiveParticipants AS DECIMAL(10,2)) * 100.0 / Capacity, 1) >= 80)
                         OR (@Fill = 'empty' AND ActiveParticipants = 0)
                         OR (@Fill = 'low' AND ActiveParticipants > 0 AND ActiveParticipants < Capacity AND Capacity > 0
                             AND ROUND(CAST(ActiveParticipants AS DECIMAL(10,2)) * 100.0 / Capacity, 1) < 50))
                ORDER BY " + orderBy + ";";

            List<TrainingSession> results = new List<TrainingSession>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 100).Value = search;
                command.Parameters.Add("@Like", SqlDbType.NVarChar, 220).Value = "%" + EscapeLike(search) + "%";
                command.Parameters.Add("@CourseID", SqlDbType.Int).Value = filter.CourseID;
                command.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
                command.Parameters.Add("@Fill", SqlDbType.VarChar, 20).Value = fill;
                command.Parameters.Add("@TimeScope", SqlDbType.VarChar, 20).Value = timeScope;

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(MapSession(reader));
                    }
                }
            }

            return results;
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

        /// <summary>
        /// Counts participant and attendance records attached to a session so
        /// the delete routine can protect linked records from orphaning.
        /// </summary>
        public SessionLinkCounts GetLinkCounts(int sessionId)
        {
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM dbo.Participant WHERE SessionID = @Id) AS ParticipantCount,
                    (SELECT COUNT(*) FROM dbo.Participant WHERE SessionID = @Id AND RegistrationStatus = 'Active') AS ActiveCount,
                    (SELECT COUNT(*) FROM dbo.Participant WHERE SessionID = @Id AND RegistrationStatus = 'Waitlisted') AS WaitlistedCount,
                    (SELECT COUNT(*) FROM dbo.Participant WHERE SessionID = @Id AND RegistrationStatus = 'Cancelled') AS CancelledCount,
                    (SELECT COUNT(*) FROM dbo.AttendanceRecord WHERE SessionID = @Id) AS AttendanceCount;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = sessionId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    SessionLinkCounts counts = new SessionLinkCounts();
                    if (reader.Read())
                    {
                        counts.ParticipantCount = Convert.ToInt32(reader["ParticipantCount"], CultureInfo.InvariantCulture);
                        counts.ActiveCount = Convert.ToInt32(reader["ActiveCount"], CultureInfo.InvariantCulture);
                        counts.WaitlistedCount = Convert.ToInt32(reader["WaitlistedCount"], CultureInfo.InvariantCulture);
                        counts.CancelledCount = Convert.ToInt32(reader["CancelledCount"], CultureInfo.InvariantCulture);
                        counts.AttendanceCount = Convert.ToInt32(reader["AttendanceCount"], CultureInfo.InvariantCulture);
                    }

                    return counts;
                }
            }
        }

        // ---------- validation helpers ----------

        /// <summary>Returns true when another session already uses this code.</summary>
        public bool CodeExists(string sessionCode, int excludeSessionId)
        {
            const string sql = @"
                SELECT COUNT(*) FROM dbo.TrainingSession
                WHERE SessionCode = @Code AND SessionID <> @ExcludeID;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = sessionCode ?? string.Empty;
                command.Parameters.Add("@ExcludeID", SqlDbType.Int).Value = excludeSessionId;
                return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
            }
        }

        /// <summary>Suggests the next free session code, e.g. TS-008 after TS-007.</summary>
        public string GetNextSessionCode()
        {
            const string sql = "SELECT SessionCode FROM dbo.TrainingSession WHERE SessionCode LIKE 'TS-%';";

            int highest = 0;
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    string code = Convert.ToString(reader["SessionCode"], CultureInfo.InvariantCulture);
                    int number;
                    if (code != null && code.StartsWith("TS-", StringComparison.OrdinalIgnoreCase)
                        && int.TryParse(code.Substring(3), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)
                        && number > highest)
                    {
                        highest = number;
                    }
                }
            }

            return "TS-" + (highest + 1).ToString("000", CultureInfo.InvariantCulture);
        }

        // ---------- write ----------

        public int Insert(TrainingSession session)
        {
            const string sql = @"
                INSERT INTO dbo.TrainingSession
                (
                    SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate,
                    StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status
                )
                VALUES
                (
                    @SessionCode, @CourseID, @TrainerName, @Venue, @StartDate, @EndDate,
                    @StartTime, @EndTime, @Capacity, @Fee, @EarlyBirdDeadline, @Status
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddEditableParameters(command, session);
                int newId = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                session.SessionID = newId;
                return newId;
            }
        }

        /// <summary>
        /// Updates every editable session field. The WHERE clause refuses the
        /// update when the new capacity is below the live active participant
        /// count, so a concurrent registration can never be pushed over capacity.
        /// </summary>
        public bool Update(TrainingSession session)
        {
            const string sql = @"
                UPDATE ts SET
                    SessionCode = @SessionCode,
                    CourseID = @CourseID,
                    TrainerName = @TrainerName,
                    Venue = @Venue,
                    StartDate = @StartDate,
                    EndDate = @EndDate,
                    StartTime = @StartTime,
                    EndTime = @EndTime,
                    Capacity = @Capacity,
                    Fee = @Fee,
                    EarlyBirdDeadline = @EarlyBirdDeadline,
                    Status = @Status
                FROM dbo.TrainingSession ts
                WHERE ts.SessionID = @SessionID
                  AND @Capacity >= (SELECT COUNT(*) FROM dbo.Participant p
                                    WHERE p.SessionID = ts.SessionID AND p.RegistrationStatus = 'Active');";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddEditableParameters(command, session);
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = session.SessionID;
                return command.ExecuteNonQuery() > 0;
            }
        }

        /// <summary>
        /// Deletes a session only when no participant or attendance record
        /// references it. Returns false when the session is missing or protected.
        /// </summary>
        public bool Delete(int sessionId)
        {
            const string sql = @"
                DELETE FROM dbo.TrainingSession
                WHERE SessionID = @Id
                  AND NOT EXISTS (SELECT 1 FROM dbo.Participant WHERE SessionID = @Id)
                  AND NOT EXISTS (SELECT 1 FROM dbo.AttendanceRecord WHERE SessionID = @Id);";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = sessionId;
                return command.ExecuteNonQuery() > 0;
            }
        }

        // ---------- mapping and helpers ----------

        private static void AddEditableParameters(SqlCommand command, TrainingSession session)
        {
            command.Parameters.Add("@SessionCode", SqlDbType.VarChar, 20).Value = session.SessionCode;
            command.Parameters.Add("@CourseID", SqlDbType.Int).Value = session.CourseID;
            command.Parameters.Add("@TrainerName", SqlDbType.NVarChar, 100).Value = session.TrainerName;
            command.Parameters.Add("@Venue", SqlDbType.NVarChar, 100).Value = session.Venue;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = session.StartDate.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = session.EndDate.Date;
            command.Parameters.Add("@StartTime", SqlDbType.Time).Value = session.StartTime;
            command.Parameters.Add("@EndTime", SqlDbType.Time).Value = session.EndTime;
            command.Parameters.Add("@Capacity", SqlDbType.Int).Value = session.Capacity;
            command.Parameters.Add("@Fee", SqlDbType.Decimal).Value = session.Fee;
            command.Parameters["@Fee"].Precision = 10;
            command.Parameters["@Fee"].Scale = 2;
            command.Parameters.Add("@EarlyBirdDeadline", SqlDbType.Date).Value =
                session.EarlyBirdDeadline.HasValue ? (object)session.EarlyBirdDeadline.Value.Date : DBNull.Value;
            command.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = session.Status;
        }

        private static string ResolveOrderBy(string sort)
        {
            switch ((sort ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "start_desc":
                    return "EndDate DESC, StartDate DESC, StartTime DESC, SessionCode DESC";
                case "fill_desc":
                    return "CASE WHEN Capacity > 0 THEN CAST(ActiveParticipants AS DECIMAL(10,2)) * 100.0 / Capacity ELSE 0 END DESC, StartDate ASC, SessionCode ASC";
                case "fill_asc":
                    return "CASE WHEN Capacity > 0 THEN CAST(ActiveParticipants AS DECIMAL(10,2)) * 100.0 / Capacity ELSE 0 END ASC, StartDate ASC, SessionCode ASC";
                case "code_asc":
                    return "SessionCode ASC";
                case "fee_desc":
                    return "Fee DESC, StartDate ASC, SessionCode ASC";
                default:
                    return "CASE WHEN Status = 'Open' AND EndDate >= CAST(GETDATE() AS DATE) THEN 0 ELSE 1 END, StartDate ASC, StartTime ASC, SessionCode ASC";
            }
        }

        private static string EscapeLike(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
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
