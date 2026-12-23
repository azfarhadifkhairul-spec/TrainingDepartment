using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;
using TrainingDepartment.Data;
using TrainingDepartment.Infrastructure;
using TrainingDepartment.Models;
using TrainingDepartment.Services;

namespace TrainingDepartment
{
    /// <summary>
    /// Training Session Management (Scope 13, Module 2): add/edit form with
    /// client and server validation plus a live fill-rate preview that mirrors
    /// <see cref="FillRateCalculator"/> in the browser.
    /// </summary>
    public partial class SessionForm : SecurePage
    {
        private readonly SessionRepository _sessions = new SessionRepository();
        private readonly CourseRepository _courses = new CourseRepository();

        private int _sessionId;
        private TrainingSession _existing;
        private List<CourseOption> _allCourses = new List<CourseOption>();
        private bool _loadSucceeded;

        /// <summary>Protected so the Cancel link can be rendered after Page_Load.</summary>
        protected string CancelUrl { get; private set; }

        private bool IsEditMode
        {
            get { return _sessionId > 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            CancelUrl = "Sessions.aspx";
            PnlFormError.Visible = false;

            if (Page.Form != null)
            {
                Page.Form.DefaultButton = BtnSave.UniqueID;
            }

            try
            {
                if (!IsPostBack)
                {
                    InitializeForm();
                }
                else
                {
                    RestoreModeFromPostback();
                }

                ConfigureModeTexts();
                BindCoursesAndScript();
                _loadSucceeded = true;
            }
            catch (SqlException ex)
            {
                _loadSucceeded = false;
                LitFillConfigJson.Text = BuildConfigJson();
                ShowFormError("We could not load the session form because the database is unavailable: " + ex.Message);
            }
        }

        // ---------- initialisation ----------

        private void InitializeForm()
        {
            int id;
            if (int.TryParse(Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0)
            {
                _sessionId = id;
                _existing = _sessions.GetById(id);
                if (_existing == null)
                {
                    Flash.Error(this, "That training session could not be found. It may have been deleted.");
                    Response.Redirect("~/Sessions.aspx", true);
                    return;
                }

                PopulateForm(_existing);
            }
            else
            {
                _sessionId = 0;
                _existing = null;
                SetAddDefaults();
            }
        }

        private void RestoreModeFromPostback()
        {
            int id;
            int.TryParse(HfSessionId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
            _sessionId = id > 0 ? id : 0;

            if (_sessionId > 0)
            {
                _existing = _sessions.GetById(_sessionId);
                if (_existing == null)
                {
                    Flash.Error(this, "That training session no longer exists. It may have been deleted by another staff member.");
                    Response.Redirect("~/Sessions.aspx", true);
                    return;
                }
            }
        }

        private void SetAddDefaults()
        {
            TbSessionCode.Text = _sessions.GetNextSessionCode();
            DdlCourse.SelectedIndex = 0;
            TbTrainerName.Text = string.Empty;
            TbVenue.Text = string.Empty;
            DdlStatus.SelectedValue = SessionRules.StatusOpen;

            string today = DateTime.Today.ToString(SessionRules.DateFormat, CultureInfo.InvariantCulture);
            TbStartDate.Text = today;
            TbEndDate.Text = today;
            TbStartTime.Text = "09:00";
            TbEndTime.Text = "17:00";
            TbCapacity.Text = string.Empty;
            TbFee.Text = string.Empty;
            TbEarlyBird.Text = string.Empty;
        }

        private void PopulateForm(TrainingSession session)
        {
            TbSessionCode.Text = session.SessionCode;
            TbTrainerName.Text = session.TrainerName;
            TbVenue.Text = session.Venue;
            DdlStatus.SelectedValue = session.Status;
            TbStartDate.Text = session.StartDate.ToString(SessionRules.DateFormat, CultureInfo.InvariantCulture);
            TbEndDate.Text = session.EndDate.ToString(SessionRules.DateFormat, CultureInfo.InvariantCulture);
            TbStartTime.Text = session.StartTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
            TbEndTime.Text = session.EndTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
            TbCapacity.Text = session.Capacity.ToString(CultureInfo.InvariantCulture);
            TbFee.Text = session.Fee.ToString("0.00", CultureInfo.InvariantCulture);
            TbEarlyBird.Text = session.EarlyBirdDeadline.HasValue
                ? session.EarlyBirdDeadline.Value.ToString(SessionRules.DateFormat, CultureInfo.InvariantCulture)
                : string.Empty;
        }

        private void ConfigureModeTexts()
        {
            HfSessionId.Value = _sessionId.ToString(CultureInfo.InvariantCulture);

            if (IsEditMode)
            {
                Page.Title = "Edit Training Session";
                CancelUrl = "Sessions.aspx";
                LitCrumbCurrent.Text = "Edit session";
                LitFormTitle.Text = "Edit training session";
                LitFormSubtitle.Text = "Update the course, trainer, venue, schedule, capacity, fee or status. The fill-rate analysis recalculates as you edit and the overall fill rate is refreshed when you save.";
                LocSaveText.Text = "Save changes";
                PnlEditBadge.Visible = true;
                LitEditCode.Text = _existing == null ? string.Empty : _existing.SessionCode;
                CvStartDate.ErrorMessage = "Start date cannot be moved into the past. Keep the original date or choose today or a later date.";
            }
            else
            {
                Page.Title = "Add Training Session";
                CancelUrl = "Sessions.aspx";
                LitCrumbCurrent.Text = "Add session";
                LitFormTitle.Text = "Add a training session";
                LitFormSubtitle.Text = "Schedule a session for an existing training course. A new session starts with 0.0% fill rate and the overall fill rate updates as soon as it is saved.";
                LocSaveText.Text = "Save session";
                PnlEditBadge.Visible = false;
                LitEditCode.Text = string.Empty;
                CvStartDate.ErrorMessage = "A new session cannot start in the past. Choose today or a later date.";
            }
        }

        // ---------- courses and live-calculation configuration ----------

        private void BindCoursesAndScript()
        {
            LitFillConfigJson.Text = BuildConfigJson();
            _allCourses = _courses.GetAll();

            // On postbacks the DropDownList items and selected value are restored
            // from ViewState, so only bind the list on the first request.
            if (IsPostBack)
            {
                return;
            }

            DdlCourse.Items.Clear();
            DdlCourse.Items.Add(new ListItem("Select a training course", string.Empty));

            int currentCourseId = IsEditMode && _existing != null ? _existing.CourseID : 0;
            foreach (CourseOption course in _allCourses)
            {
                if (course.IsActive || course.CourseID == currentCourseId)
                {
                    DdlCourse.Items.Add(new ListItem(BuildCourseOptionText(course), course.CourseID.ToString(CultureInfo.InvariantCulture)));
                }
            }

            if (currentCourseId > 0)
            {
                string currentValue = currentCourseId.ToString(CultureInfo.InvariantCulture);
                if (DdlCourse.Items.FindByValue(currentValue) != null)
                {
                    DdlCourse.SelectedValue = currentValue;
                }
            }
        }

        private static string BuildCourseOptionText(CourseOption course)
        {
            return course.CourseCode + " \u00B7 " + course.CourseTitle
                + (course.IsActive ? string.Empty : " \u00B7 inactive");
        }

        private CourseOption FindCourse(int courseId)
        {
            foreach (CourseOption course in _allCourses)
            {
                if (course.CourseID == courseId)
                {
                    return course;
                }
            }

            return null;
        }

        private string BuildConfigJson()
        {
            int activeParticipants = IsEditMode && _existing != null ? _existing.ActiveParticipants : 0;
            string originalStartDate = IsEditMode && _existing != null
                ? _existing.StartDate.ToString(SessionRules.DateFormat, CultureInfo.InvariantCulture)
                : null;

            Dictionary<string, object> config = new Dictionary<string, object>();
            config["isEdit"] = IsEditMode;
            config["sessionId"] = _sessionId;
            config["activeParticipants"] = activeParticipants;
            config["originalStartDate"] = originalStartDate;
            config["today"] = DateTime.Today.ToString(SessionRules.DateFormat, CultureInfo.InvariantCulture);
            config["moderateThreshold"] = FillRateCalculator.ModerateThreshold;
            config["almostFullThreshold"] = FillRateCalculator.AlmostFullThreshold;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(config);
            return json.Replace("<", "\\u003c")
                .Replace(">", "\\u003e")
                .Replace("&", "\\u0026")
                .Replace("\u2028", "\\u2028")
                .Replace("\u2029", "\\u2029");
        }

        // ---------- custom validators (server side) ----------

        protected void CvSessionCode_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string code = SessionRules.NormalizeSessionCode(args.Value);
            string error;
            if (!SessionRules.IsValidSessionCode(code, out error))
            {
                // The RequiredFieldValidator and RegularExpressionValidator report format issues.
                args.IsValid = true;
                return;
            }

            try
            {
                args.IsValid = !_sessions.CodeExists(code, _sessionId);
            }
            catch (SqlException)
            {
                // The save routine reports database failures with a clear message.
                args.IsValid = true;
            }
        }

        protected void CvStartDate_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime startDate;
            if (!SessionRules.TryParseDate(args.Value, out startDate))
            {
                args.IsValid = false;
                return;
            }

            if (startDate.Date >= DateTime.Today)
            {
                args.IsValid = true;
                return;
            }

            // Editing an existing past/completed session is allowed as long as
            // its original start date is kept unchanged.
            args.IsValid = IsEditMode && _existing != null && startDate.Date == _existing.StartDate.Date;
        }

        protected void CvEndDate_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime endDate;
            if (!SessionRules.TryParseDate(args.Value, out endDate))
            {
                args.IsValid = false;
                return;
            }

            DateTime startDate;
            if (!SessionRules.TryParseDate(TbStartDate.Text, out startDate))
            {
                // The start date validator reports the missing or invalid start date.
                args.IsValid = true;
                return;
            }

            args.IsValid = endDate.Date >= startDate.Date;
        }

        protected void CvStartTime_ServerValidate(object source, ServerValidateEventArgs args)
        {
            TimeSpan startTime;
            args.IsValid = SessionRules.TryParseTime(args.Value, out startTime);
        }

        protected void CvEndTime_ServerValidate(object source, ServerValidateEventArgs args)
        {
            TimeSpan endTime;
            if (!SessionRules.TryParseTime(args.Value, out endTime))
            {
                args.IsValid = false;
                return;
            }

            TimeSpan startTime;
            if (!SessionRules.TryParseTime(TbStartTime.Text, out startTime))
            {
                // The start time validator reports an invalid or missing start time.
                args.IsValid = true;
                return;
            }

            DateTime startDate;
            DateTime endDate;
            bool hasStartDate = SessionRules.TryParseDate(TbStartDate.Text, out startDate);
            bool hasEndDate = SessionRules.TryParseDate(TbEndDate.Text, out endDate);

            // Multi-day sessions may legitimately end at an earlier clock time
            // than they start (for example 14:00 on day 1 to 12:00 on day 2).
            if (hasStartDate && hasEndDate && endDate.Date > startDate.Date)
            {
                args.IsValid = true;
                return;
            }

            args.IsValid = endTime > startTime;
        }

        protected void CvCapacity_ServerValidate(object source, ServerValidateEventArgs args)
        {
            int capacity;
            if (!int.TryParse((args.Value ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out capacity))
            {
                // The RegularExpressionValidator reports non-numeric input.
                args.IsValid = true;
                return;
            }

            if (!SessionRules.IsValidCapacity(capacity))
            {
                args.IsValid = false;
                return;
            }

            int activeParticipants = IsEditMode && _existing != null ? _existing.ActiveParticipants : 0;
            args.IsValid = capacity >= activeParticipants;
        }

        protected void CvEarlyBird_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string raw = (args.Value ?? string.Empty).Trim();
            if (raw.Length == 0)
            {
                args.IsValid = true;
                return;
            }

            DateTime earlyBird;
            if (!SessionRules.TryParseDate(raw, out earlyBird))
            {
                args.IsValid = false;
                return;
            }

            DateTime startDate;
            if (SessionRules.TryParseDate(TbStartDate.Text, out startDate) && earlyBird.Date > startDate.Date)
            {
                args.IsValid = false;
                return;
            }

            args.IsValid = true;
        }

        // ---------- save ----------

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            PnlFormError.Visible = false;

            if (!_loadSucceeded)
            {
                ShowFormError("The form is not ready because the database could not be loaded. Refresh the page and try again.");
                return;
            }

            if (!Page.IsValid)
            {
                return;
            }

            TrainingSession session;
            string error;
            if (!TryBuildSession(out session, out error))
            {
                ShowFormError(error);
                return;
            }

            try
            {
                if (IsEditMode)
                {
                    bool updated = _sessions.Update(session);
                    if (!updated)
                    {
                        HandleUpdateBlocked(session);
                        return;
                    }
                }
                else
                {
                    int newId = _sessions.Insert(session);
                    session.SessionID = newId;
                }
            }
            catch (SqlException ex)
            {
                HandleSaveException(ex, session);
                return;
            }

            int fallbackActive = IsEditMode && _existing != null ? _existing.ActiveParticipants : 0;
            Flash.Success(this, BuildSavedMessage(session, fallbackActive, !IsEditMode));
            RedirectToList();
        }

        /// <summary>Re-checks every rule on the server and builds the session to save.</summary>
        private bool TryBuildSession(out TrainingSession session, out string error)
        {
            session = null;
            error = string.Empty;

            string sessionCode = SessionRules.NormalizeSessionCode(TbSessionCode.Text);
            if (!SessionRules.IsValidSessionCode(sessionCode, out error))
            {
                return false;
            }

            int courseId;
            if (!int.TryParse(DdlCourse.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out courseId) || courseId <= 0)
            {
                error = "Choose a training course for this session.";
                return false;
            }

            CourseOption course = FindCourse(courseId);
            if (course == null)
            {
                error = "The selected training course no longer exists. Refresh the page and try again.";
                return false;
            }

            bool keepingExistingCourse = IsEditMode && _existing != null && _existing.CourseID == courseId;
            if (!course.IsActive && !keepingExistingCourse)
            {
                error = "The selected training course is inactive and cannot be used for a new session. Choose an active course.";
                return false;
            }

            string trainerName = SessionRules.CleanName(TbTrainerName.Text);
            if (!SessionRules.IsValidTrainerName(trainerName, out error))
            {
                return false;
            }

            string venue = SessionRules.CleanName(TbVenue.Text);
            if (!SessionRules.IsValidVenue(venue, out error))
            {
                return false;
            }

            string status = DdlStatus.SelectedValue;
            if (!SessionRules.IsValidStatus(status))
            {
                error = "Choose a valid session status.";
                return false;
            }

            DateTime startDate;
            if (!SessionRules.TryParseDate(TbStartDate.Text, out startDate))
            {
                error = "Enter a valid start date in YYYY-MM-DD format.";
                return false;
            }

            bool keepingOriginalStart = IsEditMode && _existing != null && startDate.Date == _existing.StartDate.Date;
            if (startDate.Date < DateTime.Today && !keepingOriginalStart)
            {
                error = IsEditMode
                    ? "Start date cannot be moved into the past. Keep the original date or choose today or a later date."
                    : "A new session cannot start in the past. Choose today or a later date.";
                return false;
            }

            DateTime endDate;
            if (!SessionRules.TryParseDate(TbEndDate.Text, out endDate))
            {
                error = "Enter a valid end date in YYYY-MM-DD format.";
                return false;
            }

            if (endDate.Date < startDate.Date)
            {
                error = "End date must be on or after the start date.";
                return false;
            }

            TimeSpan startTime;
            if (!SessionRules.TryParseTime(TbStartTime.Text, out startTime))
            {
                error = "Enter a valid start time.";
                return false;
            }

            TimeSpan endTime;
            if (!SessionRules.TryParseTime(TbEndTime.Text, out endTime))
            {
                error = "Enter a valid end time.";
                return false;
            }

            if (endDate.Date == startDate.Date && endTime <= startTime)
            {
                error = "For a same-day session, end time must be later than the start time. For a multi-day session, the end time may be earlier than the start time.";
                return false;
            }

            int capacity;
            if (!int.TryParse(TbCapacity.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out capacity)
                || !SessionRules.IsValidCapacity(capacity))
            {
                error = "Capacity must be a whole number between 1 and 500.";
                return false;
            }

            int activeParticipants = IsEditMode && _existing != null ? _existing.ActiveParticipants : 0;
            if (capacity < activeParticipants)
            {
                error = "Capacity cannot be lower than the " + activeParticipants.ToString(CultureInfo.InvariantCulture)
                    + (activeParticipants == 1 ? " active participant" : " active participants")
                    + " already registered for this session. Increase the capacity and save again.";
                return false;
            }

            decimal fee;
            if (!SessionRules.TryParseFee(TbFee.Text, out fee))
            {
                error = "Enter the session fee as a number from 0.00 to 99999.99 with up to two decimal places. Enter 0 for a free session.";
                return false;
            }

            DateTime? earlyBirdDeadline = null;
            string earlyBirdRaw = TbEarlyBird.Text.Trim();
            if (earlyBirdRaw.Length > 0)
            {
                DateTime parsedEarlyBird;
                if (!SessionRules.TryParseDate(earlyBirdRaw, out parsedEarlyBird))
                {
                    error = "Early-bird deadline must be a valid date in YYYY-MM-DD format, or left blank.";
                    return false;
                }

                if (parsedEarlyBird.Date > startDate.Date)
                {
                    error = "Early-bird deadline must be on or before the session start date.";
                    return false;
                }

                earlyBirdDeadline = parsedEarlyBird.Date;
            }

            session = new TrainingSession();
            session.SessionID = _sessionId;
            session.SessionCode = sessionCode;
            session.CourseID = courseId;
            session.CourseCode = course.CourseCode;
            session.CourseTitle = course.CourseTitle;
            session.TrainerName = trainerName;
            session.Venue = venue;
            session.StartDate = startDate.Date;
            session.EndDate = endDate.Date;
            session.StartTime = startTime;
            session.EndTime = endTime;
            session.Capacity = capacity;
            session.Fee = fee;
            session.EarlyBirdDeadline = earlyBirdDeadline;
            session.Status = status;
            session.ActiveParticipants = activeParticipants;
            return true;
        }

        /// <summary>
        /// Called when the guarded UPDATE affected no row. This can happen when
        /// another staff member deleted the session, or registered a participant
        /// so the new capacity is now below the live active count.
        /// </summary>
        private void HandleUpdateBlocked(TrainingSession session)
        {
            TrainingSession current = _sessions.GetById(_sessionId);
            if (current == null)
            {
                Flash.Error(this, "That training session no longer exists. It may have been deleted by another staff member.");
                RedirectToList();
                return;
            }

            if (session.Capacity < current.ActiveParticipants)
            {
                int active = current.ActiveParticipants;
                ShowFormError("Capacity (" + session.Capacity.ToString(CultureInfo.InvariantCulture)
                    + ") cannot be lower than the " + active.ToString(CultureInfo.InvariantCulture)
                    + (active == 1 ? " active participant" : " active participants")
                    + " now registered for this session. Increase the capacity and save again.");
                return;
            }

            ShowFormError("We could not update this training session because it changed at the same time. Review the values and save again.");
        }

        private void HandleSaveException(SqlException ex, TrainingSession session)
        {
            if (ex.Number == 2601 || ex.Number == 2627)
            {
                ShowFormError("Session code " + session.SessionCode + " is already used by another session. Choose a different code.");
                return;
            }

            if (ex.Number == 547)
            {
                ShowFormError("The session could not be saved because it conflicts with a database rule or a related record (for example, the selected course may have been removed). Refresh the page and try again.");
                return;
            }

            ShowFormError("We could not save the training session: " + ex.Message);
        }

        /// <summary>
        /// Builds the post-save confirmation using freshly read fill-rate inputs so
        /// the per-session rate and overall fill rate in the message match the list.
        /// </summary>
        private string BuildSavedMessage(TrainingSession saved, int fallbackActiveParticipants, bool created)
        {
            TrainingSession fresh = null;
            FillRateResult overall = null;
            try
            {
                fresh = _sessions.GetById(saved.SessionID);
                overall = FillRateCalculator.Summarize(_sessions.GetAll());
            }
            catch (SqlException)
            {
                // The save already succeeded; fall back to the values just validated.
            }

            string code = fresh != null ? fresh.SessionCode : saved.SessionCode;
            string courseTitle = fresh != null ? fresh.CourseTitle : saved.CourseTitle;
            int active = fresh != null ? fresh.ActiveParticipants : fallbackActiveParticipants;
            int capacity = fresh != null ? fresh.Capacity : saved.Capacity;
            FillRateResult rate = FillRateCalculator.Calculate(active, capacity);

            StringBuilder message = new StringBuilder();
            message.Append("Session ").Append(code).Append(" (").Append(courseTitle).Append(") was ");
            message.Append(created ? "created" : "updated").Append(". Fill rate is ");
            message.Append(rate.DisplayPercent).Append("% (").Append(rate.BandLabel).Append(") \u2014 ");
            message.Append(DescribeSeats(rate)).Append(".");

            if (overall != null)
            {
                message.Append(" Overall fill rate is now ").Append(DescribeOverall(overall)).Append(".");
            }

            return message.ToString();
        }

        private static string DescribeSeats(FillRateResult fill)
        {
            string result = fill.ActiveParticipants.ToString(CultureInfo.InvariantCulture) + " of "
                + fill.Capacity.ToString(CultureInfo.InvariantCulture) + " seats filled";

            if (fill.SeatsOverCapacity > 0)
            {
                return result + ", " + fill.SeatsOverCapacity.ToString(CultureInfo.InvariantCulture) + " over capacity";
            }

            if (fill.SeatsRemaining == 0)
            {
                return result + " (all seats taken)";
            }

            return result + ", " + fill.SeatsRemaining.ToString(CultureInfo.InvariantCulture)
                + (fill.SeatsRemaining == 1 ? " seat left" : " seats left");
        }

        private static string DescribeOverall(FillRateResult overall)
        {
            if (overall == null || overall.CountedSessions == 0)
            {
                return "0.0% (no active sessions counted)";
            }

            string text = overall.DisplayPercent + "% across "
                + overall.CountedSessions.ToString("N0", CultureInfo.InvariantCulture)
                + (overall.CountedSessions == 1 ? " active session" : " active sessions")
                + " (" + overall.ActiveParticipants.ToString("N0", CultureInfo.InvariantCulture)
                + " of " + overall.Capacity.ToString("N0", CultureInfo.InvariantCulture) + " seats filled";

            if (overall.CancelledSessions > 0)
            {
                text += "; " + overall.CancelledSessions.ToString("N0", CultureInfo.InvariantCulture)
                    + (overall.CancelledSessions == 1 ? " cancelled session excluded" : " cancelled sessions excluded");
            }

            return text + ")";
        }

        // ---------- helpers ----------

        private void ShowFormError(string message)
        {
            LitFormError.Text = message;
            PnlFormError.Visible = true;
        }

        private void RedirectToList()
        {
            Response.Redirect("~/Sessions.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
