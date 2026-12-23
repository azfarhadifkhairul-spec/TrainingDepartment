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
    public partial class AttendanceAnalysis : SecurePage
    {
        private readonly AttendanceRepository _attendance = new AttendanceRepository();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            try
            {
                BindReport();
            }
            catch (SqlException ex)
            {
                SetSummaryUnavailable();
                ShowPageError("We could not load the attendance analysis because the database is unavailable: " + ex.Message);
            }
        }

        // ---------- report binding ----------

        private void BindReport()
        {
            List<SessionAttendanceRow> sessions = _attendance.GetSessionAttendanceRows();
            List<AttendanceAnalysisRow> participants = _attendance.GetParticipantAnalysisRows();
            participants.Sort(CompareAnalysisRows);

            GvSessions.DataSource = sessions;
            GvSessions.DataBind();

            GvParticipants.DataSource = participants;
            GvParticipants.DataBind();

            UpdateSummary(sessions, participants);
        }

        /// <summary>At-risk first, then monitor, not assessed, and good standing; lowest rate first within each group.</summary>
        private static int CompareAnalysisRows(AttendanceAnalysisRow a, AttendanceAnalysisRow b)
        {
            int rank = StandingRank(a.StandingKey).CompareTo(StandingRank(b.StandingKey));
            if (rank != 0)
            {
                return rank;
            }

            int rate = a.AttendanceRate.CompareTo(b.AttendanceRate);
            if (rate != 0)
            {
                return rate;
            }

            return string.Compare(a.FullName, b.FullName, StringComparison.CurrentCultureIgnoreCase);
        }

        private static int StandingRank(string key)
        {
            switch (key)
            {
                case "risk":
                    return 0;
                case "monitor":
                    return 1;
                case "none":
                    return 2;
                case "good":
                    return 3;
                default:
                    return 4;
            }
        }

        private void UpdateSummary(List<SessionAttendanceRow> sessions, List<AttendanceAnalysisRow> participants)
        {
            int present = 0;
            int absent = 0;
            int excused = 0;
            int pending = 0;
            foreach (SessionAttendanceRow row in sessions)
            {
                present += row.PresentCount;
                absent += row.AbsentCount;
                excused += row.ExcusedCount;
                pending += row.PendingCount;
            }

            int assessed = present + absent + excused;
            decimal rate = AttendanceCalculator.CalculateRate(present, assessed);

            LitKpiRate.Text = assessed == 0 ? "\u2014" : AttendanceCalculator.FormatPercent(rate);
            LitKpiRateSub.Text = assessed == 0
                ? "No assessed records yet"
                : present.ToString("N0", CultureInfo.InvariantCulture) + " present of "
                    + assessed.ToString("N0", CultureInfo.InvariantCulture)
                    + (assessed == 1 ? " assessed record" : " assessed records");

            LitKpiPresent.Text = present.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiPresentSub.Text = absent.ToString("N0", CultureInfo.InvariantCulture) + " absent \u00B7 "
                + excused.ToString("N0", CultureInfo.InvariantCulture) + " excused";

            LitKpiPending.Text = pending.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiPendingSub.Text = pending == 0 ? "Every record has a decided status" : "excluded from the attendance rate";

            int tracked = 0;
            int good = 0;
            int monitor = 0;
            int risk = 0;
            int none = 0;
            foreach (AttendanceAnalysisRow row in participants)
            {
                if (row.TotalRecords > 0)
                {
                    tracked++;
                }

                switch (row.StandingKey)
                {
                    case "good":
                        good++;
                        break;
                    case "monitor":
                        monitor++;
                        break;
                    case "risk":
                        risk++;
                        break;
                    default:
                        none++;
                        break;
                }
            }

            LitKpiTracked.Text = tracked.ToString("N0", CultureInfo.InvariantCulture);
            if (participants.Count == 0)
            {
                LitKpiTrackedSub.Text = "No non-cancelled participants in scope";
            }
            else if (tracked == 0)
            {
                LitKpiTrackedSub.Text = "No participant has an attendance record yet";
            }
            else if (tracked == participants.Count)
            {
                LitKpiTrackedSub.Text = "every non-cancelled participant has at least one record";
            }
            else
            {
                LitKpiTrackedSub.Text = "out of " + participants.Count.ToString("N0", CultureInfo.InvariantCulture)
                    + " non-cancelled participants in scope";
            }

            LitSessionCount.Text = sessions.Count == 1
                ? "1 session"
                : sessions.Count.ToString("N0", CultureInfo.InvariantCulture) + " sessions";
            LitParticipantCount.Text = participants.Count == 1
                ? "1 participant"
                : participants.Count.ToString("N0", CultureInfo.InvariantCulture) + " participants";

            StringBuilder badges = new StringBuilder();
            if (participants.Count == 0)
            {
                badges.Append("<span class=\"badge-soft badge-muted\">No participants in scope</span>");
            }
            else
            {
                AppendStandingBadge(badges, "badge-danger", risk.ToString(CultureInfo.InvariantCulture) + " at risk");
                AppendStandingBadge(badges, "badge-warning", monitor.ToString(CultureInfo.InvariantCulture) + " monitor");
                AppendStandingBadge(badges, "badge-success", good.ToString(CultureInfo.InvariantCulture) + " good standing");
                AppendStandingBadge(badges, "badge-muted", none.ToString(CultureInfo.InvariantCulture) + " not assessed");
            }

            LitStandingSummary.Text = badges.ToString();
        }

        private static void AppendStandingBadge(StringBuilder builder, string badgeClass, string label)
        {
            builder.Append("<span class=\"badge-soft ").Append(badgeClass).Append("\">")
                .Append(HttpUtility.HtmlEncode(label)).Append("</span>");
        }

        private void SetSummaryUnavailable()
        {
            LitKpiRate.Text = "\u2014";
            LitKpiRateSub.Text = "Data unavailable";
            LitKpiPresent.Text = "\u2014";
            LitKpiPresentSub.Text = "Data unavailable";
            LitKpiPending.Text = "\u2014";
            LitKpiPendingSub.Text = "Data unavailable";
            LitKpiTracked.Text = "\u2014";
            LitKpiTrackedSub.Text = "Data unavailable";
            LitSessionCount.Text = "0 sessions";
            LitParticipantCount.Text = "0 participants";
            LitStandingSummary.Text = "<span class=\"badge-soft badge-muted\">Data unavailable</span>";
        }

        private void ShowPageError(string message)
        {
            LitError.Text = message;
            PnlError.Visible = true;
        }

        // ---------- CSV export ----------

        protected void BtnExport_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;

            List<AttendanceAnalysisRow> participants;
            try
            {
                participants = _attendance.GetParticipantAnalysisRows();
                participants.Sort(CompareAnalysisRows);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not export the analysis because the database is unavailable: " + ex.Message);
                return;
            }

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("ParticipantID,RegistrationNo,FullName,ICNumber,ParticipantType,RegistrationStatus,SessionCode,Present,Absent,Excused,Pending,Assessed,AttendanceRate,Standing");

            foreach (AttendanceAnalysisRow row in participants)
            {
                csv.Append(row.ParticipantID.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(row.RegistrationNo)).Append(',');
                csv.Append(Csv(row.FullName)).Append(',');
                csv.Append(Csv(row.ICNumber)).Append(',');
                csv.Append(Csv(row.ParticipantType)).Append(',');
                csv.Append(Csv(row.ParticipantRegistrationStatus)).Append(',');
                csv.Append(Csv(row.SessionCode)).Append(',');
                csv.Append(row.PresentCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(row.AbsentCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(row.ExcusedCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(row.PendingCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(row.AssessedCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                csv.Append(row.AssessedCount == 0 ? string.Empty : row.AttendanceRate.ToString("0.0", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(AttendanceCalculator.GetStandingLabel(row.StandingKey))).AppendLine();
            }

            string fileName = "attendance-analysis-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv";
            Response.Clear();
            Response.ContentType = "text/csv; charset=utf-8";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.ContentEncoding = Encoding.UTF8;
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.Write(csv.ToString());
            Response.End();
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

        // ---------- grid helpers ----------

        protected void GvSessions_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            ApplyCardLabels(e, new[] { "Session", "Enrolled", "Attendance logged", "Present", "Absent", "Excused", "Pending", "Attendance rate" });
        }

        protected void GvParticipants_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            ApplyCardLabels(e, new[] { "Participant", "Session", "Present", "Absent", "Excused", "Pending", "Assessed", "Attendance rate" });
        }

        private static void ApplyCardLabels(GridViewRowEventArgs e, string[] labels)
        {
            if (e.Row.RowType != DataControlRowType.Header && e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.Attributes["class"] = "grid-head";
            }

            for (int i = 0; i < e.Row.Cells.Count && i < labels.Length; i++)
            {
                if (e.Row.RowType == DataControlRowType.DataRow && (i == 0 || i == labels.Length - 1))
                {
                    continue;
                }

                e.Row.Cells[i].Attributes["data-label"] = labels[i];
            }
        }

        // ---------- display helpers used inside the GridViews ----------

        protected string Initials(object value)
        {
            return DomainRules.Initials(Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        protected string DateRangeText(object startValue, object endValue)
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

        protected string CoverageText(object loggedValue, object enrolledValue)
        {
            int logged = Convert.ToInt32(loggedValue, CultureInfo.InvariantCulture);
            int enrolled = Convert.ToInt32(enrolledValue, CultureInfo.InvariantCulture);
            if (enrolled <= 0)
            {
                return "No participants enrolled";
            }

            decimal coverage = AttendanceCalculator.CalculateCoverage(logged, enrolled);
            return logged.ToString(CultureInfo.InvariantCulture) + " of " + enrolled.ToString(CultureInfo.InvariantCulture)
                + " enrolled (" + AttendanceCalculator.FormatPercent(coverage) + " logged)";
        }

        protected string RateText(object presentValue, object assessedValue)
        {
            int assessed = Convert.ToInt32(assessedValue, CultureInfo.InvariantCulture);
            if (assessed <= 0)
            {
                // The standing badge already states "Not assessed"; avoid repeating it in the rate column.
                return "\u2014";
            }

            int present = Convert.ToInt32(presentValue, CultureInfo.InvariantCulture);
            return AttendanceCalculator.FormatPercent(AttendanceCalculator.CalculateRate(present, assessed));
        }

        protected string StandingTextClass(object key)
        {
            return AttendanceCalculator.GetStandingTextClass(Convert.ToString(key, CultureInfo.InvariantCulture));
        }

        protected string StandingBadgeClass(object key)
        {
            return AttendanceCalculator.GetStandingBadgeClass(Convert.ToString(key, CultureInfo.InvariantCulture));
        }

        protected string StandingLabel(object key)
        {
            return AttendanceCalculator.GetStandingLabel(Convert.ToString(key, CultureInfo.InvariantCulture));
        }

        protected string ParticipantUrl(object sessionIdValue, object participantIdValue, object latestAttendanceIdValue)
        {
            int latest = Convert.ToInt32(latestAttendanceIdValue, CultureInfo.InvariantCulture);
            if (latest > 0)
            {
                return "AttendanceDetails.aspx?id=" + latest.ToString(CultureInfo.InvariantCulture);
            }

            return "AttendanceForm.aspx?sessionId=" + Convert.ToInt32(sessionIdValue, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
                + "&amp;participantId=" + Convert.ToInt32(participantIdValue, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        protected string ParticipantLinkTitle(object latestAttendanceIdValue)
        {
            return Convert.ToInt32(latestAttendanceIdValue, CultureInfo.InvariantCulture) > 0
                ? "View the latest attendance record for this participant"
                : "Log attendance for this participant";
        }
    }
}
