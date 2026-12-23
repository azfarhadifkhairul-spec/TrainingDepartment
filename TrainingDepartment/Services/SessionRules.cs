using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace TrainingDepartment.Services
{
    /// <summary>
    /// Validation and normalisation rules for Training Session Management.
    /// The ASP.NET validators, the server save routine and
    /// Scripts/session-form.js all apply the same rules.
    /// </summary>
    public static class SessionRules
    {
        public const string StatusOpen = "Open";
        public const string StatusClosed = "Closed";
        public const string StatusCompleted = "Completed";
        public const string StatusCancelled = "Cancelled";

        public static readonly string[] Statuses = { StatusOpen, StatusClosed, StatusCompleted, StatusCancelled };

        public const int MinCapacity = 1;
        public const int MaxCapacity = 500;
        public const decimal MaxFee = 99999.99m;
        public const string DateFormat = "yyyy-MM-dd";

        private static readonly Regex CodePattern = new Regex(@"^TS-[0-9]{3}$", RegexOptions.Compiled);
        private static readonly Regex TrainerPattern = new Regex(@"^[A-Za-z][A-Za-z .,'()/&\-]{2,99}$", RegexOptions.Compiled);
        private static readonly Regex VenuePattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9 .,'()/&\-]{1,99}$", RegexOptions.Compiled);
        private static readonly Regex FeePattern = new Regex(@"^[0-9]{1,5}(\.[0-9]{1,2})?$", RegexOptions.Compiled);

        public static string NormalizeSessionCode(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
        }

        public static string CleanName(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return Regex.Replace(value.Trim(), @"\s+", " ");
        }

        public static bool IsValidSessionCode(string code, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(code))
            {
                error = "Session code is required.";
                return false;
            }

            if (!CodePattern.IsMatch(code))
            {
                error = "Session code must use the format TS-###, for example TS-008.";
                return false;
            }

            return true;
        }

        public static bool IsValidTrainerName(string name, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Trainer name is required.";
                return false;
            }

            if (name.Length > 100 || !TrainerPattern.IsMatch(name))
            {
                error = "Trainer name must be 3-100 characters and may contain letters, spaces and . ' - / ( ) & only.";
                return false;
            }

            return true;
        }

        public static bool IsValidVenue(string venue, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(venue))
            {
                error = "Venue is required.";
                return false;
            }

            if (venue.Length > 100 || !VenuePattern.IsMatch(venue))
            {
                error = "Venue must be 2-100 characters and may contain letters, numbers, spaces and basic punctuation.";
                return false;
            }

            return true;
        }

        public static bool IsValidStatus(string status)
        {
            return Array.IndexOf(Statuses, status) >= 0;
        }

        public static bool IsValidCapacity(int capacity)
        {
            return capacity >= MinCapacity && capacity <= MaxCapacity;
        }

        public static bool TryParseDate(string raw, out DateTime date)
        {
            return DateTime.TryParseExact((raw ?? string.Empty).Trim(), DateFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }

        public static bool TryParseTime(string raw, out TimeSpan time)
        {
            string text = (raw ?? string.Empty).Trim();
            return TimeSpan.TryParseExact(text, new[] { @"hh\:mm", @"hh\:mm\:ss" },
                CultureInfo.InvariantCulture, out time);
        }

        /// <summary>Parses a fee with up to two decimals between RM 0.00 and RM 99,999.99.</summary>
        public static bool TryParseFee(string raw, out decimal fee)
        {
            fee = 0m;
            string text = (raw ?? string.Empty).Trim();
            if (!FeePattern.IsMatch(text))
            {
                return false;
            }

            if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out fee))
            {
                return false;
            }

            return fee >= 0m && fee <= MaxFee;
        }
    }
}
