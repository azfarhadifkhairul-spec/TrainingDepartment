using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using TrainingDepartment.Models;

namespace TrainingDepartment.Data
{
    /// <summary>
    /// Read-only access to training courses. Course CRUD belongs to the
    /// Training Course Management module; Training Session Management reads
    /// the list only so a session can be linked to an existing course.
    /// </summary>
    public class CourseRepository
    {
        public List<CourseOption> GetAll()
        {
            const string sql = @"
                SELECT CourseID, CourseCode, CourseTitle, Category, DurationHours, IsActive
                FROM dbo.TrainingCourse
                ORDER BY IsActive DESC, CourseTitle ASC;";

            List<CourseOption> courses = new List<CourseOption>();
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    CourseOption course = new CourseOption();
                    course.CourseID = Convert.ToInt32(reader["CourseID"], CultureInfo.InvariantCulture);
                    course.CourseCode = Convert.ToString(reader["CourseCode"], CultureInfo.InvariantCulture);
                    course.CourseTitle = Convert.ToString(reader["CourseTitle"], CultureInfo.InvariantCulture);
                    course.Category = Convert.ToString(reader["Category"], CultureInfo.InvariantCulture);
                    course.DurationHours = Convert.ToDecimal(reader["DurationHours"], CultureInfo.InvariantCulture);
                    course.IsActive = Convert.ToBoolean(reader["IsActive"], CultureInfo.InvariantCulture);
                    courses.Add(course);
                }
            }

            return courses;
        }
    }
}
