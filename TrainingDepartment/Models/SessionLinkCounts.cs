namespace TrainingDepartment.Models
{
    /// <summary>
    /// Counts the child records linked to a training session. Used before a
    /// session is deleted so participant and attendance records are protected.
    /// </summary>
    public class SessionLinkCounts
    {
        public int ParticipantCount { get; set; }
        public int ActiveCount { get; set; }
        public int WaitlistedCount { get; set; }
        public int CancelledCount { get; set; }
        public int AttendanceCount { get; set; }

        public bool HasLinks
        {
            get { return ParticipantCount > 0 || AttendanceCount > 0; }
        }
    }
}
