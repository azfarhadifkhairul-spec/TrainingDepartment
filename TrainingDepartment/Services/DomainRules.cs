using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace TrainingDepartment.Services
{
    /// <summary>
    /// Shared validation rules for participant records. Both the ASP.NET
    /// validators and the save routine call these helpers so client-side and
    /// server-side checks always agree.
    /// </summary>
    public static class DomainRules
    {
        public const string TypeIndividual = "Individual";
        public const string TypeCorporate = "Corporate";
        public const string TypeGovernment = "Government";
        public const string TypeStudent = "Student";

        public const string StatusActive = "Active";
        public const string StatusWaitlisted = "Waitlisted";
        public const string StatusCancelled = "Cancelled";

        public const string PaymentUnpaid = "Unpaid";
        public const string PaymentPartial = "Partial";
        public const string PaymentPaid = "Paid";

        public static readonly string[] ParticipantTypes = { TypeIndividual, TypeCorporate, TypeGovernment, TypeStudent };
        public static readonly string[] RegistrationStatuses = { StatusActive, StatusWaitlisted, StatusCancelled };

        private static readonly Regex IcPattern = new Regex(@"^[0-9]{6}-[0-9]{2}-[0-9]{4}$", RegexOptions.Compiled);
        private static readonly Regex PhonePattern = new Regex(@"^01[0-9]-[0-9]{7,8}$", RegexOptions.Compiled);
        private static readonly Regex EmailPattern = new Regex(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$", RegexOptions.Compiled);
        private static readonly Regex FullNamePattern = new Regex(@"^[A-Za-z][A-Za-z .,'()/&\-]{2,99}$", RegexOptions.Compiled);
        private static readonly Regex OrganisationPattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9 .,'()/&\-]{1,99}$", RegexOptions.Compiled);

        public static bool IsValidParticipantType(string value)
        {
            return Array.IndexOf(ParticipantTypes, value) >= 0;
        }

        public static bool IsValidRegistrationStatus(string value)
        {
            return Array.IndexOf(RegistrationStatuses, value) >= 0;
        }

        public static bool IsValidPaymentStatus(string value)
        {
            return value == PaymentUnpaid || value == PaymentPartial || value == PaymentPaid;
        }

        // ---------- normalisation ----------

        /// <summary>Strips formatting and stores IC numbers as YYMMDD-SS-GGGG.</summary>
        public static string NormalizeIc(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string digits = Regex.Replace(value, @"\D", string.Empty);
            if (digits.Length == 12)
            {
                return digits.Substring(0, 6) + "-" + digits.Substring(6, 2) + "-" + digits.Substring(8, 4);
            }

            return value.Trim();
        }

        /// <summary>Stores Malaysian mobile numbers as 012-3456789 (or 011-22334455).</summary>
        public static string NormalizePhone(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string digits = Regex.Replace(value, @"\D", string.Empty);
            if (digits.Length == 10 || digits.Length == 11)
            {
                return digits.Substring(0, 3) + "-" + digits.Substring(3);
            }

            return value.Trim();
        }

        /// <summary>Collapses repeated whitespace and trims a display name.</summary>
        public static string CleanName(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return Regex.Replace(value.Trim(), @"\s+", " ");
        }

        // ---------- validation ----------

        public static bool IsValidIc(string ic, out string error)
        {
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(ic))
            {
                error = "IC number is required.";
                return false;
            }

            if (!IcPattern.IsMatch(ic))
            {
                error = "IC number must use the format YYMMDD-SS-GGGG, for example 020414-10-1022.";
                return false;
            }

            int yy = int.Parse(ic.Substring(0, 2), CultureInfo.InvariantCulture);
            int mm = int.Parse(ic.Substring(2, 2), CultureInfo.InvariantCulture);
            int dd = int.Parse(ic.Substring(4, 2), CultureInfo.InvariantCulture);
            // Try 2000+YY first, then 1900+YY. A century is only accepted when the
            // date exists and is not in the future (e.g. YY = 85 must resolve to
            // 1985, not the future date 2085).
            DateTime dob = DateTime.MinValue;
            bool validDate = (TryMakeDate(2000 + yy, mm, dd, out dob) && dob.Date <= DateTime.Today)
                || (TryMakeDate(1900 + yy, mm, dd, out dob) && dob.Date <= DateTime.Today);

            if (!validDate)
            {
                error = "The first six digits of the IC number must be a valid date of birth.";
                return false;
            }

            int stateCode = int.Parse(ic.Substring(7, 2), CultureInfo.InvariantCulture);
            if (stateCode < 1 || stateCode > 16)
            {
                error = "The middle two digits of the IC number must be a valid state code from 01 to 16.";
                return false;
            }

            return true;
        }

        private static bool TryMakeDate(int year, int month, int day, out DateTime date)
        {
            try
            {
                date = new DateTime(year, month, day);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                date = DateTime.MinValue;
                return false;
            }
        }

        public static bool IsValidPhone(string normalizedPhone, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedPhone))
            {
                error = "Phone number is required.";
                return false;
            }

            if (!PhonePattern.IsMatch(normalizedPhone))
            {
                error = "Enter a Malaysian mobile number such as 012-3456789 or 011-22334455.";
                return false;
            }

            return true;
        }

        public static bool IsValidEmail(string email, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(email))
            {
                error = "Email address is required.";
                return false;
            }

            if (email.Length > 120 || !EmailPattern.IsMatch(email))
            {
                error = "Enter a valid email address, for example name@example.com.";
                return false;
            }

            return true;
        }

        public static bool IsValidFullName(string name, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Full name is required.";
                return false;
            }

            if (name.Length > 100 || !FullNamePattern.IsMatch(name))
            {
                error = "Full name must be 3-100 characters and may contain letters, spaces, and . ' - / ( ) & only.";
                return false;
            }

            return true;
        }

        public static bool IsValidOrganisation(string organisation, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(organisation))
            {
                return true;
            }

            if (organisation.Length > 100 || !OrganisationPattern.IsMatch(organisation))
            {
                error = "Organisation must be 2-100 characters and may contain letters, numbers, spaces and basic punctuation.";
                return false;
            }

            return true;
        }

        /// <summary>Returns the initials used by the avatar circles, e.g. "Aisyah Nur" -> "AN".</summary>
        public static string Initials(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return "?";
            }

            string[] parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                string only = parts[0];
                return only.Substring(0, Math.Min(2, only.Length)).ToUpperInvariant();
            }

            return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
        }
    }
}
