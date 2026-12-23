using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using TrainingDepartment.Models;

namespace TrainingDepartment.Services
{
    /// <summary>
    /// Complex Calculation / Analysis (CC/A) for Attendance Record Management.
    ///
    /// Formula
    ///   Assessed records   = Present + Absent + Excused   (Pending is excluded)
    ///   Attendance rate    = Present / Assessed records x 100
    ///   Standing           = Good standing  when rate >= 80.0%
    ///                        Monitor        when 60.0% <= rate < 80.0%
    ///                        At risk        when rate < 60.0%
    ///                        Not assessed   when there are no assessed records
    ///
    /// A record with status Pending has not been decided yet, so it is counted
    /// in the record totals but omitted from the denominator until it changes
    /// to Present, Absent or Excused. Both the live browser preview and the
    /// server use these rules.
    /// </summary>
    public static class AttendanceCalculator
    {
        public const string StatusPresent = "Present";
        public const string StatusAbsent = "Absent";
        public const string StatusExcused = "Excused";
        public const string StatusPending = "Pending";

        public const decimal GoodStandingThreshold = 80m;
        public const decimal MonitorThreshold = 60m;

        public static readonly string[] Statuses =
        {
            StatusPresent, StatusAbsent, StatusExcused, StatusPending
        };

        private static readonly Regex UnsafeRemarkCharacters = new Regex(
            @"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", RegexOptions.Compiled);

        public static bool IsValidStatus(string value)
        {
            return Array.IndexOf(Statuses, value) >= 0;
        }

        public static bool IsRemarksRequired(string status)
        {
            return status == StatusAbsent || status == StatusExcused;
        }

        /// <summary>Trims remarks and keeps line breaks so a reason can use two short lines.</summary>
        public static string NormalizeRemarks(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }

        public static bool IsValidRemarks(string remarks, string status, out string error)
        {
            error = string.Empty;
            string value = NormalizeRemarks(remarks);

            if (IsRemarksRequired(status) && value.Length == 0)
            {
                error = "Remarks are required when the attendance status is Absent or Excused. Record the reason, for example a medical certificate or approved leave.";
                return false;
            }

            if (value.Length > 200)
            {
                error = "Remarks must be 200 characters or fewer.";
                return false;
            }

            if (UnsafeRemarkCharacters.IsMatch(value))
            {
                error = "Remarks contain characters that are not allowed. Use normal text and punctuation only.";
                return false;
            }

            return true;
        }

        public static bool IsValidAttendanceDate(DateTime? attendanceDate, DateTime sessionStart, DateTime sessionEnd, out string error)
        {
            error = string.Empty;
            if (!attendanceDate.HasValue)
            {
                error = "Attendance date is required.";
                return false;
            }

            DateTime date = attendanceDate.Value.Date;
            if (date < sessionStart.Date || date > sessionEnd.Date)
            {
                string range = sessionStart.Date == sessionEnd.Date
                    ? sessionStart.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                    : sessionStart.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                        + " and " + sessionEnd.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

                error = "Attendance date must fall within the training session dates (" + range + ").";
                return false;
            }

            return true;
        }

        /// <summary>Attendance percentage for a participant, session or filtered view.</summary>
        public static decimal CalculateRate(int presentCount, int assessedCount)
        {
            if (assessedCount <= 0)
            {
                return 0m;
            }

            decimal rate = presentCount * 100m / assessedCount;
            if (rate < 0m)
            {
                rate = 0m;
            }
            else if (rate > 100m)
            {
                rate = 100m;
            }

            return decimal.Round(rate, 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>Share of non-cancelled enrolees who have an attendance record logged.</summary>
        public static decimal CalculateCoverage(int recordedCount, int enrolledCount)
        {
            if (enrolledCount <= 0)
            {
                return 0m;
            }

            decimal coverage = recordedCount * 100m / enrolledCount;
            if (coverage < 0m)
            {
                coverage = 0m;
            }

            return decimal.Round(coverage, 1, MidpointRounding.AwayFromZero);
        }

        public static string FormatPercent(decimal value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        public static string ClampPercent(decimal value)
        {
            if (value < 0m)
            {
                return "0";
            }

            if (value > 100m)
            {
                return "100";
            }

            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        public static string GetStandingKey(int assessedCount, decimal attendanceRate)
        {
            if (assessedCount <= 0)
            {
                return "none";
            }

            if (attendanceRate >= GoodStandingThreshold)
            {
                return "good";
            }

            if (attendanceRate >= MonitorThreshold)
            {
                return "monitor";
            }

            return "risk";
        }

        public static string GetStandingLabel(string key)
        {
            switch (key)
            {
                case "good":
                    return "Good standing";
                case "monitor":
                    return "Monitor";
                case "risk":
                    return "At risk";
                default:
                    return "Not assessed";
            }
        }

        public static string GetStandingBadgeClass(string key)
        {
            switch (key)
            {
                case "good":
                    return "badge-success";
                case "monitor":
                    return "badge-warning";
                case "risk":
                    return "badge-danger";
                default:
                    return "badge-muted";
            }
        }

        public static string GetStandingTextClass(string key)
        {
            switch (key)
            {
                case "good":
                    return "rate-good";
                case "monitor":
                    return "rate-monitor";
                case "risk":
                    return "rate-risk";
                default:
                    return "rate-none";
            }
        }

        public static string GetStandingHint(string key)
        {
            switch (key)
            {
                case "good":
                    return "Attendance is 80.0% or above across assessed records.";
                case "monitor":
                    return "Attendance is between 60.0% and 79.9%. Follow up with the participant.";
                case "risk":
                    return "Attendance is below 60.0%. Immediate follow-up is recommended.";
                default:
                    return "No assessed attendance yet. Pending records are not included in the rate.";
            }
        }

        public static AttendanceSummary Summarize(IEnumerable<AttendanceRecord> records)
        {
            return FromCounts(records, 0);
        }

        public static AttendanceSummary FromCounts(IEnumerable<AttendanceRecord> records, int excludeAttendanceId)
        {
            AttendanceSummary summary = new AttendanceSummary();
            if (records == null)
            {
                return summary;
            }

            foreach (AttendanceRecord record in records)
            {
                if (excludeAttendanceId > 0 && record.AttendanceID == excludeAttendanceId)
                {
                    continue;
                }

                AddStatus(summary, record.AttendanceStatus);
            }

            return summary;
        }

        public static void AddStatus(AttendanceSummary summary, string status)
        {
            switch (status)
            {
                case StatusPresent:
                    summary.PresentCount++;
                    break;
                case StatusAbsent:
                    summary.AbsentCount++;
                    break;
                case StatusExcused:
                    summary.ExcusedCount++;
                    break;
                default:
                    summary.PendingCount++;
                    break;
            }
        }
    }
}
