using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using TrainingDepartment.Models;

namespace TrainingDepartment.Data
{
    /// <summary>All database operations for Attendance Record Management.</summary>
    public class AttendanceRepository
    {
        private const string SelectColumns = @"
            a.AttendanceID, a.ParticipantID, a.SessionID, a.AttendanceDate, a.AttendanceStatus, a.Remarks, a.CreatedAt,
            p.RegistrationNo AS ParticipantRegistrationNo, p.FullName AS ParticipantFullName,
            p.ICNumber AS ParticipantICNumber, p.Email AS ParticipantEmail, p.Phone AS ParticipantPhone,
            p.ParticipantType AS ParticipantType, p.RegistrationStatus AS ParticipantRegistrationStatus,
            p.SessionID AS ParticipantSessionID,
            s.SessionCode, s.TrainerName, s.Venue, s.StartDate AS SessionStartDate, s.EndDate AS SessionEndDate,
            s.StartTime AS SessionStartTime, s.EndTime AS SessionEndTime, s.Status AS SessionStatus,
            c.CourseCode, c.CourseTitle,
            (SELECT COUNT(*) FROM dbo.AttendanceRecord x
             WHERE x.ParticipantID = a.ParticipantID AND x.AttendanceStatus = 'Present') AS ParticipantPresentCount,
            (SELECT COUNT(*) FROM dbo.AttendanceRecord x
             WHERE x.ParticipantID = a.ParticipantID AND x.AttendanceStatus IN ('Present', 'Absent', 'Excused')) AS ParticipantAssessedCount,
            (SELECT COUNT(*) FROM dbo.AttendanceRecord x WHERE x.ParticipantID = a.ParticipantID) AS ParticipantTotalCount";

        private const string FromJoins = @"
            FROM dbo.AttendanceRecord a
            INNER JOIN dbo.Participant p ON p.ParticipantID = a.ParticipantID
            INNER JOIN dbo.TrainingSession s ON s.SessionID = a.SessionID
            INNER JOIN dbo.TrainingCourse c ON c.CourseID = s.CourseID";

        // ---------- read ----------

        public List<AttendanceRecord> Search(AttendanceFilter filter)
        {
            if (filter == null)
            {
                filter = new AttendanceFilter();
            }

            string search = (filter.Search ?? string.Empty).Trim();
            string status = filter.AttendanceStatus ?? string.Empty;
            string orderBy = ResolveOrderBy(filter.Sort);

            string sql = "SELECT " + SelectColumns + FromJoins + @"
                WHERE
                    (@Search = N'' OR p.FullName LIKE @Like OR p.RegistrationNo LIKE @Like OR p.ICNumber LIKE @Like
                     OR p.Email LIKE @Like OR p.Phone LIKE @Like OR s.SessionCode LIKE @Like
                     OR c.CourseTitle LIKE @Like OR c.CourseCode LIKE @Like OR ISNULL(a.Remarks, N'') LIKE @Like)
                    AND (@SessionID = 0 OR a.SessionID = @SessionID)
                    AND (@Status = '' OR a.AttendanceStatus = @Status)
                    AND (@DateFrom IS NULL OR a.AttendanceDate >= @DateFrom)
                    AND (@DateTo IS NULL OR a.AttendanceDate <= @DateTo)
                ORDER BY " + orderBy + ";";

            List<AttendanceRecord> results = new List<AttendanceRecord>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search;
                command.Parameters.Add("@Like", SqlDbType.NVarChar, 260).Value = "%" + EscapeLike(search) + "%";
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = filter.SessionID;
                command.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
                command.Parameters.Add("@DateFrom", SqlDbType.Date).Value =
                    filter.DateFrom.HasValue ? (object)filter.DateFrom.Value.Date : DBNull.Value;
                command.Parameters.Add("@DateTo", SqlDbType.Date).Value =
                    filter.DateTo.HasValue ? (object)filter.DateTo.Value.Date : DBNull.Value;

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(MapRecord(reader));
                    }
                }
            }

            return results;
        }

        public AttendanceRecord GetById(int attendanceId)
        {
            string sql = "SELECT " + SelectColumns + FromJoins + " WHERE a.AttendanceID = @Id;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = attendanceId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapRecord(reader);
                    }
                }
            }

            return null;
        }

        public List<AttendanceRecord> GetByParticipant(int participantId)
        {
            string sql = "SELECT " + SelectColumns + FromJoins + @"
                WHERE a.ParticipantID = @Id
                ORDER BY a.AttendanceDate DESC, a.AttendanceID DESC;";

            List<AttendanceRecord> results = new List<AttendanceRecord>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = participantId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(MapRecord(reader));
                    }
                }
            }

            return results;
        }

        public List<AttendanceRecord> GetBySession(int sessionId)
        {
            string sql = "SELECT " + SelectColumns + FromJoins + @"
                WHERE a.SessionID = @Id
                ORDER BY a.AttendanceDate DESC, p.FullName ASC, a.AttendanceID DESC;";

            List<AttendanceRecord> results = new List<AttendanceRecord>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = sessionId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(MapRecord(reader));
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Lightweight status rows for the live calculator on the form. The
        /// current record is excluded so adding its draft status does not count
        /// the same record twice.
        /// </summary>
        public List<AttendanceRecord> GetStatusSlices(int excludeAttendanceId)
        {
            const string sql = @"
                SELECT AttendanceID, ParticipantID, SessionID, AttendanceDate, AttendanceStatus, Remarks, CreatedAt
                FROM dbo.AttendanceRecord
                WHERE (@ExcludeID = 0 OR AttendanceID <> @ExcludeID)
                ORDER BY AttendanceID;";

            List<AttendanceRecord> results = new List<AttendanceRecord>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@ExcludeID", SqlDbType.Int).Value = excludeAttendanceId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        AttendanceRecord record = new AttendanceRecord();
                        record.AttendanceID = Int(reader, "AttendanceID");
                        record.ParticipantID = Int(reader, "ParticipantID");
                        record.SessionID = Int(reader, "SessionID");
                        record.AttendanceDate = NullableDate(reader, "AttendanceDate");
                        record.AttendanceStatus = Str(reader, "AttendanceStatus");
                        record.Remarks = Str(reader, "Remarks");
                        record.CreatedAt = Date(reader, "CreatedAt");
                        results.Add(record);
                    }
                }
            }

            return results;
        }

        public List<AttendanceParticipantOption> GetParticipantOptions()
        {
            const string sql = @"
                SELECT p.ParticipantID, p.RegistrationNo, p.FullName, p.ICNumber, p.ParticipantType,
                       p.RegistrationStatus, p.SessionID AS RegisteredSessionID,
                       s.SessionCode AS RegisteredSessionCode, c.CourseTitle AS RegisteredCourseTitle
                FROM dbo.Participant p
                INNER JOIN dbo.TrainingSession s ON s.SessionID = p.SessionID
                INNER JOIN dbo.TrainingCourse c ON c.CourseID = s.CourseID
                WHERE p.RegistrationStatus <> 'Cancelled'
                ORDER BY p.FullName ASC, p.RegistrationNo ASC;";

            List<AttendanceParticipantOption> results = new List<AttendanceParticipantOption>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    results.Add(MapParticipantOption(reader));
                }
            }

            return results;
        }

        public AttendanceParticipantOption GetParticipantOption(int participantId)
        {
            const string sql = @"
                SELECT p.ParticipantID, p.RegistrationNo, p.FullName, p.ICNumber, p.ParticipantType,
                       p.RegistrationStatus, p.SessionID AS RegisteredSessionID,
                       s.SessionCode AS RegisteredSessionCode, c.CourseTitle AS RegisteredCourseTitle
                FROM dbo.Participant p
                INNER JOIN dbo.TrainingSession s ON s.SessionID = p.SessionID
                INNER JOIN dbo.TrainingCourse c ON c.CourseID = s.CourseID
                WHERE p.ParticipantID = @Id;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = participantId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapParticipantOption(reader);
                    }
                }
            }

            return null;
        }

        public List<AttendanceAnalysisRow> GetParticipantAnalysisRows()
        {
            const string sql = @"
                SELECT
                    p.ParticipantID, p.RegistrationNo, p.FullName, p.ICNumber, p.ParticipantType,
                    p.RegistrationStatus AS ParticipantRegistrationStatus, p.SessionID AS ParticipantSessionID,
                    s.SessionCode,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Present' THEN 1 ELSE 0 END), 0) AS PresentCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Absent' THEN 1 ELSE 0 END), 0) AS AbsentCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Excused' THEN 1 ELSE 0 END), 0) AS ExcusedCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Pending' THEN 1 ELSE 0 END), 0) AS PendingCount,
                    ISNULL(MAX(a.AttendanceID), 0) AS LatestAttendanceID
                FROM dbo.Participant p
                INNER JOIN dbo.TrainingSession s ON s.SessionID = p.SessionID
                LEFT JOIN dbo.AttendanceRecord a ON a.ParticipantID = p.ParticipantID
                WHERE p.RegistrationStatus <> 'Cancelled'
                GROUP BY p.ParticipantID, p.RegistrationNo, p.FullName, p.ICNumber, p.ParticipantType,
                         p.RegistrationStatus, p.SessionID, s.SessionCode;";

            List<AttendanceAnalysisRow> results = new List<AttendanceAnalysisRow>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    AttendanceAnalysisRow row = new AttendanceAnalysisRow();
                    row.ParticipantID = Int(reader, "ParticipantID");
                    row.RegistrationNo = Str(reader, "RegistrationNo");
                    row.FullName = Str(reader, "FullName");
                    row.ICNumber = Str(reader, "ICNumber");
                    row.ParticipantType = Str(reader, "ParticipantType");
                    row.ParticipantRegistrationStatus = Str(reader, "ParticipantRegistrationStatus");
                    row.ParticipantSessionID = Int(reader, "ParticipantSessionID");
                    row.SessionCode = Str(reader, "SessionCode");
                    row.PresentCount = Int(reader, "PresentCount");
                    row.AbsentCount = Int(reader, "AbsentCount");
                    row.ExcusedCount = Int(reader, "ExcusedCount");
                    row.PendingCount = Int(reader, "PendingCount");
                    row.LatestAttendanceID = Int(reader, "LatestAttendanceID");
                    results.Add(row);
                }
            }

            return results;
        }

        public List<SessionAttendanceRow> GetSessionAttendanceRows()
        {
            const string sql = @"
                SELECT
                    s.SessionID, s.SessionCode, c.CourseTitle, s.StartDate, s.EndDate, s.Status,
                    (SELECT COUNT(*) FROM dbo.Participant p
                     WHERE p.SessionID = s.SessionID AND p.RegistrationStatus <> 'Cancelled') AS EnrolledCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Present' THEN 1 ELSE 0 END), 0) AS PresentCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Absent' THEN 1 ELSE 0 END), 0) AS AbsentCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Excused' THEN 1 ELSE 0 END), 0) AS ExcusedCount,
                    ISNULL(SUM(CASE WHEN a.AttendanceStatus = 'Pending' THEN 1 ELSE 0 END), 0) AS PendingCount
                FROM dbo.TrainingSession s
                INNER JOIN dbo.TrainingCourse c ON c.CourseID = s.CourseID
                LEFT JOIN dbo.AttendanceRecord a ON a.SessionID = s.SessionID
                GROUP BY s.SessionID, s.SessionCode, c.CourseTitle, s.StartDate, s.EndDate, s.Status, s.StartTime
                ORDER BY s.StartDate ASC, s.StartTime ASC;";

            List<SessionAttendanceRow> results = new List<SessionAttendanceRow>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    SessionAttendanceRow row = new SessionAttendanceRow();
                    row.SessionID = Int(reader, "SessionID");
                    row.SessionCode = Str(reader, "SessionCode");
                    row.CourseTitle = Str(reader, "CourseTitle");
                    row.StartDate = Date(reader, "StartDate");
                    row.EndDate = Date(reader, "EndDate");
                    row.Status = Str(reader, "Status");
                    row.EnrolledCount = Int(reader, "EnrolledCount");
                    row.PresentCount = Int(reader, "PresentCount");
                    row.AbsentCount = Int(reader, "AbsentCount");
                    row.ExcusedCount = Int(reader, "ExcusedCount");
                    row.PendingCount = Int(reader, "PendingCount");
                    results.Add(row);
                }
            }

            return results;
        }

        public List<int> GetParticipantIdsWithAttendanceInSession(int sessionId)
        {
            const string sql = @"
                SELECT DISTINCT ParticipantID FROM dbo.AttendanceRecord WHERE SessionID = @SessionID;";

            List<int> ids = new List<int>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = sessionId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ids.Add(Int(reader, "ParticipantID"));
                    }
                }
            }

            return ids;
        }

        // ---------- validation helpers ----------

        public bool ExistsForParticipantSession(int participantId, int sessionId, int excludeAttendanceId)
        {
            const string sql = @"
                SELECT COUNT(*) FROM dbo.AttendanceRecord
                WHERE ParticipantID = @ParticipantID AND SessionID = @SessionID AND AttendanceID <> @ExcludeID;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@ParticipantID", SqlDbType.Int).Value = participantId;
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = sessionId;
                command.Parameters.Add("@ExcludeID", SqlDbType.Int).Value = excludeAttendanceId;
                return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
            }
        }

        // ---------- write ----------

        public int Insert(AttendanceRecord record)
        {
            const string sql = @"
                INSERT INTO dbo.AttendanceRecord
                (ParticipantID, SessionID, AttendanceDate, AttendanceStatus, Remarks)
                VALUES
                (@ParticipantID, @SessionID, @AttendanceDate, @AttendanceStatus, @Remarks);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddEditableParameters(command, record);
                return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        public bool Update(AttendanceRecord record)
        {
            const string sql = @"
                UPDATE dbo.AttendanceRecord SET
                    ParticipantID = @ParticipantID,
                    SessionID = @SessionID,
                    AttendanceDate = @AttendanceDate,
                    AttendanceStatus = @AttendanceStatus,
                    Remarks = @Remarks
                WHERE AttendanceID = @AttendanceID;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddEditableParameters(command, record);
                command.Parameters.Add("@AttendanceID", SqlDbType.Int).Value = record.AttendanceID;
                return command.ExecuteNonQuery() > 0;
            }
        }

        public bool Delete(int attendanceId)
        {
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand("DELETE FROM dbo.AttendanceRecord WHERE AttendanceID = @Id;", connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = attendanceId;
                return command.ExecuteNonQuery() > 0;
            }
        }

        // ---------- helpers ----------

        private static void AddEditableParameters(SqlCommand command, AttendanceRecord record)
        {
            command.Parameters.Add("@ParticipantID", SqlDbType.Int).Value = record.ParticipantID;
            command.Parameters.Add("@SessionID", SqlDbType.Int).Value = record.SessionID;
            command.Parameters.Add("@AttendanceDate", SqlDbType.Date).Value =
                record.AttendanceDate.HasValue ? (object)record.AttendanceDate.Value.Date : DBNull.Value;
            command.Parameters.Add("@AttendanceStatus", SqlDbType.VarChar, 20).Value = record.AttendanceStatus;
            command.Parameters.Add("@Remarks", SqlDbType.NVarChar, 200).Value = Database.NullIfEmpty(record.Remarks);
        }

        private static string ResolveOrderBy(string sort)
        {
            switch (sort)
            {
                case "oldest":
                    return "a.CreatedAt ASC, a.AttendanceID ASC";
                case "date_desc":
                    return "a.AttendanceDate DESC, p.FullName ASC, a.AttendanceID DESC";
                case "date_asc":
                    return "a.AttendanceDate ASC, p.FullName ASC, a.AttendanceID ASC";
                case "name_asc":
                    return "p.FullName ASC, a.AttendanceDate DESC, a.AttendanceID DESC";
                case "name_desc":
                    return "p.FullName DESC, a.AttendanceDate DESC, a.AttendanceID DESC";
                case "session_asc":
                    return "s.StartDate ASC, s.SessionCode ASC, p.FullName ASC";
                case "status_asc":
                    return "a.AttendanceStatus ASC, p.FullName ASC, a.AttendanceID DESC";
                default:
                    return "a.CreatedAt DESC, a.AttendanceID DESC";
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

        private static AttendanceRecord MapRecord(SqlDataReader reader)
        {
            AttendanceRecord record = new AttendanceRecord();
            record.AttendanceID = Int(reader, "AttendanceID");
            record.ParticipantID = Int(reader, "ParticipantID");
            record.SessionID = Int(reader, "SessionID");
            record.AttendanceDate = NullableDate(reader, "AttendanceDate");
            record.AttendanceStatus = Str(reader, "AttendanceStatus");
            record.Remarks = Str(reader, "Remarks");
            record.CreatedAt = Date(reader, "CreatedAt");

            record.ParticipantRegistrationNo = Str(reader, "ParticipantRegistrationNo");
            record.ParticipantFullName = Str(reader, "ParticipantFullName");
            record.ParticipantICNumber = Str(reader, "ParticipantICNumber");
            record.ParticipantEmail = Str(reader, "ParticipantEmail");
            record.ParticipantPhone = Str(reader, "ParticipantPhone");
            record.ParticipantType = Str(reader, "ParticipantType");
            record.ParticipantRegistrationStatus = Str(reader, "ParticipantRegistrationStatus");
            record.ParticipantSessionID = Int(reader, "ParticipantSessionID");

            record.SessionCode = Str(reader, "SessionCode");
            record.CourseCode = Str(reader, "CourseCode");
            record.CourseTitle = Str(reader, "CourseTitle");
            record.TrainerName = Str(reader, "TrainerName");
            record.Venue = Str(reader, "Venue");
            record.SessionStartDate = Date(reader, "SessionStartDate");
            record.SessionEndDate = Date(reader, "SessionEndDate");
            record.SessionStartTime = Time(reader, "SessionStartTime");
            record.SessionEndTime = Time(reader, "SessionEndTime");
            record.SessionStatus = Str(reader, "SessionStatus");

            record.ParticipantPresentCount = Int(reader, "ParticipantPresentCount");
            record.ParticipantAssessedCount = Int(reader, "ParticipantAssessedCount");
            record.ParticipantTotalCount = Int(reader, "ParticipantTotalCount");
            return record;
        }

        private static AttendanceParticipantOption MapParticipantOption(SqlDataReader reader)
        {
            AttendanceParticipantOption option = new AttendanceParticipantOption();
            option.ParticipantID = Int(reader, "ParticipantID");
            option.RegistrationNo = Str(reader, "RegistrationNo");
            option.FullName = Str(reader, "FullName");
            option.ICNumber = Str(reader, "ICNumber");
            option.ParticipantType = Str(reader, "ParticipantType");
            option.RegistrationStatus = Str(reader, "RegistrationStatus");
            option.RegisteredSessionID = Int(reader, "RegisteredSessionID");
            option.RegisteredSessionCode = Str(reader, "RegisteredSessionCode");
            option.RegisteredCourseTitle = Str(reader, "RegisteredCourseTitle");
            return option;
        }

        private static string Str(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static int Int(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static DateTime Date(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(value, CultureInfo.InvariantCulture);
        }

        private static DateTime? NullableDate(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(value, CultureInfo.InvariantCulture);
        }

        private static TimeSpan Time(SqlDataReader reader, string column)
        {
            object value = reader[column];
            if (value == DBNull.Value)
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
