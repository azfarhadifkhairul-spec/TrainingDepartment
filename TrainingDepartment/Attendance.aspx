<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Attendance.aspx.cs" Inherits="TrainingDepartment.Attendance" Title="Attendance Records" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Attendance Record Management</span>
            <h1>Attendance records</h1>
            <p>Log attendance for participants across training sessions, track present, absent, excused and pending records, and monitor live attendance percentages.</p>
        </div>
        <div class="head-actions">
            <asp:LinkButton ID="BtnExport" runat="server" CssClass="btn btn-outline-brand" CausesValidation="false" OnClick="BtnExport_Click">
                <i class="bi bi-download"></i> Export CSV
            </asp:LinkButton>
            <a class="btn btn-outline-brand" href="<%= ResolveUrl("~/AttendanceAnalysis.aspx") %>"><i class="bi bi-graph-up-arrow"></i> Attendance analysis</a>
            <a class="btn btn-brand" href="<%= ResolveUrl("~/AttendanceForm.aspx") %>"><i class="bi bi-clipboard2-plus-fill"></i> Add attendance</a>
        </div>
    </div>

    <asp:Panel ID="PnlError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitError" runat="server" Mode="Encode" />
    </asp:Panel>

    <div class="row g-3">
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-collection-fill"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Records in view</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiTotal" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiTotalSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-graph-up-arrow"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Attendance rate</p>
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
                    <p class="kpi-label">Pending follow-ups</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiPending" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiPendingSub" runat="server" /></p>
                </div>
            </article>
        </div>
    </div>
    <p class="kpi-footnote"><i class="bi bi-info-circle"></i> Attendance rate = Present &divide; (Present + Absent + Excused) &times; 100. Pending records are excluded from the rate. KPI figures cover the current filtered view only.</p>

    <section class="filter-panel">
        <div class="filter-head">
            <div>
                <h2 class="filter-title"><i class="bi bi-funnel-fill"></i> Find attendance records</h2>
                <p class="filter-sub">Search by participant, registration no., IC, session, course or remarks. Narrow the register by status and attendance date.</p>
            </div>
            <button class="filter-toggle d-lg-none" type="button" data-bs-toggle="collapse" data-bs-target="#filterBody" aria-expanded="false" aria-controls="filterBody">
                <i class="bi bi-sliders"></i> Filters
            </button>
        </div>

        <div class="collapse d-lg-block" id="filterBody">
            <div class="row g-3">
                <div class="col-lg-5">
                    <label class="form-label filter-label" for="<%= TbSearch.ClientID %>">Search</label>
                    <div class="input-icon-wrap">
                        <i class="bi bi-search"></i>
                        <asp:TextBox ID="TbSearch" runat="server" CssClass="form-control input-with-icon" MaxLength="100"
                            placeholder="e.g. Aisyah, PR-2026-0001, TS-007..." />
                    </div>
                </div>
                <div class="col-sm-7 col-lg-4">
                    <label class="form-label filter-label" for="<%= DdlSessionFilter.ClientID %>">Training session</label>
                    <asp:DropDownList ID="DdlSessionFilter" runat="server" CssClass="form-select" />
                </div>
                <div class="col-sm-5 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlStatusFilter.ClientID %>">Attendance status</label>
                    <asp:DropDownList ID="DdlStatusFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All statuses" Value="" />
                        <asp:ListItem Text="Present" Value="Present" />
                        <asp:ListItem Text="Absent" Value="Absent" />
                        <asp:ListItem Text="Excused" Value="Excused" />
                        <asp:ListItem Text="Pending" Value="Pending" />
                    </asp:DropDownList>
                </div>
            </div>

            <div class="row g-3 mt-0 align-items-end">
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= TbDateFrom.ClientID %>">Attendance from</label>
                    <asp:TextBox ID="TbDateFrom" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= TbDateTo.ClientID %>">Attendance to</label>
                    <asp:TextBox ID="TbDateTo" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlSort.ClientID %>">Sort by</label>
                    <asp:DropDownList ID="DdlSort" runat="server" CssClass="form-select">
                        <asp:ListItem Text="Newest recorded first" Value="newest" />
                        <asp:ListItem Text="Oldest recorded first" Value="oldest" />
                        <asp:ListItem Text="Attendance date (newest)" Value="date_desc" />
                        <asp:ListItem Text="Attendance date (oldest)" Value="date_asc" />
                        <asp:ListItem Text="Participant name (A - Z)" Value="name_asc" />
                        <asp:ListItem Text="Participant name (Z - A)" Value="name_desc" />
                        <asp:ListItem Text="Session date (earliest)" Value="session_asc" />
                        <asp:ListItem Text="Status (A - Z)" Value="status_asc" />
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
                <h2 class="panel-title">Attendance register</h2>
                <p class="panel-subtitle">Select a record to view the full details and attendance analysis, edit it, or remove it.</p>
            </div>
            <span class="count-chip"><i class="bi bi-clipboard2-check"></i> <asp:Literal ID="LitResultCount" runat="server" /></span>
        </div>

        <div class="panel-body p-0">
            <div class="table-responsive">
                <asp:GridView ID="GvAttendance" runat="server" AutoGenerateColumns="false" AllowPaging="true" PageSize="8"
                    GridLines="None" UseAccessibleHeader="true" CssClass="table-clean mb-0 responsive-grid"
                    HeaderStyle-CssClass="grid-head" RowStyle-CssClass="grid-row"
                    OnRowDataBound="GvAttendance_RowDataBound" OnRowCommand="GvAttendance_RowCommand" OnPageIndexChanging="GvAttendance_PageIndexChanging"
                    PagerSettings-Mode="NumericFirstLast" PagerSettings-Position="Bottom"
                    PagerSettings-FirstPageText="&laquo;" PagerSettings-PreviousPageText="&lsaquo;"
                    PagerSettings-NextPageText="&rsaquo;" PagerSettings-LastPageText="&raquo;"
                    PagerStyle-CssClass="table-pager">
                    <Columns>
                        <asp:TemplateField HeaderText="Participant">
                            <ItemTemplate>
                                <div class="person-cell">
                                    <span class="avatar"><%#: Initials(Eval("ParticipantFullName")) %></span>
                                    <div>
                                        <a class="person-name" href="<%# DetailsUrl(Eval("AttendanceID")) %>"><%#: Eval("ParticipantFullName") %></a>
                                        <span class="person-sub"><%#: Eval("ParticipantRegistrationNo") %> &middot; <%#: Eval("ParticipantICNumber") %></span>
                                        <span class="person-contact"><%#: Eval("ParticipantEmail") %></span>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Training session">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong"><%#: Eval("SessionCode") %></span>
                                    <span class="cell-sub"><%#: Eval("CourseTitle") %></span>
                                    <span class="cell-sub cell-date"><i class="bi bi-calendar-event"></i> <%#: SessionDateText(Eval("SessionStartDate"), Eval("SessionEndDate")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Attendance date">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong cell-nowrap"><%#: DateText(Eval("AttendanceDate")) %></span>
                                    <span class="cell-sub cell-nowrap"><%#: LoggedText(Eval("CreatedAt")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>
                                <span class='<%# "badge-soft " + StatusBadgeClass(Eval("AttendanceStatus")) %>'><%#: Eval("AttendanceStatus") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Attendance rate">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class='<%# "cell-strong cell-nowrap " + RateTextClass(Eval("ParticipantPresentCount"), Eval("ParticipantAssessedCount")) %>'><%# RateText(Eval("ParticipantPresentCount"), Eval("ParticipantAssessedCount")) %></span>
                                    <span class="cell-sub cell-nowrap"><%# RateNote(Eval("ParticipantPresentCount"), Eval("ParticipantAssessedCount")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Remarks">
                            <ItemTemplate>
                                <span class="remarks-preview"><%#: RemarksText(Eval("Remarks")) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Actions" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <div class="row-actions">
                                    <asp:LinkButton runat="server" CommandName="ViewRecord" CommandArgument='<%# Eval("AttendanceID") %>'
                                        CssClass="icon-btn" ToolTip="View attendance details" CausesValidation="false">
                                        <i class="bi bi-eye"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton runat="server" CommandName="EditRecord" CommandArgument='<%# Eval("AttendanceID") %>'
                                        CssClass="icon-btn" ToolTip="Edit attendance record" CausesValidation="false">
                                        <i class="bi bi-pencil-square"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton runat="server" CommandName="DeletePrompt" CommandArgument='<%# Eval("AttendanceID") %>'
                                        CssClass="icon-btn icon-btn-danger" ToolTip="Delete attendance record" CausesValidation="false">
                                        <i class="bi bi-trash3"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <span class="empty-icon"><i class="bi bi-clipboard2-x"></i></span>
                            <h3>No matching attendance records</h3>
                            <p>Try a different search term or date range, or clear the filters to see every attendance record.</p>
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
