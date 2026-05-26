using System;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Nop.Services.Logging;

namespace Nop.Plugin.Payments.Saman.Services
{
    /// <summary>
    /// Handles HTTP communication with the Saman Electronic Payment (SEP) gateway
    /// </summary>
    public class SamanPaymentManager
    {
        #region Fields

        //a single shared HttpClient avoids socket exhaustion under load
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        private readonly SamanPaymentSettings _samanPaymentSettings;
        private readonly ILogger _logger;

        #endregion

        #region Ctor

        public SamanPaymentManager(SamanPaymentSettings samanPaymentSettings, ILogger logger)
        {
            _samanPaymentSettings = samanPaymentSettings;
            _logger = logger;
        }

        #endregion

        #region Utilities

        private string Post(string url, object body)
        {
            var json = JsonConvert.SerializeObject(body);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            //the surrounding nopCommerce 4.30 pipeline is synchronous, so block on the async call
            var response = _httpClient.PostAsync(url, content).GetAwaiter().GetResult();
            return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Requests a payment token for the given order from the gateway
        /// </summary>
        /// <param name="amount">Amount to be paid, in Rials</param>
        /// <param name="resNum">Merchant reference number (the order GUID)</param>
        /// <param name="redirectUrl">Absolute URL the gateway should redirect the customer back to</param>
        public SamanTokenResult RequestToken(long amount, string resNum, string redirectUrl)
        {
            try
            {
                var request = new SamanTokenRequest
                {
                    TerminalId = _samanPaymentSettings.TerminalId,
                    Amount = amount,
                    ResNum = resNum,
                    RedirectUrl = redirectUrl
                };

                var raw = Post(_samanPaymentSettings.GetTokenUrl, request);
                var data = JObject.Parse(raw);

                var status = data.Value<int?>("status") ?? 0;
                var token = data.Value<string>("token");
                var errorCode = data.Value<string>("errorCode");
                var errorDesc = data.Value<string>("errorDesc");

                if (status == 1 && !string.IsNullOrEmpty(token))
                    return new SamanTokenResult { Success = true, Token = token };

                return new SamanTokenResult
                {
                    Success = false,
                    Error = $"Saman token request failed (status: {status}, code: {errorCode}, message: {errorDesc})"
                };
            }
            catch (Exception exception)
            {
                _logger.Error("Saman: error requesting payment token", exception);
                return new SamanTokenResult { Success = false, Error = exception.Message };
            }
        }

        /// <summary>
        /// Verifies (and thereby settles) a transaction with the gateway
        /// </summary>
        /// <param name="refNum">Reference number returned by the gateway in the callback</param>
        public SamanVerifyResult Verify(string refNum)
        {
            try
            {
                long.TryParse(_samanPaymentSettings.TerminalId, out var terminalNumber);

                var request = new SamanVerifyRequest
                {
                    RefNum = refNum,
                    TerminalNumber = terminalNumber
                };

                var raw = Post(_samanPaymentSettings.VerifyUrl, request);
                var data = JObject.Parse(raw);

                var success = data.Value<bool?>("Success") ?? false;
                var resultCode = data.Value<int?>("ResultCode") ?? -1;
                var description = data.Value<string>("ResultDescription");

                long amount = 0;
                var detail = data["TransactionDetail"];
                if (detail != null)
                {
                    //the gateway has shipped this field under both spellings over time
                    amount = detail.Value<long?>("OriginalAmount")
                        ?? detail.Value<long?>("OrginalAmount")
                        ?? detail.Value<long?>("AffectiveAmount")
                        ?? 0;
                }

                return new SamanVerifyResult
                {
                    Success = success,
                    Amount = amount,
                    ResultCode = resultCode,
                    Description = description
                };
            }
            catch (Exception exception)
            {
                _logger.Error("Saman: error verifying transaction", exception);
                return new SamanVerifyResult { Success = false, Description = exception.Message };
            }
        }

        #endregion
    }
}
