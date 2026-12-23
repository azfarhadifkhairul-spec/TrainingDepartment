using System;
using System.Collections.Generic;
using TrainingDepartment.Models;

namespace TrainingDepartment.Services
{
    /// <summary>
    /// Complex Calculation / Analysis (CC/A) for Training Session Management.
    ///
    /// Formula
    ///   Fill rate (%)      = active participants / capacity * 100
    ///   Seats remaining    = capacity - active participants (never below 0)
    ///   Overall fill rate  = sum(active participants) / sum(capacity) * 100
    ///                        across the non-cancelled sessions in the current view
    ///
    /// Only participant records with RegistrationStatus = 'Active' occupy a seat.
    /// Waitlisted and Cancelled registrations are excluded. Cancelled sessions are
    /// excluded from the overall utilisation figure because they no longer run.
    ///
    /// Utilisation bands (based on the displayed, one-decimal fill rate)
    ///   Empty         active = 0                                -> 0.0%
    ///   Low           below 50%                                 -> 0.1% - 49.9%
    ///   Moderate      50% to below 80%                          -> 50.0% - 79.9%
    ///   Almost full   80% to below 100%                         -> 80.0% - 99.9%
    ///   Full          active >= capacity (may exceed capacity)  -> 100.0% or more
    ///
    /// Scripts/session-form.js mirrors this class in the browser for the live
    /// preview card; the server always recalculates before displaying or saving.
    /// </summary>
    public static class FillRateCalculator
    {
        public const decimal ModerateThreshold = 50m;
        public const decimal AlmostFullThreshold = 80m;

        public const string BandEmpty = "empty";
        public const string BandLow = "low";
        public const string BandModerate = "moderate";
        public const string BandAlmost = "almost";
        public const string BandFull = "full";

        public static FillRateResult Calculate(int activeParticipants, int capacity)
        {
            FillRateResult result = new FillRateResult();

            if (activeParticipants < 0)
            {
                activeParticipants = 0;
            }

            if (capacity < 0)
            {
                capacity = 0;
            }

            result.ActiveParticipants = activeParticipants;
            result.Capacity = capacity;

            if (capacity == 0)
            {
                // Division-by-zero guard: no capacity means no measurable fill rate.
                result.RatePercent = 0m;
                result.BarWidth = 0;
                result.SeatsRemaining = 0;
                result.SeatsOverCapacity = activeParticipants;
                SetBand(result, BandEmpty, "Empty");
                return result;
            }

            decimal rawRate = activeParticipants * 100m / capacity;
            result.RatePercent = decimal.Round(rawRate, 1, MidpointRounding.AwayFromZero);
            result.SeatsRemaining = Math.Max(0, capacity - activeParticipants);
            result.SeatsOverCapacity = Math.Max(0, activeParticipants - capacity);
            result.CountedSessions = 1;

            decimal clamped = Math.Max(0m, Math.Min(100m, rawRate));
            result.BarWidth = (int)decimal.Round(clamped, 0, MidpointRounding.AwayFromZero);

            if (activeParticipants <= 0)
            {
                SetBand(result, BandEmpty, "Empty");
            }
            else if (activeParticipants >= capacity)
            {
                SetBand(result, BandFull, "Full");
            }
            else if (result.RatePercent >= AlmostFullThreshold)
            {
                SetBand(result, BandAlmost, "Almost full");
            }
            else if (result.RatePercent >= ModerateThreshold)
            {
                SetBand(result, BandModerate, "Moderate");
            }
            else
            {
                SetBand(result, BandLow, "Low");
            }

            return result;
        }

        /// <summary>
        /// Aggregates fill rate across a list of sessions. Cancelled sessions are
        /// counted separately and excluded from both numerator and denominator.
        /// </summary>
        public static FillRateResult Summarize(IEnumerable<TrainingSession> sessions)
        {
            int active = 0;
            int capacity = 0;
            int counted = 0;
            int cancelled = 0;

            if (sessions != null)
            {
                foreach (TrainingSession session in sessions)
                {
                    if (session == null)
                    {
                        continue;
                    }

                    if (string.Equals(session.Status, SessionRules.StatusCancelled, StringComparison.OrdinalIgnoreCase))
                    {
                        cancelled++;
                        continue;
                    }

                    active += Math.Max(0, session.ActiveParticipants);
                    capacity += Math.Max(0, session.Capacity);
                    counted++;
                }
            }

            FillRateResult result = Calculate(active, capacity);
            result.CountedSessions = counted;
            result.CancelledSessions = cancelled;
            return result;
        }

        private static void SetBand(FillRateResult result, string key, string label)
        {
            result.BandKey = key;
            result.BandLabel = label;
        }
    }
}
