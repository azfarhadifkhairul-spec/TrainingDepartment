<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ParticipantDetails.aspx.cs" Inherits="TrainingDepartment.ParticipantDetails" Title="Participant Profile" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="crumbs" aria-label="Breadcrumb">
        <a href="<%= ResolveUrl("~/Participants.aspx") %>">Participant records</a>
        <i class="bi bi-chevron-right"></i>
        <span>Participant profile</span>
    </nav>

    <div class="page-head">
        <div class="page-head-copy">
            <span class="page-eyebrow">Participant Record Management</span>
            <h1>Participant profile</h1>
            <p>Full registration, session and fee details for this trainee.</p>
        </div>
        <div class="head-actions no-print">
            <a class="btn btn-outline-brand" href="<%= ResolveUrl("~/Participants.aspx") %>"><i class="bi bi-arrow-left"></i> Back to records</a>
            <button type="button" class="btn btn-outline-brand" onclick="window.print()"><i class="bi bi-printer"></i> Print</button>
            <a class="btn btn-brand" href="<%: EditUrl %>"><i class="bi bi-pencil-square"></i> Edit record</a>
        </div>
    </div>

    <asp:Panel ID="PnlError" runat="server" Visible="false" CssClass="inline-alert inline-alert-danger" role="alert">
        <i class="bi bi-exclamation-octagon-fill"></i>
        <asp:Literal ID="LitError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:FormView ID="FvParticipant" runat="server" DataKeyNames="ParticipantID">
        <ItemTemplate>
            <section class="panel profile-hero">
                <div class="profile-identity">
                    <span class="avatar avatar-xl"><%#: Initials(Eval("FullName")) %></span>
                    <div class="profile-main">
                        <div class="profile-badges">
                            <span class='<%# "badge-soft " + RegBadgeClass(Eval("RegistrationStatus")) %>'><%#: Eval("RegistrationStatus") %></span>
                            <span class='<%# "badge-soft " + PayBadgeClass(Eval("PaymentStatus")) %>'><%#: Eval("PaymentStatus") %></span>
                            <span class="type-pill"><%#: Eval("ParticipantType") %></span>
                        </div>
                        <h2><%#: Eval("FullName") %></h2>
                        <p class="profile-meta">
                            <span><i class="bi bi-person-vcard"></i><%#: Eval("RegistrationNo") %></span>
                            <span><i class="bi bi-envelope"></i><%#: Eval("Email") %></span>
                            <span><i class="bi bi-telephone"></i><%#: Eval("Phone") %></span>
                        </p>
                    </div>
                </div>
                <div class="profile-balance">
                    <span class="profile-balance-label">Outstanding balance</span>
                    <strong class='<%# "profile-balance-value " + BalanceTextClass(Eval("OutstandingBalance")) %>'><%# Money(Eval("OutstandingBalance")) %></strong>
                    <small><%#: BalanceCaption(Eval("OutstandingBalance"), Eval("PaymentStatus")) %></small>
                    <div class="profile-progress"><span style="width: <%# PaidPercent(Eval("AmountPaid"), Eval("NetFee")) %>%"></span></div>
                    <small><%#: PaidPercent(Eval("AmountPaid"), Eval("NetFee")) %>% of net fee paid</small>
                </div>
            </section>

            <div class="row g-4 mt-1">
                <div class="col-xl-8">
                    <section class="panel">
                        <div class="panel-header">
                            <div class="panel-heading-with-icon">
                                <span class="section-icon"><i class="bi bi-person-vcard"></i></span>
                                <div>
                                    <h2 class="panel-title">Personal information</h2>
                                    <p class="panel-subtitle">Identity and contact details captured at registration.</p>
                                </div>
                            </div>
                        </div>
                        <div class="panel-body">
                            <div class="detail-grid">
                                <div class="detail-item">
                                    <span class="detail-label">Full name</span>
                                    <span class="detail-value"><%#: Eval("FullName") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">IC / MyKad number</span>
                                    <span class="detail-value"><%#: Eval("ICNumber") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Email address</span>
                                    <span class="detail-value"><%#: Eval("Email") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Phone number</span>
                                    <span class="detail-value"><%#: Eval("Phone") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Participant type</span>
                                    <span class="detail-value"><%#: Eval("ParticipantType") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Organisation / company</span>
                                    <span class="detail-value"><%#: OrganisationText(Eval("Organisation")) %></span>
                                </div>
                                <div class="detail-item detail-item-wide">
                                    <span class="detail-label">Remarks</span>
                                    <span class="detail-value"><%#: RemarksText(Eval("Remarks")) %></span>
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
                                    <p class="panel-subtitle">The session this participant is registered for.</p>
                                </div>
                            </div>
                            <span class='<%# "badge-soft " + SessionBadgeClass(Eval("SessionStatus")) %>'><%#: Eval("SessionStatus") %></span>
                        </div>
                        <div class="panel-body">
                            <div class="detail-grid">
                                <div class="detail-item detail-item-wide">
                                    <span class="detail-label">Course</span>
                                    <span class="detail-value"><%#: Eval("CourseTitle") %> <small class="detail-inline"><%#: Eval("CourseCode") %></small></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Session</span>
                                    <span class="detail-value"><%#: Eval("SessionCode") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Trainer</span>
                                    <span class="detail-value"><%#: Eval("TrainerName") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Date</span>
                                    <span class="detail-value"><%#: DateRangeText(Eval("SessionStartDate"), Eval("SessionEndDate")) %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Time</span>
                                    <span class="detail-value"><%#: TimeRangeText(Eval("SessionStartTime"), Eval("SessionEndTime")) %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Venue</span>
                                    <span class="detail-value"><%#: Eval("Venue") %></span>
                                </div>
                                <div class="detail-item">
                                    <span class="detail-label">Early-bird deadline</span>
                                    <span class="detail-value"><%#: EarlyBirdDeadlineText(Eval("EarlyBirdDeadline")) %></span>
                                </div>
                            </div>
                        </div>
                    </section>

                    <section class="panel mt-4">
                        <div class="panel-header">
                            <div class="panel-heading-with-icon">
                                <span class="section-icon"><i class="bi bi-receipt-cutoff"></i></span>
                                <div>
                                    <h2 class="panel-title">Fee &amp; payment breakdown</h2>
                                    <p class="panel-subtitle">The fee snapshot stored when this record was saved.</p>
                                </div>
                            </div>
                        </div>
                        <div class="panel-body">
                            <div class="fee-breakdown">
                                <div class="fee-row">
                                    <span>Base training fee <small><%#: Eval("SessionCode") %> session fee</small></span>
                                    <strong><%# Money(Eval("BaseFee")) %></strong>
                                </div>
                                <div class="fee-row">
                                    <span>Early-bird discount <em>(10%)</em><small><%#: EarlyBirdNote(Eval("RegistrationDate"), Eval("EarlyBirdDeadline")) %></small></span>
                                    <strong class="fee-discount">&minus; <%# Money(Eval("EarlyBirdDiscount")) %></strong>
                                </div>
                                <div class="fee-row">
                                    <span>Corporate discount <em>(5%)</em><small><%#: CorporateNote(Eval("ParticipantType"), Eval("Organisation")) %></small></span>
                                    <strong class="fee-discount">&minus; <%# Money(Eval("CorporateDiscount")) %></strong>
                                </div>
                                <div class="fee-row fee-row-total">
                                    <span>Net payable fee</span>
                                    <strong><%# Money(Eval("NetFee")) %></strong>
                                </div>
                                <div class="fee-row">
                                    <span>Amount paid</span>
                                    <strong><%# Money(Eval("AmountPaid")) %></strong>
                                </div>
                                <div class="fee-row fee-row-due">
                                    <span>Outstanding balance</span>
                                    <strong><%# Money(Eval("OutstandingBalance")) %></strong>
                                </div>
                            </div>
                            <p class="fee-formula">
                                <i class="bi bi-info-circle-fill"></i>
                                <span>Net fee = base fee &minus; early-bird 10% &minus; corporate 5%. Outstanding balance = net fee &minus; amount paid. Edit the record if the session, registration date, participant type or amount paid changes.</span>
                            </p>
                        </div>
                    </section>
                </div>

                <div class="col-xl-4">
                    <aside class="detail-aside">
                        <section class="panel">
                            <div class="panel-header">
                                <div>
                                    <h2 class="panel-title">Record summary</h2>
                                    <p class="panel-subtitle">Key dates and linked activity.</p>
                                </div>
                            </div>
                            <div class="panel-body pt-0">
                                <dl class="summary-list">
                                    <div><dt>Registration no.</dt><dd><%#: Eval("RegistrationNo") %></dd></div>
                                    <div><dt>Registered on</dt><dd><%#: DateText(Eval("RegistrationDate")) %></dd></div>
                                    <div><dt>Last updated</dt><dd><%#: DateTimeText(Eval("UpdatedAt")) %></dd></div>
                                    <div><dt>Attendance records</dt><dd><%#: AttendanceText(Eval("AttendanceCount")) %></dd></div>
                                    <div><dt>Session status</dt><dd><%#: Eval("SessionStatus") %></dd></div>
                                </dl>
                            </div>
                        </section>

                        <section class="panel mt-4">
                            <div class="panel-header">
                                <div>
                                    <h2 class="panel-title">Payment summary</h2>
                                    <p class="panel-subtitle">How the balance is currently classified.</p>
                                </div>
                            </div>
                            <div class="panel-body pt-0">
                                <div class="summary-payment">
                                    <div><span>Net fee</span><strong><%# Money(Eval("NetFee")) %></strong></div>
                                    <div><span>Paid</span><strong><%# Money(Eval("AmountPaid")) %></strong></div>
                                    <div class="summary-payment-due"><span>Balance</span><strong><%# Money(Eval("OutstandingBalance")) %></strong></div>
                                </div>
                                <p class="payment-rule">
                                    <span class='<%# "badge-soft " + PayBadgeClass(Eval("PaymentStatus")) %>'><%#: Eval("PaymentStatus") %></span>
                                    <span>Unpaid = RM 0.00 paid &middot; Partial = some payment received &middot; Paid = net fee settled in full.</span>
                                </p>
                            </div>
                        </section>

                        <section class="panel danger-zone mt-4 no-print">
                            <div class="panel-body">
                                <span class="danger-icon"><i class="bi bi-trash3"></i></span>
                                <h2 class="panel-title">Delete participant</h2>
                                <p><%#: DeleteHint(Eval("AttendanceCount")) %></p>
                                <button type="button" class="btn btn-danger-outline w-100" onclick="openDeleteDialog()">
                                    <i class="bi bi-trash3"></i> Delete participant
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
