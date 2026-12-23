using System.Collections.Generic;

namespace TrainingDepartment.Models
{
    /// <summary>
    /// Everything the attendance details page needs: the selected record, the
    /// participant's attendance analysis, the session's attendance analysis and
    /// the participant's full attendance history (newest first).
    /// </summary>
    public class AttendanceDetailsModel
    {
        public AttendanceRecord Record { get; set; }
        public AttendanceSummary ParticipantSummary { get; set; }
        public AttendanceSummary SessionSummary { get; set; }
        public List<AttendanceRecord> ParticipantHistory { get; set; }

        public AttendanceDetailsModel()
        {
            ParticipantSummary = new AttendanceSummary();
            SessionSummary = new AttendanceSummary();
            ParticipantHistory = new List<AttendanceRecord>();
        }
    }
}
