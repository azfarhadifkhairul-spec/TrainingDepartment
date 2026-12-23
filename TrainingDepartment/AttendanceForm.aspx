<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AttendanceForm.aspx.cs" Inherits="TrainingDepartment.AttendanceForm" Title="Log Attendance" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="crumbs" aria-label="Breadcrumb">
        <a href="<%= ResolveUrl("~/Attendance.aspx") %>">Attendance records</a>
        <i class="bi bi-chevron-right"></i>
        <span><asp:Literal ID="LitCrumbCurrent" runat="server" Mode="Encode" /></span>
    </nav>

    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Attendance Record Management</span>
            <h1><asp:Literal ID="LitFormTitle" runat="server" Mode="Encode" /></h1>
            <p><asp:Literal ID="LitFormSubtitle" runat="server" Mode="Encode" /></p>
        </div>
        <div class="head-actions">
            <asp:Panel ID="PnlEditBadge" runat="server" Visible="false" CssClass="reg-badge">
                <i class="bi bi-clipboard2-check"></i> Editing <strong><asp:Literal ID="LitEditRef" runat="server" Mode="Encode" /></strong>
            </asp:Panel>
        </div>
    </div>

    <asp:Panel ID="PnlFormError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitFormError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:ValidationSummary ID="VsForm" runat="server" ValidationGroup="AttendanceForm" CssClass="validation-summary"
        HeaderText="Please fix the following before saving:" DisplayMode="BulletList" />

    <div class="row g-4">
        <div class="col-xl-8">
            <section class="panel form-panel">
                <div class="panel-header">
                    <div class="panel-heading-with-icon">
                        <span class="section-icon"><i class="bi bi-clipboard2-check"></i></span>
                        <div>
                            <h2 class="panel-title">Attendance details</h2>
                            <p class="panel-subtitle">Link a registered participant to the session they attended and record their status.</p>
                        </div>
                    </div>
                </div>
                <div class="panel-body">
                    <div class="row g-3">
                        <div class="col-12">
                            <label class="form-label" for="<%= DdlSession.ClientID %>">Training session <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlSession" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvSession" runat="server" ControlToValidate="DdlSession" InitialValue="" ValidationGroup="AttendanceForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Choose a training session." />

                            <div id="attSessionInfo" class="session-info d-none" aria-live="polite">
                                <div class="session-info-top">
                                    <span class="code-chip" id="attSessionCode"></span>
                                    <span class="seats-chip seats-ok" id="attSessionStatus"></span>
                                </div>
                                <strong id="attSessionTitle"></strong>
                                <p><i class="bi bi-calendar-event"></i> <span id="attSessionDate"></span> &middot; <span id="attSessionTime"></span></p>
                                <p><i class="bi bi-geo-alt"></i> <span id="attSessionVenue"></span> &middot; <span id="attSessionTrainer"></span></p>
                                <p class="session-info-eb"><i class="bi bi-info-circle-fill"></i> <span id="attSessionRange"></span></p>
                            </div>
                            <p id="attSessionEmptyNote" class="field-hint">Pick a training session to see its schedule, venue and registered participants.</p>
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= DdlParticipant.ClientID %>">Participant <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlParticipant" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvParticipant" runat="server" ControlToValidate="DdlParticipant" InitialValue="" ValidationGroup="AttendanceForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Choose a participant." />
                            <p id="attParticipantHint" class="field-hint">Choose a training session first to see its registered participants.</p>

                            <div id="attParticipantInfo" class="session-info d-none" aria-live="polite">
                                <div class="session-info-top">
                                    <span class="code-chip" id="attParticipantReg"></span>
                                    <span class="type-pill" id="attParticipantType"></span>
                                </div>
                                <strong id="attParticipantName"></strong>
                                <p><i class="bi bi-person-vcard"></i> IC <span id="attParticipantIc"></span> &middot; <span id="attParticipantStatus"></span></p>
                                <p><i class="bi bi-journal-bookmark"></i> Registered for <span id="attParticipantSession"></span></p>
                            </div>
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= TbAttendanceDate.ClientID %>">Attendance date <span class="req">*</span></label>
                            <asp:TextBox ID="TbAttendanceDate" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:RequiredFieldValidator ID="RfvAttendanceDate" runat="server" ControlToValidate="TbAttendanceDate" ValidationGroup="AttendanceForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Attendance date is required." />
                            <asp:CustomValidator ID="CvDate" runat="server" ControlToValidate="TbAttendanceDate" ValidationGroup="AttendanceForm"
                                CssClass="field-error" Display="Dynamic" ClientValidationFunction="validateAttendanceDate" OnServerValidate="CvDate_ServerValidate"
                                ErrorMessage="Attendance date must fall within the selected training session's start and end dates." />
                            <p id="attDateHint" class="field-hint">Choose a session to see the allowed attendance date range.</p>
                        </div>

                        <div class="col-md-6">
                            <label class="form-label" for="<%= DdlStatus.ClientID %>">Attendance status <span class="req">*</span></label>
                            <asp:DropDownList ID="DdlStatus" runat="server" CssClass="form-select">
                                <asp:ListItem Text="Select attendance status" Value="" />
                                <asp:ListItem Text="Present" Value="Present" />
                                <asp:ListItem Text="Absent" Value="Absent" />
                                <asp:ListItem Text="Excused" Value="Excused" />
                                <asp:ListItem Text="Pending" Value="Pending" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvStatus" runat="server" ControlToValidate="DdlStatus" InitialValue="" ValidationGroup="AttendanceForm"
                                CssClass="field-error" Display="Dynamic" ErrorMessage="Choose an attendance status." />
                            <p class="field-hint">Present counts towards the rate; Pending is held back until the status is decided.</p>
                        </div>

                        <div class="col-12">
                            <div class="field-label-row">
                                <label class="form-label" for="<%= TbRemarks.ClientID %>">Remarks <span id="attRemarksReq" class="optional">Optional</span></label>
                                <span class="char-count" id="attRemarksCount">0 / 200</span>
                            </div>
                            <asp:TextBox ID="TbRemarks" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="200"
                                placeholder="Reason for absence or excuse, or a short note about this attendance entry." />
                            <asp:CustomValidator ID="CvRemarks" runat="server" ControlToValidate="TbRemarks" ValidationGroup="AttendanceForm"
                                CssClass="field-error" Display="Dynamic" ValidateEmptyText="true"
                                ClientValidationFunction="validateAttendanceRemarks" OnServerValidate="CvRemarks_ServerValidate"
                                ErrorMessage="Remarks are required when the status is Absent or Excused, must be 200 characters or fewer and use normal text only." />
                            <p class="field-hint">Required when the status is Absent or Excused, for example a reason or medical certificate reference. Up to 200 characters.</p>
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
                            <span class="section-icon section-icon-light"><i class="bi bi-graph-up-arrow"></i></span>
                            <div>
                                <h2 class="panel-title">Attendance analysis</h2>
                                <p class="panel-subtitle">Calculated live as you edit.</p>
                            </div>
                        </div>
                        <span class="live-chip"><span class="live-dot"></span> Live</span>
                    </div>
                    <div class="quote-body">
                        <p class="quote-session" id="quoteParticipantName">Select a participant to see their attendance rate.</p>

                        <div class="quote-row">
                            <span>Present</span>
                            <strong id="quotePresent">&mdash;</strong>
                        </div>
                        <div class="quote-row">
                            <span>Absent</span>
                            <strong id="quoteAbsent">&mdash;</strong>
                        </div>
                        <div class="quote-row">
                            <span>Excused</span>
                            <strong id="quoteExcused">&mdash;</strong>
                        </div>
                        <div class="quote-row">
                            <span>Pending <em>(excluded from rate)</em></span>
                            <strong id="quotePending">&mdash;</strong>
                        </div>

                        <div class="quote-divider"></div>

                        <div class="quote-row quote-row-net">
                            <span>Attendance rate</span>
                            <strong id="quoteRate" class="rate-none">Not assessed</strong>
                        </div>
                        <div class="quote-status-row">
                            <span>Standing</span>
                            <span class="badge-soft badge-muted" id="quoteStanding">Not assessed</span>
                        </div>
                        <div class="quote-progress">
                            <div class="quote-progress-track"><span id="quoteProgressBar" style="width: 0%"></span></div>
                            <small id="quoteProgressText">No assessed records yet</small>
                        </div>

                        <p class="quote-footnote" id="quoteDraftNote">Choose a participant and status to preview how this record changes the attendance rate.</p>

                        <div class="quote-rule">
                            <i class="bi bi-lightbulb-fill"></i>
                            <div>
                                <strong>How this is calculated</strong>
                                <p>Attendance rate = Present &divide; (Present + Absent + Excused) &times; 100. Pending records are excluded from the rate until decided. Standing: 80.0% and above is good standing, 60.0% to 79.9% is monitor, below 60.0% is at risk.</p>
                            </div>
                        </div>

                        <div class="quote-actions">
                            <asp:LinkButton ID="BtnSave" runat="server" CssClass="btn btn-brand btn-lg w-100" ValidationGroup="AttendanceForm" OnClick="BtnSave_Click">
                                <i class="bi bi-check2-circle"></i> <asp:Localize ID="LocSaveText" runat="server" Text="Save attendance record" />
                            </asp:LinkButton>
                            <a class="btn btn-outline-brand w-100" href="<%: CancelUrl %>">Cancel</a>
                        </div>
                        <p class="quote-footnote"><i class="bi bi-shield-check"></i> All fields are validated again on the server before the record is saved.</p>
                    </div>
                </section>
            </aside>
        </div>
    </div>

    <asp:HiddenField ID="HfAttendanceId" runat="server" />
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script>
        window.ATTENDANCE_FORM_CONFIG = <asp:Literal ID="LitConfigJson" runat="server" />;
    </script>
    <script src="<%= ResolveUrl("~/Scripts/attendance-form.js") %>"></script>
</asp:Content>
