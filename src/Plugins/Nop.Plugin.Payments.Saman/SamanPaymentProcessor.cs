using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Payments.Saman.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;

namespace Nop.Plugin.Payments.Saman
{
    /// <summary>
    /// Saman Bank (SEP) payment processor
    /// </summary>
    public class SamanPaymentProcessor : BasePlugin, IPaymentMethod
    {
        #region Fields

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILocalizationService _localizationService;
        private readonly IOrderService _orderService;
        private readonly IOrderTotalCalculationService _orderTotalCalculationService;
        private readonly ISettingService _settingService;
        private readonly IWebHelper _webHelper;
        private readonly SamanPaymentManager _samanPaymentManager;
        private readonly SamanPaymentSettings _samanPaymentSettings;

        #endregion

        #region Ctor

        public SamanPaymentProcessor(IHttpContextAccessor httpContextAccessor,
            ILocalizationService localizationService,
            IOrderService orderService,
            IOrderTotalCalculationService orderTotalCalculationService,
            ISettingService settingService,
            IWebHelper webHelper,
            SamanPaymentManager samanPaymentManager,
            SamanPaymentSettings samanPaymentSettings)
        {
            _httpContextAccessor = httpContextAccessor;
            _localizationService = localizationService;
            _orderService = orderService;
            _orderTotalCalculationService = orderTotalCalculationService;
            _settingService = settingService;
            _webHelper = webHelper;
            _samanPaymentManager = samanPaymentManager;
            _samanPaymentSettings = samanPaymentSettings;
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Converts the order total into the amount (in Rials) expected by the gateway
        /// </summary>
        public long GetGatewayAmount(Order order)
        {
            var multiplier = _samanPaymentSettings.AmountMultiplier <= decimal.Zero
                ? decimal.One
                : _samanPaymentSettings.AmountMultiplier;

            return (long)Math.Round(order.OrderTotal * multiplier, MidpointRounding.AwayFromZero);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Process a payment
        /// </summary>
        public ProcessPaymentResult ProcessPayment(ProcessPaymentRequest processPaymentRequest)
        {
            //nothing happens here; the customer is redirected to the bank in PostProcessPayment
            return new ProcessPaymentResult();
        }

        /// <summary>
        /// Post process payment (the gateway requires redirecting to a third-party URL)
        /// </summary>
        public void PostProcessPayment(PostProcessPaymentRequest postProcessPaymentRequest)
        {
            var order = postProcessPaymentRequest.Order;

            var amount = GetGatewayAmount(order);
            var resNum = order.OrderGuid.ToString();
            var redirectUrl = $"{_webHelper.GetStoreLocation()}{SamanPaymentDefaults.CallbackRelativePath}";

            var tokenResult = _samanPaymentManager.RequestToken(amount, resNum, redirectUrl);

            if (!tokenResult.Success || string.IsNullOrEmpty(tokenResult.Token))
            {
                _orderService.InsertOrderNote(new OrderNote
                {
                    OrderId = order.Id,
                    Note = $"Saman: unable to start payment. {tokenResult.Error}",
                    DisplayToCustomer = false,
                    CreatedOnUtc = DateTime.UtcNow
                });

                //let the customer retry from the order details page
                _httpContextAccessor.HttpContext.Response.Redirect($"{_webHelper.GetStoreLocation()}orderdetails/{order.Id}");
                return;
            }

            var payUrl = $"{_samanPaymentSettings.PaymentPageUrl}?token={tokenResult.Token}";
            _httpContextAccessor.HttpContext.Response.Redirect(payUrl);
        }

        /// <summary>
        /// Returns a value indicating whether payment method should be hidden during checkout
        /// </summary>
        public bool HidePaymentMethod(IList<ShoppingCartItem> cart)
        {
            return false;
        }

        /// <summary>
        /// Gets additional handling fee
        /// </summary>
        public decimal GetAdditionalHandlingFee(IList<ShoppingCartItem> cart)
        {
            return _orderTotalCalculationService.GetPaymentAdditionalFee(cart,
                _samanPaymentSettings.AdditionalFee, _samanPaymentSettings.AdditionalFeePercentage);
        }

        /// <summary>
        /// Captures payment
        /// </summary>
        public CapturePaymentResult Capture(CapturePaymentRequest capturePaymentRequest)
        {
            return new CapturePaymentResult { Errors = new[] { "Capture method not supported" } };
        }

        /// <summary>
        /// Refunds a payment
        /// </summary>
        public RefundPaymentResult Refund(RefundPaymentRequest refundPaymentRequest)
        {
            return new RefundPaymentResult { Errors = new[] { "Refund method not supported" } };
        }

        /// <summary>
        /// Voids a payment
        /// </summary>
        public VoidPaymentResult Void(VoidPaymentRequest voidPaymentRequest)
        {
            return new VoidPaymentResult { Errors = new[] { "Void method not supported" } };
        }

        /// <summary>
        /// Process recurring payment
        /// </summary>
        public ProcessPaymentResult ProcessRecurringPayment(ProcessPaymentRequest processPaymentRequest)
        {
            return new ProcessPaymentResult { Errors = new[] { "Recurring payment not supported" } };
        }

        /// <summary>
        /// Cancels a recurring payment
        /// </summary>
        public CancelRecurringPaymentResult CancelRecurringPayment(CancelRecurringPaymentRequest cancelPaymentRequest)
        {
            return new CancelRecurringPaymentResult { Errors = new[] { "Recurring payment not supported" } };
        }

        /// <summary>
        /// Gets a value indicating whether customers can complete a payment after the order is placed but not completed (for redirection payment methods)
        /// </summary>
        public bool CanRePostProcessPayment(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            //let the customer retry an unpaid redirection payment
            return true;
        }

        /// <summary>
        /// Validate payment form
        /// </summary>
        public IList<string> ValidatePaymentForm(IFormCollection form)
        {
            return new List<string>();
        }

        /// <summary>
        /// Get payment information
        /// </summary>
        public ProcessPaymentRequest GetPaymentInfo(IFormCollection form)
        {
            return new ProcessPaymentRequest();
        }

        /// <summary>
        /// Gets a configuration page URL
        /// </summary>
        public override string GetConfigurationPageUrl()
        {
            return $"{_webHelper.GetStoreLocation()}Admin/PaymentSaman/Configure";
        }

        /// <summary>
        /// Gets the name of a view component for displaying plugin in public store ("payment info" checkout step)
        /// </summary>
        public string GetPublicViewComponentName()
        {
            return SamanPaymentDefaults.PaymentInfoViewComponentName;
        }

        /// <summary>
        /// Install the plugin
        /// </summary>
        public override void Install()
        {
            var settings = new SamanPaymentSettings
            {
                TerminalId = string.Empty,
                GetTokenUrl = SamanPaymentDefaults.DefaultGetTokenUrl,
                PaymentPageUrl = SamanPaymentDefaults.DefaultPaymentPageUrl,
                VerifyUrl = SamanPaymentDefaults.DefaultVerifyUrl,
                AmountMultiplier = decimal.One,
                DescriptionText = "You will be redirected to the Saman Bank secure gateway to complete your payment."
            };
            _settingService.SaveSetting(settings);

            //locales
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.TerminalId", "Terminal ID");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.TerminalId.Hint", "Enter the terminal identifier (TerminalId / MID) issued to you by Saman Bank.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.GetTokenUrl", "Token request URL");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.GetTokenUrl.Hint", "The SEP endpoint used to request a payment token.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.PaymentPageUrl", "Payment page URL");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.PaymentPageUrl.Hint", "The SEP page the customer is redirected to with the issued token.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.VerifyUrl", "Verification URL");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.VerifyUrl.Hint", "The SEP endpoint used to verify and settle a transaction.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.AmountMultiplier", "Amount multiplier");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.AmountMultiplier.Hint", "Multiplier applied to the order total to convert it into Rials. Use 1 if the store currency is Rials, or 10 if it is Toman.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.DescriptionText", "Description");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.DescriptionText.Hint", "Text shown to the customer during checkout.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.AdditionalFee", "Additional fee");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.AdditionalFee.Hint", "The additional fee.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.AdditionalFeePercentage", "Additional fee. Use percentage");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.Fields.AdditionalFeePercentage.Hint", "Determines whether to apply a percentage additional fee to the order total. If not enabled, a fixed value is used.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.PaymentMethodDescription", "Pay securely through the Saman Bank (SEP) gateway");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.PaymentFailed", "Your Saman Bank payment was not successful.");
            _localizationService.AddOrUpdatePluginLocaleResource("Plugins.Payments.Saman.PaymentCancelled", "Your Saman Bank payment was cancelled.");

            base.Install();
        }

        /// <summary>
        /// Uninstall the plugin
        /// </summary>
        public override void Uninstall()
        {
            //settings
            _settingService.DeleteSetting<SamanPaymentSettings>();

            //locales
            _localizationService.DeletePluginLocaleResource("Plugins.Payments.Saman");

            base.Uninstall();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether capture is supported
        /// </summary>
        public bool SupportCapture => false;

        /// <summary>
        /// Gets a value indicating whether partial refund is supported
        /// </summary>
        public bool SupportPartiallyRefund => false;

        /// <summary>
        /// Gets a value indicating whether refund is supported
        /// </summary>
        public bool SupportRefund => false;

        /// <summary>
        /// Gets a value indicating whether void is supported
        /// </summary>
        public bool SupportVoid => false;

        /// <summary>
        /// Gets a recurring payment type of payment method
        /// </summary>
        public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;

        /// <summary>
        /// Gets a payment method type
        /// </summary>
        public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;

        /// <summary>
        /// Gets a value indicating whether we should display a payment information page for this plugin
        /// </summary>
        public bool SkipPaymentInfo => false;

        /// <summary>
        /// Gets a payment method description that will be displayed on checkout pages in the public store
        /// </summary>
        public string PaymentMethodDescription =>
            _localizationService.GetResource("Plugins.Payments.Saman.PaymentMethodDescription");

        #endregion
    }
}
