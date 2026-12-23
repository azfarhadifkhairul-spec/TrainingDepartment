using System;
using System.Diagnostics;
using TrainingDepartment.Data;

namespace TrainingDepartment
{
    public class Global : System.Web.HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            try
            {
                DbInitializer.EnsureCreated();
            }
            catch (Exception ex)
            {
                // The login page reads LastError and shows a helpful database message.
                DbInitializer.RecordError(ex);
                Trace.TraceError("TrainingDepartment database initialisation failed: " + ex);
            }
        }
    }
}
