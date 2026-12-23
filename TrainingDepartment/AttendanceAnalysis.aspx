<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AttendanceAnalysis.aspx.cs" Inherits="TrainingDepartment.AttendanceAnalysis" Title="Attendance Analysis" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Attendance Record Management</span>
            <h1>Attendance analysis</h1>
            <p>Attendance percentage by training session and participant, calculated from the saved attendance register. Pending records are excluded from the rate until they are decided.</p>
        </div>
        <div class="head-actions no-print">
            <asp:LinkButton ID="BtnExport" runat="server" CssClass="btn btn-outline-brand" CausesValidation="false" OnClick="BtnExport_Click">
                <i class="bi bi-download"></i> Export analysis CSV
            </asp:LinkButton>
            <a class="btn btn-outline-brand" href="<%= ResolveUrl("~/Attendance.aspx") %>"><i class="bi bi-clipboard2-check"></i> Attendance records</a>
            <a class="btn btn-brand" href="<%= ResolveUrl("~/AttendanceForm.aspx") %>"><i class="bi bi-clipboard2-plus-fill"></i> Log attendance</a>
        </div>
    </div>

    <asp:Panel ID="PnlError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitError" runat="server" Mode="Encode" />
    </asp:Panel>

    <div class="row g-3">
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-graph-up-arrow"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Overall attendance rate</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiRate" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiRateSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-person-check-fill"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Present records</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiPresent" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiPresentSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-hourglass-split"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Pending records</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiPending" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiPendingSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-people-fill"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Participants tracked</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiTracked" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiTrackedSub" runat="server" /></p>
                </div>
            </article>
        </div>
    </div>
    <p class="kpi-footnote"><i class="bi bi-info-circle"></i> Attendance rate = Present &divide; (Present + Absent + Excused) &times; 100. Standing: 80.0% and above is good standing, 60.0% to 79.9% is monitor, below 60.0% is at risk. Participants with no assessed records are shown as not assessed.</p>

    <section class="panel">
        <div class="panel-header">
            <div class="panel-heading-with-icon">
                <span class="section-icon"><i class="bi bi-calendar2-range"></i></span>
                <div>
                    <h2 class="panel-title">Attendance by training session</h2>
                    <p class="panel-subtitle">Enrolment, records logged and the attendance rate for every training session.</p>
                </div>
            </div>
            <span class="count-chip"><i class="bi bi-calendar3"></i> <asp:Literal ID="LitSessionCount" runat="server" /></span>
        </div>
        <div class="panel-body p-0">
            <div class="table-responsive">
                <asp:GridView ID="GvSessions" runat="server" AutoGenerateColumns="false" GridLines="None" UseAccessibleHeader="true"
                    CssClass="table-clean mb-0 responsive-grid" HeaderStyle-CssClass="grid-head" RowStyle-CssClass="grid-row"
                    OnRowDataBound="GvSessions_RowDataBound">
                    <Columns>
                        <asp:TemplateField HeaderText="Session">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong"><%#: Eval("SessionCode") %></span>
                                    <span class="cell-sub"><%#: Eval("CourseTitle") %></span>
                                    <span class="cell-sub cell-date"><i class="bi bi-calendar-event"></i> <%#: DateRangeText(Eval("StartDate"), Eval("EndDate")) %> &middot; <%#: Eval("Status") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="EnrolledCount" HeaderText="Enrolled" />
                        <asp:TemplateField HeaderText="Attendance logged">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong cell-nowrap"><%#: Eval("RecordedCount") %> logged</span>
                                    <span class="cell-sub cell-nowrap"><%#: CoverageText(Eval("RecordedCount"), Eval("EnrolledCount")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="PresentCount" HeaderText="Present" />
                        <asp:BoundField DataField="AbsentCount" HeaderText="Absent" />
                        <asp:BoundField DataField="ExcusedCount" HeaderText="Excused" />
                        <asp:BoundField DataField="PendingCount" HeaderText="Pending" />
                        <asp:TemplateField HeaderText="Attendance rate">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class='<%# "cell-strong cell-nowrap " + StandingTextClass(Eval("StandingKey")) %>'><%# RateText(Eval("PresentCount"), Eval("AssessedCount")) %></span>
                                    <span class='<%# "badge-soft " + StandingBadgeClass(Eval("StandingKey")) %>'><%#: StandingLabel(Eval("StandingKey")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <span class="empty-icon"><i class="bi bi-calendar2-x"></i></span>
                            <h3>No training sessions to analyse</h3>
                            <p>Once training sessions exist, their enrolment and attendance rates will appear here.</p>
                        </div>
                    </EmptyDataTemplate>
                </asp:GridView>
            </div>
        </div>
    </section>

    <section class="panel mt-4">
        <div class="panel-header">
            <div class="panel-heading-with-icon">
                <span class="section-icon"><i class="bi bi-bar-chart-line"></i></span>
                <div>
                    <h2 class="panel-title">Participant attendance analysis</h2>
                    <p class="panel-subtitle">Attendance percentage across every record logged for each non-cancelled participant. At-risk and monitor participants are listed first for follow-up.</p>
                </div>
            </div>
            <span class="count-chip"><i class="bi bi-people"></i> <asp:Literal ID="LitParticipantCount" runat="server" /></span>
        </div>
        <div class="panel-body">
            <div class="att-standing-strip" aria-label="Standing summary">
                <asp:Literal ID="LitStandingSummary" runat="server" />
            </div>
        </div>
        <div class="panel-body p-0 border-top-soft">
            <div class="table-responsive">
                <asp:GridView ID="GvParticipants" runat="server" AutoGenerateColumns="false" GridLines="None" UseAccessibleHeader="true"
                    CssClass="table-clean mb-0 responsive-grid" HeaderStyle-CssClass="grid-head" RowStyle-CssClass="grid-row"
                    OnRowDataBound="GvParticipants_RowDataBound">
                    <Columns>
                        <asp:TemplateField HeaderText="Participant">
                            <ItemTemplate>
                                <div class="person-cell">
                                    <span class="avatar"><%#: Initials(Eval("FullName")) %></span>
                                    <div>
                                        <a class="person-name" href='<%# ParticipantUrl(Eval("ParticipantSessionID"), Eval("ParticipantID"), Eval("LatestAttendanceID")) %>' title='<%# ParticipantLinkTitle(Eval("LatestAttendanceID")) %>'><%#: Eval("FullName") %></a>
                                        <span class="person-sub"><%#: Eval("RegistrationNo") %> &middot; <%#: Eval("ICNumber") %></span>
                                        <span class="person-sub"><%#: Eval("ParticipantType") %> &middot; <%#: Eval("ParticipantRegistrationStatus") %></span>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="SessionCode" HeaderText="Session" />
                        <asp:BoundField DataField="PresentCount" HeaderText="Present" />
                        <asp:BoundField DataField="AbsentCount" HeaderText="Absent" />
                        <asp:BoundField DataField="ExcusedCount" HeaderText="Excused" />
                        <asp:BoundField DataField="PendingCount" HeaderText="Pending" />
                        <asp:BoundField DataField="AssessedCount" HeaderText="Assessed" />
                        <asp:TemplateField HeaderText="Attendance rate">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class='<%# "cell-strong cell-nowrap " + StandingTextClass(Eval("StandingKey")) %>'><%# RateText(Eval("PresentCount"), Eval("AssessedCount")) %></span>
                                    <span class='<%# "badge-soft " + StandingBadgeClass(Eval("StandingKey")) %>'><%#: StandingLabel(Eval("StandingKey")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <span class="empty-icon"><i class="bi bi-people"></i></span>
                            <h3>No participants to analyse</h3>
                            <p>Non-cancelled participants will appear here with their attendance percentage once they are registered.</p>
                        </div>
                    </EmptyDataTemplate>
                </asp:GridView>
            </div>
        </div>
    </section>
</asp:Content>
