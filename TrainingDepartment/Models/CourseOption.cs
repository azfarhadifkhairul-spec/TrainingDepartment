namespace TrainingDepartment.Models
{
    /// <summary>
    /// Read-only view of a training course (Module 1 - Training Course Management).
    /// Training Session Management only reads this table to let staff pick the
    /// course a session belongs to.
    /// </summary>
    public class CourseOption
    {
        public int CourseID { get; set; }
        public string CourseCode { get; set; }
        public string CourseTitle { get; set; }
        public string Category { get; set; }
        public decimal DurationHours { get; set; }
        public bool IsActive { get; set; }

        public CourseOption()
        {
            CourseCode = string.Empty;
            CourseTitle = string.Empty;
            Category = string.Empty;
        }
    }
}
