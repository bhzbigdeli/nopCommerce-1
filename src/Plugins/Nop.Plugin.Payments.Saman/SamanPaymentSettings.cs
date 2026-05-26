using Nop.Core.Configuration;

namespace Nop.Plugin.Payments.Saman
{
    /// <summary>
    /// Represents settings of the Saman Bank (SEP) payment plugin
    /// </summary>
    public class SamanPaymentSettings : ISettings
    {
        /// <summary>
        /// Gets or sets the terminal identifier (TerminalId / MID) issued by Saman Bank
        /// </summary>
        public string TerminalId { get; set; }

        /// <summary>
        /// Gets or sets the URL of the SEP token request endpoint
        /// </summary>
        public string GetTokenUrl { get; set; }

        /// <summary>
        /// Gets or sets the URL of the SEP payment page (the customer is redirected here with the issued token)
        /// </summary>
        public string PaymentPageUrl { get; set; }

        /// <summary>
        /// Gets or sets the URL of the SEP transaction verification endpoint
        /// </summary>
        public string VerifyUrl { get; set; }

        /// <summary>
        /// Gets or sets a multiplier applied to the order total to convert it into the currency unit
        /// expected by the gateway (Rials). Use 1 when the store currency is already in Rials,
        /// or 10 when the store currency is in Toman.
        /// </summary>
        public decimal AmountMultiplier { get; set; }

        /// <summary>
        /// Gets or sets a description text shown to the customer during checkout
        /// </summary>
        public string DescriptionText { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the "additional fee" is specified as a percentage. true - percentage, false - fixed value.
        /// </summary>
        public bool AdditionalFeePercentage { get; set; }

        /// <summary>
        /// Gets or sets an additional fee
        /// </summary>
        public decimal AdditionalFee { get; set; }
    }
}
