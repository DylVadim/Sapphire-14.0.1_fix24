using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using AdvantShop.Catalog;
using AdvantShop.Configuration;
using AdvantShop.Core.Common.Extensions;
using AdvantShop.Core.Modules;
using AdvantShop.Core.Services.Attachments;
using AdvantShop.Core.Services.Bonuses;
using AdvantShop.Core.Services.Bonuses.Internal.Service;
using AdvantShop.Core.Services.Catalog;
using AdvantShop.Core.Services.Localization;
using AdvantShop.Core.Services.Orders;
using AdvantShop.Customers;
using AdvantShop.Extensions;
using AdvantShop.Handlers.Common;
using AdvantShop.Helpers;
using AdvantShop.Localization;
using AdvantShop.Models.Attachments;
using AdvantShop.Models.MyAccount;
using AdvantShop.Orders;
using AdvantShop.Payment;
using AdvantShop.Shipping;

namespace AdvantShop.Handlers.MyAccount
{
    public class GetOrderDetailsHandler
    {
        private readonly Order _order;
        private readonly UrlHelper _urlHelper;

        public GetOrderDetailsHandler(Order order)
        {
            _order = order;
            _urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
        }

        public OrderDetailsModel Get()
        {
            var shippingInfo = new CustomerContact
            {
                Name = _order.OrderCustomer.GetFullName(),
                Street = _order.OrderCustomer.GetCustomerAddress(),
                City = _order.OrderCustomer.City,
                District = _order.OrderCustomer.District,
                Country = _order.OrderCustomer.Country,
                Region = _order.OrderCustomer.Region.IsNullOrEmpty() ? "-" : _order.OrderCustomer.Region,
                Zip = _order.OrderCustomer.Zip.IsNullOrEmpty() ? "-" : _order.OrderCustomer.Zip
            };

            var deliveryDate = _order.DeliveryDate.HasValue
                                    ? $"{Culture.ConvertShortDate(_order.DeliveryDate.Value)} {_order.DeliveryInterval.ReadableString}"
                                    : null;

            var items = new List<OrderDetailsItemModel>();
            foreach (var orderItem in _order.OrderItems)
            {
                var product = orderItem.ProductID.HasValue
                    ? ProductService.GetProduct(orderItem.ProductID.Value)
                    : null;

                items.Add(new OrderDetailsItemModel
                {
                    Name = orderItem.Name,
                    Price = PriceFormatService.FormatPrice(orderItem.Price, _order.OrderCurrency),
                    Amount = orderItem.Amount,
                    ArtNo = orderItem.ArtNo,
                    Id = orderItem.ProductID,
                    TotalPrice = PriceFormatService.FormatPrice(PriceService.SimpleRoundPrice(orderItem.Amount * orderItem.Price, _order.OrderCurrency), _order.OrderCurrency),
                    Photo = orderItem.Photo != null
                        ? orderItem.Photo.ImageSrcXSmall()
                        : "images/nophoto_xsmall.png",
                    Url = product != null ? _urlHelper.RouteUrl("Product", new { url = product.UrlPath }) : string.Empty,
                    ColorHeader = SettingsCatalog.ColorsHeader,
                    SizeHeader = SettingsCatalog.SizesHeader,
                    ColorName = orderItem.Color,
                    SizeName = orderItem.Size,
                    UnitName = orderItem.Unit,
                    CustomOptions = orderItem.SelectedOptions,
                    Width = orderItem.Width,
                    Length = orderItem.Length,
                    Height = orderItem.Height
                });
            }

            var payments = new List<OrderDetailsPaymentModel>();
            if (_order.OrderStatusId != OrderStatusService.CanceledOrderStatus && (!SettingsCheckout.ManagerConfirmed || _order.ManagerConfirmed))
            {
                var paymentOptions = new GetPaymentsOfOrderForCustomer(_order).Get();

                foreach (var paymentOption in paymentOptions)
                    payments.Add(new OrderDetailsPaymentModel
                    {
                        Id = paymentOption.Id,
                        Name = paymentOption.Name
                    });
            }
            else
            {
                payments.Add(new OrderDetailsPaymentModel
                {
                    Id = _order.PaymentMethodId,
                    Name = _order.PaymentMethodName
                });
            }

            var taxes = _order.Taxes;

            string coupon = "";
            if (_order.Coupon != null)
            {
                switch (_order.Coupon.Type)
                {
                    case CouponType.Fixed:
                        coupon = string.Format("- {0} ({1})",
                                        _order.Coupon.Value.FormatPrice(_order.OrderCurrency),
                                        _order.Coupon.Code);
                        break;
                    case CouponType.Percent:
                        var productsWithCoupon = _order.OrderItems.Where(item => item.IsCouponApplied).Sum(item => item.Price * item.Amount);

                        coupon = string.Format("- {0} ({1}%) ({2})",
                                        PriceService.SimpleRoundPrice(productsWithCoupon * _order.Coupon.Value / 100, _order.OrderCurrency).FormatPrice(_order.OrderCurrency),
                                        _order.Coupon.Value.FormatPriceInvariant(),
                                        _order.Coupon.Code);
                        break;
                }
            }

            var orderDetails = new OrderDetailsModel
            {
                Email = CustomerContext.CurrentCustomer.EMail,
                OrderID = _order.OrderID,
                Number = _order.Number,
                Code = _order.Code,
                StatusName = _order.OrderStatus.Hidden ? _order.PreviousStatus : _order.OrderStatus.StatusName,
                OrderItems = items,
                OrderCertificates = _order.OrderCertificates != null && _order.OrderCertificates.Any()
                    ? _order.OrderCertificates.Select(x => new OrderDetailsCertificateModel { Code = x.CertificateCode, Price = x.Sum.FormatPrice(_order.OrderCurrency) }).ToList()
                    : null,
                BillingAddress = shippingInfo,
                ShippingName = _order.OrderCustomer.FirstName + " " + _order.OrderCustomer.LastName,
                ShippingInfo = shippingInfo,
                ArchivedShippingName = _order.ArchivedShippingName,
                //ShippingAddress = _order.OrderPickPoint != null ? _order.OrderPickPoint.PickPointAddress : null,GlorySoft_027
                ShippingAddress = _order.OrderPickPoint != null && !_order.ShippingMethod.ShippingType.Contains("RussianPost")//GlorySoft_027
                    ? _order.OrderPickPoint.PickPointAddress
                    : (_order.ShippingMethod.TypeOfDelivery == EnTypeOfDelivery.SelfDelivery
                        ? _order.ShippingMethod.Description
                        : (shippingInfo.Zip.IsNotEmpty() ? shippingInfo.Zip + ", " : "") + shippingInfo.Street),
                PaymentMethodId = _order.PaymentMethodId,
                PaymentMethodName = _order.PaymentMethodName,
                TotalDiscountPrice = /*GlorySoft_027 _order.*/GetOrderDiscountPrice(),
                TotalDiscountPriceFormatted = /*GlorySoft_027 _order.*/GetOrderDiscountPrice().FormatPrice(_order.OrderCurrency),
                ProductsPrice = GetOrderProductPrice()/*GlorySoft_027 _order.OrderItems.Sum(item => PriceService.SimpleRoundPrice(item.Amount * item.Price, _order.OrderCurrency))*/.FormatPrice(_order.OrderCurrency),
                TotalDiscount = GetOrderProductPrice() != 0 ? (float)Math.Round(GetOrderDiscountPrice() * 100 / GetOrderProductPrice()) : 0/*GlorySoft_027 _order.OrderDiscount*/,
                CertificatePrice = _order.Certificate != null
                                        ? _order.Certificate.Price.FormatPrice(_order.OrderCurrency)
                                        : string.Empty,
                TotalPrice = _order.Sum.FormatPrice(_order.OrderCurrency),
                ShippingPrice = _order.ShippingCost.FormatPrice(_order.OrderCurrency),
                PaymentPrice = _order.PaymentCost != 0 ?
                                  (_order.PaymentCost > 0 ? "+ " : string.Empty) + _order.PaymentCost.FormatPrice(_order.OrderCurrency)
                                : string.Empty,
                PaymentPriceText = _order.PaymentCost != 0
                                        ? LocalizationService.GetResource("Checkout.PaymentCost")
                                        : LocalizationService.GetResource("Checkout.PaymentDiscount"),
                CustomerComment = _order.CustomerComment,
                Payments = payments,
                PaymentDetails = _order.PaymentDetails,
                Canceled = _order.OrderStatus.IsCanceled,
                Payed = _order.Payed,
                Bonus = _order.BonusCost != 0 ? _order.BonusCost.FormatPrice(_order.OrderCurrency) : "",
                TaxesNames = taxes.Select(tax => tax.Name).AggregateString(','),
                TaxesPrice = taxes.Any(x => x.Sum.HasValue) ? taxes.Sum(x => x.Sum).Value.FormatPrice(_order.OrderCurrency) : "-",
                TrackNumber = _order.TrackNumber,
                Coupon = coupon,
                StatusCancelForbidden = _order.OrderStatus.CancelForbidden,
                ChangePaymentForbidden = _order.OrderStatus.ChangePaymentForbidden,
                OrderDate = _order.OrderDate.ToString("dd.MM.yyyy HH:mm"), // Vadim_Dyl_398328878: дата и время оформления для шапки T-27
                BonusCardPurchase = BonusSystem.IsInternal ? PurchaseService.GetByOrderId(_order.OrderID) : null,
                OrderRecipient = OrderService.GetOrderRecipient(_order.OrderID),
                OrderReview = _order.OrderReview,
                HasReview = _order.OrderReview != null && _order.OrderReview.Readonly, // Vadim_Dyl_398328878: отзыв уже оставлен
                DeliveryDateTime = deliveryDate,
                AllowAddOrderReview = SettingsCheckout.AllowAddOrderReview && (_order.Payed || !SettingsCheckout.ReviewOnlyPaidOrder),
                AllowUploadFiles = SettingsCheckout.AllowUploadFiles,
                FilesHelpText = FileHelpers.GetFilesHelpText(AttachmentService.FileTypes[AttachmentType.CustomerOrderFile], "15MB"),
                AllowedFileExtensions = FileHelpers.GetAllowedFileExtensions(AttachmentService.FileTypes[AttachmentType.AdminOrderFile]).AggregateString(","),
                ShowProductArtNo = SettingsCatalog.ShowProductArtNoInOrder,
                CustomerOrderAttachments = 
                    AttachmentService.GetAttachments<CustomerOrderAttachment>(_order.OrderID)
                        .Select(x => new AttachmentModel
                        {
                            Id = x.Id,
                            ObjId = x.ObjId,
                            FileName = x.OriginFileName.IsNullOrEmpty() ? x.FileName : x.OriginFileName
                        }).ToList(),
                ShippingHistory = new GetShippingHistoryAndPointInfoHandler(_order).Get(),

                //GlorySoft_027
                StatusColor = $"#{_order.OrderStatus.Color}",
                Manager = _order.Manager,
                ManagerPhone = _order.Manager != null ? _order.Manager.Customer.Phone : null,
                EmailForFeedback = SettingsMail.EmailForFeedback,
                ChequeUrl = OrderService.GetOrderAdditionalData(_order.OrderID, "ChequeUrl"),
                PaymentMethodIsOnline = _order.PaymentMethod?.ProcessType != null && _order.PaymentMethod?.ProcessType != ProcessType.None
            };

            // Vadim_Dyl_398328878: T-27 — данные шапки и блоков «Заказа подробно» по макету «Модерн».
            var status = _order.OrderStatus;
            var statusName = NormalizeOrderDetailsStatusName(status != null ? status.StatusName : orderDetails.StatusName);
            var isActiveStatus = status != null && !status.IsCanceled && !status.IsCompleted;
            var manager = _order.Manager;

            orderDetails.IsCompleted = status != null && status.IsCompleted;
            orderDetails.IsLegalEntity = _order.OrderCustomer != null && _order.OrderCustomer.CustomerType == CustomerType.LegalEntity;
            orderDetails.IsPaymentBill = _order.PaymentMethod?.PaymentKey == "Bill";
            orderDetails.IsFreeShipping = _order.ShippingCost == 0;
            orderDetails.CustomerPhone = _order.OrderCustomer != null ? _order.OrderCustomer.Phone : null;
            orderDetails.Hash = OrderService.GetBillingLinkHash(_order);
            orderDetails.CanPay = !_order.Payed && isActiveStatus &&
                (statusName == "оформлен" || statusName == "подтвержден" || statusName == "на сборке");
            orderDetails.CanRepeat = ModulesRepository.IsActiveModule("RepeatOrder") &&
                status != null && (status.IsCompleted || status.IsCanceled);
            orderDetails.ShowTrackNumber = status != null && !status.IsCanceled &&
                (statusName == "передан в доставку" || statusName == "готов к выдаче" ||
                 statusName == "получите на складе" || statusName == "исполнен");
            orderDetails.KeepFreeUntilMode = GetOrderDetailsKeepFreeUntilMode(status);
            orderDetails.KeepFreeUntil = isActiveStatus
                ? OrderService.GetOrderAdditionalData(_order.OrderID, "KeepFreeUntil")
                : null;

            if (manager != null)
            {
                var managerCustomer = manager.Customer;
                orderDetails.ManagerName = managerCustomer != null
                    ? StringHelper.AggregateStrings(" ", managerCustomer.LastName, managerCustomer.FirstName, managerCustomer.Patronymic)
                    : manager.FullName;
                orderDetails.ManagerEmail = manager.Email;
                orderDetails.ManagerPosition = manager.Position;
            }

            var pickPoint = _order.OrderPickPoint;
            var isSelfDelivery = _order.ShippingMethod != null &&
                                 _order.ShippingMethod.TypeOfDelivery == EnTypeOfDelivery.SelfDelivery;
            var isPickPoint = (pickPoint != null && pickPoint.PickPointId.IsNotEmpty()) || isSelfDelivery;
            orderDetails.IsPickPoint = isPickPoint;
            if (isPickPoint)
            {
                var pointInfo = orderDetails.ShippingHistory != null ? orderDetails.ShippingHistory.PointInfo : null;
                if (pointInfo != null && pointInfo.Address.IsNotEmpty())
                {
                    orderDetails.PickPointAddress = pointInfo.Address;
                    orderDetails.PickPointNote = pointInfo.Description.IsNotEmpty() ? pointInfo.Description : pointInfo.Name;
                }
                else if (isSelfDelivery && _order.ShippingMethod.Description.IsNotEmpty())
                {
                    SplitPickPointDescription(_order.ShippingMethod.Description, out var address, out var note);
                    orderDetails.PickPointAddress = address;
                    orderDetails.PickPointNote = note;
                }
                else if (pickPoint != null)
                {
                    orderDetails.PickPointAddress = StringHelper.AggregateStrings(", ", shippingInfo.City, pickPoint.PickPointAddress);
                }
            }
            
            var accrueBonusesByOrder = BonusSystem.GetAccrueBonusesByOrder(_order.Number);
            if (accrueBonusesByOrder.IsNotDefault())
                orderDetails.AccrueBonuses = new AccrueBonusesModel
                {
                    Bonuses = accrueBonusesByOrder.AccrueBonuses,
                    IsAccrued = accrueBonusesByOrder.IsAccrued
                };

            //GlorySoft_027
            // Vadim_Dyl_398266929: нативный TrackingUrl метода из админки, иначе российский сервис по ArchivedShippingName
            orderDetails.TrackingUrl = OrderTrackingUrlBuilder.Build(
                _order.ArchivedShippingName,
                orderDetails.TrackNumber,
                _order.ShippingMethod?.TrackingUrl);
            if (_order.OrderStatusId == OrderStatusService.DefaultOrderStatus)
                orderDetails.AdminComment = LocalizationService.GetResource("MyAccount.OrderDetails.AdminComment.DefaultOrderStatus");

            return orderDetails;
        }

        private float GetOrderDiscountPrice()//GlorySoft_027
        {
            return _order.OrderItems.Sum(item => PriceService.SimpleRoundPrice(item.Amount * ((item.BasePrice ?? item.Price) - item.Price), _order.OrderCurrency));
        }

        private float GetOrderProductPrice()//GlorySoft_027
        {
            return _order.OrderItems.Sum(item => PriceService.SimpleRoundPrice(item.Amount * (item.BasePrice ?? item.Price), _order.OrderCurrency));
        }

        // Vadim_Dyl_398328878: T-27 — правила шапки «Заказа подробно» (сроки, трек, повтор) как в T-26.
        private static string NormalizeOrderDetailsStatusName(string statusName)
        {
            return (statusName ?? string.Empty).Trim().ToLowerInvariant().Replace('ё', 'е');
        }

        private static string GetOrderDetailsKeepFreeUntilMode(OrderStatus status)
        {
            if (status == null || status.IsCompleted || status.IsCanceled)
                return null;

            var statusName = NormalizeOrderDetailsStatusName(status.StatusName);
            if (statusName == "подтвержден" || statusName == "на сборке")
                return "reserve";

            if (statusName == "готов к выдаче" || statusName == "получите на складе")
                return "storage";

            return null;
        }

        private static void SplitPickPointDescription(string description, out string address, out string note)
        {
            address = description;
            note = null;
            if (description.IsNullOrEmpty())
                return;

            var open = description.IndexOf('(');
            if (open <= 0)
                return;

            address = description.Substring(0, open).Trim();
            note = description.Substring(open + 1).Trim().TrimEnd(')').Trim();
        }

    }
}