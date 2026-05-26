using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Payments.Saman.Models;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.Saman.Controllers
{
    [AuthorizeAdmin]
    [Area(AreaNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class PaymentSamanController : BasePaymentController
    {
        #region Fields

        private readonly ILocalizationService _localizationService;
        private readonly INotificationService _notificationService;
        private readonly IPermissionService _permissionService;
        private readonly ISettingService _settingService;
        private readonly IStoreContext _storeContext;

        #endregion

        #region Ctor

        public PaymentSamanController(ILocalizationService localizationService,
            INotificationService notificationService,
            IPermissionService permissionService,
            ISettingService settingService,
            IStoreContext storeContext)
        {
            _localizationService = localizationService;
            _notificationService = notificationService;
            _permissionService = permissionService;
            _settingService = settingService;
            _storeContext = storeContext;
        }

        #endregion

        #region Methods

        public IActionResult Configure()
        {
            if (!_permissionService.Authorize(StandardPermissionProvider.ManagePaymentMethods))
                return AccessDeniedView();

            //load settings for a chosen store scope
            var storeScope = _storeContext.ActiveStoreScopeConfiguration;
            var settings = _settingService.LoadSetting<SamanPaymentSettings>(storeScope);

            var model = new ConfigurationModel
            {
                TerminalId = settings.TerminalId,
                GetTokenUrl = settings.GetTokenUrl,
                PaymentPageUrl = settings.PaymentPageUrl,
                VerifyUrl = settings.VerifyUrl,
                AmountMultiplier = settings.AmountMultiplier,
                DescriptionText = settings.DescriptionText,
                AdditionalFee = settings.AdditionalFee,
                AdditionalFeePercentage = settings.AdditionalFeePercentage,
                ActiveStoreScopeConfiguration = storeScope
            };

            if (storeScope > 0)
            {
                model.TerminalId_OverrideForStore = _settingService.SettingExists(settings, x => x.TerminalId, storeScope);
                model.GetTokenUrl_OverrideForStore = _settingService.SettingExists(settings, x => x.GetTokenUrl, storeScope);
                model.PaymentPageUrl_OverrideForStore = _settingService.SettingExists(settings, x => x.PaymentPageUrl, storeScope);
                model.VerifyUrl_OverrideForStore = _settingService.SettingExists(settings, x => x.VerifyUrl, storeScope);
                model.AmountMultiplier_OverrideForStore = _settingService.SettingExists(settings, x => x.AmountMultiplier, storeScope);
                model.DescriptionText_OverrideForStore = _settingService.SettingExists(settings, x => x.DescriptionText, storeScope);
                model.AdditionalFee_OverrideForStore = _settingService.SettingExists(settings, x => x.AdditionalFee, storeScope);
                model.AdditionalFeePercentage_OverrideForStore = _settingService.SettingExists(settings, x => x.AdditionalFeePercentage, storeScope);
            }

            return View("~/Plugins/Payments.Saman/Views/Configure.cshtml", model);
        }

        [HttpPost]
        public IActionResult Configure(ConfigurationModel model)
        {
            if (!_permissionService.Authorize(StandardPermissionProvider.ManagePaymentMethods))
                return AccessDeniedView();

            if (!ModelState.IsValid)
                return Configure();

            //load settings for a chosen store scope
            var storeScope = _storeContext.ActiveStoreScopeConfiguration;
            var settings = _settingService.LoadSetting<SamanPaymentSettings>(storeScope);

            //save settings
            settings.TerminalId = model.TerminalId;
            settings.GetTokenUrl = model.GetTokenUrl;
            settings.PaymentPageUrl = model.PaymentPageUrl;
            settings.VerifyUrl = model.VerifyUrl;
            settings.AmountMultiplier = model.AmountMultiplier;
            settings.DescriptionText = model.DescriptionText;
            settings.AdditionalFee = model.AdditionalFee;
            settings.AdditionalFeePercentage = model.AdditionalFeePercentage;

            _settingService.SaveSettingOverridablePerStore(settings, x => x.TerminalId, model.TerminalId_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.GetTokenUrl, model.GetTokenUrl_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.PaymentPageUrl, model.PaymentPageUrl_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.VerifyUrl, model.VerifyUrl_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.AmountMultiplier, model.AmountMultiplier_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.DescriptionText, model.DescriptionText_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.AdditionalFee, model.AdditionalFee_OverrideForStore, storeScope, false);
            _settingService.SaveSettingOverridablePerStore(settings, x => x.AdditionalFeePercentage, model.AdditionalFeePercentage_OverrideForStore, storeScope, false);

            //now clear settings cache
            _settingService.ClearCache();

            _notificationService.SuccessNotification(_localizationService.GetResource("Admin.Plugins.Saved"));

            return Configure();
        }

        #endregion
    }
}
