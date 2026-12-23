namespace TrainingDepartment.Models
{
    /// <summary>Aggregated participant-record figures shown on the dashboard.</summary>
    public class DashboardStats
    {
        public int TotalRecords { get; set; }
        public int ActiveCount { get; set; }
        public int WaitlistedCount { get; set; }
        public int CancelledCount { get; set; }
        public decimal ActiveBilled { get; set; }
        public decimal ActiveCollected { get; set; }
        public decimal ActiveOutstanding { get; set; }

        /// <summary>Collected fees as a percentage of fees billed for active records.</summary>
        public decimal CollectionRate
        {
            get
            {
                if (ActiveBilled <= 0m)
                {
                    return 0m;
                }

                return decimal.Round(ActiveCollected / ActiveBilled * 100m, 1, System.MidpointRounding.AwayFromZero);
            }
        }
    }
}
