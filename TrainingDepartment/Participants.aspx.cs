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
    public partial class Participants : SecurePage
    {
        private readonly ParticipantRepository _participants = new ParticipantRepository();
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
                    BindGrid(true);
                }
                catch (SqlException ex)
                {
                    SetSummaryUnavailable();
                    ShowPageError("We could not load participant records because the database is unavailable: " + ex.Message);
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

                if (!session.IsOpenForRegistration)
                {
                    label.Append(" (");
                    label.Append(session.Status == "Open" ? "Ended" : session.Status);
                    label.Append(")");
                }

                DdlSessionFilter.Items.Add(new ListItem(label.ToString(), session.SessionID.ToString(CultureInfo.InvariantCulture)));
            }

            DdlSessionFilter.SelectedValue = "0";
        }

        private ParticipantFilter BuildFilter()
        {
            int sessionId;
            if (!int.TryParse(DdlSessionFilter.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sessionId))
            {
                sessionId = 0;
            }

            ParticipantFilter filter = new ParticipantFilter();
            filter.Search = TbSearch.Text.Trim();
            filter.SessionID = sessionId;
            filter.RegistrationStatus = DdlRegStatusFilter.SelectedValue;
            filter.PaymentStatus = DdlPayStatusFilter.SelectedValue;
            filter.ParticipantType = DdlTypeFilter.SelectedValue;
            filter.Sort = DdlSort.SelectedValue;
            return filter;
        }

        private void BindGrid(bool resetPage)
        {
            List<Participant> results = _participants.Search(BuildFilter());

            int pageSize = GvParticipants.PageSize;
            int totalPages = results.Count == 0 ? 0 : (int)Math.Ceiling(results.Count / (double)pageSize);

            if (resetPage || totalPages == 0)
            {
                GvParticipants.PageIndex = 0;
            }
            else if (GvParticipants.PageIndex >= totalPages)
            {
                GvParticipants.PageIndex = totalPages - 1;
            }

            GvParticipants.DataSource = results;
            GvParticipants.DataBind();

            UpdateSummary(results);
        }

        private void UpdateSummary(List<Participant> results)
        {
            int total = results.Count;
            int active = 0;
            decimal billed = 0m;
            decimal collected = 0m;
            decimal outstanding = 0m;

            foreach (Participant p in results)
            {
                if (p.RegistrationStatus == DomainRules.StatusActive)
                {
                    active++;
                    billed += p.NetFee;
                    collected += p.AmountPaid;
                    outstanding += p.OutstandingBalance;
                }
            }

            LitKpiTotal.Text = total.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiTotalSub.Text = total == 0 ? "No records match this view" : "matching the current filters";

            LitKpiActive.Text = active.ToString("N0", CultureInfo.InvariantCulture);
            LitKpiActiveSub.Text = total == 0
                ? "Nothing to show yet"
                : "of " + total.ToString("N0", CultureInfo.InvariantCulture) + (total == 1 ? " record in view" : " records in view");

            LitKpiOutstanding.Text = Money(outstanding);
            LitKpiOutstandingSub.Text = active == 0
                ? "No active registrations in view"
                : "across " + active.ToString("N0", CultureInfo.InvariantCulture) + (active == 1 ? " active registration" : " active registrations");

            LitKpiCollected.Text = Money(collected);
            if (billed > 0m)
            {
                decimal rate = decimal.Round(collected / billed * 100m, 1, MidpointRounding.AwayFromZero);
                LitKpiCollectedSub.Text = rate.ToString("0.0", CultureInfo.InvariantCulture) + "% of " + Money(billed) + " billed";
            }
            else
            {
                LitKpiCollectedSub.Text = "No active fees billed in view";
            }

            LitResultCount.Text = total == 1
                ? "1 record"
                : total.ToString("N0", CultureInfo.InvariantCulture) + " records";
        }

        private void SetSummaryUnavailable()
        {
            LitKpiTotal.Text = "\u2014";
            LitKpiTotalSub.Text = "Data unavailable";
            LitKpiActive.Text = "\u2014";
            LitKpiActiveSub.Text = "Data unavailable";
            LitKpiOutstanding.Text = "\u2014";
            LitKpiOutstandingSub.Text = "Data unavailable";
            LitKpiCollected.Text = "\u2014";
            LitKpiCollectedSub.Text = "Data unavailable";
            LitResultCount.Text = "0 records";
        }

        // ---------- filter buttons ----------

        protected void BtnApplyFilters_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;
            if (TbSearch.Text.Trim().Length > 100)
            {
                ShowPageError("Search text must be 100 characters or fewer.");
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
            DdlRegStatusFilter.SelectedValue = string.Empty;
            DdlPayStatusFilter.SelectedValue = string.Empty;
            DdlTypeFilter.SelectedValue = string.Empty;
            DdlSort.SelectedValue = "newest";

            try
            {
                BindGrid(true);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not reload the participant records: " + ex.Message);
            }
        }

        // ---------- grid events ----------

        /// <summary>
        /// Adds data-label attributes so the same GridView can switch to compact
        /// cards on tablets and smaller laptops without duplicating any markup.
        /// </summary>
        protected void GvParticipants_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.Header && e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            if (e.Row.RowType == DataControlRowType.Header)
            {
                // The header row is hidden when the responsive card layout is active.
                e.Row.Attributes["class"] = "grid-head";
            }

            string[] labels = { "Participant", "Training session", "Type", "Net fee", "Balance", "Status", "Actions" };
            for (int i = 0; i < e.Row.Cells.Count && i < labels.Length; i++)
            {
                if (e.Row.RowType == DataControlRowType.DataRow && (i == 0 || i == labels.Length - 1))
                {
                    continue;
                }

                e.Row.Cells[i].Attributes["data-label"] = labels[i];
            }
        }

        protected void GvParticipants_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            PnlError.Visible = false;
            GvParticipants.PageIndex = e.NewPageIndex;
            try
            {
                BindGrid(false);
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not open that page of results: " + ex.Message);
            }
        }

        protected void GvParticipants_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out id))
            {
                return;
            }

            if (e.CommandName == "ViewRecord")
            {
                Response.Redirect("~/ParticipantDetails.aspx?id=" + id.ToString(CultureInfo.InvariantCulture), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (e.CommandName == "EditRecord")
            {
                Response.Redirect("~/ParticipantForm.aspx?id=" + id.ToString(CultureInfo.InvariantCulture), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (e.CommandName == "DeletePrompt")
            {
                PnlError.Visible = false;
                try
                {
                    Participant participant = _participants.GetById(id);
                    if (participant == null)
                    {
                        ShowPageError("That participant record no longer exists. The list has been refreshed.");
                        BindGrid(false);
                        return;
                    }

                    HfDeleteId.Value = participant.ParticipantID.ToString(CultureInfo.InvariantCulture);
                    LitDeleteName.Text = participant.FullName;
                    LitDeleteReg.Text = participant.RegistrationNo;
                    LitDeleteWarning.Text = BuildDeleteWarning(participant);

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
            if (!int.TryParse(HfDeleteId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
            {
                ShowPageError("Choose a participant record to delete first.");
                return;
            }

            try
            {
                Participant participant = _participants.GetById(id);
                if (participant == null)
                {
                    Flash.Info(this, "That participant record had already been removed.");
                    RedirectToList();
                    return;
                }

                bool deleted = _participants.Delete(id);
                if (!deleted)
                {
                    Flash.Info(this, "That participant record had already been removed.");
                }
                else
                {
                    string message = "Participant " + participant.RegistrationNo + " (" + participant.FullName + ") was deleted.";
                    if (participant.AttendanceCount > 0)
                    {
                        message += " " + participant.AttendanceCount.ToString(CultureInfo.InvariantCulture)
                            + (participant.AttendanceCount == 1 ? " linked attendance record was" : " linked attendance records were")
                            + " removed automatically to preserve database integrity.";
                    }

                    Flash.Success(this, message);
                }

                RedirectToList();
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not delete that participant record: " + ex.Message);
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
            if (TbSearch.Text.Trim().Length > 100)
            {
                ShowPageError("Search text must be 100 characters or fewer before exporting.");
                return;
            }

            List<Participant> results;
            try
            {
                results = _participants.Search(BuildFilter());
            }
            catch (SqlException ex)
            {
                ShowPageError("We could not export the records because the database is unavailable: " + ex.Message);
                return;
            }

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("RegistrationNo,FullName,ICNumber,Email,Phone,Organisation,ParticipantType,SessionCode,CourseTitle,SessionStartDate,RegistrationDate,BaseFee,EarlyBirdDiscount,CorporateDiscount,NetFee,AmountPaid,OutstandingBalance,PaymentStatus,RegistrationStatus,Remarks");

            foreach (Participant p in results)
            {
                csv.Append(Csv(p.RegistrationNo)).Append(',');
                csv.Append(Csv(p.FullName)).Append(',');
                csv.Append(Csv(p.ICNumber)).Append(',');
                csv.Append(Csv(p.Email)).Append(',');
                csv.Append(Csv(p.Phone)).Append(',');
                csv.Append(Csv(p.Organisation)).Append(',');
                csv.Append(Csv(p.ParticipantType)).Append(',');
                csv.Append(Csv(p.SessionCode)).Append(',');
                csv.Append(Csv(p.CourseTitle)).Append(',');
                csv.Append(Csv(p.SessionStartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))).Append(',');
                csv.Append(Csv(p.RegistrationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))).Append(',');
                csv.Append(p.BaseFee.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(p.EarlyBirdDiscount.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(p.CorporateDiscount.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(p.NetFee.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(p.AmountPaid.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(p.OutstandingBalance.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
                csv.Append(Csv(p.PaymentStatus)).Append(',');
                csv.Append(Csv(p.RegistrationStatus)).Append(',');
                csv.Append(Csv(p.Remarks));
                csv.AppendLine();
            }

            string fileName = "participant-records-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv";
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
            Response.Redirect("~/Participants.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static string BuildDeleteWarning(Participant p)
        {
            if (p.AttendanceCount > 0)
            {
                return "This will permanently delete the participant record and "
                    + p.AttendanceCount.ToString(CultureInfo.InvariantCulture)
                    + (p.AttendanceCount == 1 ? " linked attendance record" : " linked attendance records")
                    + ". This action cannot be undone.";
            }

            return "This will permanently delete the participant record and cannot be undone.";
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
            return HttpUtility.HtmlEncode(DomainRules.Initials(Convert.ToString(value, CultureInfo.InvariantCulture)));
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

        protected string DateText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            return Convert.ToDateTime(value, CultureInfo.InvariantCulture).ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected string DetailsUrl(object participantId)
        {
            return "ParticipantDetails.aspx?id=" + Convert.ToInt32(participantId, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        protected string RegBadgeClass(object status)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture);
            if (value == DomainRules.StatusActive)
            {
                return "badge-brand";
            }

            if (value == DomainRules.StatusWaitlisted)
            {
                return "badge-warning";
            }

            return "badge-muted";
        }

        protected string PayBadgeClass(object status)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture);
            if (value == DomainRules.PaymentPaid)
            {
                return "badge-success";
            }

            if (value == DomainRules.PaymentPartial)
            {
                return "badge-warning";
            }

            if (value == DomainRules.PaymentUnpaid)
            {
                return "badge-danger";
            }

            return "badge-muted";
        }

        protected string BalanceClass(object value)
        {
            decimal balance = 0m;
            if (value != null && value != DBNull.Value)
            {
                balance = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            return balance > 0m ? "money-due" : "money-clear";
        }

        protected string PaidNote(object value)
        {
            decimal paid = 0m;
            if (value != null && value != DBNull.Value)
            {
                paid = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            return "Paid " + Money(paid);
        }
    }
}
