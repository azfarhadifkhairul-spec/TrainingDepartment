<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AttendanceDetails.aspx.cs" Inherits="TrainingDepartment.AttendanceDetails" Title="Attendance Details" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="crumbs" aria-label="Breadcrumb">
        <a href="<%= ResolveUrl("~/Attendance.aspx") %>">Attendance records</a>
        <i class="bi bi-chevron-right"></i>
        <span>Attendance details</span>
    </nav>

    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Attendance Record Management</span>
            <h1>Attendance details</h1>
            <p>The saved attendance record, the participant's attendance percentage and the session register it belongs to.</p>
        </div>
        <div class="head-actions no-print">
            <a class="btn btn-outline-brand" href="<%= ResolveUrl("~/Attendance.aspx") %>"><i class="bi bi-arrow-left"></i> Back to records</a>
            <button type="button" class="btn btn-outline-brand" onclick="window.print()"><i class="bi bi-printer"></i> Print</button>
            <a class="btn btn-brand" href="<%: EditUrl %>"><i class="bi bi-pencil-square"></i> Edit record</a>
        </div>
    </div>

    <asp:Panel ID="PnlError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:FormView ID="FvAttendance" runat="server" OnDataBound="FvAttendance_DataBound">
        <ItemTemplate>
            <section class="panel profile-hero">
                <div class="profile-identity">
                    <span class="avatar avatar-xl"><%#: Initials(Eval("Record.ParticipantFullName")) %></span>
                    <div class="profile-main">
                        <div class="profile-badges">
                            <span class='<%# "badge-soft " + StatusBadgeClass(Eval("Record.AttendanceStatus")) %>'><%#: Eval("Record.AttendanceStatus") %></span>
                            <span class='<%# "badge-soft " + SessionBadgeClass(Eval("Record.SessionStatus")) %>'><%#: Eval("Record.SessionStatus") %> session</span>
                            <span class="type-pill"><%#: Eval("Record.ParticipantType") %></span>
                        </div>
                        <h2><%#: Eval("Record.ParticipantFullName") %></h2>
                        <p class="profile-meta">
                            <span><i class="bi bi-person-vcard"></i><%#: Eval("Record.ParticipantRegistrationNo") %></span>
                            <span><i class="bi bi-calendar2-check"></i><%#: Eval("Record.SessionCode") %> &middot; <%#: DateText(Eval("Record.AttendanceDate")) %></span>
                            <span><i class="bi bi-envelope"></i><%#: Eval("Record.ParticipantEmail") %></span>
                        </p>
                    </div>
                </div>
                <div class="profile-balance">
                    <span class="profile-balance-label">Participant attendance rate</span>
                    <strong class='<%# "profile-balance-value " + RateTextClass(Eval("ParticipantSummary")) %>'><%# RateText(Eval("ParticipantSummary")) %></strong>
                    <small><%#: PresentOfAssessed(Eval("ParticipantSummary")) %> &middot; <%#: StandingLabel(Eval("ParticipantSummary")) %></small>
                    <div class="profile-progress"><span style="width: <%# RateWidth(Eval("ParticipantSummary")) %>%"></span></div>
                    <small><%#: StandingHint(Eval("ParticipantSummary")) %></small>
                </div>
            </section>

            <div class="row g-4 mt-1">
                <div class="col-xl-8">
                    <section class="panel">
                        <div class="panel-header">
                            <div class="panel-heading-with-icon">
                                <span class="section-icon"><i class="bi bi-clipboard2-check"></i></span>
                                <div>
                                    <h2 class="panel-title">Attendance record</h2>
                                    <p class="panel-subtitle">The attendance entry as saved.</p>
                                </div>
                            </div>
                            <span class='<%# "badge-soft " + StatusBadgeClass(Eval("Record.AttendanceStatus")) %>'><%#: Eval("Record.AttendanceStatus") %></span>
                        </div>
                        <div class="panel-body">
                            <div class="detail-grid">
                                <div class="detail-item">
                                    <span class="detail-label">Attendance date</span>
                                    <span class="detail-value"><%#: DateText(Eval("Record.AttendanceDate")) %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Attendance status</span>
                                    <span class="detail-value"><%#: Eval("Record.AttendanceStatus") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Logged at</span>
                                    <span class="detail-value"><%#: DateTimeText(Eval("Record.CreatedAt")) %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Record reference</span>
                                    <span class="detail-value"><%#: RecordRef(Eval("Record.AttendanceID")) %></span>
                                </div>
                                <div class="detail-item detail-item-wide">
                                    <span class="detail-label">Remarks</span>
                                    <span class="detail-value att-remarks"><%#: RemarksText(Eval("Record.Remarks")) %></span>
                                </div>
                            </div>
                        </div>
                    </section>

                    <section class="panel mt-4">
                        <div class="panel-header">
                            <div class="panel-heading-with-icon">
                                <span class="section-icon"><i class="bi bi-person-vcard"></i></span>
                                <div>
                                    <h2 class="panel-title">Participant information</h2>
                                    <p class="panel-subtitle">The registered participant this attendance belongs to.</p>
                                </div>
                            </div>
                            <a class="btn btn-outline-brand btn-sm no-print" href="Participants.aspx?search=<%#: Server.UrlEncode(Convert.ToString(Eval("Record.ParticipantRegistrationNo"))) %>"><i class="bi bi-people"></i> Participant module</a>
                        </div>
                        <div class="panel-body">
                            <div class="detail-grid">
                                <div class="detail-item">
                                    <span class="detail-label">Full name</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantFullName") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Registration no.</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantRegistrationNo") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">IC / MyKad number</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantICNumber") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Participant type</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantType") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Email address</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantEmail") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Phone number</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantPhone") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Registration status</span>
                                    <span class="detail-value"><%#: Eval("Record.ParticipantRegistrationStatus") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Registered session</span>
                                    <span class="detail-value"><%#: Eval("Record.SessionCode") %></span>
                                </div>
                            </div>
                        </div>
                    </section>

                    <section class="panel mt-4">
                        <div class="panel-header">
                            <div class="panel-heading-with-icon">
                                <span class="section-icon"><i class="bi bi-calendar2-week"></i></span>
                                <div>
                                    <h2 class="panel-title">Training session</h2>
                                    <p class="panel-subtitle">The session this attendance was recorded for.</p>
                                </div>
                            </div>
                            <span class='<%# "badge-soft " + SessionBadgeClass(Eval("Record.SessionStatus")) %>'><%#: Eval("Record.SessionStatus") %></span>
                        </div>
                        <div class="panel-body">
                            <div class="detail-grid">
                                <div class="detail-item detail-item-wide">
                                    <span class="detail-label">Course</span>
                                    <span class="detail-value"><%#: Eval("Record.CourseTitle") %> <small class="detail-inline"><%#: Eval("Record.CourseCode") %> &middot; <%#: Eval("Record.SessionCode") %></small></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Trainer</span>
                                    <span class="detail-value"><%#: Eval("Record.TrainerName") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Venue</span>
                                    <span class="detail-value"><%#: Eval("Record.Venue") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Session date</span>
                                    <span class="detail-value"><%#: DateRangeText(Eval("Record.SessionStartDate"), Eval("Record.SessionEndDate")) %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Session time</span>
                                    <span class="detail-value"><%#: TimeRangeText(Eval("Record.SessionStartTime"), Eval("Record.SessionEndTime")) %></span>
                                </div>
                            </div>
                        </div>
                    </section>

                    <section class="panel mt-4">
                        <div class="panel-header">
                            <div class="panel-heading-with-icon">
                                <span class="section-icon"><i class="bi bi-clock-history"></i></span>
                                <div>
                                    <h2 class="panel-title">Attendance history</h2>
                                    <p class="panel-subtitle">Every attendance record logged for this participant, newest first. The current record is highlighted.</p>
                                </div>
                            </div>
                            <span class="count-chip"><i class="bi bi-list-ul"></i> <%#: HistoryCount(Eval("ParticipantHistory")) %></span>
                        </div>
                        <div class="panel-body p-0">
                            <div class="att-history">
                                <asp:Repeater ID="RptHistory" runat="server">
                                    <ItemTemplate>
                                        <a class='<%# HistoryRowClass(Eval("AttendanceID")) %>' href='<%# HistoryUrl(Eval("AttendanceID")) %>'>
                                            <span class="att-history-main">
                                                <span class='<%# "badge-soft " + StatusBadgeClass(Eval("AttendanceStatus")) %>'><%#: Eval("AttendanceStatus") %></span>
                                                <span class="att-history-copy">
                                                    <strong><%#: Eval("SessionCode") %></strong>
                                                    <small><%#: Eval("CourseTitle") %></small>
                                                </span>
                                            </span>
                                            <span class="att-history-side">
                                                <strong><%#: DateText(Eval("AttendanceDate")) %></strong>
                                                <small><%#: HistoryNote(Eval("AttendanceID"), Eval("Remarks")) %></small>
                                            </span>
                                        </a>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </div>
                    </section>
                </div>

                <div class="col-xl-4">
                    <aside class="detail-aside">
                        <section class="panel">
                            <div class="panel-header">
                                <div>
                                    <h2 class="panel-title">Attendance analysis</h2>
                                    <p class="panel-subtitle">Participant standing across all recorded sessions.</p>
                                </div>
                            </div>
                            <div class="panel-body pt-0">
                                <div class="summary-payment att-summary">
                                    <div><span>Present</span><strong><%#: Eval("ParticipantSummary.PresentCount") %></strong></div>
                                    <div><span>Absent</span><strong><%#: Eval("ParticipantSummary.AbsentCount") %></strong></div>
                                    <div><span>Excused</span><strong><%#: Eval("ParticipantSummary.ExcusedCount") %></strong></div>
                                    <div><span>Pending <small>excluded from the rate</small></span><strong><%#: Eval("ParticipantSummary.PendingCount") %></strong></div>
                                    <div><span>Assessed records <small>Present + Absent + Excused</small></span><strong><%#: Eval("ParticipantSummary.AssessedCount") %></strong></div>
                                    <div class="summary-payment-due"><span>Attendance rate</span><strong><%# RateText(Eval("ParticipantSummary")) %></strong></div>
                                </div>
                                <p class="payment-rule">
                                    <span class='<%# "badge-soft " + StandingBadgeClass(Eval("ParticipantSummary")) %>'><%#: StandingLabel(Eval("ParticipantSummary")) %></span>
                                    <span><%#: StandingHint(Eval("ParticipantSummary")) %></span>
                                </p>
                                <p class="fee-formula">
                                    <i class="bi bi-info-circle-fill"></i>
                                    <span>Attendance rate = Present &divide; (Present + Absent + Excused) &times; 100. Pending records are excluded from the rate until they are decided.</span>
                                </p>
                            </div>
                        </section>

                        <section class="panel mt-4">
                            <div class="panel-header">
                                <div>
                                    <h2 class="panel-title">Session register</h2>
                                    <p class="panel-subtitle">Attendance logged for session <%#: Eval("Record.SessionCode") %>.</p>
                                </div>
                            </div>
                            <div class="panel-body pt-0">
                                <div class="summary-payment att-summary">
                                    <div><span>Present</span><strong><%#: Eval("SessionSummary.PresentCount") %></strong></div>
                                    <div><span>Absent</span><strong><%#: Eval("SessionSummary.AbsentCount") %></strong></div>
                                    <div><span>Excused</span><strong><%#: Eval("SessionSummary.ExcusedCount") %></strong></div>
                                    <div><span>Pending <small>excluded from the rate</small></span><strong><%#: Eval("SessionSummary.PendingCount") %></strong></div>
                                    <div><span>Records logged <small>all statuses</small></span><strong><%#: Eval("SessionSummary.TotalRecords") %></strong></div>
                                    <div class="summary-payment-due"><span>Session attendance rate</span><strong><%# RateText(Eval("SessionSummary")) %></strong></div>
                                </div>
                                <p class="payment-rule">
                                    <span class='<%# "badge-soft " + StandingBadgeClass(Eval("SessionSummary")) %>'><%#: StandingLabel(Eval("SessionSummary")) %></span>
                                    <span><%#: StandingHint(Eval("SessionSummary")) %></span>
                                </p>
                            </div>
                        </section>

                        <section class="panel danger-zone mt-4 no-print">
                            <div class="panel-body">
                                <span class="danger-icon"><i class="bi bi-trash3"></i></span>
                                <h2 class="panel-title">Delete attendance record</h2>
                                <p><%#: DeleteHint(Eval("Record")) %></p>
                                <button type="button" class="btn btn-danger-outline w-100" onclick="openDeleteDialog()">
                                    <i class="bi bi-trash3"></i> Delete record
                                </button>
                            </div>
                        </section>
                    </aside>
                </div>
            </div>
        </ItemTemplate>
    </asp:FormView>

    <dialog id="deleteDialog" class="confirm-dialog" aria-labelledby="deleteDialogTitle">
        <div class="confirm-dialog-icon"><i class="bi bi-trash3"></i></div>
        <h2 id="deleteDialogTitle">Delete attendance record?</h2>
        <p class="confirm-dialog-name"><strong><asp:Literal ID="LitDeleteName" runat="server" Mode="Encode" /></strong> &middot; <span><asp:Literal ID="LitDeleteReg" runat="server" Mode="Encode" /></span></p>
        <p class="confirm-dialog-text"><asp:Literal ID="LitDeleteWarning" runat="server" Mode="Encode" /></p>
        <div class="confirm-dialog-actions">
            <button type="button" class="btn btn-outline-brand" onclick="closeDeleteDialog()">Keep record</button>
            <button type="button" class="btn btn-danger-solid" onclick="confirmDeleteRecord('<%= BtnConfirmDelete.ClientID %>')">
                <i class="bi bi-trash3"></i> Delete record
            </button>
        </div>
    </dialog>

    <asp:HiddenField ID="HfDeleteId" runat="server" />
    <asp:Button ID="BtnConfirmDelete" runat="server" CssClass="d-none" CausesValidation="false" OnClick="BtnConfirmDelete_Click" />
</asp:Content>
