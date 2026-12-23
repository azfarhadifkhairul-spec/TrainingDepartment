/* ============================================================================
   Attendance Record Management - live attendance analysis and client validation
   ----------------------------------------------------------------------------
   This file mirrors AttendanceCalculator.cs in the browser so the analysis card
   updates while the user chooses a session, participant and status. The server
   always recalculates and re-validates before saving; browser values are never
   trusted as final.

   Formula: Attendance % = Present / (Present + Absent + Excused) x 100
   Pending records are excluded from the denominator until they are decided.
   ============================================================================ */
(function () {
    'use strict';

    var config = window.ATTENDANCE_FORM_CONFIG || {};
    var sessions = config.sessions || [];
    var participants = config.participants || [];
    var existing = config.existing || [];
    var goodThreshold = Number(config.goodThreshold || 80);
    var monitorThreshold = Number(config.monitorThreshold || 60);
    var monthNames = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

    var sessionMap = {};
    var participantMap = {};
    var i;

    for (i = 0; i < sessions.length; i++) {
        sessionMap[String(sessions[i].id)] = sessions[i];
    }

    for (i = 0; i < participants.length; i++) {
        participantMap[String(participants[i].id)] = participants[i];
    }

    function byId(id) {
        return document.getElementById(id);
    }

    function bySuffix(suffix) {
        return document.querySelector('[id$="' + suffix + '"]');
    }

    function setText(element, value) {
        if (element) {
            element.textContent = value;
        }
    }

    // ---------- small utilities ----------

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

    function todayIso() {
        var now = new Date();
        var month = now.getMonth() + 1;
        var day = now.getDate();
        return now.getFullYear() + '-' + (month < 10 ? '0' + month : month) + '-' + (day < 10 ? '0' + day : day);
    }

    function prettyDate(value) {
        var match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(String(value || ''));
        if (!match) {
            return '';
        }

        return match[3] + ' ' + monthNames[parseInt(match[2], 10) - 1] + ' ' + match[1];
    }

    function formatDateRange(session) {
        if (session.startDate === session.endDate) {
            return prettyDate(session.startDate);
        }

        return prettyDate(session.startDate) + ' \u2013 ' + prettyDate(session.endDate);
    }

    function defaultDateForSession(session) {
        var today = todayIso();
        if (today < session.startDate) {
            return session.startDate;
        }
        if (today > session.endDate) {
            return session.endDate;
        }
        return today;
    }

    function formatPercent(rate) {
        return Number(rate).toFixed(1) + '%';
    }

    function standingLabel(key) {
        if (key === 'good') {
            return 'Good standing';
        }
        if (key === 'monitor') {
            return 'Monitor';
        }
        if (key === 'risk') {
            return 'At risk';
        }
        return 'Not assessed';
    }

    function standingBadgeClass(key) {
        if (key === 'good') {
            return 'badge-success';
        }
        if (key === 'monitor') {
            return 'badge-warning';
        }
        if (key === 'risk') {
            return 'badge-danger';
        }
        return 'badge-muted';
    }

    function standingTextClass(key) {
        return 'rate-' + (key || 'none');
    }

    // ---------- form control references ----------

    var els = {
        session: bySuffix('DdlSession'),
        participant: bySuffix('DdlParticipant'),
        date: bySuffix('TbAttendanceDate'),
        status: bySuffix('DdlStatus'),
        remarks: bySuffix('TbRemarks')
    };

    var ui = {
        sessionInfo: byId('attSessionInfo'),
        sessionEmptyNote: byId('attSessionEmptyNote'),
        sessionCode: byId('attSessionCode'),
        sessionStatus: byId('attSessionStatus'),
        sessionTitle: byId('attSessionTitle'),
        sessionDate: byId('attSessionDate'),
        sessionTime: byId('attSessionTime'),
        sessionVenue: byId('attSessionVenue'),
        sessionTrainer: byId('attSessionTrainer'),
        sessionRange: byId('attSessionRange'),

        participantHint: byId('attParticipantHint'),
        participantInfo: byId('attParticipantInfo'),
        participantReg: byId('attParticipantReg'),
        participantType: byId('attParticipantType'),
        participantName: byId('attParticipantName'),
        participantIc: byId('attParticipantIc'),
        participantStatus: byId('attParticipantStatus'),
        participantSession: byId('attParticipantSession'),

        dateHint: byId('attDateHint'),
        remarksReq: byId('attRemarksReq'),
        remarksCount: byId('attRemarksCount'),

        quoteName: byId('quoteParticipantName'),
        quotePresent: byId('quotePresent'),
        quoteAbsent: byId('quoteAbsent'),
        quoteExcused: byId('quoteExcused'),
        quotePending: byId('quotePending'),
        quoteRate: byId('quoteRate'),
        quoteStanding: byId('quoteStanding'),
        quoteProgressBar: byId('quoteProgressBar'),
        quoteProgressText: byId('quoteProgressText'),
        quoteDraftNote: byId('quoteDraftNote')
    };

    function selectedSession() {
        if (!els.session) {
            return null;
        }

        return sessionMap[String(els.session.value)] || null;
    }

    function selectedParticipant() {
        if (!els.participant) {
            return null;
        }

        return participantMap[String(els.participant.value)] || null;
    }

    // ---------- participant filtering by session ----------

    function filterParticipants() {
        if (!els.participant) {
            return;
        }

        var session = selectedSession();
        var current = els.participant.value;
        var currentStillValid = current === '';
        var visibleCount = 0;
        var options = els.participant.options;

        for (var index = 0; index < options.length; index++) {
            var option = options[index];
            if (option.value === '') {
                option.hidden = false;
                option.disabled = false;
                continue;
            }

            var participant = participantMap[option.value];
            var matchesSession = !!session && !!participant && String(participant.sessionId) === String(session.id);
            if (matchesSession) {
                visibleCount++;
                if (option.value === current) {
                    currentStillValid = true;
                }
            }

            option.hidden = !matchesSession;
            option.disabled = !matchesSession;
        }

        if (!currentStillValid) {
            els.participant.value = '';
        }

        if (session) {
            setText(ui.participantHint, visibleCount === 1
                ? '1 participant is registered for ' + session.code + '. Only participants registered for the selected session can be chosen.'
                : visibleCount + ' participants are registered for ' + session.code + '. Only participants registered for the selected session can be chosen.');
        } else {
            setText(ui.participantHint, 'Choose a training session first to see its registered participants.');
        }
    }

    // ---------- session and participant information panels ----------

    function updateSessionInfo(session) {
        if (!ui.sessionInfo || !ui.sessionEmptyNote) {
            return;
        }

        if (!session) {
            ui.sessionInfo.classList.add('d-none');
            ui.sessionEmptyNote.classList.remove('d-none');
            return;
        }

        ui.sessionInfo.classList.remove('d-none');
        ui.sessionEmptyNote.classList.add('d-none');

        setText(ui.sessionCode, session.code);
        setText(ui.sessionTitle, session.title);
        setText(ui.sessionDate, formatDateRange(session));
        setText(ui.sessionTime, session.startTime + ' \u2013 ' + session.endTime);
        setText(ui.sessionVenue, session.venue);
        setText(ui.sessionTrainer, session.trainer);

        var rangeText;
        if (session.startDate === session.endDate) {
            rangeText = 'Attendance date must be ' + prettyDate(session.startDate) + ' for this one-day session.';
        } else {
            rangeText = 'Attendance date must fall between ' + prettyDate(session.startDate) + ' and ' + prettyDate(session.endDate) + '.';
        }
        setText(ui.sessionRange, rangeText);

        if (ui.sessionStatus) {
            var chipClass = 'seats-ok';
            if (session.status === 'Completed') {
                chipClass = 'seats-low';
            } else if (session.status === 'Cancelled') {
                chipClass = 'seats-full';
            }
            ui.sessionStatus.className = 'seats-chip ' + chipClass;
            setText(ui.sessionStatus, session.status);
        }
    }

    function updateParticipantInfo(participant, session) {
        if (!ui.participantInfo) {
            return;
        }

        if (!participant || !session || String(participant.sessionId) !== String(session.id)) {
            ui.participantInfo.classList.add('d-none');
            return;
        }

        ui.participantInfo.classList.remove('d-none');
        setText(ui.participantReg, participant.regNo);
        setText(ui.participantType, participant.type);
        setText(ui.participantName, participant.name);
        setText(ui.participantIc, participant.ic);
        setText(ui.participantStatus, participant.status);
        setText(ui.participantSession, participant.sessionCode + ' \u00B7 ' + participant.courseTitle);
    }

    // ---------- date range helpers ----------

    function applySessionDateLimits(session) {
        if (!els.date) {
            return;
        }

        if (!session) {
            els.date.removeAttribute('min');
            els.date.removeAttribute('max');
            setText(ui.dateHint, 'Choose a session to see the allowed attendance date range.');
            return;
        }

        els.date.min = session.startDate;
        els.date.max = session.endDate;

        var current = els.date.value;
        if (!isRealDateString(current) || current < session.startDate || current > session.endDate) {
            els.date.value = defaultDateForSession(session);
        }

        setText(ui.dateHint, session.startDate === session.endDate
            ? 'This one-day session accepts attendance on ' + prettyDate(session.startDate) + ' only.'
            : 'Attendance date must fall between ' + prettyDate(session.startDate) + ' and ' + prettyDate(session.endDate) + '.');
    }

    // ---------- attendance analysis (mirrors AttendanceCalculator.cs) ----------

    function addStatus(analysis, status) {
        if (status === 'Present') {
            analysis.present++;
        } else if (status === 'Absent') {
            analysis.absent++;
        } else if (status === 'Excused') {
            analysis.excused++;
        } else if (status === 'Pending') {
            analysis.pending++;
        }
    }

    function computeAnalysis() {
        var participant = selectedParticipant();
        var status = els.status ? els.status.value : '';
        var analysis = {
            participant: participant,
            status: status,
            present: 0,
            absent: 0,
            excused: 0,
            pending: 0,
            assessed: 0,
            rate: null,
            key: 'none'
        };

        if (!participant) {
            return analysis;
        }

        // Saved records for this participant, with the record being edited already excluded.
        for (var index = 0; index < existing.length; index++) {
            var slice = existing[index];
            if (Number(slice.participantId) === Number(participant.id)) {
                addStatus(analysis, slice.status);
            }
        }

        // Draft of the record on this form, so the preview shows the would-be result.
        if (status === 'Present' || status === 'Absent' || status === 'Excused' || status === 'Pending') {
            addStatus(analysis, status);
        }

        analysis.assessed = analysis.present + analysis.absent + analysis.excused;
        if (analysis.assessed > 0) {
            analysis.rate = Math.round(analysis.present * 1000 / analysis.assessed) / 10;
            if (analysis.rate >= goodThreshold) {
                analysis.key = 'good';
            } else if (analysis.rate >= monitorThreshold) {
                analysis.key = 'monitor';
            } else {
                analysis.key = 'risk';
            }
        }

        return analysis;
    }

    function updateAnalysis() {
        var analysis = computeAnalysis();
        var hasParticipant = !!analysis.participant;
        var hasRate = hasParticipant && analysis.assessed > 0;

        setText(ui.quoteName, hasParticipant
            ? analysis.participant.name + ' \u00B7 ' + analysis.participant.regNo
            : 'Select a participant to see their attendance rate.');

        setText(ui.quotePresent, hasParticipant ? String(analysis.present) : '\u2014');
        setText(ui.quoteAbsent, hasParticipant ? String(analysis.absent) : '\u2014');
        setText(ui.quoteExcused, hasParticipant ? String(analysis.excused) : '\u2014');
        setText(ui.quotePending, hasParticipant ? String(analysis.pending) : '\u2014');

        if (ui.quoteRate) {
            ui.quoteRate.textContent = hasRate ? formatPercent(analysis.rate) : 'Not assessed';
            ui.quoteRate.className = standingTextClass(hasRate ? analysis.key : 'none');
        }

        if (ui.quoteStanding) {
            var standingKey = hasRate ? analysis.key : 'none';
            ui.quoteStanding.className = 'badge-soft ' + standingBadgeClass(standingKey);
            ui.quoteStanding.textContent = standingLabel(standingKey);
        }

        var width = hasRate ? Math.max(0, Math.min(100, analysis.rate)) : 0;
        if (ui.quoteProgressBar) {
            ui.quoteProgressBar.style.width = width + '%';
        }
        setText(ui.quoteProgressText, hasRate
            ? analysis.present + ' of ' + analysis.assessed + ' assessed ' + (analysis.assessed === 1 ? 'record' : 'records') + ' present'
            : 'No assessed records yet');

        var note;
        if (!hasParticipant) {
            note = 'Choose a participant and status to preview how this record changes the attendance rate.';
        } else if (!analysis.status) {
            note = 'Choose an attendance status to preview how this record changes the attendance rate.';
        } else if (config.isEdit) {
            note = 'Preview only: this record changed to ' + analysis.status + ' (not saved yet), together with the participant\u2019s other saved records.';
        } else {
            note = 'Preview only: includes this unsaved record as ' + analysis.status + ', together with the participant\u2019s saved records.';
        }
        setText(ui.quoteDraftNote, note);
    }

    // ---------- remarks helpers ----------

    function updateRemarksCount() {
        if (!els.remarks || !ui.remarksCount) {
            return;
        }

        var length = els.remarks.value.length;
        setText(ui.remarksCount, length + ' / 200');
        ui.remarksCount.classList.toggle('is-limit', length >= 200);
    }

    function updateRemarksRequirement() {
        var status = els.status ? els.status.value : '';
        var required = status === 'Absent' || status === 'Excused';

        if (ui.remarksReq) {
            ui.remarksReq.textContent = required ? 'Required' : 'Optional';
            ui.remarksReq.className = required ? 'req' : 'optional';
        }

        if (els.remarks) {
            if (required) {
                els.remarks.setAttribute('aria-required', 'true');
            } else {
                els.remarks.removeAttribute('aria-required');
            }
        }
    }

    // ---------- event handlers ----------

    function onSessionChanged() {
        var session = selectedSession();
        filterParticipants();
        updateSessionInfo(session);
        applySessionDateLimits(session);
        updateParticipantInfo(selectedParticipant(), session);
        updateAnalysis();
    }

    function onParticipantChanged() {
        updateParticipantInfo(selectedParticipant(), selectedSession());
        updateAnalysis();
    }

    function onStatusChanged() {
        updateRemarksRequirement();
        updateAnalysis();
    }

    function onRemarksInput() {
        if (els.remarks && els.remarks.value.length > 200) {
            els.remarks.value = els.remarks.value.slice(0, 200);
        }
        updateRemarksCount();
    }

    // ---------- ASP.NET CustomValidator client callbacks ----------

    window.validateAttendanceDate = function (source, args) {
        var value = String(args.Value || '').trim();
        if (value.length === 0) {
            // The RequiredFieldValidator reports the empty field.
            args.IsValid = true;
            return;
        }

        if (!isRealDateString(value)) {
            args.IsValid = false;
            return;
        }

        var session = selectedSession();
        if (session && (value < session.startDate || value > session.endDate)) {
            args.IsValid = false;
            return;
        }

        args.IsValid = true;
    };

    window.validateAttendanceRemarks = function (source, args) {
        var value = String(args.Value === null || args.Value === undefined ? '' : args.Value).trim();
        var status = els.status ? els.status.value : '';

        if ((status === 'Absent' || status === 'Excused') && value.length === 0) {
            args.IsValid = false;
            return;
        }

        if (value.length > 200) {
            args.IsValid = false;
            return;
        }

        args.IsValid = !/[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]/.test(value);
    };

    // ---------- initialise ----------

    function init() {
        if (!els.session || !els.participant || !ui.quoteRate) {
            return;
        }

        els.session.addEventListener('change', onSessionChanged);
        els.participant.addEventListener('change', onParticipantChanged);
        if (els.status) {
            els.status.addEventListener('change', onStatusChanged);
        }
        if (els.remarks) {
            els.remarks.addEventListener('input', onRemarksInput);
        }

        onSessionChanged();
        updateRemarksRequirement();
        updateRemarksCount();
        updateAnalysis();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
