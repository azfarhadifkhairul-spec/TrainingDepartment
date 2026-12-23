namespace TrainingDepartment.Models
{
    /// <summary>Counts used by the attendance percentage calculation.</summary>
    public class AttendanceSummary
    {
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int ExcusedCount { get; set; }
        public int PendingCount { get; set; }

        /// <summary>Decided records used as the denominator: Present + Absent + Excused.</summary>
        public int AssessedCount
        {
            get { return PresentCount + AbsentCount + ExcusedCount; }
        }

        public int TotalRecords
        {
            get { return PresentCount + AbsentCount + ExcusedCount + PendingCount; }
        }
    }
}
