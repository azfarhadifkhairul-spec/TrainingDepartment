using System;
using System.Collections.Generic;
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
    public partial class Dashboard : SecurePage
    {
        private readonly ParticipantRepository _participants = new ParticipantRepository();
        private readonly SessionRepository _sessions = new SessionRepository();

        protected string BannerRateWidth { get; private set; }
        protected string RateBarWidth { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            BannerRateWidth = "0";
            RateBarWidth = "0";

            if (!IsPostBack)
            {
                LoadDashboard();
            }
        }

        private void LoadDashboard()
        {
            string fullName = CurrentUserFullName;
            string firstName = string.IsNullOrWhiteSpace(fullName) ? "there" : fullName.Trim().Split(' ')[0];
            LitFirstName.Text = HttpUtility.HtmlEncode(firstName);

            try
            {
                DashboardStats stats = _participants.GetStats();

                LitWelcomeText.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "You are managing {0} active {1}, with {2} awaiting a seat. RM {3} in fees is still outstanding across active registrations.",
                    stats.ActiveCount,
                    stats.ActiveCount == 1 ? "participant" : "participants",
                    stats.WaitlistedCount,
                    Money(stats.ActiveOutstanding));

                string rateText = stats.CollectionRate.ToString("0.0", CultureInfo.InvariantCulture);
                LitBannerRate.Text = rateText;
                LitBannerCollected.Text = Money(stats.ActiveCollected);
                LitBannerBilled.Text = Money(stats.ActiveBilled);
                BannerRateWidth = ClampPercent(stats.CollectionRate);
                RateBarWidth = BannerRateWidth;

                LitStatActive.Text = stats.ActiveCount.ToString("N0", CultureInfo.InvariantCulture);
                LitStatActiveSub.Text = "of " + stats.TotalRecords.ToString("N0", CultureInfo.InvariantCulture) + " total participant records";

                LitStatWaitlist.Text = stats.WaitlistedCount.ToString("N0", CultureInfo.InvariantCulture);
                LitStatWaitlistSub.Text = stats.WaitlistedCount == 0
                    ? "No one is waiting for a seat right now."
                    : "awaiting confirmation when a seat opens";

                LitStatOutstanding.Text = Money(stats.ActiveOutstanding);
                LitStatOutstandingSub.Text = "from active registrations only";

                LitStatRate.Text = rateText + "%";
                LitStatRateSub.Text = Money(stats.ActiveCollected) + " collected of " + Money(stats.ActiveBilled) + " billed";

                List<Participant> recent = _participants.GetRecent(5);
                RptRecent.DataSource = recent;
                RptRecent.DataBind();
                PhNoRecent.Visible = recent.Count == 0;

                List<TrainingSession> sessions = _sessions.GetUpcoming(4);
                RptSessions.DataSource = sessions;
                RptSessions.DataBind();
                PhNoSessions.Visible = sessions.Count == 0;
            }
            catch (SqlException ex)
            {
                SetEmptyState();
                Flash.Error(this, "We could not load the dashboard because the database is unavailable: " + ex.Message);
            }
        }

        private void SetEmptyState()
        {
            LitWelcomeText.Text = "The dashboard data is temporarily unavailable. Please check the database connection and refresh the page.";
            LitBannerRate.Text = "0.0";
            LitBannerCollected.Text = Money(0m);
            LitBannerBilled.Text = Money(0m);
            LitStatActive.Text = "0";
            LitStatActiveSub.Text = "No data available";
            LitStatWaitlist.Text = "0";
            LitStatWaitlistSub.Text = "No data available";
            LitStatOutstanding.Text = Money(0m);
            LitStatOutstandingSub.Text = "No data available";
            LitStatRate.Text = "0.0%";
            LitStatRateSub.Text = "No data available";
            PhNoRecent.Visible = true;
            PhNoSessions.Visible = true;
        }

        private static string ClampPercent(decimal value)
        {
            if (value < 0m)
            {
                return "0";
            }

            if (value > 100m)
            {
                return "100";
            }

            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        // ---------- helpers used by the data-binding expressions ----------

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

        protected string TimeText(object value)
        {
            if (value is TimeSpan)
            {
                return ((TimeSpan)value).ToString(@"hh\:mm", CultureInfo.InvariantCulture);
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        protected string DetailUrl(object participantId)
        {
            return "ParticipantDetails.aspx?id=" + Convert.ToInt32(participantId, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        protected string SessionFormUrl(object sessionId)
        {
            return "ParticipantForm.aspx?sessionId=" + Convert.ToInt32(sessionId, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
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

        protected string SessionPercent(object activeValue, object capacityValue)
        {
            int active = Convert.ToInt32(activeValue, CultureInfo.InvariantCulture);
            int capacity = Convert.ToInt32(capacityValue, CultureInfo.InvariantCulture);
            if (capacity <= 0)
            {
                return "0";
            }

            double percent = active * 100.0 / capacity;
            if (percent > 100.0)
            {
                percent = 100.0;
            }

            if (percent < 0.0)
            {
                percent = 0.0;
            }

            return Math.Round(percent).ToString("0", CultureInfo.InvariantCulture);
        }

        protected string SeatsChipClass(object seatsValue)
        {
            int seats = Convert.ToInt32(seatsValue, CultureInfo.InvariantCulture);
            if (seats <= 0)
            {
                return "seats-full";
            }

            if (seats <= 3)
            {
                return "seats-low";
            }

            return "seats-ok";
        }

        protected string SeatsLeftText(object seatsValue)
        {
            int seats = Convert.ToInt32(seatsValue, CultureInfo.InvariantCulture);
            if (seats <= 0)
            {
                return "Full";
            }

            return seats.ToString(CultureInfo.InvariantCulture) + (seats == 1 ? " seat left" : " seats left");
        }

        protected bool IsFull(object seatsValue)
        {
            return Convert.ToInt32(seatsValue, CultureInfo.InvariantCulture) <= 0;
        }
    }
}
