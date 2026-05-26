using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Payments.Saman.Infrastructure
{
    /// <summary>
    /// Represents the plugin route provider
    /// </summary>
    public class RouteProvider : IRouteProvider
    {
        /// <summary>
        /// Register routes
        /// </summary>
        public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
        {
            //the URL the Saman gateway redirects the customer back to after payment
            endpointRouteBuilder.MapControllerRoute("Plugin.Payments.Saman.Callback",
                "Plugins/PaymentSaman/Callback",
                new { controller = "SamanCallback", action = "Callback" });
        }

        /// <summary>
        /// Gets a priority of route provider
        /// </summary>
        public int Priority => 0;
    }
}
