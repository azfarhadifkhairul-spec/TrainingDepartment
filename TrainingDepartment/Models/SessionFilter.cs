namespace TrainingDepartment.Models
{
    /// <summary>Search, filter and sort options for the Training Session list.</summary>
    public class SessionFilter
    {
        public string Search { get; set; }
        public int CourseID { get; set; }
        public string Status { get; set; }
        public string Fill { get; set; }
        public string TimeScope { get; set; }
        public string Sort { get; set; }

        public SessionFilter()
        {
            Search = string.Empty;
            Status = string.Empty;
            Fill = string.Empty;
            TimeScope = string.Empty;
            Sort = "start_asc";
        }
    }
}
