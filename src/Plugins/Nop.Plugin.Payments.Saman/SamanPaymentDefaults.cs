namespace Nop.Plugin.Payments.Saman
{
    /// <summary>
    /// Represents constants of the Saman payment plugin
    /// </summary>
    public static class SamanPaymentDefaults
    {
        /// <summary>
        /// Gets the plugin system name
        /// </summary>
        public static string SystemName => "Payments.Saman";

        /// <summary>
        /// Gets the name of the view component used to display payment info in public store
        /// </summary>
        public const string PaymentInfoViewComponentName = "PaymentSaman";

        /// <summary>
        /// Gets the relative path of the gateway callback handler (the URL the bank redirects back to)
        /// </summary>
        public static string CallbackRelativePath => "Plugins/PaymentSaman/Callback";

        /// <summary>
        /// Default URL of the SEP token request endpoint
        /// </summary>
        public static string DefaultGetTokenUrl => "https://sep.shaparak.ir/onlinepg/onlinepg/GetToken";

        /// <summary>
        /// Default URL of the SEP payment page (the customer is redirected here with the issued token)
        /// </summary>
        public static string DefaultPaymentPageUrl => "https://sep.shaparak.ir/OnlinePG/OnlinePG";

        /// <summary>
        /// Default URL of the SEP transaction verification endpoint
        /// </summary>
        public static string DefaultVerifyUrl => "https://sep.shaparak.ir/verifyTxnRandomSessionkey/ipg/VerifyTransaction";
    }
}
