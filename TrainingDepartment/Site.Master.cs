using System;
using System.Globalization;
using System.IO;
using System.Web;
using TrainingDepartment.Services;

namespace TrainingDepartment
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        /// <summary>Contextual text for the sidebar focus card.</summary>
        protected string SideFocusTitle { get; private set; }
        protected string SideFocusText { get; private set; }

        /// <summary>Name of the module shown in the page footer.</summary>
        protected string FooterModuleText { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            SideFocusTitle = "Fee & payment analysis";
            SideFocusText = "Early-bird 10% and corporate 5% discounts are calculated live and stored with every record.";
            FooterModuleText = "Participant Record Management";

            if (Session == null || Session["UserID"] == null)
            {
                Response.Redirect("~/Login.aspx", true);
                return;
            }

            string fullName = Convert.ToString(Session["UserFullName"] ?? string.Empty, CultureInfo.InvariantCulture);
            string role = Convert.ToString(Session["UserRole"] ?? string.Empty, CultureInfo.InvariantCulture);

            LitUserName.Text = HttpUtility.HtmlEncode(fullName);
            LitUserRole.Text = HttpUtility.HtmlEncode(role);
            LitUserInitials.Text = HttpUtility.HtmlEncode(DomainRules.Initials(fullName));

            ApplyActiveNavigation();
            ShowFlashIfAny();
        }

        private void ApplyActiveNavigation()
        {
            string file = Path.GetFileName(Request.AppRelativeCurrentExecutionFilePath ?? string.Empty).ToLowerInvariant();
            bool dashboardActive = file == "dashboard.aspx" || file == "index.aspx";
            bool sessionsActive = file == "sessions.aspx" || file == "sessionform.aspx";
            bool participantsActive = file == "participants.aspx"
                || file == "participantform.aspx"
                || file == "participantdetails.aspx";
            bool attendanceActive = file == "attendance.aspx"
                || file == "attendanceform.aspx"
                || file == "attendancedetails.aspx"
                || file == "attendanceanalysis.aspx";

            NavDashboard.Attributes["class"] = "side-link" + (dashboardActive ? " is-active" : string.Empty);
            NavSessions.Attributes["class"] = "side-link" + (sessionsActive ? " is-active" : string.Empty);
            NavParticipants.Attributes["class"] = "side-link" + (participantsActive ? " is-active" : string.Empty);
            NavAttendance.Attributes["class"] = "side-link" + (attendanceActive ? " is-active" : string.Empty);

            SetCurrentPage(NavDashboard, dashboardActive);
            SetCurrentPage(NavSessions, sessionsActive);
            SetCurrentPage(NavParticipants, participantsActive);
            SetCurrentPage(NavAttendance, attendanceActive);

            if (sessionsActive)
            {
                SideFocusTitle = "Fill-rate analysis";
                SideFocusText = "Fill rate = active participants \u00F7 capacity \u00D7 100, recalculated live from participant records and updated after every session save or delete.";
                FooterModuleText = "Training Session Management";
            }
            else if (attendanceActive)
            {
                SideFocusTitle = "Attendance percentage analysis";
                SideFocusText = "Attendance rate = Present \u00F7 (Present + Absent + Excused) \u00D7 100. Pending records are excluded until decided, so standing stays accurate.";
                FooterModuleText = "Attendance Record Management";
            }
        }

        private static void SetCurrentPage(System.Web.UI.HtmlControls.HtmlAnchor link, bool active)
        {
            if (active)
            {
                link.Attributes["aria-current"] = "page";
            }
            else
            {
                link.Attributes.Remove("aria-current");
            }
        }

        private void ShowFlashIfAny()
        {
            string message = Session["Flash.Message"] as string;
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            string type = Convert.ToString(Session["Flash.Type"] ?? "info", CultureInfo.InvariantCulture);
            string cssClass;
            string iconClass;

            switch (type)
            {
                case "success":
                    cssClass = "flash alert alert-dismissible fade show flash-success";
                    iconClass = "bi bi-check-circle-fill flash-icon";
                    break;
                case "danger":
                    cssClass = "flash alert alert-dismissible fade show flash-danger";
                    iconClass = "bi bi-exclamation-octagon-fill flash-icon";
                    break;
                case "warning":
                    cssClass = "flash alert alert-dismissible fade show flash-warning";
                    iconClass = "bi bi-exclamation-triangle-fill flash-icon";
                    break;
                default:
                    cssClass = "flash alert alert-dismissible fade show flash-info";
                    iconClass = "bi bi-info-circle-fill flash-icon";
                    break;
            }

            PnlFlash.CssClass = cssClass;
            FlashIcon.Attributes["class"] = iconClass;
            LitFlash.Text = message;
            PnlFlash.Visible = true;

            Session.Remove("Flash.Message");
            Session.Remove("Flash.Type");
        }
    }
}
