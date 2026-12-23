using System;
using System.Globalization;
using System.IO;
using System.Web;
using TrainingDepartment.Services;

namespace TrainingDepartment
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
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
            bool participantsActive = file == "participants.aspx"
                || file == "participantform.aspx"
                || file == "participantdetails.aspx";
            bool attendanceActive = file == "attendance.aspx"
                || file == "attendanceform.aspx"
                || file == "attendancedetails.aspx"
                || file == "attendanceanalysis.aspx";

            NavDashboard.Attributes["class"] = "side-link" + (dashboardActive ? " is-active" : string.Empty);
            NavParticipants.Attributes["class"] = "side-link" + (participantsActive ? " is-active" : string.Empty);
            NavAttendance.Attributes["class"] = "side-link" + (attendanceActive ? " is-active" : string.Empty);

            if (dashboardActive)
            {
                NavDashboard.Attributes["aria-current"] = "page";
            }
            else
            {
                NavDashboard.Attributes.Remove("aria-current");
            }

            if (participantsActive)
            {
                NavParticipants.Attributes["aria-current"] = "page";
            }
            else
            {
                NavParticipants.Attributes.Remove("aria-current");
            }

            if (attendanceActive)
            {
                NavAttendance.Attributes["aria-current"] = "page";
            }
            else
            {
                NavAttendance.Attributes.Remove("aria-current");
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
