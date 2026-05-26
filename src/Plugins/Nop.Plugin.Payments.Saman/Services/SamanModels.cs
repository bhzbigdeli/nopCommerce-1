namespace Nop.Plugin.Payments.Saman.Services
{
    /// <summary>
    /// Represents the body of a token request sent to the SEP gateway
    /// </summary>
    public class SamanTokenRequest
    {
        public string action { get; set; } = "token";

        public string TerminalId { get; set; }

        public long Amount { get; set; }

        public string ResNum { get; set; }

        public string RedirectUrl { get; set; }

        public string CellNumber { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents the outcome of a token request
    /// </summary>
    public class SamanTokenResult
    {
        public bool Success { get; set; }

        public string Token { get; set; }

        public string Error { get; set; }
    }

    /// <summary>
    /// Represents the body of a verification request sent to the SEP gateway
    /// </summary>
    public class SamanVerifyRequest
    {
        public string RefNum { get; set; }

        public long TerminalNumber { get; set; }
    }

    /// <summary>
    /// Represents the outcome of a transaction verification
    /// </summary>
    public class SamanVerifyResult
    {
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the amount (in Rials) that was actually settled, as reported by the gateway
        /// </summary>
        public long Amount { get; set; }

        public int ResultCode { get; set; }

        public string Description { get; set; }
    }
}
