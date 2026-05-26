using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.Saman.Models
{
    public class ConfigurationModel : BaseNopModel
    {
        public int ActiveStoreScopeConfiguration { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.TerminalId")]
        public string TerminalId { get; set; }
        public bool TerminalId_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.GetTokenUrl")]
        public string GetTokenUrl { get; set; }
        public bool GetTokenUrl_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.PaymentPageUrl")]
        public string PaymentPageUrl { get; set; }
        public bool PaymentPageUrl_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.VerifyUrl")]
        public string VerifyUrl { get; set; }
        public bool VerifyUrl_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.AmountMultiplier")]
        public decimal AmountMultiplier { get; set; }
        public bool AmountMultiplier_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.DescriptionText")]
        public string DescriptionText { get; set; }
        public bool DescriptionText_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.AdditionalFee")]
        public decimal AdditionalFee { get; set; }
        public bool AdditionalFee_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.Saman.Fields.AdditionalFeePercentage")]
        public bool AdditionalFeePercentage { get; set; }
        public bool AdditionalFeePercentage_OverrideForStore { get; set; }
    }
}
