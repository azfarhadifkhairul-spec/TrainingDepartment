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
    public partial class ParticipantForm : SecurePage
    {
        private readonly ParticipantRepository _participants = new ParticipantRepository();
        private readonly SessionRepository _sessions = new SessionRepository();

        private int _participantId;
        private Participant _existing;
        private List<TrainingSession> _allSessions = new List<TrainingSession>();
        private bool _loadSucceeded;

        protected string CancelUrl { get; private set; }

        private bool IsEditMode
        {
            get { return _participantId > 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            CancelUrl = "Participants.aspx";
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
                BindSessionsAndScript();
                _loadSucceeded = true;
            }
            catch (SqlException ex)
            {
                _loadSucceeded = false;
                ShowFormError("We could not load the participant form because the database is unavailable: " + ex.Message);
            }
        }

        // ---------- initialisation ----------

        private void InitializeForm()
        {
            int id;
            if (int.TryParse(Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0)
            {
                _participantId = id;
                _existing = _participants.GetById(id);
                if (_existing == null)
                {
                    Flash.Error(this, "That participant record could not be found. It may have been deleted.");
                    Response.Redirect("~/Participants.aspx", true);
                    return;
                }

                PopulateForm(_existing);
            }
            else
            {
                _participantId = 0;
                _existing = null;
                SetAddDefaults();
            }
        }

        private void RestoreModeFromPostback()
        {
            int id;
            int.TryParse(HfParticipantId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
            _participantId = id > 0 ? id : 0;

            if (_participantId > 0)
            {
                _existing = _participants.GetById(_participantId);
                if (_existing == null)
                {
                    Flash.Error(this, "That participant record no longer exists.");
                    Response.Redirect("~/Participants.aspx", true);
                    return;
                }
            }
        }

        private void SetAddDefaults()
        {
            TbFullName.Text = string.Empty;
            TbIC.Text = string.Empty;
            TbEmail.Text = string.Empty;
            TbPhone.Text = string.Empty;
            TbOrganisation.Text = string.Empty;
            TbRemarks.Text = string.Empty;
            TbRegistrationDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            DdlParticipantType.SelectedValue = DomainRules.TypeIndividual;
            DdlRegistrationStatus.SelectedValue = DomainRules.StatusActive;
            TbAmountPaid.Text = "0.00";
        }

        private void PopulateForm(Participant p)
        {
            TbFullName.Text = p.FullName;
            TbIC.Text = p.ICNumber;
            TbEmail.Text = p.Email;
            TbPhone.Text = p.Phone;
            TbOrganisation.Text = p.Organisation ?? string.Empty;
            DdlParticipantType.SelectedValue = p.ParticipantType;
            TbRegistrationDate.Text = p.RegistrationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            DdlRegistrationStatus.SelectedValue = p.RegistrationStatus;
            TbAmountPaid.Text = p.AmountPaid.ToString("0.00", CultureInfo.InvariantCulture);
            TbRemarks.Text = p.Remarks ?? string.Empty;
        }

        private void ConfigureModeTexts()
        {
            HfParticipantId.Value = _participantId.ToString(CultureInfo.InvariantCulture);
            TbRegistrationDate.Attributes["max"] = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (IsEditMode)
            {
                Page.Title = "Edit Participant";
                CancelUrl = "ParticipantDetails.aspx?id=" + _participantId.ToString(CultureInfo.InvariantCulture);
                LitCrumbCurrent.Text = "Edit record";
                LitFormTitle.Text = "Edit participant record";
                LitFormSubtitle.Text = "Update the participant's details, session, status or payment. The fee analysis recalculates before you save.";
                LocSaveText.Text = "Save changes";
                PnlEditBadge.Visible = true;
                LitEditRegNo.Text = _existing == null ? string.Empty : _existing.RegistrationNo;
            }
            else
            {
                Page.Title = "Register Participant";
                CancelUrl = "Participants.aspx";
                LitCrumbCurrent.Text = "Register participant";
                LitFormTitle.Text = "Register a participant";
                LitFormSubtitle.Text = "Add a trainee to an open session. Fees, discounts and payment status are calculated automatically.";
                LocSaveText.Text = "Save participant";
                PnlEditBadge.Visible = false;
                LitEditRegNo.Text = string.Empty;
            }
        }

        // ---------- sessions and live-calculation configuration ----------

        private void BindSessionsAndScript()
        {
            _allSessions = _sessions.GetAll();
            LitSessionJson.Text = BuildConfigJson();

            // On postbacks the DropDownList items and selected value are restored
            // from ViewState, so only bind the list on the first request.
            if (IsPostBack)
            {
                return;
            }

            DdlSession.Items.Clear();
            DdlSession.Items.Add(new ListItem("Select a training session", string.Empty));

            int currentSessionId = IsEditMode && _existing != null ? _existing.SessionID : 0;
            foreach (TrainingSession session in _allSessions)
            {
                if (session.IsOpenForRegistration || session.SessionID == currentSessionId)
                {
                    DdlSession.Items.Add(new ListItem(
                        BuildSessionOptionText(session),
                        session.SessionID.ToString(CultureInfo.InvariantCulture)));
                }
            }

            if (currentSessionId > 0)
            {
                string currentValue = currentSessionId.ToString(CultureInfo.InvariantCulture);
                if (DdlSession.Items.FindByValue(currentValue) != null)
                {
                    DdlSession.SelectedValue = currentValue;
                }
                return;
            }

            // Optional convenience link from the dashboard: ParticipantForm.aspx?sessionId=3
            int prefillSessionId;
            if (int.TryParse(Request.QueryString["sessionId"], NumberStyles.Integer, CultureInfo.InvariantCulture, out prefillSessionId)
                && prefillSessionId > 0)
            {
                ListItem match = DdlSession.Items.FindByValue(prefillSessionId.ToString(CultureInfo.InvariantCulture));
                if (match != null)
                {
                    DdlSession.SelectedValue = match.Value;
                }
            }
        }

        private static string BuildSessionOptionText(TrainingSession s)
        {
            StringBuilder text = new StringBuilder();
            text.Append(s.SessionCode);
            text.Append(" \u00B7 ");
            text.Append(s.CourseTitle);
            text.Append(" \u00B7 ");
            text.Append(s.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
            text.Append(" \u00B7 RM ");
            text.Append(s.Fee.ToString("N2", CultureInfo.InvariantCulture));
            text.Append(" \u00B7 ");
            text.Append(s.IsFull ? "Full" : s.SeatsLeft + (s.SeatsLeft == 1 ? " seat left" : " seats left"));

            if (!s.IsOpenForRegistration)
            {
                text.Append(" \u00B7 ");
                text.Append(s.Status == "Open" ? "Ended" : s.Status);
                text.Append(" (current)");
            }

            return text.ToString();
        }

        private string BuildConfigJson()
        {
            Dictionary<string, object> config = new Dictionary<string, object>();
            config["isEdit"] = IsEditMode;
            config["participantId"] = _participantId;
            config["earlyBirdRate"] = FeeCalculator.EarlyBirdRate;
            config["corporateRate"] = FeeCalculator.CorporateRate;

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
                item["fee"] = s.Fee;
                item["earlyBirdDeadline"] = s.EarlyBirdDeadline.HasValue
                    ? s.EarlyBirdDeadline.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : null;
                item["seatsLeft"] = s.SeatsLeft;
                item["capacity"] = s.Capacity;
                item["active"] = s.ActiveParticipants;
                item["status"] = s.Status;
                item["isOpen"] = s.IsOpenForRegistration;
                sessions.Add(item);
            }

            config["sessions"] = sessions;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(config);
            return json.Replace("<", "\\u003c")
                .Replace(">", "\\u003e")
                .Replace("&", "\\u0026")
                .Replace("\u2028", "\\u2028")
                .Replace("\u2029", "\\u2029");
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

        // ---------- custom validators (server side) ----------

        protected void CvIC_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string error;
            args.IsValid = DomainRules.IsValidIc(DomainRules.NormalizeIc(args.Value), out error);
        }

        protected void CvOrganisation_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string organisation = (args.Value ?? string.Empty).Trim();
            if (DdlParticipantType.SelectedValue == DomainRules.TypeCorporate && organisation.Length == 0)
            {
                args.IsValid = false;
                return;
            }

            string error;
            args.IsValid = DomainRules.IsValidOrganisation(organisation, out error);
        }

        protected void CvRegDate_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime registrationDate;
            if (!DateTime.TryParseExact((args.Value ?? string.Empty).Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out registrationDate))
            {
                args.IsValid = false;
                return;
            }

            if (registrationDate.Date > DateTime.Today)
            {
                args.IsValid = false;
                return;
            }

            int sessionId;
            if (int.TryParse(DdlSession.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sessionId))
            {
                TrainingSession session = FindSession(sessionId);
                if (session != null && registrationDate.Date > session.StartDate.Date)
                {
                    args.IsValid = false;
                    return;
                }
            }

            args.IsValid = true;
        }

        protected void CvAmountPaid_ServerValidate(object source, ServerValidateEventArgs args)
        {
            decimal amountPaid;
            if (!TryParseAmount(args.Value, out amountPaid) || amountPaid < 0m)
            {
                args.IsValid = false;
                return;
            }

            FeeQuote quote;
            if (!TryCalculateQuote(amountPaid, out quote))
            {
                // Missing session or date is reported by the other validators.
                args.IsValid = true;
                return;
            }

            args.IsValid = amountPaid <= quote.NetFee;
        }

        private bool TryCalculateQuote(decimal amountPaid, out FeeQuote quote)
        {
            quote = null;

            int sessionId;
            if (!int.TryParse(DdlSession.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sessionId) || sessionId <= 0)
            {
                return false;
            }

            TrainingSession session = FindSession(sessionId);
            if (session == null)
            {
                return false;
            }

            DateTime registrationDate;
            if (!DateTime.TryParseExact(TbRegistrationDate.Text.Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out registrationDate))
            {
                return false;
            }

            string participantType = DdlParticipantType.SelectedValue;
            if (!DomainRules.IsValidParticipantType(participantType))
            {
                return false;
            }

            quote = FeeCalculator.Calculate(session.Fee, registrationDate, participantType,
                TbOrganisation.Text.Trim(), session.EarlyBirdDeadline, amountPaid);
            return true;
        }

        private static bool TryParseAmount(string raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            if (!decimal.TryParse(raw.Trim(), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
                    CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            return decimal.Round(value, 2) == value;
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

            Participant participant;
            string error;
            if (!TryBuildParticipant(out participant, out error))
            {
                ShowFormError(error);
                return;
            }

            try
            {
                if (IsEditMode)
                {
                    bool updated = _participants.Update(participant);
                    if (!updated)
                    {
                        Flash.Error(this, "That participant record no longer exists. It may have been deleted by another staff member.");
                        Response.Redirect("~/Participants.aspx", true);
                        return;
                    }

                    Flash.Success(this, "Participant " + _existing.RegistrationNo + " (" + participant.FullName + ") was updated. Net fee "
                        + Money(participant.NetFee) + ", outstanding balance " + Money(participant.OutstandingBalance)
                        + " (" + participant.PaymentStatus + ").");
                    Response.Redirect("~/ParticipantDetails.aspx?id=" + _participantId.ToString(CultureInfo.InvariantCulture), true);
                }
                else
                {
                    int newId = _participants.Insert(participant);
                    Flash.Success(this, "Participant " + participant.RegistrationNo + " (" + participant.FullName + ") was registered successfully. Net fee "
                        + Money(participant.NetFee) + ", outstanding balance " + Money(participant.OutstandingBalance)
                        + " (" + participant.PaymentStatus + ").");
                    Response.Redirect("~/ParticipantDetails.aspx?id=" + newId.ToString(CultureInfo.InvariantCulture), true);
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    ShowFormError("This participant (same IC number) is already registered for the selected session. Open the existing record to update it instead.");
                }
                else
                {
                    ShowFormError("We could not save the participant record: " + ex.Message);
                }
            }
        }

        /// <summary>Re-checks every rule on the server and builds the participant to save.</summary>
        private bool TryBuildParticipant(out Participant participant, out string error)
        {
            participant = null;
            error = string.Empty;

            string fullName = DomainRules.CleanName(TbFullName.Text);
            string icNumber = DomainRules.NormalizeIc(TbIC.Text);
            string email = TbEmail.Text.Trim();
            string phone = DomainRules.NormalizePhone(TbPhone.Text);
            string organisation = DomainRules.CleanName(TbOrganisation.Text);
            string participantType = DdlParticipantType.SelectedValue;
            string registrationStatus = DdlRegistrationStatus.SelectedValue;
            string remarks = TbRemarks.Text.Trim();

            if (!DomainRules.IsValidFullName(fullName, out error)) { return false; }
            if (!DomainRules.IsValidIc(icNumber, out error)) { return false; }
            if (!DomainRules.IsValidEmail(email, out error)) { return false; }
            if (!DomainRules.IsValidPhone(phone, out error)) { return false; }
            if (!DomainRules.IsValidOrganisation(organisation, out error)) { return false; }

            if (!DomainRules.IsValidParticipantType(participantType))
            {
                error = "Choose a valid participant type.";
                return false;
            }

            if (!DomainRules.IsValidRegistrationStatus(registrationStatus))
            {
                error = "Choose a valid registration status.";
                return false;
            }

            if (participantType == DomainRules.TypeCorporate && organisation.Length == 0)
            {
                error = "Organisation is required for Corporate participants.";
                return false;
            }

            if (remarks.Length > 300)
            {
                error = "Remarks must be 300 characters or fewer.";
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

            bool keepingExistingSession = IsEditMode && _existing != null && _existing.SessionID == sessionId;
            if (!keepingExistingSession && !session.IsOpenForRegistration)
            {
                error = "The session " + session.SessionCode + " is no longer open for registration. Choose an open session, or keep the participant's original session unchanged.";
                return false;
            }

            DateTime registrationDate;
            if (!DateTime.TryParseExact(TbRegistrationDate.Text.Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out registrationDate))
            {
                error = "Enter a valid registration date in YYYY-MM-DD format.";
                return false;
            }

            if (registrationDate.Date > DateTime.Today)
            {
                error = "Registration date cannot be in the future.";
                return false;
            }

            if (registrationDate.Date > session.StartDate.Date)
            {
                error = "Registration date cannot be after the session starts on "
                    + session.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) + ".";
                return false;
            }

            decimal amountPaid;
            if (!TryParseAmount(TbAmountPaid.Text, out amountPaid) || amountPaid < 0m)
            {
                error = "Enter amount paid as a number with up to two decimal places, for example 500 or 500.50.";
                return false;
            }

            FeeQuote quote = FeeCalculator.Calculate(session.Fee, registrationDate, participantType,
                organisation, session.EarlyBirdDeadline, amountPaid);

            if (amountPaid > quote.NetFee)
            {
                error = "Amount paid (" + Money(amountPaid) + ") cannot be more than the net payable fee ("
                    + Money(quote.NetFee) + "). Reduce the amount paid or change the session, registration date or participant type.";
                return false;
            }

            int excludeParticipantId = IsEditMode ? _participantId : 0;

            if (_participants.ExistsForSession(sessionId, icNumber, excludeParticipantId))
            {
                error = "A participant with IC number " + icNumber + " is already registered for " + session.SessionCode
                    + ". Open the existing record to update it instead of adding a duplicate.";
                return false;
            }

            if (registrationStatus == DomainRules.StatusActive)
            {
                int activeSeats = _sessions.CountActiveParticipants(sessionId, excludeParticipantId);
                if (activeSeats >= session.Capacity)
                {
                    error = "Session " + session.SessionCode + " is full (" + session.Capacity.ToString(CultureInfo.InvariantCulture)
                        + " of " + session.Capacity.ToString(CultureInfo.InvariantCulture)
                        + " active seats taken). Choose Waitlisted to hold the registration, or pick another open session.";
                    return false;
                }
            }

            participant = new Participant();
            participant.ParticipantID = _participantId;
            participant.RegistrationNo = IsEditMode && _existing != null ? _existing.RegistrationNo : string.Empty;
            participant.FullName = fullName;
            participant.ICNumber = icNumber;
            participant.Email = email;
            participant.Phone = phone;
            participant.Organisation = organisation;
            participant.ParticipantType = participantType;
            participant.SessionID = sessionId;
            participant.RegistrationDate = registrationDate.Date;
            participant.BaseFee = quote.BaseFee;
            participant.EarlyBirdDiscount = quote.EarlyBirdDiscount;
            participant.CorporateDiscount = quote.CorporateDiscount;
            participant.NetFee = quote.NetFee;
            participant.AmountPaid = quote.AmountPaid;
            participant.OutstandingBalance = quote.OutstandingBalance;
            participant.PaymentStatus = quote.PaymentStatus;
            participant.RegistrationStatus = registrationStatus;
            participant.Remarks = remarks;
            return true;
        }

        // ---------- helpers ----------

        private void ShowFormError(string message)
        {
            LitFormError.Text = message;
            PnlFormError.Visible = true;
        }

        private static string Money(decimal value)
        {
            return "RM " + value.ToString("N2", CultureInfo.InvariantCulture);
        }
    }
}
