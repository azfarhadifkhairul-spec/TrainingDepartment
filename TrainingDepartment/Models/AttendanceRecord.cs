using System;

namespace TrainingDepartment.Models
{
    /// <summary>
    /// One attendance record for a participant in a training session, joined
    /// with participant, session and course details for display. The trailing
    /// counts summarise the participant's attendance across every recorded
    /// session so the list can show a live attendance percentage per row.
    /// </summary>
    public class AttendanceRecord
    {
        public int AttendanceID { get; set; }
        public int ParticipantID { get; set; }
        public int SessionID { get; set; }
        public DateTime? AttendanceDate { get; set; }
        public string AttendanceStatus { get; set; }
        public string Remarks { get; set; }
        public DateTime CreatedAt { get; set; }

        // Joined participant details.
        public string ParticipantRegistrationNo { get; set; }
        public string ParticipantFullName { get; set; }
        public string ParticipantICNumber { get; set; }
        public string ParticipantEmail { get; set; }
        public string ParticipantPhone { get; set; }
        public string ParticipantType { get; set; }
        public string ParticipantRegistrationStatus { get; set; }
        public int ParticipantSessionID { get; set; }

        // Joined training session and course details.
        public string SessionCode { get; set; }
        public string CourseCode { get; set; }
        public string CourseTitle { get; set; }
        public string TrainerName { get; set; }
        public string Venue { get; set; }
        public DateTime SessionStartDate { get; set; }
        public DateTime SessionEndDate { get; set; }
        public TimeSpan SessionStartTime { get; set; }
        public TimeSpan SessionEndTime { get; set; }
        public string SessionStatus { get; set; }

        // Participant-wide attendance totals (all sessions).
        public int ParticipantPresentCount { get; set; }
        public int ParticipantAssessedCount { get; set; }
        public int ParticipantTotalCount { get; set; }

        public AttendanceRecord()
        {
            AttendanceStatus = string.Empty;
            Remarks = string.Empty;
            ParticipantRegistrationNo = string.Empty;
            ParticipantFullName = string.Empty;
            ParticipantICNumber = string.Empty;
            ParticipantEmail = string.Empty;
            ParticipantPhone = string.Empty;
            ParticipantType = string.Empty;
            ParticipantRegistrationStatus = string.Empty;
            SessionCode = string.Empty;
            CourseCode = string.Empty;
            CourseTitle = string.Empty;
            TrainerName = string.Empty;
            Venue = string.Empty;
            SessionStatus = string.Empty;
        }
    }
}
