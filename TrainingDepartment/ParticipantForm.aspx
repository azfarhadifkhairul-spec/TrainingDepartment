<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ParticipantForm.aspx.cs" Inherits="TrainingDepartment.ParticipantForm" Title="Register Participant" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="crumbs" aria-label="Breadcrumb">
        <a href="<%= ResolveUrl("~/Participants.aspx") %>">Participant records</a>
        <i class="bi bi-chevron-right"></i>
        <span><asp:Literal ID="LitCrumbCurrent" runat="server" Mode="Encode" /></span>
    </nav>

    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Participant Record Management</span>
            <h1><asp:Literal ID="LitFormTitle" runat="server" Mode="Encode" /></h1>
            <p><asp:Literal ID="LitFormSubtitle" runat="server" Mode="Encode" /></p>
        </div>
        <div class="head-actions">
            <asp:Panel ID="PnlEditBadge" runat="server" Visible="false" CssClass="reg-badge">
                <i class="bi bi-person-vcard"></i> Registration no. <strong><asp:Literal ID="LitEditRegNo" runat="server" Mode="Encode" /></strong>
            </asp:Panel>
        </div>
    </div>

    <asp:Panel ID="PnlFormError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitFormError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:ValidationSummary ID="VsForm" runat="server" ValidationGroup="ParticipantForm" CssClass="validation-summary"
        HeaderText="Please fix the following before saving:" DisplayMode="BulletList" />

    <div class="row g-4">
        <div class="col-xl-8">
            <section class="panel form-panel">
                <div class="panel-header">
                    <div class="panel-heading-with-icon">
                        <span class="section-icon"><i class="bi bi-person-vcard"></i></span>
                        <div>
                            <h2 class="panel-title">Participant details</h2>
                            <p class="panel-subtitle">Identity and contact information for the trainee.</p>
                        </div>
                    </div>
                </div>
                <div class="panel-body">
                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbFullName.ClientID %>">Full name <span class="req">*</span></label>
                            <asp:TextBox ID="TbFullName" runat="server" CssClass="form-control" MaxLength="100" placeholder="e.g. Aisyah Nur binti Rahman" autocomplete="name" />
                            <asp:RequiredFieldValidator ID="RfvFullName" runat="server" ControlToValidate="TbFullName" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Full name is required." />
                            <asp:RegularExpressionValidator ID="RevFullName" runat="server" ControlToValidate="TbFullName" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^[A-Za-z][A-Za-z .,'()/&amp;-]{2,99}$"
                                ErrorMessage="Full name must be 3-100 characters and use letters, spaces or . ' - / ( ) &amp; only." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbIC.ClientID %>">IC / MyKad number <span class="req">*</span></label>
                            <asp:TextBox ID="TbIC" runat="server" CssClass="form-control" MaxLength="14" placeholder="e.g. 020414-10-1022" inputmode="numeric" autocomplete="off" />
                            <asp:RequiredFieldValidator ID="RfvIC" runat="server" ControlToValidate="TbIC" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="IC number is required." />
                            <asp:RegularExpressionValidator ID="RevIC" runat="server" ControlToValidate="TbIC" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^[0-9]{6}-?[0-9]{2}-?[0-9]{4}$"
                                ErrorMessage="IC number must use the format YYMMDD-SS-GGGG, e.g. 020414-10-1022." />
                            <asp:CustomValidator ID="CvIC" runat="server" ControlToValidate="TbIC" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateIcNumber" OnServerValidate="CvIC_ServerValidate"
                                ErrorMessage="IC number must contain a valid date of birth and a state code from 01 to 16." />
                            <p class="field-hint">Format YYMMDD-SS-GGGG. Hyphens are added for you as you type.</p>
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbEmail.ClientID %>">Email address <span class="req">*</span></label>
                            <asp:TextBox ID="TbEmail" runat="server" CssClass="form-control" MaxLength="120" placeholder="e.g. name@example.com" inputmode="email" autocomplete="email" spellcheck="false" />
                            <asp:RequiredFieldValidator ID="RfvEmail" runat="server" ControlToValidate="TbEmail" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Email address is required." />
                            <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TbEmail" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$"
                                ErrorMessage="Enter a valid email address, for example name@example.com." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbPhone.ClientID %>">Phone number <span class="req">*</span></label>
                            <asp:TextBox ID="TbPhone" runat="server" CssClass="form-control" MaxLength="14" placeholder="e.g. 012-3456789" inputmode="tel" autocomplete="tel" />
                            <asp:RequiredFieldValidator ID="RfvPhone" runat="server" ControlToValidate="TbPhone" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Phone number is required." />
                            <asp:RegularExpressionValidator ID="RevPhone" runat="server" ControlToValidate="TbPhone" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^01[0-9]-?[0-9]{7,8}$"
                                ErrorMessage="Enter a Malaysian mobile number such as 012-3456789 or 011-22334455." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= DdlParticipantType.ClientID %>">Participant type <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlParticipantType" runat="server" CssClass="form-select">
                                <asp:ListItem Text="Select participant type" Value="" />
                                <asp:ListItem Text="Individual" Value="Individual" />
                                <asp:ListItem Text="Corporate" Value="Corporate" />
                                <asp:ListItem Text="Government" Value="Government" />
                                <asp:ListItem Text="Student" Value="Student" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvParticipantType" runat="server" ControlToValidate="DdlParticipantType" InitialValue=""
                                ValidationGroup="ParticipantForm" CssClass="field-error" Display="Dynamic" ErrorMessage="Choose a participant type." />
                            <p class="field-hint">Corporate participants with an organisation receive a 5% discount.</p>
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbOrganisation.ClientID %>">Organisation / company <span class="optional">Optional</span></label>
                            <asp:TextBox ID="TbOrganisation" runat="server" CssClass="form-control" MaxLength="100" placeholder="e.g. TechNova Solutions Sdn Bhd" autocomplete="organization" />
                            <asp:CustomValidator ID="CvOrganisation" runat="server" ControlToValidate="TbOrganisation" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ValidateEmptyText="true" ClientValidationFunction="validateOrganisation"
                                OnServerValidate="CvOrganisation_ServerValidate"
                                ErrorMessage="Organisation is required for Corporate participants and must be 2-100 valid characters." />
                            <p class="field-hint">Required when the participant type is Corporate.</p>
                        </div>
                    </div>
                </div>
            </section>

            <section class="panel form-panel mt-4">
                <div class="panel-header">
                    <div class="panel-heading-with-icon">
                        <span class="section-icon"><i class="bi bi-calendar2-check"></i></span>
                        <div>
                            <h2 class="panel-title">Session &amp; registration</h2>
                            <p class="panel-subtitle">Choose where the participant is placed and how much has been paid.</p>
                        </div>
                    </div>
                </div>
                <div class="panel-body">
                    <div class="row g-3">
                        <div class="col-12">
                            <label class="form-label" for="<%= DdlSession.ClientID %>">Training session <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlSession" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvSession" runat="server" ControlToValidate="DdlSession" InitialValue=""
                                ValidationGroup="ParticipantForm" CssClass="field-error" Display="Dynamic" ErrorMessage="Choose a training session." />

                            <div id="sessionInfo" class="session-info d-none" aria-live="polite">
                                <div class="session-info-top">
                                    <span class="code-chip" id="sessionInfoCode"></span>
                                    <span class="seats-chip seats-ok" id="sessionInfoSeats"></span>
                                </div>
                                <strong id="sessionInfoTitle"></strong>
                                <p><i class="bi bi-calendar-event"></i> <span id="sessionInfoDate"></span> &middot; <span id="sessionInfoTime"></span></p>
                                <p><i class="bi bi-geo-alt"></i> <span id="sessionInfoVenue"></span> &middot; <span id="sessionInfoTrainer"></span></p>
                                <p class="session-info-eb"><i class="bi bi-lightning-charge-fill"></i> <span id="sessionInfoEarlyBird"></span></p>
                            </div>
                            <p id="sessionEmptyNote" class="field-hint">Pick a session to see its schedule, venue, fee, seats and early-bird deadline.</p>
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TbRegistrationDate.ClientID %>">Registration date <span class="req">*</span></label>
                            <asp:TextBox ID="TbRegistrationDate" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:RequiredFieldValidator ID="RfvRegDate" runat="server" ControlToValidate="TbRegistrationDate" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Registration date is required." />
                            <asp:CustomValidator ID="CvRegDate" runat="server" ControlToValidate="TbRegistrationDate" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateRegistrationDate" OnServerValidate="CvRegDate_ServerValidate"
                                ErrorMessage="Registration date cannot be in the future or after the session starts." />
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= DdlRegistrationStatus.ClientID %>">Registration status <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlRegistrationStatus" runat="server" CssClass="form-select">
                                <asp:ListItem Text="Select status" Value="" />
                                <asp:ListItem Text="Active" Value="Active" />
                                <asp:ListItem Text="Waitlisted" Value="Waitlisted" />
                                <asp:ListItem Text="Cancelled" Value="Cancelled" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvRegStatus" runat="server" ControlToValidate="DdlRegistrationStatus" InitialValue=""
                                ValidationGroup="ParticipantForm" CssClass="field-error" Display="Dynamic" ErrorMessage="Choose a registration status." />
                            <p class="field-hint">Active reserves a seat while capacity is available.</p>
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TbAmountPaid.ClientID %>">Amount paid <span class="req">*</span></label>
                            <div class="input-group money-input">
                                <span class="input-group-text">RM</span>
                                <asp:TextBox ID="TbAmountPaid" runat="server" CssClass="form-control" MaxLength="10" placeholder="0.00" inputmode="decimal" autocomplete="off" />
                            </div>
                            <asp:RequiredFieldValidator ID="RfvAmountPaid" runat="server" ControlToValidate="TbAmountPaid" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Amount paid is required. Enter 0 if no payment has been received." />
                            <asp:RegularExpressionValidator ID="RevAmountPaid" runat="server" ControlToValidate="TbAmountPaid" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^[0-9]{1,7}(\.[0-9]{1,2})?$"
                                ErrorMessage="Enter amount paid as a number with up to two decimal places, e.g. 500 or 500.50." />
                            <asp:CustomValidator ID="CvAmountPaid" runat="server" ControlToValidate="TbAmountPaid" ValidationGroup="ParticipantForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateAmountPaid" OnServerValidate="CvAmountPaid_ServerValidate"
                                ErrorMessage="Amount paid must be between RM 0.00 and the net payable fee." />
                            <p class="field-hint">Enter 0 if no payment has been received yet.</p>
                        </div>

                        <div class="col-12">
                            <label class="form-label" for="<%= TbRemarks.ClientID %>">Remarks <span class="optional">Optional</span></label>
                            <asp:TextBox ID="TbRemarks" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="300"
                                placeholder="Any useful note about this registration, e.g. waiting list reason or payment arrangement." />
                            <p class="field-hint">Up to 300 characters. Do not record sensitive payment card details here.</p>
                        </div>
                    </div>
                </div>
            </section>
        </div>

        <div class="col-xl-4">
            <aside class="quote-column">
                <section class="panel quote-card">
                    <div class="quote-head">
                        <div class="panel-heading-with-icon">
                            <span class="section-icon section-icon-light"><i class="bi bi-calculator"></i></span>
                            <div>
                                <h2 class="panel-title">Fee &amp; payment analysis</h2>
                                <p class="panel-subtitle">Calculated live as you edit.</p>
                            </div>
                        </div>
                        <span class="live-chip"><span class="live-dot"></span> Live</span>
                    </div>
                    <div class="quote-body">
                        <p class="quote-session" id="quoteSessionName">Select a session to see the fee.</p>

                        <div class="quote-row">
                            <span>Base training fee</span>
                            <strong id="quoteBase">RM 0.00</strong>
                        </div>
                        <div class="quote-row quote-row-discount">
                            <span>
                                Early-bird discount <em>(10%)</em>
                                <small id="quoteEarlyNote">Choose a session and registration date</small>
                            </span>
                            <strong id="quoteEarly">&minus; RM 0.00</strong>
                        </div>
                        <div class="quote-row quote-row-discount">
                            <span>
                                Corporate discount <em>(5%)</em>
                                <small id="quoteCorporateNote">Corporate participant with an organisation</small>
                            </span>
                            <strong id="quoteCorporate">&minus; RM 0.00</strong>
                        </div>

                        <div class="quote-divider"></div>

                        <div class="quote-row quote-row-net">
                            <span>Net payable fee</span>
                            <strong id="quoteNet">RM 0.00</strong>
                        </div>
                        <div class="quote-row">
                            <span>Amount paid</span>
                            <strong id="quotePaid">RM 0.00</strong>
                        </div>
                        <div class="quote-row quote-row-due">
                            <span>Outstanding balance</span>
                            <strong id="quoteOutstanding">RM 0.00</strong>
                        </div>

                        <div class="quote-status-row">
                            <span>Payment status</span>
                            <span class="badge-soft badge-muted" id="quotePayBadge">Unpaid</span>
                        </div>
                        <div class="quote-progress">
                            <div class="quote-progress-track"><span id="quoteProgressBar" style="width: 0%"></span></div>
                            <small id="quoteProgressText">0% of net fee paid</small>
                        </div>

                        <div class="quote-rule">
                            <i class="bi bi-lightbulb-fill"></i>
                            <div>
                                <strong>How this is calculated</strong>
                                <p>Net fee = session fee &minus; early-bird 10% (registered on or before the deadline) &minus; corporate 5% (Corporate participant with an organisation). Outstanding = net fee &minus; amount paid.</p>
                            </div>
                        </div>

                        <div class="quote-actions">
                            <asp:LinkButton ID="BtnSave" runat="server" CssClass="btn btn-brand btn-lg w-100" ValidationGroup="ParticipantForm" OnClick="BtnSave_Click">
                                <i class="bi bi-check2-circle"></i> <asp:Localize ID="LocSaveText" runat="server" Text="Save participant" />
                            </asp:LinkButton>
                            <a class="btn btn-outline-brand w-100" href="<%: CancelUrl %>">Cancel</a>
                        </div>
                        <p class="quote-footnote"><i class="bi bi-shield-check"></i> All fields are validated again on the server before the record is saved.</p>
                    </div>
                </section>
            </aside>
        </div>
    </div>

    <asp:HiddenField ID="HfParticipantId" runat="server" />
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script>
        window.PARTICIPANT_FORM_CONFIG = <asp:Literal ID="LitSessionJson" runat="server" />;
    </script>
    <script src="<%= ResolveUrl("~/Scripts/participant-form.js") %>"></script>
</asp:Content>
