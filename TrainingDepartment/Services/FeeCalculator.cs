using System;
using TrainingDepartment.Models;

namespace TrainingDepartment.Services
{
    /// <summary>
    /// Complex Calculation / Analysis (CC/A) for Participant Record Management.
    ///
    /// Formula
    ///   Base fee           = fee of the selected training session
    ///   Early-bird         = 10% of base fee when registration date is on or before the
    ///                        session's early-bird deadline; otherwise RM 0.00
    ///   Corporate          = 5% of base fee when participant type is Corporate and an
    ///                        organisation is supplied; otherwise RM 0.00
    ///   Net fee            = base fee - early-bird discount - corporate discount
    ///   Outstanding        = net fee - amount paid
    ///   Payment status     = Paid (amount paid = net fee), Partial (0 < paid < net fee),
    ///                        Unpaid (paid = 0)
    ///
    /// Discounts stack (maximum 15%). Money is rounded to two decimal places using
    /// away-from-zero rounding, which matches the JavaScript preview in
    /// Scripts/participant-form.js.
    /// </summary>
    public static class FeeCalculator
    {
        public const decimal EarlyBirdRate = 0.10m;
        public const decimal CorporateRate = 0.05m;

        public static FeeQuote Calculate(
            decimal baseFee,
            DateTime registrationDate,
            string participantType,
            string organisation,
            DateTime? earlyBirdDeadline,
            decimal amountPaid)
        {
            if (baseFee < 0m)
            {
                throw new ArgumentOutOfRangeException("baseFee", "Base fee cannot be negative.");
            }

            baseFee = RoundMoney(baseFee);
            amountPaid = RoundMoney(amountPaid);

            bool earlyBirdApplied = earlyBirdDeadline.HasValue
                && registrationDate.Date <= earlyBirdDeadline.Value.Date;

            bool corporateApplied = string.Equals(participantType, DomainRules.TypeCorporate, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(organisation);

            decimal earlyBirdDiscount = earlyBirdApplied ? RoundMoney(baseFee * EarlyBirdRate) : 0m;
            decimal corporateDiscount = corporateApplied ? RoundMoney(baseFee * CorporateRate) : 0m;
            decimal totalDiscount = earlyBirdDiscount + corporateDiscount;
            decimal netFee = baseFee - totalDiscount;
            if (netFee < 0m)
            {
                netFee = 0m;
            }

            decimal outstanding = amountPaid >= netFee ? 0m : RoundMoney(netFee - amountPaid);

            FeeQuote quote = new FeeQuote();
            quote.BaseFee = baseFee;
            quote.EarlyBirdDiscount = earlyBirdDiscount;
            quote.CorporateDiscount = corporateDiscount;
            quote.TotalDiscount = totalDiscount;
            quote.NetFee = netFee;
            quote.AmountPaid = amountPaid;
            quote.OutstandingBalance = outstanding;
            quote.EarlyBirdApplied = earlyBirdApplied;
            quote.CorporateDiscountApplied = corporateApplied;
            quote.PaymentStatus = DerivePaymentStatus(amountPaid, netFee);
            return quote;
        }

        public static string DerivePaymentStatus(decimal amountPaid, decimal netFee)
        {
            if (amountPaid >= netFee)
            {
                return DomainRules.PaymentPaid;
            }

            if (amountPaid > 0m)
            {
                return DomainRules.PaymentPartial;
            }

            return DomainRules.PaymentUnpaid;
        }

        public static decimal RoundMoney(decimal value)
        {
            return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
