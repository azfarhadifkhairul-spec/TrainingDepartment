using System;
using System.Web;

namespace TrainingDepartment
{
    public partial class Logout : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session != null)
            {
                Session.Clear();
                Session.Abandon();
            }

            // Remove the session cookie so the browser cannot reuse the old session id.
            HttpCookie cookie = Request.Cookies["ASP.NET_SessionId"];
            if (cookie != null)
            {
                HttpCookie expired = new HttpCookie("ASP.NET_SessionId", string.Empty);
                expired.Expires = DateTime.Now.AddYears(-1);
                expired.Path = "/";
                Response.Cookies.Set(expired);
            }

            Response.Redirect("~/Login.aspx?loggedout=1", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
