using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using TrainingDepartment.Models;
using TrainingDepartment.Services;

namespace TrainingDepartment.Data
{
    /// <summary>All database operations for Participant Record Management.</summary>
    public class ParticipantRepository
    {
        private const string SelectColumns = @"
            p.ParticipantID, p.RegistrationNo, p.FullName, p.ICNumber, p.Email, p.Phone, p.Organisation,
            p.ParticipantType, p.SessionID, p.RegistrationDate, p.BaseFee, p.EarlyBirdDiscount, p.CorporateDiscount,
            p.NetFee, p.AmountPaid, p.OutstandingBalance, p.PaymentStatus, p.RegistrationStatus, p.Remarks,
            p.CreatedAt, p.UpdatedAt,
            s.SessionCode, s.TrainerName, s.Venue,
            s.StartDate AS SessionStartDate, s.EndDate AS SessionEndDate,
            s.StartTime AS SessionStartTime, s.EndTime AS SessionEndTime,
            s.EarlyBirdDeadline, s.Status AS SessionStatus, s.Capacity AS SessionCapacity,
            c.CourseCode, c.CourseTitle,
            (SELECT COUNT(*) FROM dbo.AttendanceRecord a WHERE a.ParticipantID = p.ParticipantID) AS AttendanceCount";

        private const string FromJoins = @"
            FROM dbo.Participant p
            INNER JOIN dbo.TrainingSession s ON s.SessionID = p.SessionID
            INNER JOIN dbo.TrainingCourse c ON c.CourseID = s.CourseID";

        // ---------- read ----------

        public List<Participant> Search(ParticipantFilter filter)
        {
            if (filter == null)
            {
                filter = new ParticipantFilter();
            }

            string search = (filter.Search ?? string.Empty).Trim();
            string registrationStatus = filter.RegistrationStatus ?? string.Empty;
            string paymentStatus = filter.PaymentStatus ?? string.Empty;
            string participantType = filter.ParticipantType ?? string.Empty;
            string orderBy = ResolveOrderBy(filter.Sort);

            string sql = "SELECT " + SelectColumns + FromJoins + @"
                WHERE
                    (@Search = N'' OR p.FullName LIKE @Like OR p.RegistrationNo LIKE @Like OR p.ICNumber LIKE @Like
                     OR p.Email LIKE @Like OR p.Phone LIKE @Like OR ISNULL(p.Organisation, N'') LIKE @Like
                     OR s.SessionCode LIKE @Like OR c.CourseTitle LIKE @Like OR c.CourseCode LIKE @Like)
                    AND (@SessionID = 0 OR p.SessionID = @SessionID)
                    AND (@RegStatus = '' OR p.RegistrationStatus = @RegStatus)
                    AND (@PayStatus = '' OR p.PaymentStatus = @PayStatus)
                    AND (@Type = '' OR p.ParticipantType = @Type)
                ORDER BY " + orderBy + ";";

            List<Participant> results = new List<Participant>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search;
                command.Parameters.Add("@Like", SqlDbType.NVarChar, 260).Value = "%" + EscapeLike(search) + "%";
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = filter.SessionID;
                command.Parameters.Add("@RegStatus", SqlDbType.VarChar, 20).Value = registrationStatus;
                command.Parameters.Add("@PayStatus", SqlDbType.VarChar, 20).Value = paymentStatus;
                command.Parameters.Add("@Type", SqlDbType.VarChar, 20).Value = participantType;

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(MapParticipant(reader));
                    }
                }
            }

            return results;
        }

        public Participant GetById(int participantId)
        {
            string sql = "SELECT " + SelectColumns + FromJoins + " WHERE p.ParticipantID = @Id;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = participantId;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapParticipant(reader);
                    }
                }
            }

            return null;
        }

        public List<Participant> GetRecent(int count)
        {
            if (count < 1)
            {
                count = 5;
            }

            string sql = "SELECT TOP (@Top) " + SelectColumns + FromJoins + @"
                ORDER BY p.CreatedAt DESC, p.ParticipantID DESC;";

            List<Participant> results = new List<Participant>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Top", SqlDbType.Int).Value = count;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(MapParticipant(reader));
                    }
                }
            }

            return results;
        }

        public DashboardStats GetStats()
        {
            const string sql = @"
                SELECT
                    COUNT(*) AS TotalRecords,
                    COALESCE(SUM(CASE WHEN RegistrationStatus = 'Active' THEN 1 ELSE 0 END), 0) AS ActiveCount,
                    COALESCE(SUM(CASE WHEN RegistrationStatus = 'Waitlisted' THEN 1 ELSE 0 END), 0) AS WaitlistedCount,
                    COALESCE(SUM(CASE WHEN RegistrationStatus = 'Cancelled' THEN 1 ELSE 0 END), 0) AS CancelledCount,
                    COALESCE(SUM(CASE WHEN RegistrationStatus = 'Active' THEN NetFee ELSE 0 END), 0) AS ActiveBilled,
                    COALESCE(SUM(CASE WHEN RegistrationStatus = 'Active' THEN AmountPaid ELSE 0 END), 0) AS ActiveCollected,
                    COALESCE(SUM(CASE WHEN RegistrationStatus = 'Active' THEN OutstandingBalance ELSE 0 END), 0) AS ActiveOutstanding
                FROM dbo.Participant;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                DashboardStats stats = new DashboardStats();
                if (reader.Read())
                {
                    stats.TotalRecords = Convert.ToInt32(reader["TotalRecords"], CultureInfo.InvariantCulture);
                    stats.ActiveCount = Convert.ToInt32(reader["ActiveCount"], CultureInfo.InvariantCulture);
                    stats.WaitlistedCount = Convert.ToInt32(reader["WaitlistedCount"], CultureInfo.InvariantCulture);
                    stats.CancelledCount = Convert.ToInt32(reader["CancelledCount"], CultureInfo.InvariantCulture);
                    stats.ActiveBilled = Convert.ToDecimal(reader["ActiveBilled"], CultureInfo.InvariantCulture);
                    stats.ActiveCollected = Convert.ToDecimal(reader["ActiveCollected"], CultureInfo.InvariantCulture);
                    stats.ActiveOutstanding = Convert.ToDecimal(reader["ActiveOutstanding"], CultureInfo.InvariantCulture);
                }

                return stats;
            }
        }

        // ---------- validation helpers ----------

        public bool ExistsForSession(int sessionId, string icNumber, int excludeParticipantId)
        {
            const string sql = @"
                SELECT COUNT(*) FROM dbo.Participant
                WHERE SessionID = @SessionID AND ICNumber = @IC AND ParticipantID <> @ExcludeID;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@SessionID", SqlDbType.Int).Value = sessionId;
                command.Parameters.Add("@IC", SqlDbType.VarChar, 14).Value = icNumber;
                command.Parameters.Add("@ExcludeID", SqlDbType.Int).Value = excludeParticipantId;
                return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
            }
        }

        // ---------- write ----------

        public int Insert(Participant p)
        {
            const string insertSql = @"
                INSERT INTO dbo.Participant
                (
                    RegistrationNo, FullName, ICNumber, Email, Phone, Organisation, ParticipantType,
                    SessionID, RegistrationDate, BaseFee, EarlyBirdDiscount, CorporateDiscount, NetFee,
                    AmountPaid, OutstandingBalance, PaymentStatus, RegistrationStatus, Remarks
                )
                VALUES
                (
                    @RegistrationNo, @FullName, @ICNumber, @Email, @Phone, @Organisation, @ParticipantType,
                    @SessionID, @RegistrationDate, @BaseFee, @EarlyBirdDiscount, @CorporateDiscount, @NetFee,
                    @AmountPaid, @OutstandingBalance, @PaymentStatus, @RegistrationStatus, @Remarks
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int newId;
                    // A unique temporary key keeps RegistrationNo NOT NULL + UNIQUE until the
                    // identity value is known and the readable PR-YYYY-NNNN number can be set.
                    string temporaryKey = "TMP-" + Guid.NewGuid().ToString("N");

                    using (SqlCommand command = new SqlCommand(insertSql, connection, transaction))
                    {
                        command.Parameters.Add("@RegistrationNo", SqlDbType.VarChar, 40).Value = temporaryKey;
                        AddEditableParameters(command, p);
                        newId = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    string registrationNo = "PR-"
                        + p.RegistrationDate.Year.ToString("0000", CultureInfo.InvariantCulture) + "-"
                        + newId.ToString("0000", CultureInfo.InvariantCulture);

                    using (SqlCommand update = new SqlCommand(
                        "UPDATE dbo.Participant SET RegistrationNo = @RegistrationNo WHERE ParticipantID = @Id;",
                        connection, transaction))
                    {
                        update.Parameters.Add("@RegistrationNo", SqlDbType.VarChar, 40).Value = registrationNo;
                        update.Parameters.Add("@Id", SqlDbType.Int).Value = newId;
                        update.ExecuteNonQuery();
                    }

                    transaction.Commit();
                    p.ParticipantID = newId;
                    p.RegistrationNo = registrationNo;
                    return newId;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public bool Update(Participant p)
        {
            const string sql = @"
                UPDATE dbo.Participant SET
                    FullName = @FullName,
                    ICNumber = @ICNumber,
                    Email = @Email,
                    Phone = @Phone,
                    Organisation = @Organisation,
                    ParticipantType = @ParticipantType,
                    SessionID = @SessionID,
                    RegistrationDate = @RegistrationDate,
                    BaseFee = @BaseFee,
                    EarlyBirdDiscount = @EarlyBirdDiscount,
                    CorporateDiscount = @CorporateDiscount,
                    NetFee = @NetFee,
                    AmountPaid = @AmountPaid,
                    OutstandingBalance = @OutstandingBalance,
                    PaymentStatus = @PaymentStatus,
                    RegistrationStatus = @RegistrationStatus,
                    Remarks = @Remarks,
                    UpdatedAt = SYSDATETIME()
                WHERE ParticipantID = @ParticipantID;";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddEditableParameters(command, p);
                command.Parameters.Add("@ParticipantID", SqlDbType.Int).Value = p.ParticipantID;
                return command.ExecuteNonQuery() > 0;
            }
        }

        public bool Delete(int participantId)
        {
            // dbo.AttendanceRecord has ON DELETE CASCADE for this participant.
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand("DELETE FROM dbo.Participant WHERE ParticipantID = @Id;", connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = participantId;
                return command.ExecuteNonQuery() > 0;
            }
        }

        // ---------- helpers ----------

        private static void AddEditableParameters(SqlCommand command, Participant p)
        {
            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = p.FullName;
            command.Parameters.Add("@ICNumber", SqlDbType.VarChar, 14).Value = p.ICNumber;
            command.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = p.Email;
            command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = p.Phone;
            command.Parameters.Add("@Organisation", SqlDbType.NVarChar, 100).Value = Database.NullIfEmpty(p.Organisation);
            command.Parameters.Add("@ParticipantType", SqlDbType.VarChar, 20).Value = p.ParticipantType;
            command.Parameters.Add("@SessionID", SqlDbType.Int).Value = p.SessionID;
            command.Parameters.Add("@RegistrationDate", SqlDbType.Date).Value = p.RegistrationDate.Date;
            command.Parameters.Add("@BaseFee", SqlDbType.Decimal).Value = p.BaseFee;
            command.Parameters.Add("@EarlyBirdDiscount", SqlDbType.Decimal).Value = p.EarlyBirdDiscount;
            command.Parameters.Add("@CorporateDiscount", SqlDbType.Decimal).Value = p.CorporateDiscount;
            command.Parameters.Add("@NetFee", SqlDbType.Decimal).Value = p.NetFee;
            command.Parameters.Add("@AmountPaid", SqlDbType.Decimal).Value = p.AmountPaid;
            command.Parameters.Add("@OutstandingBalance", SqlDbType.Decimal).Value = p.OutstandingBalance;
            command.Parameters.Add("@PaymentStatus", SqlDbType.VarChar, 20).Value = p.PaymentStatus;
            command.Parameters.Add("@RegistrationStatus", SqlDbType.VarChar, 20).Value = p.RegistrationStatus;
            command.Parameters.Add("@Remarks", SqlDbType.NVarChar, 300).Value = Database.NullIfEmpty(p.Remarks);

            foreach (SqlParameter parameter in command.Parameters)
            {
                if (parameter.ParameterName == "@BaseFee" || parameter.ParameterName == "@EarlyBirdDiscount"
                    || parameter.ParameterName == "@CorporateDiscount" || parameter.ParameterName == "@NetFee"
                    || parameter.ParameterName == "@AmountPaid" || parameter.ParameterName == "@OutstandingBalance")
                {
                    parameter.Precision = 10;
                    parameter.Scale = 2;
                }
            }
        }

        private static string ResolveOrderBy(string sort)
        {
            switch (sort)
            {
                case "oldest":
                    return "p.RegistrationDate ASC, p.ParticipantID ASC";
                case "name_asc":
                    return "p.FullName ASC, p.ParticipantID ASC";
                case "name_desc":
                    return "p.FullName DESC, p.ParticipantID DESC";
                case "fee_desc":
                    return "p.NetFee DESC, p.FullName ASC";
                case "balance_desc":
                    return "p.OutstandingBalance DESC, p.FullName ASC";
                case "session_asc":
                    return "s.StartDate ASC, p.FullName ASC";
                default:
                    return "p.RegistrationDate DESC, p.ParticipantID DESC";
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

        private static Participant MapParticipant(SqlDataReader reader)
        {
            Participant p = new Participant();
            p.ParticipantID = Int(reader, "ParticipantID");
            p.RegistrationNo = Str(reader, "RegistrationNo");
            p.FullName = Str(reader, "FullName");
            p.ICNumber = Str(reader, "ICNumber");
            p.Email = Str(reader, "Email");
            p.Phone = Str(reader, "Phone");
            p.Organisation = Str(reader, "Organisation");
            p.ParticipantType = Str(reader, "ParticipantType");
            p.SessionID = Int(reader, "SessionID");
            p.RegistrationDate = Date(reader, "RegistrationDate");
            p.BaseFee = Dec(reader, "BaseFee");
            p.EarlyBirdDiscount = Dec(reader, "EarlyBirdDiscount");
            p.CorporateDiscount = Dec(reader, "CorporateDiscount");
            p.NetFee = Dec(reader, "NetFee");
            p.AmountPaid = Dec(reader, "AmountPaid");
            p.OutstandingBalance = Dec(reader, "OutstandingBalance");
            p.PaymentStatus = Str(reader, "PaymentStatus");
            p.RegistrationStatus = Str(reader, "RegistrationStatus");
            p.Remarks = Str(reader, "Remarks");
            p.CreatedAt = Date(reader, "CreatedAt");
            p.UpdatedAt = Date(reader, "UpdatedAt");

            p.SessionCode = Str(reader, "SessionCode");
            p.CourseCode = Str(reader, "CourseCode");
            p.CourseTitle = Str(reader, "CourseTitle");
            p.TrainerName = Str(reader, "TrainerName");
            p.Venue = Str(reader, "Venue");
            p.SessionStartDate = Date(reader, "SessionStartDate");
            p.SessionEndDate = Date(reader, "SessionEndDate");
            p.SessionStartTime = Time(reader, "SessionStartTime");
            p.SessionEndTime = Time(reader, "SessionEndTime");
            p.EarlyBirdDeadline = NullableDate(reader, "EarlyBirdDeadline");
            p.SessionStatus = Str(reader, "SessionStatus");
            p.SessionCapacity = Int(reader, "SessionCapacity");
            p.AttendanceCount = Int(reader, "AttendanceCount");
            return p;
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

        private static decimal Dec(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? 0m : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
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
