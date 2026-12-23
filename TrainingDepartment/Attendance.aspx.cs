using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using TrainingDepartment.Data;
using TrainingDepartment.Infrastructure;
using TrainingDepartment.Models;
using TrainingDepartment.Services;

namespace TrainingDepartment
{
    public partial class Attendance : SecurePage
    {
        private readonly AttendanceRepository _attendance = new AttendanceRepository();
        private readonly SessionRepository _sessions = new SessionRepository();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.Form != null)
            {
                Page.Form.DefaultButton = BtnApplyFilters.UniqueID;
            }

            if (!IsPostBack)
            {
                try
                {
                    BindSessionFilter();
                    ApplyQueryStringToFilters();
                    BindGrid(true);
                }
                catch (SqlException ex)
                {
                    SetSummaryUnavailable();
                    ShowPageError("We could not load attendance records because the database is unavailable: " + ex.Message);
                }
            }
        }

        // ---------- data binding ----------

        private void BindSessionFilter()
        {
            DdlSessionFilter.Items.Clear();
            DdlSessionFilter.Items.Add(new ListItem("All training sessions", "0"));

            foreach (TrainingSession session in _sessions.GetAll())
            {
                StringBuilder label = new StringBuilder();
                label.Append(session.SessionCode);
                label.Append(" \u00B7 ");
                label.Append(session.CourseTitle);
                label.Append(" \u00B7 ");
                label.Append(session.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));

                DdlSessionFilter.Items.Add(new ListItem(label.ToString(), session.SessionID.ToString(CultureInfo.InvariantCulture)));
            }

            DdlSessionFilter.SelectedValue = "0";
        }

        private void ApplyQueryStringToFilters()
        {
            string search = Request.QueryString["search"];
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                TbSearch.Text = search.Length > 100 ? search.Substring(0, 100) : search;
            }

            int sessionId;
            if (int.TryParse(Request.QueryString["sessionId"], NumberStyles.Integer, CultureInfo.InvariantCulture, out sessionId)
                && sessionId > 0)
            {
                string sessionValue = sessionId.ToString(CultureInfo.InvariantCulture);
                if (DdlSessionFilter.Items.FindByValue(sessionValue) != null)
                {
                    DdlSessionFilter.SelectedValue = sessionValue;
                }
            }

            string status = Request.QueryString["status"];
            if (AttendanceCalculator.IsValidStatus(status) && DdlStatusFilter.Items.FindByValue(status) != null)
            {
                DdlStatusFilter.SelectedValue = status;
            }
        }

        private bool TryBuildFilter(out AttendanceFilter filter, out string error)
        {
            filter = new AttendanceFilter();
            error = string.Empty;

            string search = TbSearch.Text.Trim();
            if (search.Length > 100)
            {
                error = "Search text must be 100 characters or fewer.";
                return false;
            }

            int sessionId;
            if (!int.TryParse(DdlSessionFilter.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sessionId))
            {
                sessionId = 0;
            }

            DateTime? dateFrom;
            DateTime? dateTo;
            if (!TryParseOptionalDate(TbDateFrom, "Attendance from date", out dateFrom, out error))
            {
                return false;
            }

            if (!TryParseOptionalDate(TbDateTo, "Attendance to date", out dateTo, out error))
            {
                return false;
            }

            if (dateFrom.HasValue && dateTo.HasValue && dateFrom.Value.Date > dateTo.Value.Date)
            {
                error = "The 'Attendance from' date cannot be after the 'Attendance to' date. Choose a valid date range and try again.";
                return false;
            }

            string status = DdlStatusFilter.SelectedValue;
            if (!string.IsNullOrEmpty(status) && !AttendanceCalculator.IsValidStatus(status))
            {
                error = "Choose a valid attendance status.";
                return false;
            }

            filter.Search = search;
            filter.SessionID = sessionId;
            filter.AttendanceStatus = status;
            filter.DateFrom = dateFrom;
            filter.DateTo = dateTo;
            filter.Sort = DdlSort.SelectedValue;
            return true;
        }

        private static bool TryParseOptionalDate(TextBox textBox, string label, out DateTime? value, out string error)
        {
            value = null;
            error = string.Empty;
            string raw = textBox.Text.Trim();
            if (raw.Length == 0)
            {
                return true;
            }

            DateTime parsed;
            if (!DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                error = label + " must be a valid date. Use the date picker or type a date in YYYY-MM-DD format.";
                return false;
            }

            value = parsed.Date;
            return true;
        }

        private void BindGrid(bool resetPage)
        {
            AttendanceFilter filter;
            string error;
            if (!TryBuildFilter(out filter, out error))
            {
                ShowPageError(error);
                return;
            }

            List<AttendanceRecord> results = _attendance.Search(filter);

            int pageSize = GvAttendance.PageSize;
            int totalPages = results.Count == 0 ? 0 : (int)Math.Ceiling(results.Count / (double)pageSize);

            if (resetPage || totalPages == 0)
            {
                GvAttendance.PageIndex = 0;
            }
            else if (GvAttendance.PageIndex >= totalPages)
            {
                GvAttendance.PageIndex = totalPages - 1;
            }

            GvAttendance.DataSource = results;
            GvAttendance.DataBind();

            UpdateSummary(results);
        }

        private void UpdateSummary(List<AttendanceRecord> results)
        {
            AttendanceSummary summary = AttendanceCalculator.Summarize(results);
            int total = summary.TotalRecords;
            int assessed = summary.AssessedCount;
            decimal rate = AttendanceCalculator.CalculateRate(summary.PresentCount, assessed);

            LitKpiTotal.Text = total.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiTotalSub.Text = total == 0 ? "No records match this view" : "matching the current filters";

            LitKpiRate.Text = assessed == 0 ? "\u2014" : AttendanceCalculator.FormatPercent(rate);
            LitKpiRateSub.Text = assessed == 0
                ? "No assessed records yet"
                : summary.PresentCount.ToString("N0", CultureInfo.InvariantCulture)
                    + " present of " + assessed.ToString("N0", CultureInfo.InvariantCulture) + " assessed";

            LitKpiPresent.Text = summary.PresentCount.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiPresentSub.Text = summary.AbsentCount.ToString("N0", CultureInfo.InvariantCulture) + " absent \u00B7 "
                + summary.ExcusedCount.ToString("N0", CultureInfo.InvariantCulture) + " excused";

            LitKpiPending.Text = summary.PendingCount.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiPendingSub.Text = summary.PendingCount == 0
                ? "All records have a decided status"
                : "awaiting attendance confirmation";

            LitResultCount.Text = total == 1
                ? "1 record"
                : total.ToString("N0", CultureInfo.InvariantCulture) + " records";
        }

        private void SetSummaryUnavailable()
        {
            LitKpiTotal.Text = "\u2014";
            LitKpiTotalSub.Text = "Data unavailable";
            LitKpiRate.Text = "\u2014";
            LitKpiRateSub.Text = "Data unavailable";
            LitKpiPresent.Text = "\u2014";
            LitKpiPresentSub.Text = "Data unavailable";
            LitKpiPending.Text = "\u2014";
            LitKpiPendingSub.Text = "Data unavailable";
            LitResultCount.Text = "0 records";
        }

        // ---------- filter buttons ----------

        protected void BtnApplyFilters_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;

            AttendanceFilter filter;
            string error;
            if (!TryBuildFilter(out filter, out error))
            {
                ShowPageError(error);
                return;
            }

            try
            {
                BindGrid(true);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not apply the filters because the database is unavailable: " + ex.Message);
            }
        }

        protected void BtnResetFilters_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;
            TbSearch.Text = string.Empty;
            DdlSessionFilter.SelectedValue = "0";
            DdlStatusFilter.SelectedValue = string.Empty;
            TbDateFrom.Text = string.Empty;
            TbDateTo.Text = string.Empty;
            DdlSort.SelectedValue = "newest";

            try
            {
                BindGrid(true);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not reload the attendance records: " + ex.Message);
            }
        }

        // ---------- grid events ----------

        /// <summary>
        /// Adds data-label attributes so the same GridView switches to compact
        /// cards on tablets and smaller laptops, matching the participant pages.
        /// </summary>
        protected void GvAttendance_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.Header && e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.Attributes["class"] = "grid-head";
            }

            string[] labels = { "Participant", "Training session", "Attendance date", "Status", "Attendance rate", "Remarks", "Actions" };
            for (int i = 0; i < e.Row.Cells.Count && i < labels.Length; i++)
            {
                if (e.Row.RowType == DataControlRowType.DataRow && (i == 0 || i == labels.Length - 1))
                {
                    continue;
                }

                e.Row.Cells[i].Attributes["data-label"] = labels[i];
            }
        }

        protected void GvAttendance_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            PnlError.Visible = false;
            GvAttendance.PageIndex = e.NewPageIndex;
            try
            {
                BindGrid(false);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not open that page of results: " + ex.Message);
            }
        }

        protected void GvAttendance_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out id))
            {
                return;
            }

            if (e.CommandName == "ViewRecord")
            {
                Response.Redirect("~/AttendanceDetails.aspx?id=" + id.ToString(CultureInfo.InvariantCulture), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (e.CommandName == "EditRecord")
            {
                Response.Redirect("~/AttendanceForm.aspx?id=" + id.ToString(CultureInfo.InvariantCulture), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (e.CommandName == "DeletePrompt")
            {
                PnlError.Visible = false;
                try
                {
                    AttendanceRecord record = _attendance.GetById(id);
                    if (record == null)
                    {
                        ShowPageError("That attendance record no longer exists. The list has been refreshed.");
                        BindGrid(false);
                        return;
                    }

                    HfDeleteId.Value = record.AttendanceID.ToString(CultureInfo.InvariantCulture);
                    LitDeleteName.Text = record.ParticipantFullName;
                    LitDeleteReg.Text = DeleteReferenceText(record);
                    LitDeleteWarning.Text = BuildDeleteWarning(record);

                    string script = "setTimeout(function () { if (window.openDeleteDialog) { window.openDeleteDialog(); } }, 40);";
                    ClientScript.RegisterStartupScript(GetType(), "openDeleteDialog", script, true);
                }
                catch (SqlException ex)
                {
                    ShowPageError("We could not prepare the delete confirmation: " + ex.Message);
                }
            }
        }

        protected void BtnConfirmDelete_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;
            int id;
            if (!int.TryParse(HfDeleteId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                ShowPageError("Choose an attendance record to delete first.");
                return;
            }

            try
            {
                AttendanceRecord record = _attendance.GetById(id);
                if (record == null)
                {
                    Flash.Info(this, "That attendance record had already been removed.");
                    RedirectToList();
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
                        + " on " + DateText(record.AttendanceDate) + " (" + record.AttendanceStatus + ") was deleted. The participant record and training session were not changed.");
                }

                RedirectToList();
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not delete that attendance record: " + ex.Message);
                try
                {
                    BindGrid(false);
                }
                catch (SqlException)
                {
                    SetSummaryUnavailable();
                }
            }
        }

        // ---------- CSV export ----------

        protected void BtnExport_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;

            AttendanceFilter filter;
            string error;
            if (!TryBuildFilter(out filter, out error))
            {
                ShowPageError(error);
                return;
            }

            List<AttendanceRecord> results;
            try
            {
                results = _attendance.Search(filter);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not export the records because the database is unavailable: " + ex.Message);
                return;
            }

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("AttendanceID,RegistrationNo,FullName,ICNumber,SessionCode,CourseTitle,SessionStartDate,SessionEndDate,AttendanceDate,AttendanceStatus,ParticipantPresent,ParticipantAssessed,ParticipantAttendanceRate,ParticipantStanding,Remarks,CreatedAt");

            foreach (AttendanceRecord record in results)
            {
                decimal rate = AttendanceCalculator.CalculateRate(record.ParticipantPresentCount, record.ParticipantAssessedCount);
                string standingKey = AttendanceCalculator.GetStandingKey(record.ParticipantAssessedCount, rate);
                csv.Append(record.AttendanceID.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(record.ParticipantRegistrationNo)).Append(',');
                csv.Append(Csv(record.ParticipantFullName)).Append(',');
                csv.Append(Csv(record.ParticipantICNumber)).Append(',');
                csv.Append(Csv(record.SessionCode)).Append(',');
                csv.Append(Csv(record.CourseTitle)).Append(',');
                csv.Append(record.SessionStartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(record.SessionEndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(record.AttendanceDate.HasValue
                    ? record.AttendanceDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : string.Empty).Append(',');
                csv.Append(Csv(record.AttendanceStatus)).Append(',');
                csv.Append(record.ParticipantPresentCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(record.ParticipantAssessedCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(record.ParticipantAssessedCount == 0 ? string.Empty : rate.ToString("0.0", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(AttendanceCalculator.GetStandingLabel(standingKey))).Append(',');
                csv.Append(Csv(record.Remarks)).Append(',');
                csv.Append(record.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                csv.AppendLine();
            }

            string fileName = "attendance-records-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv";
            Response.Clear();
            Response.ContentType = "text/csv; charset=utf-8";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.ContentEncoding = Encoding.UTF8;
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.Write(csv.ToString());
            Response.End();
        }

        // ---------- helpers ----------

        private void ShowPageError(string message)
        {
            LitError.Text = message;
            PnlError.Visible = true;
        }

        private void RedirectToList()
        {
            Response.Redirect("~/Attendance.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static string DeleteReferenceText(AttendanceRecord record)
        {
            return record.SessionCode + " \u00B7 " + (record.AttendanceDate.HasValue
                ? record.AttendanceDate.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                : "No attendance date");
        }

        private static string BuildDeleteWarning(AttendanceRecord record)
        {
            return "This will permanently delete the " + record.AttendanceStatus + " attendance record for "
                + record.ParticipantFullName + " in session " + record.SessionCode + " on "
                + (record.AttendanceDate.HasValue
                    ? record.AttendanceDate.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                    : "an unspecified date")
                + ". The participant record and training session are not affected. This action cannot be undone.";
        }

        private static string Csv(string value)
        {
            if (value == null)
            {
                value = string.Empty;
            }

            // Neutralise spreadsheet formula injection (for example a remark starting with "=").
            if (value.Length > 0 && "=+-@\t\r".IndexOf(value[0]) >= 0)
            {
                value = "'" + value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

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

        protected string LoggedText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            DateTime created = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
            if (created == DateTime.MinValue)
            {
                return string.Empty;
            }

            return "Logged " + created.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected string SessionDateText(object startValue, object endValue)
        {
            if (startValue == null || startValue == DBNull.Value)
            {
                return string.Empty;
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

        protected string RateText(object presentValue, object assessedValue)
        {
            int assessed = Convert.ToInt32(assessedValue, CultureInfo.InvariantCulture);
            if (assessed <= 0)
            {
                return "Not assessed";
            }

            int present = Convert.ToInt32(presentValue, CultureInfo.InvariantCulture);
            return AttendanceCalculator.FormatPercent(AttendanceCalculator.CalculateRate(present, assessed));
        }

        protected string RateNote(object presentValue, object assessedValue)
        {
            int assessed = Convert.ToInt32(assessedValue, CultureInfo.InvariantCulture);
            if (assessed <= 0)
            {
                return "No assessed records";
            }

            int present = Convert.ToInt32(presentValue, CultureInfo.InvariantCulture);
            return present.ToString(CultureInfo.InvariantCulture) + " present / "
                + assessed.ToString(CultureInfo.InvariantCulture) + " assessed";
        }

        protected string RateTextClass(object presentValue, object assessedValue)
        {
            int assessed = Convert.ToInt32(assessedValue, CultureInfo.InvariantCulture);
            int present = Convert.ToInt32(presentValue, CultureInfo.InvariantCulture);
            decimal rate = AttendanceCalculator.CalculateRate(present, assessed);
            string key = AttendanceCalculator.GetStandingKey(assessed, rate);
            return AttendanceCalculator.GetStandingTextClass(key);
        }

        protected string RemarksText(object value)
        {
            string remarks = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(remarks))
            {
                return "\u2014";
            }

            return remarks.Trim();
        }

        protected string DetailsUrl(object attendanceId)
        {
            return "AttendanceDetails.aspx?id=" + Convert.ToInt32(attendanceId, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }
    }
}
