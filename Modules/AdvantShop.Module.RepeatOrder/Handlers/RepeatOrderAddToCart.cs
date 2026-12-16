using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using AdvantShop.Catalog;
using AdvantShop.Configuration;
using AdvantShop.Core.Modules;
using AdvantShop.Core.Services.Catalog;
using AdvantShop.Core.Services.Landing.Forms;
using AdvantShop.Helpers;
using AdvantShop.Models.Cart;
using AdvantShop.Orders;
using AdvantShop.Module.RepeatOrder.Models;

namespace AdvantShop.Module.RepeatOrder.Handlers
{
    public class RepeatOrderAddToCart
    {
        #region Ctor

        private readonly RepeatOrderCartItemAddingModel _item;
        private readonly List<EvaluatedCustomOptions> _listOptions;

        public RepeatOrderAddToCart(RepeatOrderCartItemAddingModel item, List<EvaluatedCustomOptions> listOptions)
        {
            _item = item;
            _listOptions = listOptions;
        }
        
        #endregion

        public RepeatOrderAddToCartResult Execute()
        {
            var cartId = 0;
            
            Offer offer;

            if (_item.OfferId == 0 && _item.ProductId != 0)
            {
                var product = ProductService.GetProduct(_item.ProductId);

                if (product == null || product.Offers.Count <= 0)
                    return new RepeatOrderAddToCartResult("fail") { IsOffersExists = false, Enabled = true };

                offer = product.Offers.First();
            }
            else
            {
                offer = OfferService.GetOffer(_item.OfferId);
            }

            if (offer == null)
                return new RepeatOrderAddToCartResult("fail") { IsOffersExists = false, Enabled = true };

            if (!offer.Product.Enabled || !offer.Product.CategoryEnabled)
                return new RepeatOrderAddToCartResult("fail") { Enabled = false, IsOffersExists = true };
            
            if (CustomOptionsService.DoesProductHaveRequiredCustomOptions(offer.ProductId) && _listOptions == null)
                return new RepeatOrderAddToCartResult("redirect");

            var selectedOptions = CustomOptionsService.SerializeToXml(_listOptions);
            var cartItem = GetCartItem(offer, _listOptions, selectedOptions);

            cartId = ShoppingCartService.AddShoppingCartItem(cartItem);

            // #region gifts
            // var cart = ShoppingCartService.CurrentShoppingCart;
            // foreach (var gift in OfferService.GetProductGifts(offer.ProductId))
            // {
            //     var giftProducts = OfferService.GetGiftProducts(gift.OfferId);    // products with this gift
            //     var giftCount = cart.Where(x => giftProducts.ContainsKey(x.Offer.ProductId) && !x.IsGift)
            //         .GroupBy(x => x.Offer.ProductId) // по модификациям одного товара
            //         .Select(x => new
            //         {
            //             Amount = x.Sum(y => y.Amount),
            //             ProductId = x.Key
            //         })
            //         .Sum(x => x.Amount >= giftProducts[x.ProductId]
            //                   ? SettingsCheckout.MultiplyGiftsCount ? (int)Math.Floor(x.Amount / giftProducts[x.ProductId]) : 1
            //                   : 0);
            //
            //     if (giftCount <= 0)
            //         continue;
            //
            //     var giftItem = cart.Find(x => x.OfferId == gift.OfferId && x.IsGift);
            //     if (giftItem != null)
            //     {
            //         giftItem.Amount = giftCount;
            //         ShoppingCartService.UpdateShoppingCartItem(giftItem);
            //     }
            //     else
            //     {
            //         ShoppingCartService.AddShoppingCartItem(new ShoppingCartItem()
            //         {
            //             OfferId = gift.OfferId,
            //             Amount = giftCount,
            //             IsGift = true
            //         });
            //     }
            // }
            //
            // #endregion
            ProductGiftService.AddGiftByOfferToCart(offer);

            if (_item.Payment != 0)
                CommonHelper.SetCookie("payment", _item.Payment.ToString());

            ModulesExecuter.AddToCart(cartItem, "");

            var url = "";
            return new RepeatOrderAddToCartResult("success")
            {
                Enabled = true,
                IsOffersExists = true,
                Amount = cartItem.Amount,
                Url = url,
                CartId = cartId,
                TotalItems = ShoppingCartService.CurrentShoppingCart.TotalItems,
            };
        }
        
        private ShoppingCartItem GetCartItem(Offer offer, List<EvaluatedCustomOptions> listOptions = null, string selectedOptions = null)
        {
            if (Single.IsNaN(_item.Amount) || _item.Amount == 0)
            {
                var prodMinAmount = offer.Product.MinAmount == null
                            ? offer.Product.Multiplicity
                            : offer.Product.Multiplicity > offer.Product.MinAmount
                                ? offer.Product.Multiplicity
                                : offer.Product.MinAmount.Value;

                _item.Amount = prodMinAmount > 0 ? prodMinAmount : 1;
            }

            var item = new ShoppingCartItem()
            {
                OfferId = offer.OfferId,
                Amount = _item.Amount,
                AttributesXml = listOptions != null ? selectedOptions : string.Empty,
            };

            return item;
        }
        
        private LpButtonOfferItem GetActionOfferItem(LpButton button, Offer offer)
        {
            if (button == null)
                return null;

            if (button.ActionOfferItems != null && button.ActionOfferItems.Count > 0)
                return button.ActionOfferItems.Find(x => x.OfferId == offer.OfferId.ToString());

            return null;
        }
    }
}