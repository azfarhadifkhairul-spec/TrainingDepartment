using System;
using System.Globalization;
using System.Web;
using System.Web.UI;

namespace TrainingDepartment.Infrastructure
{
    /// <summary>
    /// Base page for every protected departmental page. Session authentication
    /// is checked before the page lifecycle continues so unauthorised visitors
    /// never see protected content.
    /// </summary>
    public abstract class SecurePage : Page
    {
        protected int CurrentUserID
        {
            get
            {
                object value = Session["UserID"];
                return value == null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
        }

        protected string CurrentUserFullName
        {
            get
            {
                object value = Session["UserFullName"];
                return value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);

            if (Session == null || Session["UserID"] == null)
            {
                string returnUrl = Request.RawUrl;
                string target = "~/Login.aspx";
                if (!string.IsNullOrEmpty(returnUrl)
                    && !returnUrl.StartsWith("/Login.aspx", StringComparison.OrdinalIgnoreCase))
                {
                    target += "?returnUrl=" + HttpUtility.UrlEncode(returnUrl);
                }

                Response.Redirect(target, true);
                return;
            }

            // Protected pages must not be served from the browser cache after logout.
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-5));
            Response.Cache.SetValidUntilExpires(false);
            Response.AppendHeader("Pragma", "no-cache");
        }
    }
}
