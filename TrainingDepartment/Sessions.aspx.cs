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
    /// <summary>
    /// Training Session Management (Scope 13, Module 2): session list,
    /// search/filter/sort, CSV export, delete confirmation and the overall
    /// fill-rate analysis (CC/A) for the current view.
    /// </summary>
    public partial class Sessions : SecurePage
    {
        private readonly SessionRepository _sessions = new SessionRepository();
        private readonly CourseRepository _courses = new CourseRepository();

        /// <summary>Clamped 0-100 width for the overall fill-rate progress bar.</summary>
        protected string OverallBarWidth { get; private set; }

        /// <summary>Bootstrap icon shown in the delete/blocked confirmation dialog.</summary>
        protected string DeleteDialogIcon { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            OverallBarWidth = "0";
            DeleteDialogIcon = "bi-trash3-fill";

            if (Page.Form != null)
            {
                Page.Form.DefaultButton = BtnApplyFilters.UniqueID;
            }

            if (!IsPostBack)
            {
                try
                {
                    BindCourseFilter();
                    BindGrid(true);
                }
                catch (SqlException ex)
                {
                    SetSummaryUnavailable();
                    ShowPageError("We could not load training sessions because the database is unavailable: " + ex.Message);
                }
            }
        }

        // ---------- data binding ----------

        private void BindCourseFilter()
        {
            DdlCourseFilter.Items.Clear();
            DdlCourseFilter.Items.Add(new ListItem("All training courses", "0"));

            foreach (CourseOption course in _courses.GetAll())
            {
                string label = course.CourseCode + " \u00B7 " + course.CourseTitle
                    + (course.IsActive ? string.Empty : " (inactive)");
                DdlCourseFilter.Items.Add(new ListItem(label, course.CourseID.ToString(CultureInfo.InvariantCulture)));
            }

            DdlCourseFilter.SelectedValue = "0";
        }

        private SessionFilter BuildFilter()
        {
            int courseId;
            if (!int.TryParse(DdlCourseFilter.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out courseId))
            {
                courseId = 0;
            }

            SessionFilter filter = new SessionFilter();
            filter.Search = TbSearch.Text.Trim();
            filter.CourseID = courseId;
            filter.TimeScope = DdlTimeFilter.SelectedValue;
            filter.Status = DdlStatusFilter.SelectedValue;
            filter.Fill = DdlFillFilter.SelectedValue;
            filter.Sort = DdlSort.SelectedValue;
            return filter;
        }

        private void BindGrid(bool resetPage)
        {
            List<TrainingSession> results = _sessions.Search(BuildFilter());

            int pageSize = GvSessions.PageSize;
            int totalPages = results.Count == 0 ? 0 : (int)Math.Ceiling(results.Count / (double)pageSize);

            if (resetPage || totalPages == 0)
            {
                GvSessions.PageIndex = 0;
            }
            else if (GvSessions.PageIndex >= totalPages)
            {
                GvSessions.PageIndex = totalPages - 1;
            }

            GvSessions.DataSource = results;
            GvSessions.DataBind();

            UpdateSummary(results);
        }

        /// <summary>
        /// Refreshes the four KPI cards. The overall fill rate is a weighted
        /// calculation (total active participants / total capacity) across all
        /// non-cancelled sessions in the current filtered view, so it is always
        /// recalculated from live participant records after a save or delete.
        /// </summary>
        private void UpdateSummary(List<TrainingSession> results)
        {
            int total = results.Count;
            int open = 0;
            foreach (TrainingSession session in results)
            {
                if (session.IsOpenForRegistration)
                {
                    open++;
                }
            }

            FillRateResult overall = FillRateCalculator.Summarize(results);

            LitKpiTotal.Text = total.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiTotalSub.Text = total == 0 ? "No sessions match this view" : "matching the current filters";

            LitKpiOpen.Text = open.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiOpenSub.Text = total == 0
                ? "Nothing to show yet"
                : "of " + total.ToString("N0", CultureInfo.InvariantCulture) + (total == 1 ? " session" : " sessions") + " in view";

            LitKpiSeats.Text = overall.ActiveParticipants.ToString("N0", CultureInfo.InvariantCulture);
            if (overall.CountedSessions == 0)
            {
                LitKpiSeatsSub.Text = total == 0
                    ? "No sessions in view"
                    : "No countable seats (cancelled sessions excluded)";
                LitKpiFillRate.Text = overall.DisplayPercent + "%";
                OverallBarWidth = "0";
                LitKpiFillRateSub.Text = total == 0
                    ? "No sessions in view"
                    : "Cancelled sessions are excluded from the overall fill rate";
            }
            else
            {
                LitKpiSeatsSub.Text = "of " + overall.Capacity.ToString("N0", CultureInfo.InvariantCulture)
                    + (overall.Capacity == 1 ? " seat" : " seats") + " in "
                    + overall.CountedSessions.ToString("N0", CultureInfo.InvariantCulture)
                    + (overall.CountedSessions == 1 ? " active session" : " active sessions");

                LitKpiFillRate.Text = overall.DisplayPercent + "%";
                OverallBarWidth = overall.BarWidth.ToString(CultureInfo.InvariantCulture);

                string summary = overall.CountedSessions.ToString("N0", CultureInfo.InvariantCulture)
                    + (overall.CountedSessions == 1 ? " session counted" : " sessions counted")
                    + " \u00B7 " + overall.ActiveParticipants.ToString("N0", CultureInfo.InvariantCulture)
                    + " of " + overall.Capacity.ToString("N0", CultureInfo.InvariantCulture) + " seats filled";
                if (overall.CancelledSessions > 0)
                {
                    summary += " \u00B7 " + overall.CancelledSessions.ToString("N0", CultureInfo.InvariantCulture)
                        + " cancelled excluded";
                }

                LitKpiFillRateSub.Text = summary;
            }

            LitResultCount.Text = total == 1
                ? "1 session"
                : total.ToString("N0", CultureInfo.InvariantCulture) + " sessions";
        }

        private void SetSummaryUnavailable()
        {
            LitKpiTotal.Text = "\u2014";
            LitKpiTotalSub.Text = "Data unavailable";
            LitKpiOpen.Text = "\u2014";
            LitKpiOpenSub.Text = "Data unavailable";
            LitKpiSeats.Text = "\u2014";
            LitKpiSeatsSub.Text = "Data unavailable";
            LitKpiFillRate.Text = "\u2014";
            LitKpiFillRateSub.Text = "Data unavailable";
            LitResultCount.Text = "0 sessions";
            OverallBarWidth = "0";
        }

        // ---------- filter buttons ----------

        private bool ValidateSearchText(string action)
        {
            if (TbSearch.Text.Trim().Length > 100)
            {
                ShowPageError("Search text must be 100 characters or fewer before " + action + ".");
                return false;
            }

            return true;
        }

        protected void BtnApplyFilters_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;
            if (!ValidateSearchText("applying the filters"))
            {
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
            DdlTimeFilter.SelectedValue = string.Empty;
            DdlStatusFilter.SelectedValue = string.Empty;
            DdlFillFilter.SelectedValue = string.Empty;
            DdlSort.SelectedValue = "start_asc";

            try
            {
                BindCourseFilter();
                BindGrid(true);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not reload the training sessions: " + ex.Message);
            }
        }

        // ---------- grid events ----------

        /// <summary>
        /// Adds data-label attributes so the same GridView switches to compact
        /// cards on tablets and smaller laptops without duplicating markup.
        /// </summary>
        protected void GvSessions_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.Header && e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.Attributes["class"] = "grid-head";
            }

            string[] labels = { "Session", "Schedule", "Trainer & venue", "Fee", "Seats", "Fill rate", "Status", "Actions" };
            for (int i = 0; i < e.Row.Cells.Count && i < labels.Length; i++)
            {
                if (e.Row.RowType == DataControlRowType.DataRow && (i == 0 || i == labels.Length - 1))
                {
                    continue;
                }

                e.Row.Cells[i].Attributes["data-label"] = labels[i];
            }
        }

        protected void GvSessions_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            PnlError.Visible = false;
            GvSessions.PageIndex = e.NewPageIndex;
            try
            {
                BindGrid(false);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not open that page of sessions: " + ex.Message);
            }
        }

        protected void GvSessions_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out id))
            {
                return;
            }

            if (e.CommandName == "DeletePrompt")
            {
                PnlError.Visible = false;
                try
                {
                    TrainingSession session = _sessions.GetById(id);
                    if (session == null)
                    {
                        ShowPageError("That training session no longer exists. The list has been refreshed.");
                        BindGrid(false);
                        return;
                    }

                    SessionLinkCounts links = _sessions.GetLinkCounts(id);
                    PrepareDeleteDialog(session, links);

                    string script = "setTimeout(function () { if (window.openDeleteDialog) { window.openDeleteDialog(); } }, 40);";
                    ClientScript.RegisterStartupScript(GetType(), "openDeleteDialog", script, true);
                }
                catch (SqlException ex)
                {
                    ShowPageError("We could not prepare the delete confirmation: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Shows the delete confirmation. A session with participant or
        /// attendance records is protected: the dialog explains why it cannot
        /// be deleted, and the delete button is not offered. This preserves
        /// database integrity without orphaning related records.
        /// </summary>
        private void PrepareDeleteDialog(TrainingSession session, SessionLinkCounts links)
        {
            HfDeleteId.Value = session.SessionID.ToString(CultureInfo.InvariantCulture);
            LitDeleteName.Text = session.SessionCode + " \u00B7 " + session.CourseTitle;
            LitDeleteMeta.Text = session.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                + " \u00B7 " + session.Capacity.ToString(CultureInfo.InvariantCulture)
                + (session.Capacity == 1 ? " seat" : " seats");

            if (links.HasLinks)
            {
                DeleteDialogIcon = "bi-shield-lock-fill";
                LitDeleteTitle.Text = "Session cannot be deleted";
                LitDeleteWarning.Text = BuildProtectedWarning(links);
                LitDeleteCancel.Text = "Close";
                PhDeleteYes.Visible = false;
            }
            else
            {
                DeleteDialogIcon = "bi-trash3-fill";
                LitDeleteTitle.Text = "Delete this training session?";
                LitDeleteWarning.Text = "No participant or attendance records are linked to this session. Deleting it permanently removes it from the session list and recalculates the overall fill rate. This action cannot be undone.";
                LitDeleteCancel.Text = "Cancel";
                PhDeleteYes.Visible = true;
            }
        }

        protected void BtnConfirmDelete_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;
            int id;
            if (!int.TryParse(HfDeleteId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                ShowPageError("Choose a training session to delete first.");
                return;
            }

            try
            {
                TrainingSession session = _sessions.GetById(id);
                if (session == null)
                {
                    Flash.Info(this, "That training session had already been removed.");
                    RedirectToList();
                    return;
                }

                SessionLinkCounts links = _sessions.GetLinkCounts(id);
                if (links.HasLinks)
                {
                    // The dialog normally blocks this path, but the hidden
                    // confirm button is re-checked on the server in case the
                    // page was stale or the request was crafted manually.
                    BindGrid(false);
                    ShowPageError("Session " + session.SessionCode + " cannot be deleted because " + BuildLinkSummary(links)
                        + ". Reassign or delete the linked records first. The fill rate was not changed.");
                    return;
                }

                FillRateResult before = FillRateCalculator.Summarize(_sessions.GetAll());
                bool deleted = _sessions.Delete(id);
                if (!deleted)
                {
                    TrainingSession fresh = _sessions.GetById(id);
                    if (fresh == null)
                    {
                        Flash.Info(this, "That training session had already been removed.");
                        RedirectToList();
                        return;
                    }

                    SessionLinkCounts freshLinks = _sessions.GetLinkCounts(id);
                    BindGrid(false);
                    ShowPageError("Session " + session.SessionCode
                        + " could not be deleted because linked records were added while you were confirming"
                        + (freshLinks.HasLinks ? " (" + BuildLinkSummary(freshLinks) + ")" : string.Empty)
                        + ". Reassign or delete those records first. The fill rate was not changed.");
                    return;
                }

                FillRateResult after;
                try
                {
                    after = FillRateCalculator.Summarize(_sessions.GetAll());
                }
                catch (SqlException)
                {
                    after = null;
                }

                StringBuilder message = new StringBuilder();
                message.Append("Session ").Append(session.SessionCode).Append(" (").Append(session.CourseTitle).Append(") was deleted.");
                if (after != null)
                {
                    message.Append(" Overall fill rate recalculated: ").Append(DescribeOverall(after)).Append(".");
                    if (before.CountedSessions > 0)
                    {
                        message.Append(" It was ").Append(before.DisplayPercent).Append("% before the delete.");
                    }
                }

                Flash.Success(this, message.ToString());
                RedirectToList();
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not delete that training session: " + ex.Message);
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
            if (!ValidateSearchText("exporting"))
            {
                return;
            }

            List<TrainingSession> results;
            try
            {
                results = _sessions.Search(BuildFilter());
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not export the sessions because the database is unavailable: " + ex.Message);
                return;
            }

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("SessionCode,CourseCode,CourseTitle,TrainerName,Venue,StartDate,EndDate,StartTime,EndTime,Capacity,ActiveParticipants,SeatsRemaining,FillRatePercent,FillBand,Status,Fee,EarlyBirdDeadline");

            foreach (TrainingSession session in results)
            {
                FillRateResult fill = FillRateCalculator.Calculate(session.ActiveParticipants, session.Capacity);

                csv.Append(Csv(session.SessionCode)).Append(',');
                csv.Append(Csv(session.CourseCode)).Append(',');
                csv.Append(Csv(session.CourseTitle)).Append(',');
                csv.Append(Csv(session.TrainerName)).Append(',');
                csv.Append(Csv(session.Venue)).Append(',');
                csv.Append(session.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(session.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(TimeText(session.StartTime)).Append(',');
                csv.Append(TimeText(session.EndTime)).Append(',');
                csv.Append(session.Capacity.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(fill.ActiveParticipants.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(fill.SeatsRemaining.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(fill.DisplayPercent).Append(',');
                csv.Append(Csv(fill.BandLabel)).Append(',');
                csv.Append(Csv(session.Status)).Append(',');
                csv.Append(session.Fee.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(session.EarlyBirdDeadline.HasValue
                    ? session.EarlyBirdDeadline.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : string.Empty));
                csv.AppendLine();
            }

            string fileName = "training-sessions-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv";
            Response.Clear();
            Response.ContentType = "text/csv; charset=utf-8";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.ContentEncoding = Encoding.UTF8;
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.Write(csv.ToString());
            Response.End();
        }

        // ---------- helpers used by data-binding expressions ----------

        protected string DateRangeText(object startValue, object endValue)
        {
            DateTime start = Convert.ToDateTime(startValue, CultureInfo.InvariantCulture);
            DateTime end = Convert.ToDateTime(endValue, CultureInfo.InvariantCulture);

            if (end.Date == start.Date)
            {
                return start.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            }

            if (start.Year == end.Year && start.Month == end.Month)
            {
                return start.ToString("dd", CultureInfo.InvariantCulture) + " \u2013 "
                    + end.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            }

            if (start.Year == end.Year)
            {
                return start.ToString("dd MMM", CultureInfo.InvariantCulture) + " \u2013 "
                    + end.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            }

            return start.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) + " \u2013 "
                + end.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected string TimeRangeText(object startValue, object endValue)
        {
            return TimeText(ToTimeSpan(startValue)) + " \u2013 " + TimeText(ToTimeSpan(endValue));
        }

        protected string Money(object value)
        {
            decimal amount = 0m;
            if (value != null && value != DBNull.Value)
            {
                amount = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            return "RM " + amount.ToString("N2", CultureInfo.InvariantCulture);
        }

        protected string SeatsText(object activeValue, object capacityValue)
        {
            FillRateResult fill = BuildFill(activeValue, capacityValue);
            return fill.ActiveParticipants.ToString(CultureInfo.InvariantCulture) + " / "
                + fill.Capacity.ToString(CultureInfo.InvariantCulture);
        }

        protected string SeatsNote(object activeValue, object capacityValue)
        {
            FillRateResult fill = BuildFill(activeValue, capacityValue);
            if (fill.SeatsOverCapacity > 0)
            {
                return fill.SeatsOverCapacity.ToString(CultureInfo.InvariantCulture) + " over capacity";
            }

            if (fill.SeatsRemaining <= 0)
            {
                return "All seats filled";
            }

            return fill.SeatsRemaining.ToString(CultureInfo.InvariantCulture)
                + (fill.SeatsRemaining == 1 ? " seat left" : " seats left");
        }

        protected string FillRateText(object activeValue, object capacityValue)
        {
            return BuildFill(activeValue, capacityValue).DisplayPercent + "%";
        }

        protected string FillBandCss(object activeValue, object capacityValue)
        {
            return "band-" + BuildFill(activeValue, capacityValue).BandKey;
        }

        protected string FillBandLabel(object activeValue, object capacityValue)
        {
            return BuildFill(activeValue, capacityValue).BandLabel;
        }

        protected string FillBarWidth(object activeValue, object capacityValue)
        {
            return BuildFill(activeValue, capacityValue).BarWidth.ToString(CultureInfo.InvariantCulture);
        }

        protected string SessionBadgeClass(object status)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture) ?? string.Empty;
            if (string.Equals(value, SessionRules.StatusOpen, StringComparison.OrdinalIgnoreCase))
            {
                return "badge-success";
            }

            if (string.Equals(value, SessionRules.StatusClosed, StringComparison.OrdinalIgnoreCase))
            {
                return "badge-warning";
            }

            if (string.Equals(value, SessionRules.StatusCompleted, StringComparison.OrdinalIgnoreCase))
            {
                return "badge-brand";
            }

            if (string.Equals(value, SessionRules.StatusCancelled, StringComparison.OrdinalIgnoreCase))
            {
                return "badge-danger";
            }

            return "badge-muted";
        }

        protected string EndedNote(object status, object endDate)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture) ?? string.Empty;
            if (!string.Equals(value, SessionRules.StatusOpen, StringComparison.OrdinalIgnoreCase)
                || endDate == null || endDate == DBNull.Value)
            {
                return string.Empty;
            }

            DateTime end = Convert.ToDateTime(endDate, CultureInfo.InvariantCulture);
            if (end.Date >= DateTime.Today)
            {
                return string.Empty;
            }

            return "<span class=\"cell-sub ended-note\"><i class=\"bi bi-clock-history\"></i> End date passed</span>";
        }

        protected string EditUrl(object sessionId)
        {
            return "SessionForm.aspx?id=" + Convert.ToInt32(sessionId, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        // ---------- internal helpers ----------

        private static FillRateResult BuildFill(object activeValue, object capacityValue)
        {
            int active = 0;
            int capacity = 0;
            if (activeValue != null && activeValue != DBNull.Value)
            {
                active = Convert.ToInt32(activeValue, CultureInfo.InvariantCulture);
            }

            if (capacityValue != null && capacityValue != DBNull.Value)
            {
                capacity = Convert.ToInt32(capacityValue, CultureInfo.InvariantCulture);
            }

            return FillRateCalculator.Calculate(active, capacity);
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

        private static string TimeText(TimeSpan time)
        {
            return time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }

        private static string BuildLinkSummary(SessionLinkCounts links)
        {
            List<string> parts = new List<string>();
            if (links.ParticipantCount > 0)
            {
                parts.Add(links.ParticipantCount.ToString(CultureInfo.InvariantCulture)
                    + (links.ParticipantCount == 1 ? " linked participant record" : " linked participant records"));
            }

            if (links.AttendanceCount > 0)
            {
                parts.Add(links.AttendanceCount.ToString(CultureInfo.InvariantCulture)
                    + (links.AttendanceCount == 1 ? " linked attendance record" : " linked attendance records"));
            }

            if (parts.Count == 0)
            {
                return "linked records still exist";
            }

            return string.Join(" and ", parts.ToArray());
        }

        private static string BuildProtectedWarning(SessionLinkCounts links)
        {
            StringBuilder text = new StringBuilder();
            text.Append("This session still has ").Append(BuildLinkSummary(links));

            if (links.ParticipantCount > 0)
            {
                List<string> breakdown = new List<string>();
                if (links.ActiveCount > 0)
                {
                    breakdown.Add(links.ActiveCount.ToString(CultureInfo.InvariantCulture) + " active");
                }

                if (links.WaitlistedCount > 0)
                {
                    breakdown.Add(links.WaitlistedCount.ToString(CultureInfo.InvariantCulture) + " waitlisted");
                }

                if (links.CancelledCount > 0)
                {
                    breakdown.Add(links.CancelledCount.ToString(CultureInfo.InvariantCulture) + " cancelled");
                }

                if (breakdown.Count > 0)
                {
                    text.Append(" (").Append(string.Join(", ", breakdown.ToArray())).Append(")");
                }
            }

            text.Append(". To preserve database integrity, reassign or delete those records first. The session was not deleted and the fill rate is unchanged.");
            return text.ToString();
        }

        private static string DescribeOverall(FillRateResult overall)
        {
            if (overall == null || overall.CountedSessions == 0)
            {
                return "0.0% (no active sessions counted)";
            }

            string text = overall.DisplayPercent + "% across "
                + overall.CountedSessions.ToString("N0", CultureInfo.InvariantCulture)
                + (overall.CountedSessions == 1 ? " active session" : " active sessions")
                + " (" + overall.ActiveParticipants.ToString("N0", CultureInfo.InvariantCulture)
                + " of " + overall.Capacity.ToString("N0", CultureInfo.InvariantCulture) + " seats filled";

            if (overall.CancelledSessions > 0)
            {
                text += "; " + overall.CancelledSessions.ToString("N0", CultureInfo.InvariantCulture)
                    + (overall.CancelledSessions == 1 ? " cancelled session excluded" : " cancelled sessions excluded");
            }

            return text + ")";
        }

        private static string Csv(string value)
        {
            if (value == null)
            {
                value = string.Empty;
            }

            // Neutralise spreadsheet formula injection (for example a value starting with "=").
            if (value.Length > 0 && "=+-@\t\r".IndexOf(value[0]) >= 0)
            {
                value = "'" + value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private void ShowPageError(string message)
        {
            LitError.Text = message;
            PnlError.Visible = true;
        }

        private void RedirectToList()
        {
            Response.Redirect("~/Sessions.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
