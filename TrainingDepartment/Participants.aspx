<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Participants.aspx.cs" Inherits="TrainingDepartment.Participants" Title="Participant Records" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Participant Record Management</span>
            <h1>Participant records</h1>
            <p>Register trainees, keep their session and contact details accurate, and follow every fee and balance in one place.</p>
        </div>
        <div class="head-actions">
            <asp:LinkButton ID="BtnExport" runat="server" CssClass="btn btn-outline-brand" CausesValidation="false" OnClick="BtnExport_Click">
                <i class="bi bi-download"></i> Export CSV
            </asp:LinkButton>
            <a class="btn btn-brand" href="<%= ResolveUrl("~/ParticipantForm.aspx") %>"><i class="bi bi-person-plus-fill"></i> Add participant</a>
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
                <span class="kpi-icon"><i class="bi bi-person-check-fill"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Active participants</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiActive" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiActiveSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-wallet2"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Outstanding balance</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiOutstanding" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiOutstandingSub" runat="server" /></p>
                </div>
            </article>
        </div>
        <div class="col-sm-6 col-xl-3">
            <article class="kpi-card">
                <span class="kpi-icon"><i class="bi bi-cash-coin"></i></span>
                <div class="kpi-copy">
                    <p class="kpi-label">Fees collected</p>
                    <p class="kpi-value"><asp:Literal ID="LitKpiCollected" runat="server" /></p>
                    <p class="kpi-note"><asp:Literal ID="LitKpiCollectedSub" runat="server" /></p>
                </div>
            </article>
        </div>
    </div>
    <p class="kpi-footnote"><i class="bi bi-info-circle"></i> Fee, paid, outstanding and collection figures include active registrations in the current filtered view only.</p>

    <section class="filter-panel">
        <div class="filter-head">
            <div>
                <h2 class="filter-title"><i class="bi bi-funnel-fill"></i> Find participants</h2>
                <p class="filter-sub">Search by name, registration no., IC, email, phone, organisation, course or session code.</p>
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
                            placeholder="e.g. Aisyah, PR-2026-0001, TS-001..." />
                    </div>
                </div>
                <div class="col-sm-6 col-lg-4">
                    <label class="form-label filter-label" for="<%= DdlSessionFilter.ClientID %>">Training session</label>
                    <asp:DropDownList ID="DdlSessionFilter" runat="server" CssClass="form-select" />
                </div>
                <div class="col-sm-6 col-lg-4">
                    <label class="form-label filter-label" for="<%= DdlSort.ClientID %>">Sort by</label>
                    <asp:DropDownList ID="DdlSort" runat="server" CssClass="form-select">
                        <asp:ListItem Text="Newest registration first" Value="newest" />
                        <asp:ListItem Text="Oldest registration first" Value="oldest" />
                        <asp:ListItem Text="Participant name (A - Z)" Value="name_asc" />
                        <asp:ListItem Text="Participant name (Z - A)" Value="name_desc" />
                        <asp:ListItem Text="Highest net fee" Value="fee_desc" />
                        <asp:ListItem Text="Highest outstanding balance" Value="balance_desc" />
                        <asp:ListItem Text="Session date (earliest first)" Value="session_asc" />
                    </asp:DropDownList>
                </div>
            </div>

            <div class="row g-3 mt-0 align-items-end">
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlRegStatusFilter.ClientID %>">Registration status</label>
                    <asp:DropDownList ID="DdlRegStatusFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All statuses" Value="" />
                        <asp:ListItem Text="Active" Value="Active" />
                        <asp:ListItem Text="Waitlisted" Value="Waitlisted" />
                        <asp:ListItem Text="Cancelled" Value="Cancelled" />
                    </asp:DropDownList>
                </div>
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlPayStatusFilter.ClientID %>">Payment status</label>
                    <asp:DropDownList ID="DdlPayStatusFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All payment statuses" Value="" />
                        <asp:ListItem Text="Paid" Value="Paid" />
                        <asp:ListItem Text="Partial" Value="Partial" />
                        <asp:ListItem Text="Unpaid" Value="Unpaid" />
                    </asp:DropDownList>
                </div>
                <div class="col-sm-6 col-lg-3">
                    <label class="form-label filter-label" for="<%= DdlTypeFilter.ClientID %>">Participant type</label>
                    <asp:DropDownList ID="DdlTypeFilter" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All types" Value="" />
                        <asp:ListItem Text="Individual" Value="Individual" />
                        <asp:ListItem Text="Corporate" Value="Corporate" />
                        <asp:ListItem Text="Government" Value="Government" />
                        <asp:ListItem Text="Student" Value="Student" />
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
                <h2 class="panel-title">Participant directory</h2>
                <p class="panel-subtitle">Select a participant to view the full profile, edit details or remove a record.</p>
            </div>
            <span class="count-chip"><i class="bi bi-people"></i> <asp:Literal ID="LitResultCount" runat="server" /></span>
        </div>

        <div class="panel-body p-0">
            <div class="table-responsive">
                <asp:GridView ID="GvParticipants" runat="server" AutoGenerateColumns="false" AllowPaging="true" PageSize="8"
                    GridLines="None" UseAccessibleHeader="true" CssClass="table-clean mb-0 responsive-grid"
                    HeaderStyle-CssClass="grid-head" RowStyle-CssClass="grid-row"
                    OnRowDataBound="GvParticipants_RowDataBound" OnRowCommand="GvParticipants_RowCommand" OnPageIndexChanging="GvParticipants_PageIndexChanging"
                    PagerSettings-Mode="NumericFirstLast" PagerSettings-Position="Bottom"
                    PagerSettings-FirstPageText="&laquo;" PagerSettings-PreviousPageText="&lsaquo;"
                    PagerSettings-NextPageText="&rsaquo;" PagerSettings-LastPageText="&raquo;"
                    PagerStyle-CssClass="table-pager">
                    <Columns>
                        <asp:TemplateField HeaderText="Participant">
                            <ItemTemplate>
                                <div class="person-cell">
                                    <span class="avatar"><%#: Initials(Eval("FullName")) %></span>
                                    <div>
                                        <a class="person-name" href="<%# DetailsUrl(Eval("ParticipantID")) %>"><%#: Eval("FullName") %></a>
                                        <span class="person-sub"><%#: Eval("RegistrationNo") %> &middot; <%#: DateText(Eval("RegistrationDate")) %></span>
                                        <span class="person-contact"><%#: Eval("Email") %></span>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Training session">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class="cell-strong"><%#: Eval("SessionCode") %></span>
                                    <span class="cell-sub"><%#: Eval("CourseTitle") %></span>
                                    <span class="cell-sub cell-date"><i class="bi bi-calendar-event"></i> <%#: DateText(Eval("SessionStartDate")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Type">
                            <ItemTemplate>
                                <span class="type-pill"><%#: Eval("ParticipantType") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Net fee" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <span class="cell-strong cell-nowrap"><%# Money(Eval("NetFee")) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Balance" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <div class="cell-stack">
                                    <span class='<%# "cell-strong cell-nowrap " + BalanceClass(Eval("OutstandingBalance")) %>'><%# Money(Eval("OutstandingBalance")) %></span>
                                    <span class="cell-sub cell-nowrap"><%# PaidNote(Eval("AmountPaid")) %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>
                                <div class="badge-stack">
                                    <span class='<%# "badge-soft " + RegBadgeClass(Eval("RegistrationStatus")) %>'><%#: Eval("RegistrationStatus") %></span>
                                    <span class='<%# "badge-soft " + PayBadgeClass(Eval("PaymentStatus")) %>'><%#: Eval("PaymentStatus") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Actions" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <div class="row-actions">
                                    <asp:LinkButton runat="server" CommandName="ViewRecord" CommandArgument='<%# Eval("ParticipantID") %>'
                                        CssClass="icon-btn" ToolTip="View participant profile" CausesValidation="false">
                                        <i class="bi bi-eye"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton runat="server" CommandName="EditRecord" CommandArgument='<%# Eval("ParticipantID") %>'
                                        CssClass="icon-btn" ToolTip="Edit participant record" CausesValidation="false">
                                        <i class="bi bi-pencil-square"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton runat="server" CommandName="DeletePrompt" CommandArgument='<%# Eval("ParticipantID") %>'
                                        CssClass="icon-btn icon-btn-danger" ToolTip="Delete participant record" CausesValidation="false">
                                        <i class="bi bi-trash3"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <span class="empty-icon"><i class="bi bi-search"></i></span>
                            <h3>No matching participants</h3>
                            <p>Try a different search term or clear the filters to see every participant record.</p>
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
        <h2 id="deleteDialogTitle">Delete participant record?</h2>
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
