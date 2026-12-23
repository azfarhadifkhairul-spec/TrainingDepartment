using System.Web.UI;

namespace TrainingDepartment.Infrastructure
{
    /// <summary>One-shot alert message stored in Session and shown by Site.Master.</summary>
    public static class Flash
    {
        public static void Success(Page page, string message)
        {
            Set(page, "success", message);
        }

        public static void Error(Page page, string message)
        {
            Set(page, "danger", message);
        }

        public static void Info(Page page, string message)
        {
            Set(page, "info", message);
        }

        public static void Warning(Page page, string message)
        {
            Set(page, "warning", message);
        }

        private static void Set(Page page, string type, string message)
        {
            page.Session["Flash.Message"] = message;
            page.Session["Flash.Type"] = type;
        }
    }
}
