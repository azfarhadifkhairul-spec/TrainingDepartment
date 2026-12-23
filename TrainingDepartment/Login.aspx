<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="TrainingDepartment.Login" Title="Sign in | Seri Harmoni Training" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Sign in | Seri Harmoni Training</title>
    <link href="<%= ResolveUrl("~/Content/bootstrap.min.css") %>" rel="stylesheet" />
    <link href="<%= ResolveUrl("~/Content/bootstrap-icons.min.css") %>" rel="stylesheet" />
    <link href="<%= ResolveUrl("~/Content/site.css") %>" rel="stylesheet" />
</head>
<body class="login-body">
    <form id="form1" runat="server">
        <div class="login-page">
            <div class="login-shell">

                <section class="login-visual">
                    <span class="login-deco login-deco-one"></span>
                    <span class="login-deco login-deco-two"></span>

                    <a class="login-brand" href="<%= ResolveUrl("~/Login.aspx") %>">
                        <span class="brand-mark"><i class="bi bi-buildings"></i></span>
                        <span class="brand-text">
                            <strong>Seri Harmoni</strong>
                            <small>Convention &amp; Leisure Centre</small>
                        </span>
                    </a>

                    <div class="login-visual-content">
                        <span class="login-kicker"><i class="bi bi-stars"></i> Scope 13 &middot; Training Department</span>
                        <h1>Every participant,<br /><span>accurately managed.</span></h1>
                        <p class="login-lead">Register trainees, track session seats and keep fees and payments clear from first enquiry to completion.</p>

                        <div class="login-flow-card" aria-hidden="true">
                            <p class="login-flow-title"><i class="bi bi-diagram-3"></i> Department workflow</p>
                            <div class="login-flow-step is-complete">
                                <span class="flow-dot"><i class="bi bi-check-lg"></i></span>
                                <div><strong>Course created</strong><small>Data Analytics with Power BI</small></div>
                            </div>
                            <div class="login-flow-step is-complete">
                                <span class="flow-dot"><i class="bi bi-check-lg"></i></span>
                                <div><strong>Session scheduled</strong><small>TS-001 &middot; Dewan Melati &middot; 20 seats</small></div>
                            </div>
                            <div class="login-flow-step is-current">
                                <span class="flow-dot">3</span>
                                <div><strong>Participant registered</strong><small>Fee, discounts and balance calculated</small></div>
                            </div>
                            <div class="login-flow-step">
                                <span class="flow-dot">4</span>
                                <div><strong>Attendance recorded</strong><small>Handed over to Attendance Records</small></div>
                            </div>
                        </div>
                    </div>

                    <p class="login-visual-foot">Seri Harmoni Convention and Leisure Centre Sdn. Bhd.</p>
                </section>

                <section class="login-panel">
                    <div class="login-panel-inner">
                        <div class="login-mobile-brand">
                            <span class="brand-mark"><i class="bi bi-buildings"></i></span>
                            <span class="brand-text"><strong>Seri Harmoni</strong><small>Training Department</small></span>
                        </div>

                        <span class="login-eyebrow">Staff access</span>
                        <h2>Welcome back</h2>
                        <p class="login-sub">Sign in to manage participant records for the Training Department.</p>

                        <asp:Panel ID="PnlInfo" runat="server" Visible="false" CssClass="login-alert login-alert-info" role="status">
                            <i class="bi bi-info-circle-fill"></i>
                            <asp:Literal ID="LitInfo" runat="server" Mode="Encode" />
                        </asp:Panel>

                        <asp:Panel ID="PnlError" runat="server" Visible="false" CssClass="login-alert login-alert-danger" role="alert">
                            <i class="bi bi-exclamation-octagon-fill"></i>
                            <asp:Literal ID="LitError" runat="server" Mode="Encode" />
                        </asp:Panel>

                        <asp:Panel ID="PnlDbError" runat="server" Visible="false" CssClass="login-alert login-alert-danger" role="alert">
                            <i class="bi bi-database-exclamation"></i>
                            <div>
                                <strong>Database is not ready.</strong><br />
                                <asp:Literal ID="LitDbError" runat="server" Mode="Encode" />
                            </div>
                        </asp:Panel>

                        <div class="login-field">
                            <label class="login-label" for="<%= TbUsername.ClientID %>">Username</label>
                            <div class="login-input-wrap">
                                <i class="bi bi-person"></i>
                                <asp:TextBox ID="TbUsername" runat="server" CssClass="login-input" MaxLength="50"
                                    placeholder="Enter your username" autocomplete="username" spellcheck="false" />
                            </div>
                        </div>

                        <div class="login-field">
                            <label class="login-label" for="<%= TbPassword.ClientID %>">Password</label>
                            <div class="login-input-wrap">
                                <i class="bi bi-lock"></i>
                                <asp:TextBox ID="TbPassword" runat="server" TextMode="Password" CssClass="login-input login-input-password"
                                    MaxLength="64" placeholder="Enter your password" autocomplete="current-password" />
                                <button type="button" class="password-toggle" id="btnTogglePassword" aria-label="Show password" aria-pressed="false">
                                    <i class="bi bi-eye" id="passwordToggleIcon"></i>
                                </button>
                            </div>
                        </div>

                        <asp:Button ID="BtnLogin" runat="server" Text="Sign in" CssClass="btn-login" OnClick="BtnLogin_Click" />

                        <div class="login-demo">
                            <div class="login-demo-head"><i class="bi bi-key"></i><span>Prototype demo accounts</span></div>
                            <div class="login-demo-list">
                                <button type="button" class="demo-account" data-username="admin" data-password="Admin@123">
                                    <span><strong>Training Manager</strong><small>admin / Admin@123</small></span>
                                    <i class="bi bi-arrow-up-right"></i>
                                </button>
                                <button type="button" class="demo-account" data-username="nurul" data-password="Trainer@123">
                                    <span><strong>Training Officer</strong><small>nurul / Trainer@123</small></span>
                                    <i class="bi bi-arrow-up-right"></i>
                                </button>
                            </div>
                        </div>

                        <p class="login-copyright">&copy; 2026 Seri Harmoni Convention and Leisure Centre Sdn. Bhd.</p>
                    </div>
                </section>

            </div>
        </div>

        <script src="<%= ResolveUrl("~/Scripts/bootstrap.bundle.min.js") %>"></script>
        <script src="<%= ResolveUrl("~/Scripts/site.js") %>"></script>
    </form>
</body>
</html>
