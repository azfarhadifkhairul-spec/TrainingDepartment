using System;

namespace TrainingDepartment.Models
{
    /// <summary>
    /// A participant registration. The stored fee columns are a snapshot produced
    /// by FeeCalculator; the extra session/course fields come from the joined query.
    /// </summary>
    public class Participant
    {
        public int ParticipantID { get; set; }
        public string RegistrationNo { get; set; }
        public string FullName { get; set; }
        public string ICNumber { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Organisation { get; set; }
        public string ParticipantType { get; set; }
        public int SessionID { get; set; }
        public DateTime RegistrationDate { get; set; }

        public decimal BaseFee { get; set; }
        public decimal EarlyBirdDiscount { get; set; }
        public decimal CorporateDiscount { get; set; }
        public decimal NetFee { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public string PaymentStatus { get; set; }
        public string RegistrationStatus { get; set; }
        public string Remarks { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // Joined display fields (read-only for this module).
        public string SessionCode { get; set; }
        public string CourseCode { get; set; }
        public string CourseTitle { get; set; }
        public string TrainerName { get; set; }
        public string Venue { get; set; }
        public DateTime SessionStartDate { get; set; }
        public DateTime SessionEndDate { get; set; }
        public TimeSpan SessionStartTime { get; set; }
        public TimeSpan SessionEndTime { get; set; }
        public DateTime? EarlyBirdDeadline { get; set; }
        public string SessionStatus { get; set; }
        public int SessionCapacity { get; set; }
        public int AttendanceCount { get; set; }

        public Participant()
        {
            RegistrationNo = string.Empty;
            FullName = string.Empty;
            ICNumber = string.Empty;
            Email = string.Empty;
            Phone = string.Empty;
            Organisation = string.Empty;
            ParticipantType = string.Empty;
            PaymentStatus = string.Empty;
            RegistrationStatus = string.Empty;
            Remarks = string.Empty;
            SessionCode = string.Empty;
            CourseCode = string.Empty;
            CourseTitle = string.Empty;
            TrainerName = string.Empty;
            Venue = string.Empty;
            SessionStatus = string.Empty;
        }
    }
}
