namespace TrainingDepartment.Models
{
    /// <summary>Search, filter and sort options for the participant directory.</summary>
    public class ParticipantFilter
    {
        public string Search { get; set; }
        public int SessionID { get; set; }
        public string RegistrationStatus { get; set; }
        public string PaymentStatus { get; set; }
        public string ParticipantType { get; set; }
        public string Sort { get; set; }

        public ParticipantFilter()
        {
            Search = string.Empty;
            RegistrationStatus = string.Empty;
            PaymentStatus = string.Empty;
            ParticipantType = string.Empty;
            Sort = "newest";
        }
    }
}
