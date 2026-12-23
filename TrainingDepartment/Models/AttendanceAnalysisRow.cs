using System;
using TrainingDepartment.Services;

namespace TrainingDepartment.Models
{
    /// <summary>
    /// Participant attendance analysis row. Counts cover every attendance
    /// record belonging to the participant, regardless of session.
    /// </summary>
    public class AttendanceAnalysisRow
    {
        public int ParticipantID { get; set; }
        public string RegistrationNo { get; set; }
        public string FullName { get; set; }
        public string ICNumber { get; set; }
        public string ParticipantType { get; set; }
        public string ParticipantRegistrationStatus { get; set; }
        public int ParticipantSessionID { get; set; }
        public string SessionCode { get; set; }

        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int ExcusedCount { get; set; }
        public int PendingCount { get; set; }
        public int LatestAttendanceID { get; set; }

        public AttendanceAnalysisRow()
        {
            RegistrationNo = string.Empty;
            FullName = string.Empty;
            ICNumber = string.Empty;
            ParticipantType = string.Empty;
            ParticipantRegistrationStatus = string.Empty;
            SessionCode = string.Empty;
        }

        public int AssessedCount
        {
            get { return PresentCount + AbsentCount + ExcusedCount; }
        }

        public int TotalRecords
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
    }
}
