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
    public partial class AttendanceForm : SecurePage
    {
        private readonly AttendanceRepository _attendance = new AttendanceRepository();
        private readonly SessionRepository _sessions = new SessionRepository();

        private int _attendanceId;
        private AttendanceRecord _existing;
        private List<TrainingSession> _allSessions = new List<TrainingSession>();
        private List<AttendanceParticipantOption> _allParticipants = new List<AttendanceParticipantOption>();
        private List<AttendanceRecord> _slices = new List<AttendanceRecord>();
        private bool _loadSucceeded;

        protected string CancelUrl { get; private set; }

        private bool IsEditMode
        {
            get { return _attendanceId > 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            CancelUrl = "Attendance.aspx";
            PnlFormError.Visible = false;

            if (Page.Form != null)
            {
                Page.Form.DefaultButton = BtnSave.UniqueID;
            }

            try
            {
                if (!IsPostBack)
                {
                    RestoreModeFromQuery();
                }
                else
                {
                    RestoreModeFromPostback();
                }

                ConfigureModeTexts();
                LoadReferenceData();

                if (!IsPostBack)
                {
                    BindDropdowns();
                    ApplyInitialValues();
                }

                LitConfigJson.Text = BuildConfigJson();
                _loadSucceeded = true;
            }
            catch (SqlException ex)
            {
                _loadSucceeded = false;
                ShowFormError("We could not load the attendance form because the database is unavailable: " + ex.Message);
            }
        }

        // ---------- initialisation ----------

        private void RestoreModeFromQuery()
        {
            int id;
            if (int.TryParse(Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0)
            {
                _attendanceId = id;
                _existing = _attendance.GetById(id);
                if (_existing == null)
                {
                    Flash.Error(this, "That attendance record could not be found. It may have been deleted.");
                    Response.Redirect("~/Attendance.aspx", true);
                    return;
                }
            }
            else
            {
                _attendanceId = 0;
                _existing = null;
            }
        }

        private void RestoreModeFromPostback()
        {
            int id;
            int.TryParse(HfAttendanceId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
            _attendanceId = id > 0 ? id : 0;

            if (_attendanceId > 0)
            {
                _existing = _attendance.GetById(_attendanceId);
                if (_existing == null)
                {
                    Flash.Error(this, "That attendance record no longer exists. It may have been deleted by another staff member.");
                    Response.Redirect("~/Attendance.aspx", true);
                }
            }
        }

        private void ConfigureModeTexts()
        {
            HfAttendanceId.Value = _attendanceId.ToString(CultureInfo.InvariantCulture);

            if (IsEditMode)
            {
                Page.Title = "Edit Attendance Record";
                CancelUrl = "AttendanceDetails.aspx?id=" + _attendanceId.ToString(CultureInfo.InvariantCulture);
                LitCrumbCurrent.Text = "Edit record";
                LitFormTitle.Text = "Edit attendance record";
                LitFormSubtitle.Text = "Update the participant, date, status or remarks. The attendance analysis recalculates before you save.";
                LocSaveText.Text = "Save changes";
                PnlEditBadge.Visible = true;
                LitEditRef.Text = _existing == null
                    ? string.Empty
                    : _existing.ParticipantFullName + " \u00B7 " + _existing.SessionCode;
            }
            else
            {
                Page.Title = "Log Attendance";
                CancelUrl = "Attendance.aspx";
                LitCrumbCurrent.Text = "Log attendance";
                LitFormTitle.Text = "Log attendance";
                LitFormSubtitle.Text = "Record a participant's attendance for a training session. The live panel calculates the participant's attendance percentage and standing as you choose.";
                LocSaveText.Text = "Save attendance record";
                PnlEditBadge.Visible = false;
                LitEditRef.Text = string.Empty;
            }
        }

        private void LoadReferenceData()
        {
            _allSessions = _sessions.GetAll();
            _allParticipants = _attendance.GetParticipantOptions();
            _slices = _attendance.GetStatusSlices(_attendanceId);
        }

        private void BindDropdowns()
        {
            DdlSession.Items.Clear();
            DdlSession.Items.Add(new ListItem("Select a training session", string.Empty));
            foreach (TrainingSession session in _allSessions)
            {
                DdlSession.Items.Add(new ListItem(BuildSessionOptionText(session), session.SessionID.ToString(CultureInfo.InvariantCulture)));
            }

            DdlParticipant.Items.Clear();
            DdlParticipant.Items.Add(new ListItem("Select a participant", string.Empty));
            foreach (AttendanceParticipantOption participant in _allParticipants)
            {
                string label = participant.FullName + " \u00B7 " + participant.RegistrationNo + " \u00B7 " + participant.ICNumber
                    + " \u00B7 " + participant.RegisteredSessionCode;
                if (!string.Equals(participant.RegistrationStatus, DomainRules.StatusActive, StringComparison.OrdinalIgnoreCase))
                {
                    label += " (" + participant.RegistrationStatus + ")";
                }

                ListItem item = new ListItem(label, participant.ParticipantID.ToString(CultureInfo.InvariantCulture));
                item.Attributes["data-session"] = participant.RegisteredSessionID.ToString(CultureInfo.InvariantCulture);
                DdlParticipant.Items.Add(item);
            }
        }

        private static string BuildSessionOptionText(TrainingSession s)
        {
            StringBuilder text = new StringBuilder();
            text.Append(s.SessionCode);
            text.Append(" \u00B7 ");
            text.Append(s.CourseTitle);
            text.Append(" \u00B7 ");
            if (s.StartDate.Date == s.EndDate.Date)
            {
                text.Append(s.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
            }
            else
            {
                text.Append(s.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
                text.Append(" \u2013 ");
                text.Append(s.EndDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
            }

            text.Append(" \u00B7 ");
            text.Append(s.Status);
            return text.ToString();
        }

        private void ApplyInitialValues()
        {
            if (IsEditMode && _existing != null)
            {
                SelectIfPresent(DdlSession, _existing.SessionID.ToString(CultureInfo.InvariantCulture));
                SelectIfPresent(DdlParticipant, _existing.ParticipantID.ToString(CultureInfo.InvariantCulture));
                TbAttendanceDate.Text = _existing.AttendanceDate.HasValue
                    ? _existing.AttendanceDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : string.Empty;
                SelectIfPresent(DdlStatus, _existing.AttendanceStatus);
                TbRemarks.Text = _existing.Remarks ?? string.Empty;
                return;
            }

            // Add mode: optional convenience links from the analysis page or details page, e.g.
            // AttendanceForm.aspx?sessionId=3&participantId=12
            int prefillSessionId;
            if (int.TryParse(Request.QueryString["sessionId"], NumberStyles.Integer, CultureInfo.InvariantCulture, out prefillSessionId)
                && prefillSessionId > 0)
            {
                SelectIfPresent(DdlSession, prefillSessionId.ToString(CultureInfo.InvariantCulture));
            }

            int prefillParticipantId;
            if (int.TryParse(Request.QueryString["participantId"], NumberStyles.Integer, CultureInfo.InvariantCulture, out prefillParticipantId)
                && prefillParticipantId > 0)
            {
                AttendanceParticipantOption participant = FindParticipant(prefillParticipantId);
                if (participant != null)
                {
                    string participantSession = participant.RegisteredSessionID.ToString(CultureInfo.InvariantCulture);
                    if (string.IsNullOrEmpty(DdlSession.SelectedValue))
                    {
                        SelectIfPresent(DdlSession, participantSession);
                    }

                    if (DdlSession.SelectedValue == participantSession)
                    {
                        SelectIfPresent(DdlParticipant, participant.ParticipantID.ToString(CultureInfo.InvariantCulture));
                    }
                }
            }

            TrainingSession selected = FindSession(ParseSelectedId(DdlSession.SelectedValue));
            if (selected != null)
            {
                TbAttendanceDate.Text = DefaultDateForSession(selected).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            DdlStatus.SelectedValue = string.Empty;
            TbRemarks.Text = string.Empty;
        }

        private static void SelectIfPresent(ListControl control, string value)
        {
            if (control.Items.FindByValue(value) != null)
            {
                control.SelectedValue = value;
            }
        }

        private static DateTime DefaultDateForSession(TrainingSession session)
        {
            DateTime today = DateTime.Today;
            if (today < session.StartDate.Date)
            {
                return session.StartDate.Date;
            }

            if (today > session.EndDate.Date)
            {
                return session.EndDate.Date;
            }

            return today;
        }

        private TrainingSession FindSession(int sessionId)
        {
            foreach (TrainingSession session in _allSessions)
            {
                if (session.SessionID == sessionId)
                {
                    return session;
                }
            }

            return null;
        }

        private AttendanceParticipantOption FindParticipant(int participantId)
        {
            foreach (AttendanceParticipantOption participant in _allParticipants)
            {
                if (participant.ParticipantID == participantId)
                {
                    return participant;
                }
            }

            return null;
        }

        private static int ParseSelectedId(string raw)
        {
            int id;
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0 ? id : 0;
        }

        // ---------- live-calculation configuration ----------

        private string BuildConfigJson()
        {
            Dictionary<string, object> config = new Dictionary<string, object>();
            config["isEdit"] = IsEditMode;
            config["attendanceId"] = _attendanceId;
            config["selectedSessionId"] = ParseSelectedId(DdlSession.SelectedValue);
            config["selectedParticipantId"] = ParseSelectedId(DdlParticipant.SelectedValue);
            config["selectedStatus"] = DdlStatus.SelectedValue ?? string.Empty;
            config["goodThreshold"] = AttendanceCalculator.GoodStandingThreshold;
            config["monitorThreshold"] = AttendanceCalculator.MonitorThreshold;

            List<Dictionary<string, object>> sessions = new List<Dictionary<string, object>>();
            foreach (TrainingSession s in _allSessions)
            {
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["id"] = s.SessionID;
                item["code"] = s.SessionCode;
                item["title"] = s.CourseTitle;
                item["courseCode"] = s.CourseCode;
                item["venue"] = s.Venue;
                item["trainer"] = s.TrainerName;
                item["startDate"] = s.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                item["endDate"] = s.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                item["startTime"] = s.StartTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                item["endTime"] = s.EndTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                item["status"] = s.Status;
                sessions.Add(item);
            }

            config["sessions"] = sessions;

            List<Dictionary<string, object>> participants = new List<Dictionary<string, object>>();
            foreach (AttendanceParticipantOption p in _allParticipants)
            {
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["id"] = p.ParticipantID;
                item["sessionId"] = p.RegisteredSessionID;
                item["regNo"] = p.RegistrationNo;
                item["name"] = p.FullName;
                item["ic"] = p.ICNumber;
                item["type"] = p.ParticipantType;
                item["status"] = p.RegistrationStatus;
                item["sessionCode"] = p.RegisteredSessionCode;
                item["courseTitle"] = p.RegisteredCourseTitle;
                participants.Add(item);
            }

            config["participants"] = participants;

            List<Dictionary<string, object>> existing = new List<Dictionary<string, object>>();
            foreach (AttendanceRecord slice in _slices)
            {
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["attendanceId"] = slice.AttendanceID;
                item["participantId"] = slice.ParticipantID;
                item["sessionId"] = slice.SessionID;
                item["status"] = slice.AttendanceStatus;
                existing.Add(item);
            }

            config["existing"] = existing;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(config);
            return json.Replace("<", "\\u003c")
                .Replace(">", "\\u003e")
                .Replace("&", "\\u0026")
                .Replace("\u2028", "\\u2028")
                .Replace("\u2029", "\\u2029");
        }

        // ---------- custom validators (server side) ----------

        protected void CvDate_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime date;
            if (!DateTime.TryParseExact((args.Value ?? string.Empty).Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                args.IsValid = false;
                return;
            }

            TrainingSession session = FindSession(ParseSelectedId(DdlSession.SelectedValue));
            if (session == null)
            {
                // The missing or invalid session is reported by the session validators.
                args.IsValid = true;
                return;
            }

            string error;
            args.IsValid = AttendanceCalculator.IsValidAttendanceDate(date, session.StartDate, session.EndDate, out error);
        }

        protected void CvRemarks_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string status = DdlStatus.SelectedValue;
            string error;
            if (!AttendanceCalculator.IsValidStatus(status))
            {
                // Status is invalid or missing; the status validator reports it. Only length and characters are checked here.
                args.IsValid = AttendanceCalculator.IsValidRemarks(args.Value, AttendanceCalculator.StatusPresent, out error);
                return;
            }

            args.IsValid = AttendanceCalculator.IsValidRemarks(args.Value, status, out error);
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

            AttendanceRecord record;
            string error;
            if (!TryBuildRecord(out record, out error))
            {
                ShowFormError(error);
                return;
            }

            try
            {
                // Only this participant's other saved records count towards their rate.
                AttendanceSummary summary = new AttendanceSummary();
                foreach (AttendanceRecord slice in _slices)
                {
                    if (slice.ParticipantID == record.ParticipantID)
                    {
                        AttendanceCalculator.AddStatus(summary, slice.AttendanceStatus);
                    }
                }

                AttendanceCalculator.AddStatus(summary, record.AttendanceStatus);
                decimal rate = AttendanceCalculator.CalculateRate(summary.PresentCount, summary.AssessedCount);
                string standingText = summary.AssessedCount == 0
                    ? "not assessed yet"
                    : AttendanceCalculator.FormatPercent(rate) + " (" + AttendanceCalculator.GetStandingLabel(
                        AttendanceCalculator.GetStandingKey(summary.AssessedCount, rate)) + ")";

                if (IsEditMode)
                {
                    bool updated = _attendance.Update(record);
                    if (!updated)
                    {
                        Flash.Error(this, "That attendance record no longer exists. It may have been deleted by another staff member.");
                        Response.Redirect("~/Attendance.aspx", true);
                        return;
                    }

                    Flash.Success(this, "Attendance record for " + record.ParticipantFullName + " in " + record.SessionCode
                        + " on " + DateText(record.AttendanceDate) + " was updated to " + record.AttendanceStatus + ". "
                        + record.ParticipantFullName + "'s attendance rate is now " + standingText + ".");
                    Response.Redirect("~/AttendanceDetails.aspx?id=" + _attendanceId.ToString(CultureInfo.InvariantCulture), true);
                }
                else
                {
                    int newId = _attendance.Insert(record);
                    Flash.Success(this, "Attendance record for " + record.ParticipantFullName + " in " + record.SessionCode
                        + " on " + DateText(record.AttendanceDate) + " was saved as " + record.AttendanceStatus + ". "
                        + record.ParticipantFullName + "'s attendance rate is now " + standingText + ".");
                    Response.Redirect("~/AttendanceDetails.aspx?id=" + newId.ToString(CultureInfo.InvariantCulture), true);
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    ShowFormError("An attendance record already exists for this participant in the selected session. Open the existing record to update it instead.");
                }
                else
                {
                    ShowFormError("We could not save the attendance record: " + ex.Message);
                }
            }
        }

        /// <summary>Re-checks every rule on the server and builds the record to save.</summary>
        private bool TryBuildRecord(out AttendanceRecord record, out string error)
        {
            record = null;
            error = string.Empty;

            string status = DdlStatus.SelectedValue;
            if (!AttendanceCalculator.IsValidStatus(status))
            {
                error = "Choose a valid attendance status.";
                return false;
            }

            int sessionId;
            if (!int.TryParse(DdlSession.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sessionId) || sessionId <= 0)
            {
                error = "Choose a training session.";
                return false;
            }

            TrainingSession session = FindSession(sessionId);
            if (session == null)
            {
                error = "The selected training session no longer exists. Refresh the page and try again.";
                return false;
            }

            int participantId;
            if (!int.TryParse(DdlParticipant.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out participantId) || participantId <= 0)
            {
                error = "Choose a participant.";
                return false;
            }

            AttendanceParticipantOption participant = FindParticipant(participantId);
            if (participant == null)
            {
                error = "The selected participant no longer exists or their registration was cancelled. Refresh the page and try again.";
                return false;
            }

            if (string.Equals(participant.RegistrationStatus, DomainRules.StatusCancelled, StringComparison.OrdinalIgnoreCase))
            {
                error = "Cancelled registrations cannot have attendance recorded. Choose an active or waitlisted participant.";
                return false;
            }

            if (participant.RegisteredSessionID != sessionId)
            {
                error = participant.FullName + " is registered for session " + participant.RegisteredSessionCode + ", not " + session.SessionCode
                    + ". Choose the session the participant is registered for.";
                return false;
            }

            DateTime attendanceDate;
            if (!DateTime.TryParseExact(TbAttendanceDate.Text.Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out attendanceDate))
            {
                error = "Enter a valid attendance date in YYYY-MM-DD format.";
                return false;
            }

            string dateError;
            if (!AttendanceCalculator.IsValidAttendanceDate(attendanceDate, session.StartDate, session.EndDate, out dateError))
            {
                error = dateError;
                return false;
            }

            string remarks = AttendanceCalculator.NormalizeRemarks(TbRemarks.Text);
            string remarksError;
            if (!AttendanceCalculator.IsValidRemarks(remarks, status, out remarksError))
            {
                error = remarksError;
                return false;
            }

            int excludeAttendanceId = IsEditMode ? _attendanceId : 0;
            if (_attendance.ExistsForParticipantSession(participantId, sessionId, excludeAttendanceId))
            {
                error = "An attendance record already exists for " + participant.FullName + " in session " + session.SessionCode
                    + ". Open the existing record to update it instead of adding a duplicate.";
                return false;
            }

            record = new AttendanceRecord();
            record.AttendanceID = _attendanceId;
            record.ParticipantID = participantId;
            record.SessionID = sessionId;
            record.AttendanceDate = attendanceDate.Date;
            record.AttendanceStatus = status;
            record.Remarks = remarks;
            record.ParticipantFullName = participant.FullName;
            record.SessionCode = session.SessionCode;
            return true;
        }

        // ---------- helpers ----------

        private void ShowFormError(string message)
        {
            LitFormError.Text = message;
            PnlFormError.Visible = true;
        }

        private static string DateText(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) : "an unspecified date";
        }
    }
}
