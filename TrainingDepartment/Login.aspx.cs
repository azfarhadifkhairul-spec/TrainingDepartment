using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;
using TrainingDepartment.Data;

namespace TrainingDepartment
{
    public partial class Login : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session != null && Session["UserID"] != null)
            {
                RedirectToLandingPage();
                return;
            }

            form1.DefaultButton = BtnLogin.UniqueID;

            if (!IsPostBack)
            {
                if (Request.QueryString["loggedout"] == "1")
                {
                    ShowInfo("You have been signed out securely.");
                }
                else if (!string.IsNullOrEmpty(Request.QueryString["returnUrl"]))
                {
                    ShowInfo("Please sign in to continue.");
                }

                if (!string.IsNullOrEmpty(DbInitializer.LastError))
                {
                    PnlDbError.Visible = true;
                    LitDbError.Text = "We could not prepare the database automatically: " + DbInitializer.LastError
                        + " Make sure SQL Server LocalDB is running and the connection string in Web.config is correct, then refresh this page.";
                }
            }
        }

        protected void BtnLogin_Click(object sender, EventArgs e)
        {
            PnlError.Visible = false;
            PnlDbError.Visible = false;

            string username = TbUsername.Text.Trim();
            string password = TbPassword.Text;

            if (username.Length == 0 || password.Length == 0)
            {
                ShowError("Enter both your username and password.");
                return;
            }

            try
            {
                StaffRepository repository = new StaffRepository();
                StaffUser user = repository.Authenticate(username, password);

                if (user == null)
                {
                    ShowError("The username or password is incorrect. Please try again.");
                    TbPassword.Text = string.Empty;
                    return;
                }

                // Start a clean authenticated session for the signed-in staff member.
                Session.Clear();
                Session["UserID"] = user.UserID;
                Session["Username"] = user.Username;
                Session["UserFullName"] = user.FullName;
                Session["UserRole"] = user.Role;

                Session["Flash.Message"] = "Welcome back, " + user.FullName + ". Signed in as " + user.Role + ".";
                Session["Flash.Type"] = "success";

                string returnUrl = Request.QueryString["returnUrl"];
                string target = IsLocalUrl(returnUrl) ? returnUrl : "~/Dashboard.aspx";

                Response.Redirect(target, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (SqlException ex)
            {
                ShowError("We could not reach the database. Make sure SQL Server LocalDB is running, then try again. (" + ex.Message + ")");
            }
            catch (ConfigurationErrorsException ex)
            {
                ShowError("The database connection is not configured correctly: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            LitError.Text = message;
            PnlError.Visible = true;
        }

        private void ShowInfo(string message)
        {
            LitInfo.Text = message;
            PnlInfo.Visible = true;
        }

        private void RedirectToLandingPage()
        {
            string returnUrl = Request.QueryString["returnUrl"];
            string target = IsLocalUrl(returnUrl) ? returnUrl : "~/Dashboard.aspx";
            Response.Redirect(target, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// Accepts only app-relative paths such as "/Participants.aspx?id=2".
        /// Rejects "//evil.example" and "/\evil.example" open-redirect attempts.
        /// </summary>
        private static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return false;
            }

            url = url.Trim();
            if (url.Length == 0 || url[0] != '/')
            {
                return false;
            }

            if (url.Length > 1 && (url[1] == '/' || url[1] == '\\'))
            {
                return false;
            }

            // Reject control characters that some browsers ignore when parsing a URL.
            for (int i = 0; i < url.Length; i++)
            {
                if (char.IsControl(url[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
