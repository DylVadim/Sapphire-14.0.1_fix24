using System.Linq;
using System.Web.Mvc;
using AdvantShop.Web.Infrastructure.Controllers;
using AdvantShop.Web.Infrastructure.Filters;
using AdvantShop.Module.RepeatOrder.Models;
using AdvantShop.Module.RepeatOrder.Handlers;

namespace AdvantShop.Module.RepeatOrder.Controllers
{
    [Module(Type = "RepeatOrder")]
    public class RepeatOrderClientController : ModuleController
    {
        string ModuleID = RepeatOrder.ModuleStringId;
        public ActionResult AddRepeatOrder(string orderNumber)
        {
            if (string.IsNullOrEmpty(orderNumber))
                return RedirectToRoute("Cart");

            //var order = Orders.OrderService.GetOrder(orderId);
            var order = Orders.OrderService.GetOrderByNumber(orderNumber);
            if (order == null)
                return RedirectToRoute("Cart");

            if (order.OrderItems == null || order.OrderItems.Count < 1)
                return RedirectToRoute("Cart");

            var information = string.Empty;
            var notAvailableArtNos = string.Empty;
            var isOffersExistsArtNos = string.Empty;
            var enabledArtNos = string.Empty;
            var amountArtNos = string.Empty;

            foreach (var orderItem in order.OrderItems)
            {
                var productId = orderItem.ProductID.HasValue ? orderItem.ProductID.Value : 0;
                if (productId <= 0)
                    continue;

                var offers = Catalog.OfferService.GetProductOffers(productId);

                var size = !string.IsNullOrEmpty(orderItem.Size) ? Catalog.SizeService.GetSize(orderItem.Size) : null;
                var sizeId = size != null ? size.SizeId : (int?)null;

                var color = !string.IsNullOrEmpty(orderItem.Color) ? Catalog.ColorService.GetColor(orderItem.Color) : null;
                var colorId = color != null ? color.ColorId : (int?)null;

                var offerId = 0;
                var offer = offers != null && offers.Count > 0 ? offers.FirstOrDefault(o => o.SizeID == sizeId && o.ColorID == colorId) : null;

                if (offer != null)
                    offerId = offer.OfferId;

                var listOptions = Orders.OrderService.GetOrderCustomOptionsByOrderItemId(orderItem.OrderItemID);

                var cartItem = new RepeatOrderCartItemAddingModel
                {
                    Amount = orderItem.Amount,
                    ProductId = orderItem.ProductID.HasValue ? orderItem.ProductID.Value : 0,
                    OfferId = offerId
                };

                var result = new RepeatOrderAddToCart(cartItem, listOptions).Execute();

                if (result != null)
                {
                    if (!result.Enabled)
                    {
                        enabledArtNos += !string.IsNullOrEmpty(enabledArtNos) ? ", " + orderItem.ArtNo + " " + orderItem.Name : orderItem.ArtNo + " " + orderItem.Name;
                        continue;
                    }

                    if (!result.IsOffersExists)
                    {
                        isOffersExistsArtNos += !string.IsNullOrEmpty(isOffersExistsArtNos) ? ", " + orderItem.ArtNo + " " + orderItem.Name : orderItem.ArtNo + " " + orderItem.Name;
                        continue;
                    }

                    if (offer != null && offer.Amount <= 0)
                    {
                        notAvailableArtNos += !string.IsNullOrEmpty(notAvailableArtNos) ? ", " + orderItem.ArtNo + " " + orderItem.Name: orderItem.ArtNo + " " + orderItem.Name;
                        continue;
                    }

                    if (offer != null && offer.Amount < orderItem.Amount)
                        amountArtNos += !string.IsNullOrEmpty(amountArtNos) ? ", " + orderItem.ArtNo + " " + orderItem.Name : orderItem.ArtNo + " " + orderItem.Name;
                }
            }

            if (!string.IsNullOrEmpty(enabledArtNos))
                information = string.Format("{0} - данные товары неактивны <br/>", enabledArtNos);

            if (!string.IsNullOrEmpty(isOffersExistsArtNos))
                information += string.Format("{0} - данные товары не имеют цены <br/>", isOffersExistsArtNos);

            if (!string.IsNullOrEmpty(notAvailableArtNos))
                information += string.Format("{0} - данных товаров нет в наличии <br/>", notAvailableArtNos);

            if (!string.IsNullOrEmpty(amountArtNos))
                information += string.Format("{0} - данные товары в наличии в меньшем количестве", amountArtNos);
            
            return RedirectToAction("RepeatOrderCart", "RepeatOrderClient", new { information });
        }

        public ActionResult RepeatOrderCart(string information)
        {
            var shpCart = Orders.ShoppingCartService.CurrentShoppingCart;
            if (!shpCart.CanOrder)
                return RedirectToRoute("Cart");

            var model = new RepeatOrderCartModel()
            {
                PhotoWidth = Configuration.SettingsPictureSize.XSmallProductImageWidth
            };
            
            model.Information = information;

            SetMetaInformation(T("Cart.Index.ShoppingCart"));
            SetNoFollowNoIndex();

            var isMobile = Helpers.MobileHelper.IsMobileEnabled();

            return View("~/modules/" + RepeatOrder.ModuleStringId + "/Views/Client/" + (!isMobile ? "_RepeatOrderCart.cshtml" : "_RepeatOrderCartMobile.cshtml"), model);
        }
    }
}
