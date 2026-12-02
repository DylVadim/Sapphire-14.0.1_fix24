using System.Collections.Generic;
using System.Linq;
using AdvantShop.Catalog;
using AdvantShop.Core.Common.Extensions;
using AdvantShop.Core.Services.Catalog.Warehouses;
using AdvantShop.Core.UrlRewriter;
using AdvantShop.Helpers;
using AdvantShop.Models.ProductDetails;
using AdvantShop.Repository;
using AdvantShop.Web.Infrastructure.Handlers;

namespace AdvantShop.Handlers.ProductDetails
{
    public class GetOfferStocks : ICommandHandler<OfferStocksModel>
    {
        private readonly int _offerId;
        private readonly int? _cityId;

        public bool ShowOnlyAvalible { get; set; }

        public GetOfferStocks(int offerId, int? cityId = null)
        {
            _offerId = offerId;
            _cityId = cityId;
        }

        public OfferStocksModel Execute()
        {
            var offer = OfferService.GetOffer(_offerId);
            if (offer is null) 
                return null;

            var model = new OfferStocksModel()
            {
                Stocks = new List<WarehouseStockModel>()
            };
            
            var warehouses = WarehouseService.GetList(enabled: true);
            var offerStocks = WarehouseStocksService.GetOfferStocks(offer.OfferId);

            foreach (var warehouse in warehouses)
            {
                // Vadim_Dyl_381073705: точки «только в шапке» (например, Беларусь)
                // не показываем во вкладке «Наличие».
                if (warehouse.ShowIn == WarehouseShowIn.TopPanelOnly)
                    continue;

                if (_cityId.HasValue && warehouse.CityId != _cityId)
                    continue;
                var offerStock = offerStocks.FirstOrDefault(offerStockItem => offerStockItem.WarehouseId == warehouse.Id);
                
                if (ShowOnlyAvalible
                    && (offerStock?.Quantity ?? 0f) <= 0f)
                    continue;

                var quantity = offerStock?.Quantity ?? 0f;

                var url = UrlService.GetUrl();
                
                model.Stocks.Add(new WarehouseStockModel()
                {
                    Name = warehouse.Name,
                    Type = warehouse.TypeId.HasValue
                        ? TypeWarehouseService.Get(warehouse.TypeId.Value)?.Name
                        : null,
                    Address = StringHelper.AggregateStrings(", ", 
                        warehouse.CityId.HasValue 
                            ? CityService.GetCity(warehouse.CityId.Value)?.Name
                            : null, 
                        warehouse.Address),
                    AddressComment = warehouse.AddressComment,
                    Latitude = warehouse.Latitude,
                    Longitude = warehouse.Longitude,
                    TimeOfWorkList =  
                        TimeOfWorkService.GetWarehouseTimeOfWork(warehouse.Id)
                                         .Select(TimeOfWorkService.FormatTimeOfWork)
                                         .ToArray(),
                    // Vadim_Dyl_381073705: в блоке «Наличие» показываем только «Есть»/«Нет»,
                    // без количества в штуках (StockLabelService и Unit не используются).
                    Stock = quantity > 0f ? "Есть" : "Нет",
                    StockColor = quantity > 0f ? "43a047" : "e53935",
                    Unit = null,
                    Url = url + UrlService.GetLink(ParamType.Warehouse, warehouse.UrlPath),
                });
            }

            return model;
        }
    }
}