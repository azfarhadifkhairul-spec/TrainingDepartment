/* ============================================================================
   Participant Record Management - live fee analysis and client validation
   ----------------------------------------------------------------------------
   This file mirrors FeeCalculator.cs and DomainRules.cs in the browser so the
   quote card updates while the user types. The server always recalculates and
   re-validates before saving; browser values are never trusted as final.
   ============================================================================ */
(function () {
    'use strict';

    var config = window.PARTICIPANT_FORM_CONFIG || { sessions: [], earlyBirdRate: 0.10, corporateRate: 0.05 };
    var sessions = config.sessions || [];
    var sessionMap = {};
    var monthNames = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

    for (var i = 0; i < sessions.length; i++) {
        sessionMap[String(sessions[i].id)] = sessions[i];
    }

    function byId(id) {
        return document.getElementById(id);
    }

    function bySuffix(suffix) {
        return document.querySelector('[id$="' + suffix + '"]');
    }

    // ---------- small utilities ----------

    function pad2(number) {
        return number < 10 ? '0' + number : String(number);
    }

    function todayIso() {
        var now = new Date();
        return now.getFullYear() + '-' + pad2(now.getMonth() + 1) + '-' + pad2(now.getDate());
    }

    function isRealDateString(value) {
        var match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(String(value || ''));
        if (!match) {
            return false;
        }

        var year = parseInt(match[1], 10);
        var month = parseInt(match[2], 10);
        var day = parseInt(match[3], 10);
        var date = new Date(year, month - 1, day);
        return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day;
    }

    function prettyDate(value) {
        var match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(String(value || ''));
        if (!match) {
            return '';
        }

        return match[3] + ' ' + monthNames[parseInt(match[2], 10) - 1] + ' ' + match[1];
    }

    function money(cents) {
        var negative = cents < 0;
        var absolute = Math.abs(cents);
        var whole = String(Math.floor(absolute / 100)).replace(/\B(?=(\d{3})+(?!\d))/g, ',');
        var fraction = pad2(absolute % 100);
        return (negative ? '-' : '') + 'RM ' + whole + '.' + fraction;
    }

    /** Returns whole cents, or null when the text is not a valid amount (max 2 decimals). */
    function parseAmountToCents(raw) {
        var text = String(raw === null || raw === undefined ? '' : raw).trim();
        if (!/^\d{1,7}(\.\d{1,2})?$/.test(text)) {
            return null;
        }

        var parts = text.split('.');
        var whole = parseInt(parts[0], 10);
        var fraction = parts.length > 1 ? parseInt((parts[1] + '00').slice(0, 2), 10) : 0;
        return whole * 100 + fraction;
    }

    // ---------- form control references ----------

    var els = {
        fullName: bySuffix('TbFullName'),
        ic: bySuffix('TbIC'),
        email: bySuffix('TbEmail'),
        phone: bySuffix('TbPhone'),
        type: bySuffix('DdlParticipantType'),
        organisation: bySuffix('TbOrganisation'),
        session: bySuffix('DdlSession'),
        registrationDate: bySuffix('TbRegistrationDate'),
        registrationStatus: bySuffix('DdlRegistrationStatus'),
        amountPaid: bySuffix('TbAmountPaid'),
        remarks: bySuffix('TbRemarks')
    };

    var quoteEls = {
        sessionName: byId('quoteSessionName'),
        base: byId('quoteBase'),
        early: byId('quoteEarly'),
        earlyNote: byId('quoteEarlyNote'),
        corporate: byId('quoteCorporate'),
        corporateNote: byId('quoteCorporateNote'),
        net: byId('quoteNet'),
        paid: byId('quotePaid'),
        outstanding: byId('quoteOutstanding'),
        payBadge: byId('quotePayBadge'),
        progressBar: byId('quoteProgressBar'),
        progressText: byId('quoteProgressText'),
        sessionInfo: byId('sessionInfo'),
        sessionInfoCode: byId('sessionInfoCode'),
        sessionInfoSeats: byId('sessionInfoSeats'),
        sessionInfoTitle: byId('sessionInfoTitle'),
        sessionInfoDate: byId('sessionInfoDate'),
        sessionInfoTime: byId('sessionInfoTime'),
        sessionInfoVenue: byId('sessionInfoVenue'),
        sessionInfoTrainer: byId('sessionInfoTrainer'),
        sessionInfoEarlyBird: byId('sessionInfoEarlyBird'),
        sessionEmptyNote: byId('sessionEmptyNote')
    };

    function selectedSession() {
        if (!els.session) {
            return null;
        }

        return sessionMap[String(els.session.value)] || null;
    }

    // ---------- fee analysis (mirrors FeeCalculator.cs) ----------

    function computeQuote() {
        var session = selectedSession();
        var participantType = els.type ? els.type.value : '';
        var organisation = els.organisation ? els.organisation.value.trim() : '';
        var registrationDate = els.registrationDate ? els.registrationDate.value : '';
        var paidCents = parseAmountToCents(els.amountPaid ? els.amountPaid.value : '0');
        if (paidCents === null) {
            paidCents = 0;
        }

        var quote = {
            session: session,
            baseCents: 0,
            earlyCents: 0,
            corporateCents: 0,
            netCents: 0,
            paidCents: paidCents,
            outstandingCents: 0,
            paymentStatus: 'Unpaid',
            earlyApplied: false,
            corporateApplied: false,
            earlyNote: 'Choose a session and registration date',
            corporateNote: 'Corporate participant with an organisation'
        };

        if (!session) {
            return quote;
        }

        var earlyRate = Number(config.earlyBirdRate);
        var corporateRate = Number(config.corporateRate);
        var baseCents = Math.round(Number(session.fee) * 100);
        var dateIsValid = isRealDateString(registrationDate);

        var earlyApplied = dateIsValid && !!session.earlyBirdDeadline && registrationDate <= session.earlyBirdDeadline;
        var earlyCents = earlyApplied ? Math.round(baseCents * earlyRate) : 0;
        var corporateApplied = participantType === 'Corporate' && organisation.length > 0;
        var corporateCents = corporateApplied ? Math.round(baseCents * corporateRate) : 0;
        var netCents = baseCents - earlyCents - corporateCents;
        if (netCents < 0) {
            netCents = 0;
        }

        var outstandingCents = paidCents >= netCents ? 0 : netCents - paidCents;
        var paymentStatus = paidCents >= netCents ? 'Paid' : (paidCents > 0 ? 'Partial' : 'Unpaid');

        if (!session.earlyBirdDeadline) {
            quote.earlyNote = 'No early-bird deadline for this session';
        } else if (!dateIsValid) {
            quote.earlyNote = 'Enter a valid registration date';
        } else if (earlyApplied) {
            quote.earlyNote = 'Applied: registered on or before ' + prettyDate(session.earlyBirdDeadline);
        } else {
            quote.earlyNote = 'Not applied: registered after ' + prettyDate(session.earlyBirdDeadline);
        }

        if (!participantType) {
            quote.corporateNote = 'Choose a participant type';
        } else if (participantType !== 'Corporate') {
            quote.corporateNote = 'Not applied: only for Corporate participants';
        } else if (organisation.length === 0) {
            quote.corporateNote = 'Add an organisation to apply the 5% discount';
        } else {
            quote.corporateNote = 'Applied: Corporate participant with an organisation';
        }

        quote.baseCents = baseCents;
        quote.earlyCents = earlyCents;
        quote.corporateCents = corporateCents;
        quote.netCents = netCents;
        quote.outstandingCents = outstandingCents;
        quote.paymentStatus = paymentStatus;
        quote.earlyApplied = earlyApplied;
        quote.corporateApplied = corporateApplied;
        return quote;
    }

    function paymentBadgeClass(status) {
        if (status === 'Paid') {
            return 'badge-soft badge-success';
        }
        if (status === 'Partial') {
            return 'badge-soft badge-warning';
        }
        return 'badge-soft badge-danger';
    }

    function setText(element, value) {
        if (element) {
            element.textContent = value;
        }
    }

    function updateSessionInfo(session) {
        if (!quoteEls.sessionInfo || !quoteEls.sessionEmptyNote) {
            return;
        }

        if (!session) {
            quoteEls.sessionInfo.classList.add('d-none');
            quoteEls.sessionEmptyNote.classList.remove('d-none');
            return;
        }

        quoteEls.sessionInfo.classList.remove('d-none');
        quoteEls.sessionEmptyNote.classList.add('d-none');

        setText(quoteEls.sessionInfoCode, session.code);
        setText(quoteEls.sessionInfoTitle, session.title);

        var dateText = session.startDate === session.endDate
            ? prettyDate(session.startDate)
            : prettyDate(session.startDate) + ' \u2013 ' + prettyDate(session.endDate);
        setText(quoteEls.sessionInfoDate, dateText);
        setText(quoteEls.sessionInfoTime, session.startTime + ' \u2013 ' + session.endTime);
        setText(quoteEls.sessionInfoVenue, session.venue);
        setText(quoteEls.sessionInfoTrainer, session.trainer);

        var seats = Number(session.seatsLeft);
        if (quoteEls.sessionInfoSeats) {
            quoteEls.sessionInfoSeats.textContent = seats <= 0 ? 'Full' : seats + (seats === 1 ? ' seat left' : ' seats left');
            quoteEls.sessionInfoSeats.className = 'seats-chip ' + (seats <= 0 ? 'seats-full' : (seats <= 3 ? 'seats-low' : 'seats-ok'));
        }

        var earlyBirdText;
        if (!session.earlyBirdDeadline) {
            earlyBirdText = 'No early-bird deadline for this session.';
        } else if (session.earlyBirdDeadline >= todayIso()) {
            earlyBirdText = 'Early-bird open until ' + prettyDate(session.earlyBirdDeadline) + ' (10% off).';
        } else {
            earlyBirdText = 'Early-bird window closed on ' + prettyDate(session.earlyBirdDeadline) + '.';
        }
        setText(quoteEls.sessionInfoEarlyBird, earlyBirdText);
    }

    function updateQuote() {
        var quote = computeQuote();
        var session = quote.session;

        if (quoteEls.sessionName) {
            quoteEls.sessionName.textContent = session
                ? session.code + ' \u00B7 ' + session.title
                : 'Select a session to see the fee.';
        }

        setText(quoteEls.base, money(quote.baseCents));
        setText(quoteEls.early, '\u2212 ' + money(quote.earlyCents));
        setText(quoteEls.corporate, '\u2212 ' + money(quote.corporateCents));
        setText(quoteEls.earlyNote, quote.earlyNote);
        setText(quoteEls.corporateNote, quote.corporateNote);
        setText(quoteEls.net, money(quote.netCents));
        setText(quoteEls.paid, money(quote.paidCents));
        setText(quoteEls.outstanding, money(quote.outstandingCents));

        var overpaid = !!session && quote.paidCents > quote.netCents;
        if (quoteEls.payBadge) {
            if (overpaid) {
                quoteEls.payBadge.textContent = 'Check amount';
                quoteEls.payBadge.className = 'badge-soft badge-danger';
            } else {
                quoteEls.payBadge.textContent = quote.paymentStatus;
                quoteEls.payBadge.className = paymentBadgeClass(quote.paymentStatus);
            }
        }

        var paidPercent = 0;
        if (session) {
            if (quote.netCents <= 0) {
                paidPercent = 100;
            } else {
                paidPercent = Math.round(quote.paidCents / quote.netCents * 100);
                if (paidPercent > 100) {
                    paidPercent = 100;
                }
                if (paidPercent < 0) {
                    paidPercent = 0;
                }
            }
        }

        if (quoteEls.progressBar) {
            quoteEls.progressBar.style.width = paidPercent + '%';
        }
        if (quoteEls.progressText) {
            if (!session) {
                quoteEls.progressText.textContent = '0% of net fee paid';
            } else if (quote.paidCents > quote.netCents) {
                quoteEls.progressText.textContent = 'Amount paid is more than the net fee';
            } else {
                quoteEls.progressText.textContent = paidPercent + '% of net fee paid';
            }
        }

        updateSessionInfo(session);
    }

    // ---------- input formatting (IC and phone) ----------

    function formatIc(value) {
        var digits = String(value || '').replace(/\D/g, '').slice(0, 12);
        var result = digits.slice(0, 6);
        if (digits.length > 6) {
            result += '-' + digits.slice(6, 8);
        }
        if (digits.length > 8) {
            result += '-' + digits.slice(8, 12);
        }
        return result;
    }

    function formatPhone(value) {
        var digits = String(value || '').replace(/\D/g, '').slice(0, 11);
        if (digits.length <= 3) {
            return digits;
        }
        return digits.slice(0, 3) + '-' + digits.slice(3);
    }

    // ---------- ASP.NET CustomValidator client callbacks ----------

    function validBirthDateForYear(year, month, day) {
        var date = new Date(year, month - 1, day);
        var today = new Date();
        today.setHours(0, 0, 0, 0);
        return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day && date <= today;
    }

    window.validateIcNumber = function (source, args) {
        var value = formatIc(args.Value);
        if (!/^\d{6}-\d{2}-\d{4}$/.test(value)) {
            args.IsValid = false;
            return;
        }

        var year = parseInt(value.substr(0, 2), 10);
        var month = parseInt(value.substr(2, 2), 10);
        var day = parseInt(value.substr(4, 2), 10);
        var dateOk = validBirthDateForYear(2000 + year, month, day) || validBirthDateForYear(1900 + year, month, day);
        var stateCode = parseInt(value.substr(7, 2), 10);
        args.IsValid = dateOk && stateCode >= 1 && stateCode <= 16;
    };

    window.validateOrganisation = function (source, args) {
        var organisation = String(args.Value || '').trim();
        var participantType = els.type ? els.type.value : '';

        if (participantType === 'Corporate' && organisation.length === 0) {
            args.IsValid = false;
            return;
        }

        if (organisation.length === 0) {
            args.IsValid = true;
            return;
        }

        args.IsValid = /^[A-Za-z0-9][A-Za-z0-9 .,'()\/&\-]{1,99}$/.test(organisation);
    };

    window.validateRegistrationDate = function (source, args) {
        var value = String(args.Value || '').trim();
        if (value.length === 0) {
            // The RequiredFieldValidator reports the empty field.
            args.IsValid = true;
            return;
        }

        if (!isRealDateString(value) || value > todayIso()) {
            args.IsValid = false;
            return;
        }

        var session = selectedSession();
        if (session && session.startDate && value > session.startDate) {
            args.IsValid = false;
            return;
        }

        args.IsValid = true;
    };

    window.validateAmountPaid = function (source, args) {
        var paidCents = parseAmountToCents(args.Value);
        if (paidCents === null || paidCents < 0) {
            args.IsValid = false;
            return;
        }

        var session = selectedSession();
        if (!session) {
            // The session and date validators report missing prerequisites.
            args.IsValid = true;
            return;
        }

        var registrationDate = els.registrationDate ? els.registrationDate.value : '';
        if (!isRealDateString(registrationDate)) {
            args.IsValid = true;
            return;
        }

        if (els.type && !els.type.value) {
            args.IsValid = true;
            return;
        }

        var quote = computeQuote();
        args.IsValid = paidCents <= quote.netCents;
    };

    // ---------- initialise ----------

    function init() {
        if (!els.session || !quoteEls.base) {
            return;
        }

        if (els.ic) {
            els.ic.addEventListener('input', function () {
                var formatted = formatIc(this.value);
                if (this.value !== formatted) {
                    this.value = formatted;
                }
            });
        }

        if (els.phone) {
            els.phone.addEventListener('blur', function () {
                var formatted = formatPhone(this.value);
                if (formatted.length > 0 && this.value !== formatted) {
                    this.value = formatted;
                }
            });
        }

        if (els.remarks) {
            els.remarks.addEventListener('input', function () {
                if (this.value.length > 300) {
                    this.value = this.value.slice(0, 300);
                }
            });
        }

        var liveControls = [els.session, els.type, els.registrationDate, els.amountPaid, els.organisation];
        for (var j = 0; j < liveControls.length; j++) {
            var control = liveControls[j];
            if (!control) {
                continue;
            }
            control.addEventListener('input', updateQuote);
            control.addEventListener('change', updateQuote);
        }

        updateQuote();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
