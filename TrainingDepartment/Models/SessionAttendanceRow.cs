using System;
using TrainingDepartment.Services;

namespace TrainingDepartment.Models
{
    /// <summary>Session-level attendance overview row for the analysis report.</summary>
    public class SessionAttendanceRow
    {
        public int SessionID { get; set; }
        public string SessionCode { get; set; }
        public string CourseTitle { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; }

        /// <summary>Non-cancelled participants registered for this session.</summary>
        public int EnrolledCount { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int ExcusedCount { get; set; }
        public int PendingCount { get; set; }

        public SessionAttendanceRow()
        {
            SessionCode = string.Empty;
            CourseTitle = string.Empty;
            Status = string.Empty;
        }

        public int AssessedCount
        {
            get { return PresentCount + AbsentCount + ExcusedCount; }
        }

        public int RecordedCount
        {
            get { return PresentCount + AbsentCount + ExcusedCount + PendingCount; }
        }

        public decimal AttendanceRate
        {
            get { return AttendanceCalculator.CalculateRate(PresentCount, AssessedCount); }
        }

        public string StandingKey
        {
            get { return AttendanceCalculator.GetStandingKey(AssessedCount, AttendanceRate); }
        }

        public decimal CoverageRate
        {
            get { return AttendanceCalculator.CalculateCoverage(RecordedCount, EnrolledCount); }
        }
    }
}
