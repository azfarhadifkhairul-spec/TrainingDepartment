using System;

namespace TrainingDepartment.Models
{
    /// <summary>Search, filter and sort options for the attendance register.</summary>
    public class AttendanceFilter
    {
        public string Search { get; set; }
        public int SessionID { get; set; }
        public string AttendanceStatus { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string Sort { get; set; }

        public AttendanceFilter()
        {
            Search = string.Empty;
            AttendanceStatus = string.Empty;
            Sort = "newest";
        }
    }
}
