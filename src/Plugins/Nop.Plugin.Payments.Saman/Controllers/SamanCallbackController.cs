using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.Saman.Services;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Web.Framework.Controllers;

namespace Nop.Plugin.Payments.Saman.Controllers
{
    public class SamanCallbackController : BasePluginController
    {
        #region Fields

        private readonly ILocalizationService _localizationService;
        private readonly INotificationService _notificationService;
        private readonly IOrderProcessingService _orderProcessingService;
        private readonly IOrderService _orderService;
        private readonly SamanPaymentManager _samanPaymentManager;
        private readonly SamanPaymentSettings _samanPaymentSettings;

        #endregion

        #region Ctor

        public SamanCallbackController(ILocalizationService localizationService,
            INotificationService notificationService,
            IOrderProcessingService orderProcessingService,
            IOrderService orderService,
            SamanPaymentManager samanPaymentManager,
            SamanPaymentSettings samanPaymentSettings)
        {
            _localizationService = localizationService;
            _notificationService = notificationService;
            _orderProcessingService = orderProcessingService;
            _orderService = orderService;
            _samanPaymentManager = samanPaymentManager;
            _samanPaymentSettings = samanPaymentSettings;
        }

        #endregion

        #region Utilities

        private long GetGatewayAmount(Order order)
        {
            var multiplier = _samanPaymentSettings.AmountMultiplier <= decimal.Zero
                ? decimal.One
                : _samanPaymentSettings.AmountMultiplier;

            return (long)Math.Round(order.OrderTotal * multiplier, MidpointRounding.AwayFromZero);
        }

        private void AddNote(Order order, string note)
        {
            _orderService.InsertOrderNote(new OrderNote
            {
                OrderId = order.Id,
                Note = note,
                DisplayToCustomer = false,
                CreatedOnUtc = DateTime.UtcNow
            });
        }

        #endregion

        #region Methods

        [HttpPost]
        public IActionResult Callback(IFormCollection form)
        {
            var state = form["State"].ToString();
            var refNum = form["RefNum"].ToString();
            var resNum = form["ResNum"].ToString();

            //resolve the order from the merchant reference number (the order GUID)
            if (!Guid.TryParse(resNum, out var orderGuid))
                return RedirectToRoute("Homepage");

            var order = _orderService.GetOrderByGuid(orderGuid);
            if (order == null)
                return RedirectToRoute("Homepage");

            //already settled (e.g. duplicate callback) - just show the completed page
            if (order.PaymentStatus == PaymentStatus.Paid)
                return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });

            //the customer cancelled or the bank declined before reaching us
            if (!string.Equals(state, "OK", StringComparison.OrdinalIgnoreCase))
            {
                AddNote(order, $"Saman: payment not completed. State: '{state}'.");
                _notificationService.WarningNotification(
                    _localizationService.GetResource("Plugins.Payments.Saman.PaymentCancelled"));
                return RedirectToRoute("OrderDetails", new { orderId = order.Id });
            }

            if (string.IsNullOrEmpty(refNum))
            {
                AddNote(order, "Saman: callback reported success but no reference number was provided.");
                _notificationService.WarningNotification(
                    _localizationService.GetResource("Plugins.Payments.Saman.PaymentFailed"));
                return RedirectToRoute("OrderDetails", new { orderId = order.Id });
            }

            //verify (and settle) the transaction with the gateway - this is the authoritative check
            var verify = _samanPaymentManager.Verify(refNum);
            var expectedAmount = GetGatewayAmount(order);

            if (!verify.Success)
            {
                AddNote(order, $"Saman: verification failed (code: {verify.ResultCode}, message: {verify.Description}). RefNum: {refNum}.");
                _notificationService.WarningNotification(
                    _localizationService.GetResource("Plugins.Payments.Saman.PaymentFailed"));
                return RedirectToRoute("OrderDetails", new { orderId = order.Id });
            }

            //guard against tampering: the settled amount must match the order amount
            if (verify.Amount > 0 && verify.Amount != expectedAmount)
            {
                AddNote(order, $"Saman: amount mismatch. Expected {expectedAmount} Rials but the gateway settled {verify.Amount}. RefNum: {refNum}.");
                _notificationService.WarningNotification(
                    _localizationService.GetResource("Plugins.Payments.Saman.PaymentFailed"));
                return RedirectToRoute("OrderDetails", new { orderId = order.Id });
            }

            if (_orderProcessingService.CanMarkOrderAsPaid(order))
            {
                order.AuthorizationTransactionId = refNum;
                _orderService.UpdateOrder(order);
                _orderProcessingService.MarkOrderAsPaid(order);
            }

            AddNote(order, $"Saman: payment verified and settled successfully. RefNum: {refNum}.");

            return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });
        }

        #endregion
    }
}
