using System;
using System.Web;

namespace TrainingDepartment
{
    /// <summary>Entry point: sends signed-in staff to the dashboard, others to sign in.</summary>
    public partial class index : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string target = (Session != null && Session["UserID"] != null)
                ? "~/Dashboard.aspx"
                : "~/Login.aspx";

            Response.Redirect(target, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
