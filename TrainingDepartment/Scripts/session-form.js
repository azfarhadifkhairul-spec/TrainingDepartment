/* ============================================================================
   Training Session Management - live fill-rate analysis and client validation
   ----------------------------------------------------------------------------
   This file mirrors FillRateCalculator.cs and SessionRules.cs in the browser so
   the fill-rate card updates while the user edits the session form. The server
   always recalculates and re-validates before saving; browser values are never
   trusted as final.

   Fill rate (%)     = active participants / capacity * 100  (1 decimal place)
   Seats remaining   = max(0, capacity - active participants)
   Seats over        = max(0, active participants - capacity)

   Bands (based on the displayed, one-decimal rate):
     Empty        0 active participants
     Low          under 50.0%
     Moderate     50.0% to under 80.0%
     Almost full  80.0% to under 100.0%
     Full         100.0% or more (active >= capacity)
   ============================================================================ */
(function () {
    'use strict';

    var config = window.SESSION_FORM_CONFIG || {};
    var activeParticipants = toNonNegativeInt(config.activeParticipants);
    var isEdit = !!config.isEdit;
    var originalStartDate = String(config.originalStartDate || '');
    var todayIso = String(config.today || localTodayIso());

    var moderateThreshold = toNumber(config.moderateThreshold, 50);
    var almostFullThreshold = toNumber(config.almostFullThreshold, 80);

    var MIN_CAPACITY = 1;
    var MAX_CAPACITY = 500;

    function toNumber(value, fallback) {
        var number = Number(value);
        return isFinite(number) ? number : fallback;
    }

    function toNonNegativeInt(value) {
        var number = Number(value);
        if (!isFinite(number) || number < 0) {
            return 0;
        }
        return Math.floor(number);
    }

    function byId(id) {
        return document.getElementById(id);
    }

    function bySuffix(suffix) {
        return document.querySelector('[id$="' + suffix + '"]');
    }

    function trim(value) {
        return String(value === null || value === undefined ? '' : value).replace(/^\s+|\s+$/g, '');
    }

    function pad2(number) {
        return number < 10 ? '0' + number : String(number);
    }

    function localTodayIso() {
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

    /** Returns minutes since midnight, or null when the time is not HH:MM (or HH:MM:SS). */
    function parseTimeMinutes(value) {
        var match = /^([01]\d|2[0-3]):([0-5]\d)(?::([0-5]\d))?$/.exec(trim(value));
        if (!match) {
            return null;
        }

        return parseInt(match[1], 10) * 60 + parseInt(match[2], 10);
    }

    /** Returns a whole number from 1 to 500, or 0 when the text is not a valid capacity. */
    function parseCapacity(raw) {
        var text = trim(raw);
        if (!/^\d{1,3}$/.test(text)) {
            return 0;
        }

        var capacity = parseInt(text, 10);
        return capacity >= MIN_CAPACITY && capacity <= MAX_CAPACITY ? capacity : 0;
    }

    // ---------- form control references ----------

    var els = {
        sessionCode: bySuffix('TbSessionCode'),
        course: bySuffix('DdlCourse'),
        trainer: bySuffix('TbTrainerName'),
        venue: bySuffix('TbVenue'),
        status: bySuffix('DdlStatus'),
        startDate: bySuffix('TbStartDate'),
        endDate: bySuffix('TbEndDate'),
        startTime: bySuffix('TbStartTime'),
        endTime: bySuffix('TbEndTime'),
        capacity: bySuffix('TbCapacity'),
        fee: bySuffix('TbFee'),
        earlyBird: bySuffix('TbEarlyBird')
    };

    var fillEls = {
        sessionName: byId('fillSessionName'),
        active: byId('fillActive'),
        capacity: byId('fillCapacity'),
        seatsNote: byId('fillSeatsNote'),
        seats: byId('fillSeats'),
        formula: byId('fillFormulaText'),
        rate: byId('fillRate'),
        bandBadge: byId('fillBandBadge'),
        bar: byId('fillBar'),
        barText: byId('fillBarText'),
        scenario: byId('fillScenario'),
        statusNote: byId('fillStatusNote')
    };

    function setText(element, value) {
        if (element) {
            element.textContent = value;
        }
    }

    function selectedCourseTitle() {
        if (!els.course || els.course.selectedIndex < 0) {
            return '';
        }

        var option = els.course.options[els.course.selectedIndex];
        if (!option || !option.value) {
            return '';
        }

        return trim(option.textContent || option.innerText || '');
    }

    // ---------- fill-rate calculation (mirrors FillRateCalculator.cs) ----------

    /**
     * Rounds active/capacity*100 to one decimal place using half-up rounding,
     * matching decimal.Round(..., 1, MidpointRounding.AwayFromZero) on the server.
     * For non-negative integers this is exact: tenths = floor((active*1000 + capacity/2) / capacity).
     */
    function computeFill(capacity) {
        var fill = {
            validCapacity: capacity >= MIN_CAPACITY && capacity <= MAX_CAPACITY,
            active: activeParticipants,
            capacity: capacity,
            rate: 0,
            rateText: '0.0%',
            bandKey: 'empty',
            bandLabel: 'Empty',
            barWidth: 0,
            seatsRemaining: 0,
            seatsOverCapacity: 0
        };

        if (!fill.validCapacity) {
            fill.capacity = 0;
            fill.seatsOverCapacity = activeParticipants;
            return fill;
        }

        var roundedTenths = Math.floor((fill.active * 1000 + capacity / 2) / capacity);
        fill.rate = roundedTenths / 10;
        fill.rateText = fill.rate.toFixed(1) + '%';

        var rawRate = fill.active * 100 / capacity;
        var clamped = Math.max(0, Math.min(100, rawRate));
        fill.barWidth = Math.floor(clamped + 0.5);
        fill.seatsRemaining = Math.max(0, capacity - fill.active);
        fill.seatsOverCapacity = Math.max(0, fill.active - capacity);

        if (fill.active <= 0) {
            fill.bandKey = 'empty';
            fill.bandLabel = 'Empty';
        } else if (fill.active >= capacity) {
            fill.bandKey = 'full';
            fill.bandLabel = 'Full';
        } else if (fill.rate >= almostFullThreshold) {
            fill.bandKey = 'almost';
            fill.bandLabel = 'Almost full';
        } else if (fill.rate >= moderateThreshold) {
            fill.bandKey = 'moderate';
            fill.bandLabel = 'Moderate';
        } else {
            fill.bandKey = 'low';
            fill.bandLabel = 'Low';
        }

        return fill;
    }

    function scenarioText(fill) {
        if (!fill.validCapacity) {
            return 'Enter a capacity from ' + MIN_CAPACITY + ' to ' + MAX_CAPACITY + ' to preview the fill rate.';
        }

        if (fill.active <= 0) {
            return 'No active participants yet, so the session is empty (0.0% filled). All '
                + fill.capacity + ' seats are available.';
        }

        if (fill.seatsOverCapacity > 0) {
            return 'All ' + fill.capacity + ' seats are filled by ' + fill.active
                + ' active participants (' + fill.rateText + ' filled) \u2014 '
                + fill.seatsOverCapacity + ' over capacity. Increase capacity to at least '
                + fill.active + ' before saving.';
        }

        if (fill.seatsRemaining === 0) {
            return 'All ' + fill.capacity + ' seats are filled (' + fill.rateText
                + ' filled) \u2014 the session is full.';
        }

        var seatWord = fill.seatsRemaining === 1 ? 'seat' : 'seats';
        var base = fill.active + ' of ' + fill.capacity + ' seats are filled (' + fill.rateText + ' filled)';

        if (fill.bandKey === 'almost') {
            return base + ' \u2014 almost full, ' + fill.seatsRemaining + ' ' + seatWord + ' left.';
        }

        if (fill.bandKey === 'moderate') {
            return base + ' \u2014 moderate utilisation, ' + fill.seatsRemaining + ' ' + seatWord + ' left.';
        }

        return base + ' \u2014 low utilisation, ' + fill.seatsRemaining + ' ' + seatWord + ' left.';
    }

    function statusNote(status) {
        if (status === 'Cancelled') {
            return 'This session is Cancelled, so the overall fill rate on the session list excludes its seats and capacity. Its per-session fill rate still counts only Active participant records.';
        }

        if (status === 'Closed' || status === 'Completed') {
            return 'Only participant records with status Active count as filled seats. New participants can only be registered in Open sessions, so this fill rate changes only when an existing registration is updated.';
        }

        if (status === 'Open') {
            return 'Only participant records with status Active count as filled seats. Waitlisted and Cancelled registrations are excluded.';
        }

        return 'Only participant records with status Active count as filled seats. Waitlisted and Cancelled registrations are excluded.';
    }

    function updateFill() {
        if (!fillEls.rate) {
            return;
        }

        var rawCapacity = els.capacity ? els.capacity.value : '';
        var rawCapacityText = trim(rawCapacity);
        var capacity = parseCapacity(rawCapacity);
        var fill = computeFill(capacity);

        // Session name preview
        var code = els.sessionCode ? trim(els.sessionCode.value).toUpperCase() : '';
        var courseTitle = selectedCourseTitle();
        var nameText;
        if (!code && !courseTitle) {
            nameText = 'Fill in the session details to preview the fill rate.';
        } else if (!code) {
            nameText = courseTitle + ' \u00B7 session code not set';
        } else if (!courseTitle) {
            nameText = code + ' \u00B7 select a course';
        } else {
            nameText = code + ' \u00B7 ' + courseTitle;
        }
        setText(fillEls.sessionName, nameText);

        // Active participants and capacity inputs
        setText(fillEls.active, String(fill.active));
        if (fill.validCapacity) {
            setText(fillEls.capacity, String(fill.capacity));
        } else {
            setText(fillEls.capacity, rawCapacityText.length > 0 ? rawCapacityText : '0');
        }

        var badgeClass;
        var barClass;

        if (!fill.validCapacity) {
            setText(fillEls.rate, '\u2014');
            badgeClass = 'fr-badge band-empty';
            barClass = 'fr-fill band-empty';
            if (fillEls.bandBadge) {
                fillEls.bandBadge.textContent = 'No capacity';
                fillEls.bandBadge.className = badgeClass;
            }
            if (fillEls.bar) {
                fillEls.bar.className = barClass;
                fillEls.bar.style.width = '0%';
            }
            setText(fillEls.barText, 'Enter a valid capacity to preview the fill rate');
            setText(fillEls.seats, '0');
            setText(fillEls.seatsNote, 'Enter a capacity from ' + MIN_CAPACITY + ' to ' + MAX_CAPACITY);
            setText(fillEls.formula, 'Fill rate = active participants \u00F7 capacity \u00D7 100');
            setText(fillEls.scenario, scenarioText(fill));
            setText(fillEls.statusNote, statusNote(els.status ? els.status.value : ''));
            return;
        }

        // Formula with live inputs
        setText(fillEls.formula, 'Fill rate = ' + fill.active + ' \u00F7 ' + fill.capacity + ' \u00D7 100');
        setText(fillEls.rate, fill.rateText);
        setText(fillEls.seats, String(fill.seatsRemaining));

        if (fill.seatsOverCapacity > 0) {
            setText(fillEls.seatsNote, fill.seatsOverCapacity + ' over capacity');
        } else if (fill.seatsRemaining === 0) {
            setText(fillEls.seatsNote, 'All seats filled');
        } else {
            setText(fillEls.seatsNote, fill.seatsRemaining + (fill.seatsRemaining === 1 ? ' seat left' : ' seats left'));
        }

        badgeClass = 'fr-badge band-' + fill.bandKey;
        barClass = 'fr-fill band-' + fill.bandKey;
        if (fillEls.bandBadge) {
            fillEls.bandBadge.textContent = fill.bandLabel;
            fillEls.bandBadge.className = badgeClass;
        }
        if (fillEls.bar) {
            fillEls.bar.className = barClass;
            fillEls.bar.style.width = fill.barWidth + '%';
        }

        setText(fillEls.barText, fill.rateText + ' filled');
        setText(fillEls.scenario, scenarioText(fill));
        setText(fillEls.statusNote, statusNote(els.status ? els.status.value : ''));
    }

    // ---------- ASP.NET CustomValidator client callbacks ----------

    window.validateSessionStartDate = function (source, args) {
        var value = trim(args.Value);
        if (value.length === 0) {
            // RequiredFieldValidator reports the empty value.
            args.IsValid = true;
            return;
        }

        if (!isRealDateString(value)) {
            args.IsValid = false;
            return;
        }

        if (value >= todayIso) {
            args.IsValid = true;
            return;
        }

        // Editing a past/completed session is allowed while its original start date is kept.
        args.IsValid = isEdit && originalStartDate.length > 0 && value === originalStartDate;
    };

    window.validateSessionEndDate = function (source, args) {
        var value = trim(args.Value);
        if (value.length === 0) {
            args.IsValid = true;
            return;
        }

        if (!isRealDateString(value)) {
            args.IsValid = false;
            return;
        }

        var startDate = els.startDate ? trim(els.startDate.value) : '';
        if (isRealDateString(startDate) && value < startDate) {
            args.IsValid = false;
            return;
        }

        args.IsValid = true;
    };

    window.validateSessionStartTime = function (source, args) {
        var value = trim(args.Value);
        args.IsValid = value.length === 0 || parseTimeMinutes(value) !== null;
    };

    window.validateSessionEndTime = function (source, args) {
        var value = trim(args.Value);
        if (value.length === 0) {
            args.IsValid = true;
            return;
        }

        var endMinutes = parseTimeMinutes(value);
        if (endMinutes === null) {
            args.IsValid = false;
            return;
        }

        var startMinutes = parseTimeMinutes(els.startTime ? els.startTime.value : '');
        if (startMinutes === null) {
            // RequiredFieldValidator / validateSessionStartTime report the start time.
            args.IsValid = true;
            return;
        }

        var startDate = els.startDate ? trim(els.startDate.value) : '';
        var endDate = els.endDate ? trim(els.endDate.value) : '';
        if (isRealDateString(startDate) && isRealDateString(endDate) && endDate > startDate) {
            // Multi-day sessions may end at any valid time.
            args.IsValid = true;
            return;
        }

        args.IsValid = endMinutes > startMinutes;
    };

    window.validateSessionCapacity = function (source, args) {
        var value = trim(args.Value);
        if (!/^\d{1,3}$/.test(value)) {
            // RequiredFieldValidator / RegularExpressionValidator report format issues.
            args.IsValid = true;
            return;
        }

        var capacity = parseInt(value, 10);
        args.IsValid = capacity >= MIN_CAPACITY && capacity <= MAX_CAPACITY && capacity >= activeParticipants;
    };

    window.validateSessionEarlyBird = function (source, args) {
        var value = trim(args.Value);
        if (value.length === 0) {
            args.IsValid = true;
            return;
        }

        if (!isRealDateString(value)) {
            args.IsValid = false;
            return;
        }

        var startDate = els.startDate ? trim(els.startDate.value) : '';
        if (isRealDateString(startDate) && value > startDate) {
            args.IsValid = false;
            return;
        }

        args.IsValid = true;
    };

    // ---------- initialise ----------

    function bindFillEvents() {
        var liveControls = [els.sessionCode, els.course, els.status, els.capacity];
        for (var i = 0; i < liveControls.length; i++) {
            var control = liveControls[i];
            if (!control) {
                continue;
            }

            control.addEventListener('input', updateFill);
            control.addEventListener('change', updateFill);
        }

        if (els.sessionCode) {
            els.sessionCode.addEventListener('input', function () {
                var normalized = this.value.replace(/\s+/g, '').toUpperCase();
                if (this.value !== normalized) {
                    this.value = normalized;
                }
                updateFill();
            });

            els.sessionCode.addEventListener('blur', function () {
                var normalized = trim(this.value).replace(/\s+/g, '').toUpperCase();
                if (this.value !== normalized) {
                    this.value = normalized;
                }
                updateFill();
            });
        }

        if (els.trainer) {
            els.trainer.addEventListener('blur', function () {
                var cleaned = trim(this.value).replace(/\s+/g, ' ');
                if (this.value !== cleaned) {
                    this.value = cleaned;
                }
            });
        }

        if (els.venue) {
            els.venue.addEventListener('blur', function () {
                var cleaned = trim(this.value).replace(/\s+/g, ' ');
                if (this.value !== cleaned) {
                    this.value = cleaned;
                }
            });
        }

        if (els.capacity) {
            els.capacity.addEventListener('blur', function () {
                var cleaned = trim(this.value);
                if (this.value !== cleaned) {
                    this.value = cleaned;
                }
                updateFill();
            });
        }

        if (els.fee) {
            els.fee.addEventListener('blur', function () {
                var cleaned = trim(this.value);
                if (this.value !== cleaned) {
                    this.value = cleaned;
                }
            });
        }
    }

    function init() {
        bindFillEvents();
        updateFill();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
