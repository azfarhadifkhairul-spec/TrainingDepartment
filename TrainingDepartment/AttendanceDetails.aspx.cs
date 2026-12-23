using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;
using TrainingDepartment.Data;
using TrainingDepartment.Infrastructure;
using TrainingDepartment.Models;
using TrainingDepartment.Services;

namespace TrainingDepartment
{
    public partial class AttendanceDetails : SecurePage
    {
        private readonly AttendanceRepository _attendance = new AttendanceRepository();
        private List<AttendanceRecord> _participantHistory = new List<AttendanceRecord>();

        protected string EditUrl { get; private set; }
        protected int CurrentAttendanceId { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            EditUrl = "Attendance.aspx";

            int id;
            bool hasValidId = int.TryParse(Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0;
            if (hasValidId)
            {
                EditUrl = "AttendanceForm.aspx?id=" + id.ToString(CultureInfo.InvariantCulture);
            }

            if (IsPostBack)
            {
                return;
            }

            if (!hasValidId)
            {
                Flash.Error(this, "Choose an attendance record to view.");
                Response.Redirect("~/Attendance.aspx", true);
                return;
            }

            try
            {
                LoadRecord(id);
            }
            catch (SqlException ex)
            {
                FvAttendance.Visible = false;
                EditUrl = "Attendance.aspx";
                ShowError("We could not load this attendance record because the database is unavailable: " + ex.Message);
            }
        }

        private void LoadRecord(int id)
        {
            AttendanceRecord record = _attendance.GetById(id);
            if (record == null)
            {
                Flash.Error(this, "That attendance record could not be found. It may have been deleted.");
                Response.Redirect("~/Attendance.aspx", true);
                return;
            }

            CurrentAttendanceId = record.AttendanceID;

            List<AttendanceRecord> history = _attendance.GetByParticipant(record.ParticipantID);
            _participantHistory = history;
            List<AttendanceRecord> sessionRecords = _attendance.GetBySession(record.SessionID);

            AttendanceDetailsModel model = new AttendanceDetailsModel();
            model.Record = record;
            model.ParticipantHistory = history;
            model.ParticipantSummary = AttendanceCalculator.Summarize(history);
            model.SessionSummary = AttendanceCalculator.Summarize(sessionRecords);

            HfDeleteId.Value = record.AttendanceID.ToString(CultureInfo.InvariantCulture);
            LitDeleteName.Text = record.ParticipantFullName;
            LitDeleteReg.Text = record.SessionCode + " \u00B7 " + DateText(record.AttendanceDate) + " \u00B7 " + record.AttendanceStatus;
            LitDeleteWarning.Text = BuildDeleteWarning(record);

            FvAttendance.DataSource = new AttendanceDetailsModel[] { model };
            FvAttendance.DataBind();
        }

        /// <summary>
        /// The FormView template contains a nested Repeater for the participant's
        /// attendance history. Nested data-bound controls inside a FormView template
        /// must be bound explicitly once the template exists.
        /// </summary>
        protected void FvAttendance_DataBound(object sender, EventArgs e)
        {
            Repeater history = FvAttendance.FindControl("RptHistory") as Repeater;
            if (history != null)
            {
                history.DataSource = _participantHistory;
                history.DataBind();
            }
        }

        protected void BtnConfirmDelete_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;

            int id;
            if (!int.TryParse(HfDeleteId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                ShowError("The attendance record could not be identified. Return to the attendance records list and try again.");
                return;
            }

            try
            {
                AttendanceRecord record = _attendance.GetById(id);
                if (record == null)
                {
                    Flash.Info(this, "That attendance record had already been removed.");
                    Response.Redirect("~/Attendance.aspx", true);
                    return;
                }

                bool deleted = _attendance.Delete(id);
                if (!deleted)
                {
                    Flash.Info(this, "That attendance record had already been removed.");
                }
                else
                {
                    Flash.Success(this, "Attendance record for " + record.ParticipantFullName + " in " + record.SessionCode
                        + " on " + DateText(record.AttendanceDate) + " (" + record.AttendanceStatus
                        + ") was deleted. The participant record and training session were not changed.");
                }

                Response.Redirect("~/Attendance.aspx", true);
            }
            catch (SqlException ex)
            {
                ShowError("We could not delete that attendance record: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            LitError.Text = message;
            PnlError.Visible = true;
        }

        private static string BuildDeleteWarning(AttendanceRecord record)
        {
            string dateText = record.AttendanceDate.HasValue
                ? record.AttendanceDate.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                : "an unspecified date";
            return "This will permanently delete the " + record.AttendanceStatus + " attendance record for "
                + record.ParticipantFullName + " in session " + record.SessionCode + " on "
                + dateText
                + ". The participant record and training session are not affected. This action cannot be undone.";
        }

        // ---------- analysis helpers ----------

        private static string StandingKeyFor(object summaryValue)
        {
            AttendanceSummary summary = summaryValue as AttendanceSummary;
            if (summary == null)
            {
                return "none";
            }

            decimal rate = AttendanceCalculator.CalculateRate(summary.PresentCount, summary.AssessedCount);
            return AttendanceCalculator.GetStandingKey(summary.AssessedCount, rate);
        }

        protected string RateText(object summaryValue)
        {
            AttendanceSummary summary = summaryValue as AttendanceSummary;
            if (summary == null || summary.AssessedCount <= 0)
            {
                return "Not assessed";
            }

            decimal rate = AttendanceCalculator.CalculateRate(summary.PresentCount, summary.AssessedCount);
            return AttendanceCalculator.FormatPercent(rate);
        }

        protected string RateTextClass(object summaryValue)
        {
            return AttendanceCalculator.GetStandingTextClass(StandingKeyFor(summaryValue));
        }

        protected string RateWidth(object summaryValue)
        {
            AttendanceSummary summary = summaryValue as AttendanceSummary;
            if (summary == null || summary.AssessedCount <= 0)
            {
                return "0";
            }

            decimal rate = AttendanceCalculator.CalculateRate(summary.PresentCount, summary.AssessedCount);
            return AttendanceCalculator.ClampPercent(rate);
        }

        protected string PresentOfAssessed(object summaryValue)
        {
            AttendanceSummary summary = summaryValue as AttendanceSummary;
            if (summary == null || summary.AssessedCount <= 0)
            {
                return "No assessed records yet";
            }

            return summary.PresentCount.ToString(CultureInfo.InvariantCulture) + " of "
                + summary.AssessedCount.ToString(CultureInfo.InvariantCulture) + " assessed "
                + (summary.AssessedCount == 1 ? "record" : "records") + " present";
        }

        protected string StandingLabel(object summaryValue)
        {
            return AttendanceCalculator.GetStandingLabel(StandingKeyFor(summaryValue));
        }

        protected string StandingBadgeClass(object summaryValue)
        {
            return AttendanceCalculator.GetStandingBadgeClass(StandingKeyFor(summaryValue));
        }

        protected string StandingHint(object summaryValue)
        {
            return AttendanceCalculator.GetStandingHint(StandingKeyFor(summaryValue));
        }

        // ---------- display helpers used inside the FormView ----------

        protected string Initials(object value)
        {
            return DomainRules.Initials(Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        protected string DateText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "Not recorded";
            }

            DateTime date = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
            if (date == DateTime.MinValue)
            {
                return "Not recorded";
            }

            return date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected string DateTimeText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "Not recorded";
            }

            DateTime date = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
            if (date == DateTime.MinValue)
            {
                return "Not recorded";
            }

            return date.ToString("dd MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);
        }

        protected string DateRangeText(object startValue, object endValue)
        {
            if (startValue == null || startValue == DBNull.Value)
            {
                return "Not scheduled";
            }

            DateTime start = Convert.ToDateTime(startValue, CultureInfo.InvariantCulture);
            if (endValue == null || endValue == DBNull.Value)
            {
                return start.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            }

            DateTime end = Convert.ToDateTime(endValue, CultureInfo.InvariantCulture);
            if (start.Date == end.Date)
            {
                return start.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            }

            return start.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                + " \u2013 " + end.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected string TimeRangeText(object startValue, object endValue)
        {
            TimeSpan start = ToTimeSpan(startValue);
            TimeSpan end = ToTimeSpan(endValue);
            return start.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
                + " \u2013 " + end.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }

        private static TimeSpan ToTimeSpan(object value)
        {
            if (value is TimeSpan)
            {
                return (TimeSpan)value;
            }

            if (value == null || value == DBNull.Value)
            {
                return TimeSpan.Zero;
            }

            TimeSpan parsed;
            if (TimeSpan.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }

            return TimeSpan.Zero;
        }

        protected string RemarksText(object value)
        {
            string remarks = Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(remarks) ? "No remarks recorded." : remarks.Trim();
        }

        protected string RecordRef(object value)
        {
            int id = 0;
            if (value != null && value != DBNull.Value)
            {
                id = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }

            return "ATT-" + id.ToString("0000", CultureInfo.InvariantCulture);
        }

        protected string HistoryCount(object value)
        {
            ICollection list = value as ICollection;
            int count = list == null ? 0 : list.Count;
            return count == 1 ? "1 record" : count.ToString(CultureInfo.InvariantCulture) + " records";
        }

        protected string HistoryRowClass(object attendanceIdValue)
        {
            int id = 0;
            if (attendanceIdValue != null && attendanceIdValue != DBNull.Value)
            {
                id = Convert.ToInt32(attendanceIdValue, CultureInfo.InvariantCulture);
            }

            return "att-history-row" + (id == CurrentAttendanceId ? " is-current" : string.Empty);
        }

        protected string HistoryUrl(object attendanceIdValue)
        {
            int id = 0;
            if (attendanceIdValue != null && attendanceIdValue != DBNull.Value)
            {
                id = Convert.ToInt32(attendanceIdValue, CultureInfo.InvariantCulture);
            }

            return "AttendanceDetails.aspx?id=" + id.ToString(CultureInfo.InvariantCulture);
        }

        protected string HistoryNote(object attendanceIdValue, object remarksValue)
        {
            int id = 0;
            if (attendanceIdValue != null && attendanceIdValue != DBNull.Value)
            {
                id = Convert.ToInt32(attendanceIdValue, CultureInfo.InvariantCulture);
            }

            if (id == CurrentAttendanceId)
            {
                return "This record";
            }

            string remarks = Convert.ToString(remarksValue, CultureInfo.InvariantCulture).Trim();
            if (remarks.Length == 0)
            {
                return "No remarks";
            }

            remarks = remarks.Replace("\r", " ").Replace("\n", " ");
            return remarks.Length > 64 ? remarks.Substring(0, 63) + "\u2026" : remarks;
        }

        protected string DeleteHint(object recordValue)
        {
            AttendanceRecord record = recordValue as AttendanceRecord;
            if (record == null)
            {
                return "This permanently deletes the attendance record. The participant and training session are not removed.";
            }

            return "This permanently deletes the " + record.AttendanceStatus + " attendance record for "
                + record.ParticipantFullName + " on " + DateText(record.AttendanceDate)
                + ". The participant and training session are not removed.";
        }

        protected string StatusBadgeClass(object status)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture);
            if (value == AttendanceCalculator.StatusPresent)
            {
                return "badge-success";
            }

            if (value == AttendanceCalculator.StatusAbsent)
            {
                return "badge-danger";
            }

            if (value == AttendanceCalculator.StatusExcused)
            {
                return "badge-warning";
            }

            return "badge-muted";
        }

        protected string SessionBadgeClass(object status)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture);
            if (value == "Open")
            {
                return "badge-success";
            }

            if (value == "Completed")
            {
                return "badge-warning";
            }

            if (value == "Cancelled")
            {
                return "badge-danger";
            }

            return "badge-muted";
        }
    }
}
