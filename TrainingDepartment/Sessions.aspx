<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Sessions.aspx.cs" Inherits="TrainingDepartment.Sessions" Title="Training Sessions" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Training Session Management</span>
            <h1>Training sessions</h1>
            <p>Plan the training calendar, keep trainers, venues and capacity accurate, and track every session's fill rate from live participant records.</p>
        </div>
        <div class="head-actions">
            <asp:LinkButton ID="BtnExport" runat="server" CssClass="btn btn-outline-brand" CausesValidation="false" OnClick="BtnExport_Click">
                <i class="bi bi-download"></i> Export CSV
            </asp:LinkButton>
            <a class="btn btn-brand" href="<%= ResolveUrl("~/SessionForm.aspx") %>"><i class="bi bi-calendar-plus-fill"></i> Add session</a>
        </div>
    </div>

    <asp:Panel ID="PnlError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitError" runat="server" Mode="Encode" />
    </asp:Panel>

    <div class="row g-3">
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-calendar3"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Sessions in view</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiTotal" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiTotalSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-calendar2-check-fill"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Open for registration</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiOpen" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiOpenSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-people-fill"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Seats filled</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiSeats" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiSeatsSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-speedometer2"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Overall fill rate</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiFillRate" runat="server" /></p>
                    <div class="stat-progress"><span style="width: <%: OverallBarWidth %>%"></span></div>
                    <p class="kpi-note"><asp:Literal ID="LitKpiFillRateSub" runat="server" /></p>
                </div>
            </article>
        </div>
    </div>
    <p class="kpi-footnote"><i class="bi bi-info-circle"></i> Fill rate = active participants &divide; capacity &times; 100. Only registrations with status Active count as filled seats; waitlisted and cancelled registrations are excluded. Overall fill rate uses the sessions in the current filtered view and excludes cancelled sessions from both the seats and the capacity.</p>

    <section class="filter-panel">
        <div class="filter-head">
            <div>
                <h2 class="filter-title"><i class="bi bi-funnel-fill"></i> Find sessions</h2>
                <p class="filter-sub">Search by session code, course, trainer or venue, then narrow by course, dates, status or fill level.</p>
            </div>
            <button class="filter-toggle d-lg-none" type="button" data-bs-toggle="collapse" data-bs-target="#filterBody" aria-expanded="false" aria-controls="filterBody">
                <i class="bi bi-sliders"></i> Filters
            </button>
        </div>

        <div class="collapse d-lg-block" id="filterBody">
            <div class="row g-3">
                <div class="col-lg-4">
                    <label class="form-label filter-label" for="<%= TbSearch.ClientID %>">Search</label>
                    <div class="input-icon-wrap">
                        <i class="bi bi-search"></i>
                        <asp:TextBox ID="TbSearch" runat="server" CssClass="form-control input-with-icon" MaxLength="100"
                            placeholder="e.g. TS-001, Power BI, Dewan Melati..." />
                    </div>
                </div>
                <div class="col-sm-6 col-lg-4">
                    <label class="form-label filter-label" for="<%= DdlCourseFilter.ClientID %>">Training course</label>
                    <asp:DropDownList ID="DdlCourseFilter" runat="server" CssClass="form-select" />
                </div>
                <div class="col-sm-6 col-lg-4">
                    <label class="form-label filter-label" for="<%= DdlTimeFilter.ClientID %>">Session dates</label>
                    <asp:DropDownList ID="DdlTimeFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All dates" Value="" />
                        <asp:ListItem Text="Upcoming and ongoing" Value="upcoming" />
                        <asp:ListItem Text="Past (ended)" Value="past" />
                    </asp:DropDownList>
                </div>
            </div>

            <div class="row g-3 mt-0 align-items-end">
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlStatusFilter.ClientID %>">Status</label>
                    <asp:DropDownList ID="DdlStatusFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All statuses" Value="" />
                        <asp:ListItem Text="Open" Value="Open" />
                        <asp:ListItem Text="Closed" Value="Closed" />
                        <asp:ListItem Text="Completed" Value="Completed" />
                        <asp:ListItem Text="Cancelled" Value="Cancelled" />
                    </asp:DropDownList>
                </div>
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlFillFilter.ClientID %>">Fill level</label>
                    <asp:DropDownList ID="DdlFillFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All fill levels" Value="" />
                        <asp:ListItem Text="Has seats available (under 100%)" Value="available" />
                        <asp:ListItem Text="Almost full (80% - 99.9%)" Value="almost" />
                        <asp:ListItem Text="Full (100% or more)" Value="full" />
                        <asp:ListItem Text="Low (under 50%)" Value="low" />
                        <asp:ListItem Text="Empty (0%)" Value="empty" />
                    </asp:DropDownList>
                </div>
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlSort.ClientID %>">Sort by</label>
                    <asp:DropDownList ID="DdlSort" runat="server" CssClass="form-select">
                        <asp:ListItem Text="Upcoming first (default)" Value="start_asc" />
                        <asp:ListItem Text="Latest dates first" Value="start_desc" />
                        <asp:ListItem Text="Fill rate (highest first)" Value="fill_desc" />
                        <asp:ListItem Text="Fill rate (lowest first)" Value="fill_asc" />
                        <asp:ListItem Text="Session code (A - Z)" Value="code_asc" />
                        <asp:ListItem Text="Highest fee first" Value="fee_desc" />
                    </asp:DropDownList>
                </div>
                <div class="col-sm-6 col-lg-3">
                    <div class="filter-actions">
                        <asp:LinkButton ID="BtnApplyFilters" runat="server" CssClass="btn btn-brand flex-fill" CausesValidation="false" OnClick="BtnApplyFilters_Click">
                            <i class="bi bi-funnel-fill"></i> Apply filters
                        </asp:LinkButton>
                        <asp:LinkButton ID="BtnResetFilters" runat="server" CssClass="btn btn-outline-brand" CausesValidation="false" OnClick="BtnResetFilters_Click" ToolTip="Clear all filters" aria-label="Reset filters">
                            <i class="bi bi-arrow-counterclockwise"></i><span class="d-none d-xxl-inline">Reset</span>
                        </asp:LinkButton>
                    </div>
                </div>
            </div>
        </div>
    </section>

    <section class="panel directory-panel">
        <div class="panel-header">
            <div>
                <h2 class="panel-title">Session directory</h2>
                <p class="panel-subtitle">Fill rate and seats left are recalculated from live participant records whenever the list loads or a session is saved.</p>
            </div>
            <span class="count-chip"><i class="bi bi-calendar3"></i> <asp:Literal ID="LitResultCount" runat="server" /></span>
        </div>

        <div class="panel-body p-0">
            <div class="table-responsive">
                <asp:GridView ID="GvSessions" runat="server" AutoGenerateColumns="false" AllowPaging="true" PageSize="8"
                    GridLines="None" UseAccessibleHeader="true" CssClass="table-clean mb-0 responsive-grid"
                    HeaderStyle-CssClass="grid-head" RowStyle-CssClass="grid-row"
                    OnRowDataBound="GvSessions_RowDataBound" OnRowCommand="GvSessions_RowCommand" OnPageIndexChanging="GvSessions_PageIndexChanging"
                    PagerSettings-Mode="NumericFirstLast" PagerSettings-Position="Bottom"
                    PagerSettings-FirstPageText="&laquo;" PagerSettings-PreviousPageText="&lsaquo;"
                    PagerSettings-NextPageText="&rsaquo;" PagerSettings-LastPageText="&raquo;"
                    PagerStyle-CssClass="table-pager">
                    <Columns>
                        <asp:TemplateField HeaderText="Session">
                            <ItemTemplate>
                                <div class="session-cell">
                                    <span class="code-chip"><%#: Eval("SessionCode") %></span>
                                    <span class="cell-strong"><%#: Eval("CourseTitle") %></span>
                                    <span class="cell-sub"><%#: Eval("CourseCode") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Schedule">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong"><%# DateRangeText(Eval("StartDate"), Eval("EndDate")) %></span>
                                    <span class="cell-sub cell-nowrap"><i class="bi bi-clock"></i> <%# TimeRangeText(Eval("StartTime"), Eval("EndTime")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Trainer &amp; venue">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong"><%#: Eval("TrainerName") %></span>
                                    <span class="cell-sub"><i class="bi bi-geo-alt"></i> <%#: Eval("Venue") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Fee" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <span class="cell-strong cell-nowrap"><%# Money(Eval("Fee")) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Seats" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong cell-nowrap"><%# SeatsText(Eval("ActiveParticipants"), Eval("Capacity")) %></span>
                                    <span class="cell-sub cell-nowrap"><%# SeatsNote(Eval("ActiveParticipants"), Eval("Capacity")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Fill rate">
                            <ItemTemplate>
                                <div class="fr-meter">
                                    <div class="fr-meter-top">
                                        <strong><%# FillRateText(Eval("ActiveParticipants"), Eval("Capacity")) %></strong>
                                        <span class='<%# "fr-badge " + FillBandCss(Eval("ActiveParticipants"), Eval("Capacity")) %>'><%# FillBandLabel(Eval("ActiveParticipants"), Eval("Capacity")) %></span>
                                    </div>
                                    <div class="fr-track"><span class='<%# "fr-fill " + FillBandCss(Eval("ActiveParticipants"), Eval("Capacity")) %>' style="width: <%# FillBarWidth(Eval("ActiveParticipants"), Eval("Capacity")) %>%"></span></div>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class='<%# "badge-soft " + SessionBadgeClass(Eval("Status")) %>'><%#: Eval("Status") %></span>
                                    <%# EndedNote(Eval("Status"), Eval("EndDate")) %>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Actions" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <div class="row-actions">
                                    <a class="icon-btn" href='<%# EditUrl(Eval("SessionID")) %>' title="Edit session" aria-label="Edit session">
                                        <i class="bi bi-pencil-square"></i>
                                    </a>
                                    <asp:LinkButton runat="server" CommandName="DeletePrompt" CommandArgument='<%# Eval("SessionID") %>'
                                        CssClass="icon-btn icon-btn-danger" ToolTip="Delete session" aria-label="Delete session" CausesValidation="false">
                                        <i class="bi bi-trash3"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <span class="empty-icon"><i class="bi bi-calendar-x"></i></span>
                            <h3>No matching sessions</h3>
                            <p>Try a different search term, fill level or date range, or clear the filters to see every training session.</p>
                            <asp:LinkButton ID="BtnEmptyReset" runat="server" CssClass="btn btn-outline-brand" CausesValidation="false" OnClick="BtnResetFilters_Click">
                                <i class="bi bi-arrow-counterclockwise"></i> Clear all filters
                            </asp:LinkButton>
                        </div>
                    </EmptyDataTemplate>
                </asp:GridView>
            </div>
        </div>
    </section>

    <dialog id="deleteDialog" class="confirm-dialog" aria-labelledby="deleteDialogTitle">
        <div class="confirm-dialog-icon"><i class='<%= "bi " + DeleteDialogIcon %>'></i></div>
        <h2 id="deleteDialogTitle"><asp:Literal ID="LitDeleteTitle" runat="server" Mode="Encode" /></h2>
        <p class="confirm-dialog-name"><strong><asp:Literal ID="LitDeleteName" runat="server" Mode="Encode" /></strong> &middot; <span><asp:Literal ID="LitDeleteMeta" runat="server" Mode="Encode" /></span></p>
        <p class="confirm-dialog-text"><asp:Literal ID="LitDeleteWarning" runat="server" Mode="Encode" /></p>
        <div class="confirm-dialog-actions">
            <button type="button" class="btn btn-outline-brand" onclick="closeDeleteDialog()"><asp:Literal ID="LitDeleteCancel" runat="server" Mode="Encode" /></button>
            <asp:PlaceHolder ID="PhDeleteYes" runat="server" Visible="false">
                <button type="button" class="btn btn-danger-solid" onclick="confirmDeleteRecord('<%= BtnConfirmDelete.ClientID %>')">
                    <i class="bi bi-trash3"></i> Delete session
                </button>
            </asp:PlaceHolder>
        </div>
    </dialog>

    <asp:HiddenField ID="HfDeleteId" runat="server" />
    <asp:Button ID="BtnConfirmDelete" runat="server" CssClass="d-none" CausesValidation="false" OnClick="BtnConfirmDelete_Click" />
</asp:Content>
