using System.Web.Mvc;
using System.Web.Routing;
using AdvantShop.Web.Infrastructure.Routing;

namespace AdvantShop.Module.RepeatOrder.Infrastructure
{
    public class RegisterRouting : IRegisterRouting
    {
        public void RegisterRoutes(RouteCollection routes)
        {
            routes.MapRoute(
                name: "RepeatOrderCart",
                url: "addrepeatorder/{orderNumber}",
                defaults: new { controller = "RepeatOrderClient", action = "AddRepeatOrder" },
                namespaces: new[] { "AdvantShop.Module.RepeatOrder.Controllers" }
                );
        }
    }
}
