<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="TrainingDepartment.Dashboard" Title="Dashboard" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="welcome-banner">
        <div class="welcome-copy">
            <span class="welcome-eyebrow"><i class="bi bi-stars"></i> Participant Record Management</span>
            <h1>Good day, <asp:Literal ID="LitFirstName" runat="server" />.</h1>
            <p><asp:Literal ID="LitWelcomeText" runat="server" Mode="Encode" /></p>
            <div class="welcome-actions">
                <a class="btn btn-white" href="<%= ResolveUrl("~/ParticipantForm.aspx") %>"><i class="bi bi-person-plus-fill"></i> Register participant</a>
                <a class="btn btn-ghost-light" href="<%= ResolveUrl("~/Participants.aspx") %>"><i class="bi bi-table"></i> View all records</a>
            </div>
        </div>
        <div class="welcome-side">
            <div class="welcome-mini-card">
                <span class="mini-label">Collection rate</span>
                <strong><asp:Literal ID="LitBannerRate" runat="server" />%</strong>
                <div class="mini-progress"><span style="width: <%: BannerRateWidth %>%"></span></div>
                <small><asp:Literal ID="LitBannerCollected" runat="server" /> collected of <asp:Literal ID="LitBannerBilled" runat="server" /> billed</small>
            </div>
        </div>
    </section>

    <div class="row g-3 mt-1">
        <div class="col-sm-6 col-xl-3">
            <article class="stat-card">
                <div class="stat-top">
                    <span class="stat-icon"><i class="bi bi-people-fill"></i></span>
                    <span class="stat-trend">Seats reserved</span>
                </div>
                <p class="stat-label">Active participants</p>
                <p class="stat-value"><asp:Literal ID="LitStatActive" runat="server" /></p>
                <p class="stat-note"><asp:Literal ID="LitStatActiveSub" runat="server" /></p>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="stat-card">
                <div class="stat-top">
                    <span class="stat-icon"><i class="bi bi-hourglass-split"></i></span>
                    <span class="stat-trend">Awaiting seats</span>
                </div>
                <p class="stat-label">Waitlisted</p>
                <p class="stat-value"><asp:Literal ID="LitStatWaitlist" runat="server" /></p>
                <p class="stat-note"><asp:Literal ID="LitStatWaitlistSub" runat="server" /></p>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="stat-card">
                <div class="stat-top">
                    <span class="stat-icon"><i class="bi bi-wallet2"></i></span>
                    <span class="stat-trend">To collect</span>
                </div>
                <p class="stat-label">Outstanding balance</p>
                <p class="stat-value"><asp:Literal ID="LitStatOutstanding" runat="server" /></p>
                <p class="stat-note"><asp:Literal ID="LitStatOutstandingSub" runat="server" /></p>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="stat-card">
                <div class="stat-top">
                    <span class="stat-icon"><i class="bi bi-graph-up-arrow"></i></span>
                    <span class="stat-trend">Fees collected</span>
                </div>
                <p class="stat-label">Collection rate</p>
                <p class="stat-value"><asp:Literal ID="LitStatRate" runat="server" /></p>
                <div class="stat-progress"><span style="width: <%: RateBarWidth %>%"></span></div>
                <p class="stat-note"><asp:Literal ID="LitStatRateSub" runat="server" /></p>
            </article>
        </div>
    </div>

    <div class="row g-4 mt-2">
        <div class="col-xl-7">
            <section class="panel h-100">
                <div class="panel-header">
                    <div>
                        <h2 class="panel-title">Recent registrations</h2>
                        <p class="panel-subtitle">The five latest participant records added to the system.</p>
                    </div>
                    <a class="panel-link" href="<%= ResolveUrl("~/Participants.aspx") %>">View all <i class="bi bi-arrow-right"></i></a>
                </div>
                <div class="panel-body p-0">
                    <div class="table-responsive">
                        <table class="table-clean mb-0">
                            <thead>
                                <tr>
                                    <th>Participant</th>
                                    <th>Session</th>
                                    <th class="text-end">Net fee</th>
                                    <th>Status</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="RptRecent" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td>
                                                <div class="person-cell">
                                                    <span class="avatar avatar-sm"><%#: Initials(Eval("FullName")) %></span>
                                                    <div>
                                                        <a class="person-name" href="<%# DetailUrl(Eval("ParticipantID")) %>"><%#: Eval("FullName") %></a>
                                                        <span class="person-sub"><%#: Eval("RegistrationNo") %> &middot; <%#: DateText(Eval("RegistrationDate")) %></span>
                                                    </div>
                                                </div>
                                            </td>
                                            <td>
                                                <span class="cell-strong"><%#: Eval("SessionCode") %></span>
                                                <span class="cell-sub"><%#: Eval("CourseTitle") %></span>
                                            </td>
                                            <td class="text-end cell-strong cell-nowrap"><%# Money(Eval("NetFee")) %></td>
                                            <td>
                                                <div class="badge-stack">
                                                    <span class='<%# "badge-soft " + RegBadgeClass(Eval("RegistrationStatus")) %>'><%#: Eval("RegistrationStatus") %></span>
                                                    <span class='<%# "badge-soft " + PayBadgeClass(Eval("PaymentStatus")) %>'><%#: Eval("PaymentStatus") %></span>
                                                </div>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>
                    <asp:Panel ID="PhNoRecent" runat="server" Visible="false" CssClass="empty-state">
                        <span class="empty-icon"><i class="bi bi-people"></i></span>
                        <h3>No participant records yet</h3>
                        <p>Register the first participant to see the latest activity here.</p>
                        <a class="btn btn-brand" href="<%= ResolveUrl("~/ParticipantForm.aspx") %>"><i class="bi bi-person-plus"></i> Register participant</a>
                    </asp:Panel>
                </div>
            </section>
        </div>

        <div class="col-xl-5">
            <section class="panel h-100">
                <div class="panel-header">
                    <div>
                        <h2 class="panel-title">Upcoming sessions</h2>
                        <p class="panel-subtitle">Upcoming open sessions with live seat utilisation.</p>
                    </div>
                    <a class="panel-link" href="<%= ResolveUrl("~/Sessions.aspx") %>">Manage sessions <i class="bi bi-arrow-right"></i></a>
                </div>
                <div class="panel-body panel-body-sessions">
                    <asp:Repeater ID="RptSessions" runat="server">
                        <ItemTemplate>
                            <div class="session-item">
                                <div class="session-head">
                                    <span class="code-chip"><%#: Eval("SessionCode") %></span>
                                    <span class='<%# "seats-chip " + SeatsChipClass(Eval("SeatsLeft")) %>'><%# SeatsLeftText(Eval("SeatsLeft")) %></span>
                                </div>
                                <h3 class="session-title"><%#: Eval("CourseTitle") %></h3>
                                <p class="session-meta">
                                    <i class="bi bi-calendar-event"></i>
                                    <%#: DateText(Eval("StartDate")) %> &middot; <%#: TimeText(Eval("StartTime")) %> &ndash; <%#: TimeText(Eval("EndTime")) %>
                                </p>
                                <p class="session-meta">
                                    <i class="bi bi-geo-alt"></i><%#: Eval("Venue") %> &middot; <%#: Eval("TrainerName") %>
                                </p>
                                <div class="session-progress"><span style="width: <%# SessionPercent(Eval("ActiveParticipants"), Eval("Capacity")) %>%"></span></div>
                                <div class="session-foot">
                                    <span><%#: Eval("ActiveParticipants") %> of <%#: Eval("Capacity") %> seats filled</span>
                                    <a class="session-link" href="<%# SessionFormUrl(Eval("SessionID")) %>">
                                        <%# IsFull(Eval("SeatsLeft")) ? "Join waitlist" : "Register" %> <i class="bi bi-arrow-right"></i>
                                    </a>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Panel ID="PhNoSessions" runat="server" Visible="false" CssClass="empty-state">
                        <span class="empty-icon"><i class="bi bi-calendar-x"></i></span>
                        <h3>No open sessions</h3>
                        <p>New sessions created by the Training Session module will appear here.</p>
                    </asp:Panel>
                </div>
            </section>
        </div>
    </div>
</asp:Content>
