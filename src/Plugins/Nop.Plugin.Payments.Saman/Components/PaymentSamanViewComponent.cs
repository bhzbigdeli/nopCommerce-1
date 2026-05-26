using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Payments.Saman.Models;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.Saman.Components
{
    [ViewComponent(Name = SamanPaymentDefaults.PaymentInfoViewComponentName)]
    public class PaymentSamanViewComponent : NopViewComponent
    {
        private readonly SamanPaymentSettings _samanPaymentSettings;

        public PaymentSamanViewComponent(SamanPaymentSettings samanPaymentSettings)
        {
            _samanPaymentSettings = samanPaymentSettings;
        }

        public IViewComponentResult Invoke()
        {
            var model = new PaymentInfoModel
            {
                DescriptionText = _samanPaymentSettings.DescriptionText
            };

            return View("~/Plugins/Payments.Saman/Views/PaymentInfo.cshtml", model);
        }
    }
}
