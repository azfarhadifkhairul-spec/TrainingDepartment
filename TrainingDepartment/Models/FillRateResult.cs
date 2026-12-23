using System.Globalization;

namespace TrainingDepartment.Models
{
    /// <summary>
    /// Result of the Training Session Management fill-rate calculation (CC/A).
    /// Produced by <see cref="Services.FillRateCalculator"/> for one session or
    /// for the aggregate view of several sessions.
    /// </summary>
    public class FillRateResult
    {
        public int ActiveParticipants { get; set; }
        public int Capacity { get; set; }
        public int SeatsRemaining { get; set; }
        public int SeatsOverCapacity { get; set; }
        public decimal RatePercent { get; set; }
        public int BarWidth { get; set; }
        public string BandKey { get; set; }
        public string BandLabel { get; set; }
        public int CountedSessions { get; set; }
        public int CancelledSessions { get; set; }

        public FillRateResult()
        {
            BandKey = "empty";
            BandLabel = "Empty";
        }

        /// <summary>Fill rate rounded to one decimal place, for example "62.5".</summary>
        public string DisplayPercent
        {
            get { return RatePercent.ToString("0.0", CultureInfo.InvariantCulture); }
        }
    }
}
