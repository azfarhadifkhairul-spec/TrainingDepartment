<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="SessionForm.aspx.cs" Inherits="TrainingDepartment.SessionForm" Title="Add Session" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="crumbs" aria-label="Breadcrumb">
        <a href="<%= ResolveUrl("~/Sessions.aspx") %>">Training sessions</a>
        <i class="bi bi-chevron-right"></i>
        <span><asp:Literal ID="LitCrumbCurrent" runat="server" Mode="Encode" /></span>
    </nav>

    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Training Session Management</span>
            <h1><asp:Literal ID="LitFormTitle" runat="server" Mode="Encode" /></h1>
            <p><asp:Literal ID="LitFormSubtitle" runat="server" Mode="Encode" /></p>
        </div>
        <div class="head-actions">
            <asp:Panel ID="PnlEditBadge" runat="server" Visible="false" CssClass="reg-badge">
                <i class="bi bi-calendar2-week"></i> Session code <strong><asp:Literal ID="LitEditCode" runat="server" Mode="Encode" /></strong>
            </asp:Panel>
        </div>
    </div>

    <asp:Panel ID="PnlFormError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitFormError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:ValidationSummary ID="VsSession" runat="server" ValidationGroup="SessionForm" CssClass="validation-summary"
        HeaderText="Please fix the following before saving:" DisplayMode="BulletList" />

    <div class="row g-4">
        <div class="col-xl-8">
            <section class="panel form-panel">
                <div class="panel-header">
                    <div class="panel-heading-with-icon">
                        <span class="section-icon"><i class="bi bi-calendar2-week"></i></span>
                        <div>
                            <h2 class="panel-title">Session details</h2>
                            <p class="panel-subtitle">Which course runs, who delivers it, where it is held and whether it is open.</p>
                        </div>
                    </div>
                </div>
                <div class="panel-body">
                    <div class="row g-3">
                        <div class="col-md-5">
                            <label class="form-label" for="<%= TbSessionCode.ClientID %>">Session code <span class="req">*</span></label>
                            <asp:TextBox ID="TbSessionCode" runat="server" CssClass="form-control" MaxLength="6" placeholder="e.g. TS-008" autocomplete="off" spellcheck="false" />
                            <asp:RequiredFieldValidator ID="RfvSessionCode" runat="server" ControlToValidate="TbSessionCode" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Session code is required." />
                            <asp:RegularExpressionValidator ID="RevSessionCode" runat="server" ControlToValidate="TbSessionCode" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^\s*[Tt][Ss]-[0-9]{3}\s*$"
                                ErrorMessage="Session code must use the format TS-###, for example TS-008." />
                            <asp:CustomValidator ID="CvSessionCode" runat="server" ControlToValidate="TbSessionCode" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" OnServerValidate="CvSessionCode_ServerValidate"
                                ErrorMessage="That session code is already used by another session. Choose a different code." />
                            <p class="field-hint">Format TS-###. The next free code is filled in for you when adding a session.</p>
                        </div>

                        <div class="col-md-7">
                            <label class="form-label" for="<%= DdlCourse.ClientID %>">Training course <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlCourse" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvCourse" runat="server" ControlToValidate="DdlCourse" InitialValue=""
                                ValidationGroup="SessionForm" CssClass="field-error" Display="Dynamic" ErrorMessage="Choose the training course for this session." />
                            <p class="field-hint">Courses are owned by Training Course Management. A session always belongs to one course.</p>
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbTrainerName.ClientID %>">Trainer name <span class="req">*</span></label>
                            <asp:TextBox ID="TbTrainerName" runat="server" CssClass="form-control" MaxLength="100" placeholder="e.g. Dr. Farah Nabila" autocomplete="off" />
                            <asp:RequiredFieldValidator ID="RfvTrainer" runat="server" ControlToValidate="TbTrainerName" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Trainer name is required." />
                            <asp:RegularExpressionValidator ID="RevTrainer" runat="server" ControlToValidate="TbTrainerName" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^\s*[A-Za-z][A-Za-z .,'()/&amp;\-]{2,99}\s*$"
                                ErrorMessage="Trainer name must be 3-100 characters using letters, spaces or . ' - / ( ) &amp; only." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbVenue.ClientID %>">Venue <span class="req">*</span></label>
                            <asp:TextBox ID="TbVenue" runat="server" CssClass="form-control" MaxLength="100" placeholder="e.g. Dewan Melati" autocomplete="off" />
                            <asp:RequiredFieldValidator ID="RfvVenue" runat="server" ControlToValidate="TbVenue" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Venue is required." />
                            <asp:RegularExpressionValidator ID="RevVenue" runat="server" ControlToValidate="TbVenue" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^\s*[A-Za-z0-9][A-Za-z0-9 .,'()/&amp;\-]{1,99}\s*$"
                                ErrorMessage="Venue must be 2-100 characters using letters, numbers, spaces or . ' - / ( ) &amp; only." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= DdlStatus.ClientID %>">Session status <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlStatus" runat="server" CssClass="form-select">
                                <asp:ListItem Text="Select status" Value="" />
                                <asp:ListItem Text="Open - accepting registrations" Value="Open" />
                                <asp:ListItem Text="Closed - not accepting registrations" Value="Closed" />
                                <asp:ListItem Text="Completed - finished and archived" Value="Completed" />
                                <asp:ListItem Text="Cancelled - will not run" Value="Cancelled" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvStatus" runat="server" ControlToValidate="DdlStatus" InitialValue=""
                                ValidationGroup="SessionForm" CssClass="field-error" Display="Dynamic" ErrorMessage="Choose a session status." />
                            <p class="field-hint">Only Open sessions that have not ended can receive new participants.</p>
                        </div>
                    </div>
                </div>
            </section>

            <section class="panel form-panel mt-4">
                <div class="panel-header">
                    <div class="panel-heading-with-icon">
                        <span class="section-icon"><i class="bi bi-clock-history"></i></span>
                        <div>
                            <h2 class="panel-title">Schedule, capacity &amp; fee</h2>
                            <p class="panel-subtitle">Dates, times, seats and pricing. Capacity drives the fill-rate calculation.</p>
                        </div>
                    </div>
                </div>
                <div class="panel-body">
                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbStartDate.ClientID %>">Start date <span class="req">*</span></label>
                            <asp:TextBox ID="TbStartDate" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:RequiredFieldValidator ID="RfvStartDate" runat="server" ControlToValidate="TbStartDate" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Start date is required." />
                            <asp:CustomValidator ID="CvStartDate" runat="server" ControlToValidate="TbStartDate" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateSessionStartDate" OnServerValidate="CvStartDate_ServerValidate"
                                ErrorMessage="A new session cannot start in the past. Choose today or a later date." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbEndDate.ClientID %>">End date <span class="req">*</span></label>
                            <asp:TextBox ID="TbEndDate" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:RequiredFieldValidator ID="RfvEndDate" runat="server" ControlToValidate="TbEndDate" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="End date is required." />
                            <asp:CustomValidator ID="CvEndDate" runat="server" ControlToValidate="TbEndDate" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateSessionEndDate" OnServerValidate="CvEndDate_ServerValidate"
                                ErrorMessage="End date must be on or after the start date." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbStartTime.ClientID %>">Start time <span class="req">*</span></label>
                            <asp:TextBox ID="TbStartTime" runat="server" CssClass="form-control" TextMode="Time" />
                            <asp:RequiredFieldValidator ID="RfvStartTime" runat="server" ControlToValidate="TbStartTime" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Start time is required." />
                            <asp:CustomValidator ID="CvStartTime" runat="server" ControlToValidate="TbStartTime" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateSessionStartTime" OnServerValidate="CvStartTime_ServerValidate"
                                ErrorMessage="Enter a valid start time." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbEndTime.ClientID %>">End time <span class="req">*</span></label>
                            <asp:TextBox ID="TbEndTime" runat="server" CssClass="form-control" TextMode="Time" />
                            <asp:RequiredFieldValidator ID="RfvEndTime" runat="server" ControlToValidate="TbEndTime" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="End time is required." />
                            <asp:CustomValidator ID="CvEndTime" runat="server" ControlToValidate="TbEndTime" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateSessionEndTime" OnServerValidate="CvEndTime_ServerValidate"
                                ErrorMessage="For a same-day session, end time must be later than the start time. Multi-day sessions may end at any valid time." />
                            <p class="field-hint">For multi-day sessions the end time may be earlier than the start time.</p>
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TbCapacity.ClientID %>">Capacity (seats) <span class="req">*</span></label>
                            <asp:TextBox ID="TbCapacity" runat="server" CssClass="form-control" MaxLength="3" placeholder="e.g. 20" inputmode="numeric" autocomplete="off" />
                            <asp:RequiredFieldValidator ID="RfvCapacity" runat="server" ControlToValidate="TbCapacity" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Capacity is required." />
                            <asp:RegularExpressionValidator ID="RevCapacity" runat="server" ControlToValidate="TbCapacity" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^[0-9]{1,3}$"
                                ErrorMessage="Capacity must be a whole number between 1 and 500." />
                            <asp:CustomValidator ID="CvCapacity" runat="server" ControlToValidate="TbCapacity" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateSessionCapacity" OnServerValidate="CvCapacity_ServerValidate"
                                ErrorMessage="Capacity must be between 1 and 500 and cannot be lower than the active participants already registered for this session." />
                            <p class="field-hint">1-500 seats. On edit it cannot drop below the current active participants.</p>
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TbFee.ClientID %>">Session fee <span class="req">*</span></label>
                            <div class="input-group money-input">
                                <span class="input-group-text">RM</span>
                                <asp:TextBox ID="TbFee" runat="server" CssClass="form-control" MaxLength="8" placeholder="0.00" inputmode="decimal" autocomplete="off" />
                            </div>
                            <asp:RequiredFieldValidator ID="RfvFee" runat="server" ControlToValidate="TbFee" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Session fee is required. Enter 0 for a free session." />
                            <asp:RegularExpressionValidator ID="RevFee" runat="server" ControlToValidate="TbFee" ValidationGroup="SessionForm"
                                CssClass="field-error" Display="Dynamic" ValidationExpression="^[0-9]{1,5}(\.[0-9]{1,2})?$"
                                ErrorMessage="Enter the fee as a number from 0.00 to 99999.99 with up to two decimal places." />
                            <p class="field-hint">Used as the base fee when participants register for this session.</p>
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TbEarlyBird.ClientID %>">Early-bird deadline <span class="optional">Optional</span></label>
                            <asp:TextBox ID="TbEarlyBird" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:CustomValidator ID="CvEarlyBird" runat="server" ControlToValidate="TbEarlyBird" ValidationGroup="SessionForm" ValidateEmptyText="true"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateSessionEarlyBird" OnServerValidate="CvEarlyBird_ServerValidate"
                                ErrorMessage="Early-bird deadline must be a valid date on or before the session start date." />
                            <p class="field-hint">Leave blank if the session has no early-bird discount window.</p>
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
                            <span class="section-icon section-icon-light"><i class="bi bi-speedometer2"></i></span>
                            <div>
                                <h2 class="panel-title">Fill rate analysis</h2>
                                <p class="panel-subtitle">Calculated live as you edit.</p>
                            </div>
                        </div>
                        <span class="live-chip"><span class="live-dot"></span> Live</span>
                    </div>
                    <div class="quote-body">
                        <p class="quote-session" id="fillSessionName">Fill in the session details to preview the fill rate.</p>

                        <div class="quote-row">
                            <span>Active participants <small>Registration status = Active only</small></span>
                            <strong id="fillActive">0</strong>
                        </div>
                        <div class="quote-row">
                            <span>Session capacity <small>Whole number from 1 to 500</small></span>
                            <strong id="fillCapacity">0</strong>
                        </div>
                        <div class="quote-row">
                            <span>Seats remaining <small id="fillSeatsNote">Enter a capacity to see seats left</small></span>
                            <strong id="fillSeats">0</strong>
                        </div>

                        <div class="quote-divider"></div>

                        <div class="quote-row quote-row-net">
                            <span>Fill rate <small id="fillFormulaText">Fill rate = 0 &divide; 0 &times; 100</small></span>
                            <strong id="fillRate">0.0%</strong>
                        </div>

                        <div class="quote-status-row">
                            <span>Utilisation band</span>
                            <span class="fr-badge band-empty" id="fillBandBadge">Empty</span>
                        </div>
                        <div class="quote-progress">
                            <div class="quote-progress-track"><span id="fillBar" class="fr-fill band-empty" style="width: 0%"></span></div>
                            <small id="fillBarText">0.0% filled</small>
                        </div>

                        <div class="quote-rule">
                            <i class="bi bi-lightbulb-fill"></i>
                            <div>
                                <strong>How fill rate is calculated</strong>
                                <p>Fill rate = active participants &divide; capacity &times; 100, rounded to one decimal place. Seats remaining = capacity &minus; active participants (never below zero).</p>
                            </div>
                        </div>

                        <p class="fill-scenario" id="fillScenario" aria-live="polite">No active participants yet, so the session is empty (0.0% filled).</p>
                        <p class="fill-status-note" id="fillStatusNote">Only participant records with status Active count as filled seats. Waitlisted and Cancelled registrations are excluded.</p>

                        <div class="fill-band-legend" aria-label="Fill rate bands">
                            <span class="fill-band-legend-title">Bands</span>
                            <ul>
                                <li><span class="fr-badge band-empty">Empty</span> 0 active participants</li>
                                <li><span class="fr-badge band-low">Low</span> under 50.0%</li>
                                <li><span class="fr-badge band-moderate">Moderate</span> 50.0% to under 80.0%</li>
                                <li><span class="fr-badge band-almost">Almost full</span> 80.0% to under 100.0%</li>
                                <li><span class="fr-badge band-full">Full</span> 100.0% or more</li>
                            </ul>
                        </div>

                        <div class="quote-actions">
                            <asp:LinkButton ID="BtnSave" runat="server" CssClass="btn btn-brand btn-lg w-100" ValidationGroup="SessionForm" OnClick="BtnSave_Click">
                                <i class="bi bi-check2-circle"></i> <asp:Localize ID="LocSaveText" runat="server" Text="Save session" />
                            </asp:LinkButton>
                            <a class="btn btn-outline-brand w-100" href="<%: CancelUrl %>">Cancel</a>
                        </div>
                        <p class="quote-footnote"><i class="bi bi-shield-check"></i> All fields are validated again on the server before the session and its fill rate are saved.</p>
                    </div>
                </section>
            </aside>
        </div>
    </div>

    <asp:HiddenField ID="HfSessionId" runat="server" />
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script>
        window.SESSION_FORM_CONFIG = <asp:Literal ID="LitFillConfigJson" runat="server" />;
    </script>
    <script src="<%= ResolveUrl("~/Scripts/session-form.js") %>"></script>
</asp:Content>
