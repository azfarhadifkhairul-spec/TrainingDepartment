using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;
using TrainingDepartment.Data;
using TrainingDepartment.Infrastructure;
using TrainingDepartment.Models;
using TrainingDepartment.Services;

namespace TrainingDepartment
{
    public partial class ParticipantDetails : SecurePage
    {
        private readonly ParticipantRepository _participants = new ParticipantRepository();

        protected string EditUrl { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            EditUrl = "Participants.aspx";

            int id;
            bool hasValidId = int.TryParse(Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0;
            if (hasValidId)
            {
                EditUrl = "ParticipantForm.aspx?id=" + id.ToString(CultureInfo.InvariantCulture);
            }

            if (IsPostBack)
            {
                return;
            }

            if (!hasValidId)
            {
                Flash.Error(this, "Choose a participant record to view.");
                Response.Redirect("~/Participants.aspx", true);
                return;
            }

            try
            {
                Participant participant = _participants.GetById(id);
                if (participant == null)
                {
                    Flash.Error(this, "That participant record could not be found. It may have been deleted.");
                    Response.Redirect("~/Participants.aspx", true);
                    return;
                }

                HfDeleteId.Value = participant.ParticipantID.ToString(CultureInfo.InvariantCulture);
                LitDeleteName.Text = participant.FullName;
                LitDeleteReg.Text = participant.RegistrationNo;
                LitDeleteWarning.Text = BuildDeleteWarning(participant);

                FvParticipant.DataSource = new Participant[] { participant };
                FvParticipant.DataBind();
            }
            catch (SqlException ex)
            {
                FvParticipant.Visible = false;
                ShowError("We could not load this participant record because the database is unavailable: " + ex.Message);
                EditUrl = "Participants.aspx";
            }
        }

        protected void BtnConfirmDelete_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;

            int id;
            if (!int.TryParse(HfDeleteId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                ShowError("The participant record could not be identified. Go back to the records list and try again.");
                return;
            }

            try
            {
                Participant participant = _participants.GetById(id);
                if (participant == null)
                {
                    Flash.Info(this, "That participant record had already been removed.");
                    Response.Redirect("~/Participants.aspx", true);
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

                Response.Redirect("~/Participants.aspx", true);
            }
            catch (SqlException ex)
            {
                ShowError("We could not delete that participant record: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            LitError.Text = message;
            PnlError.Visible = true;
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

        // ---------- display helpers used inside the FormView ----------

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

        protected string DateTimeText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            return Convert.ToDateTime(value, CultureInfo.InvariantCulture).ToString("dd MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);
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

        protected string EarlyBirdDeadlineText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "No early-bird deadline";
            }

            return Convert.ToDateTime(value, CultureInfo.InvariantCulture).ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        protected string EarlyBirdNote(object registrationDateValue, object deadlineValue)
        {
            if (deadlineValue == null || deadlineValue == DBNull.Value)
            {
                return "Not offered for this session (no deadline set).";
            }

            DateTime registrationDate = Convert.ToDateTime(registrationDateValue, CultureInfo.InvariantCulture);
            DateTime deadline = Convert.ToDateTime(deadlineValue, CultureInfo.InvariantCulture);
            string deadlineText = deadline.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

            if (registrationDate.Date <= deadline.Date)
            {
                return "Applied: registered on or before " + deadlineText + ".";
            }

            return "Not applied: registered after the " + deadlineText + " deadline.";
        }

        protected string CorporateNote(object participantTypeValue, object organisationValue)
        {
            string participantType = Convert.ToString(participantTypeValue, CultureInfo.InvariantCulture);
            string organisation = Convert.ToString(organisationValue, CultureInfo.InvariantCulture);
            if (participantType == DomainRules.TypeCorporate && !string.IsNullOrWhiteSpace(organisation))
            {
                return "Applied: Corporate participant with an organisation.";
            }

            if (participantType == DomainRules.TypeCorporate)
            {
                return "Not applied: no organisation was provided.";
            }

            return "Not applied: participant type is " + participantType + ", not Corporate.";
        }

        protected string OrganisationText(object value)
        {
            string organisation = Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(organisation) ? "Not provided" : organisation;
        }

        protected string RemarksText(object value)
        {
            string remarks = Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(remarks) ? "No remarks recorded." : remarks;
        }

        protected string AttendanceText(object value)
        {
            int count = 0;
            if (value != null && value != DBNull.Value)
            {
                count = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }

            if (count == 0)
            {
                return "None linked";
            }

            return count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " record linked" : " records linked");
        }

        protected string DeleteHint(object attendanceValue)
        {
            int count = 0;
            if (attendanceValue != null && attendanceValue != DBNull.Value)
            {
                count = Convert.ToInt32(attendanceValue, CultureInfo.InvariantCulture);
            }

            string hint = "This permanently removes the participant and their fee history.";
            if (count > 0)
            {
                hint += " " + count.ToString(CultureInfo.InvariantCulture)
                    + (count == 1 ? " linked attendance record" : " linked attendance records")
                    + " will also be removed.";
            }
            else
            {
                hint += " No attendance records are linked.";
            }

            return hint;
        }

        protected string BalanceTextClass(object value)
        {
            decimal balance = 0m;
            if (value != null && value != DBNull.Value)
            {
                balance = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            return balance > 0m ? "has-balance" : "is-settled";
        }

        protected string BalanceCaption(object outstandingValue, object paymentStatusValue)
        {
            decimal outstanding = 0m;
            if (outstandingValue != null && outstandingValue != DBNull.Value)
            {
                outstanding = Convert.ToDecimal(outstandingValue, CultureInfo.InvariantCulture);
            }

            string status = Convert.ToString(paymentStatusValue, CultureInfo.InvariantCulture);
            if (outstanding <= 0m)
            {
                return "Fully settled. No balance outstanding.";
            }

            if (status == DomainRules.PaymentUnpaid)
            {
                return "No payment has been received yet.";
            }

            return "Part payment received. The balance is still due.";
        }

        protected string PaidPercent(object paidValue, object netValue)
        {
            decimal paid = 0m;
            decimal net = 0m;
            if (paidValue != null && paidValue != DBNull.Value)
            {
                paid = Convert.ToDecimal(paidValue, CultureInfo.InvariantCulture);
            }

            if (netValue != null && netValue != DBNull.Value)
            {
                net = Convert.ToDecimal(netValue, CultureInfo.InvariantCulture);
            }

            if (net <= 0m)
            {
                return "100";
            }

            decimal percent = paid / net * 100m;
            if (percent < 0m)
            {
                percent = 0m;
            }
            else if (percent > 100m)
            {
                percent = 100m;
            }

            return Math.Round(percent, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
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

        protected string SessionBadgeClass(object status)
        {
            string value = Convert.ToString(status, CultureInfo.InvariantCulture);
            if (value == "Open")
            {
                return "badge-success";
            }

            if (value == "Closed")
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
