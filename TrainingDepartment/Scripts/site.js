(function () {
    'use strict';

    function ready(callback) {
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', callback);
        } else {
            callback();
        }
    }

    ready(function () {
        // ---------- mobile sidebar ----------
        var sidebar = document.getElementById('appSidebar');
        var backdrop = document.getElementById('sidebarBackdrop');
        var toggle = document.getElementById('sidebarToggle');

        function setSidebar(open) {
            if (!sidebar) {
                return;
            }

            sidebar.classList.toggle('is-open', open);
            if (backdrop) {
                backdrop.classList.toggle('is-open', open);
            }
            if (toggle) {
                toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
            }
            document.body.classList.toggle('sidebar-open', open);
        }

        if (toggle) {
            toggle.addEventListener('click', function () {
                setSidebar(!sidebar.classList.contains('is-open'));
            });
        }

        if (backdrop) {
            backdrop.addEventListener('click', function () {
                setSidebar(false);
            });
        }

        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape') {
                setSidebar(false);
            }
        });

        window.addEventListener('resize', function () {
            if (window.innerWidth >= 992) {
                setSidebar(false);
            }
        });

        // ---------- login: show / hide password ----------
        var passwordToggle = document.getElementById('btnTogglePassword');
        if (passwordToggle) {
            var passwordInput = document.querySelector('.login-input-password');
            var passwordIcon = document.getElementById('passwordToggleIcon');

            passwordToggle.addEventListener('click', function () {
                if (!passwordInput) {
                    return;
                }

                var showing = passwordInput.type === 'text';
                passwordInput.type = showing ? 'password' : 'text';
                passwordToggle.setAttribute('aria-pressed', showing ? 'false' : 'true');
                passwordToggle.setAttribute('aria-label', showing ? 'Show password' : 'Hide password');
                if (passwordIcon) {
                    passwordIcon.className = showing ? 'bi bi-eye' : 'bi bi-eye-slash';
                }
                passwordInput.focus();
            });
        }

        // ---------- login: one-click demo accounts ----------
        var demoButtons = document.querySelectorAll('.demo-account');
        Array.prototype.forEach.call(demoButtons, function (button) {
            button.addEventListener('click', function () {
                var username = button.getAttribute('data-username') || '';
                var password = button.getAttribute('data-password') || '';
                var usernameInput = document.querySelector('input[name$="TbUsername"]');
                var passwordInput = document.querySelector('input[name$="TbPassword"]');

                if (usernameInput) {
                    usernameInput.value = username;
                }
                if (passwordInput) {
                    passwordInput.value = password;
                    passwordInput.type = 'password';
                    passwordInput.focus();
                }

                var toggleButton = document.getElementById('btnTogglePassword');
                var toggleIcon = document.getElementById('passwordToggleIcon');
                if (toggleButton) {
                    toggleButton.setAttribute('aria-pressed', 'false');
                    toggleButton.setAttribute('aria-label', 'Show password');
                }
                if (toggleIcon) {
                    toggleIcon.className = 'bi bi-eye';
                }
            });
        });

        // ---------- confirmation dialog: close when the backdrop is clicked ----------
        var dialog = document.getElementById('deleteDialog');
        if (dialog && typeof dialog.showModal === 'function') {
            dialog.addEventListener('click', function (event) {
                if (event.target === dialog) {
                    dialog.close();
                }
            });
        }

        // ---------- keep the filter panel open after a postback when filters are active ----------
        var filterBody = document.getElementById('filterBody');
        if (filterBody && window.innerWidth < 992) {
            var filterActive = false;
            var searchInput = document.querySelector('[id$="TbSearch"]');
            if (searchInput && searchInput.value.trim().length > 0) {
                filterActive = true;
            }

            var filterSelectIds = ['DdlSessionFilter', 'DdlRegStatusFilter', 'DdlPayStatusFilter', 'DdlTypeFilter'];
            for (var i = 0; i < filterSelectIds.length; i++) {
                var filterSelect = document.querySelector('[id$="' + filterSelectIds[i] + '"]');
                if (filterSelect && filterSelect.value && filterSelect.value !== '0') {
                    filterActive = true;
                }
            }

            if (filterActive) {
                filterBody.classList.add('show');
                var filterToggle = document.querySelector('.filter-toggle');
                if (filterToggle) {
                    filterToggle.setAttribute('aria-expanded', 'true');
                }
            }
        }
    });

    // ---------- shared delete dialog helpers (used by Participants and ParticipantDetails) ----------
    window.openDeleteDialog = function () {
        var dialog = document.getElementById('deleteDialog');
        if (!dialog) {
            return;
        }

        if (typeof dialog.showModal === 'function') {
            if (!dialog.open) {
                dialog.showModal();
            }
        } else {
            dialog.setAttribute('open', 'open');
        }
    };

    window.closeDeleteDialog = function () {
        var dialog = document.getElementById('deleteDialog');
        if (!dialog) {
            return;
        }

        if (typeof dialog.close === 'function') {
            dialog.close();
        } else {
            dialog.removeAttribute('open');
        }
    };

    window.confirmDeleteRecord = function (buttonId) {
        var button = document.getElementById(buttonId);
        if (button) {
            button.click();
        }
    };
})();
