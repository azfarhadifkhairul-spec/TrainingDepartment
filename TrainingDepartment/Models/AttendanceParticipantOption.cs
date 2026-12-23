namespace TrainingDepartment.Models
{
    /// <summary>Participant choice for the attendance form.</summary>
    public class AttendanceParticipantOption
    {
        public int ParticipantID { get; set; }
        public string RegistrationNo { get; set; }
        public string FullName { get; set; }
        public string ICNumber { get; set; }
        public string ParticipantType { get; set; }
        public string RegistrationStatus { get; set; }
        public int RegisteredSessionID { get; set; }
        public string RegisteredSessionCode { get; set; }
        public string RegisteredCourseTitle { get; set; }

        public AttendanceParticipantOption()
        {
            RegistrationNo = string.Empty;
            FullName = string.Empty;
            ICNumber = string.Empty;
            ParticipantType = string.Empty;
            RegistrationStatus = string.Empty;
            RegisteredSessionCode = string.Empty;
            RegisteredCourseTitle = string.Empty;
        }
    }
}
