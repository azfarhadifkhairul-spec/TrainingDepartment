using System;

namespace TrainingDepartment.Models
{
    /// <summary>
    /// A scheduled training session joined with its course and active seat count.
    /// Owned by Module 2 (Training Session Management); Participant Records only
    /// reads this data to place a participant and calculate the fee.
    /// </summary>
    public class TrainingSession
    {
        public int SessionID { get; set; }
        public string SessionCode { get; set; }
        public int CourseID { get; set; }
        public string CourseCode { get; set; }
        public string CourseTitle { get; set; }
        public string TrainerName { get; set; }
        public string Venue { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int Capacity { get; set; }
        public decimal Fee { get; set; }
        public DateTime? EarlyBirdDeadline { get; set; }
        public string Status { get; set; }
        public int ActiveParticipants { get; set; }

        public TrainingSession()
        {
            SessionCode = string.Empty;
            CourseCode = string.Empty;
            CourseTitle = string.Empty;
            TrainerName = string.Empty;
            Venue = string.Empty;
            Status = string.Empty;
        }

        public int SeatsLeft
        {
            get
            {
                int left = Capacity - ActiveParticipants;
                return left < 0 ? 0 : left;
            }
        }

        public bool IsFull
        {
            get { return SeatsLeft <= 0; }
        }

        /// <summary>True when new participants may be registered into this session.</summary>
        public bool IsOpenForRegistration
        {
            get
            {
                return string.Equals(Status, "Open", StringComparison.OrdinalIgnoreCase)
                    && EndDate.Date >= DateTime.Today;
            }
        }
    }
}
