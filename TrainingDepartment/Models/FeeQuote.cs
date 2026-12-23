namespace TrainingDepartment.Models
{
    /// <summary>The fee and payment figures produced by FeeCalculator.</summary>
    public class FeeQuote
    {
        public decimal BaseFee { get; set; }
        public decimal EarlyBirdDiscount { get; set; }
        public decimal CorporateDiscount { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal NetFee { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public bool EarlyBirdApplied { get; set; }
        public bool CorporateDiscountApplied { get; set; }
        public string PaymentStatus { get; set; }
    }
}
