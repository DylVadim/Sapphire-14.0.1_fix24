using System;
using System.Collections.Generic;
using AdvantShop.Catalog;
using AdvantShop.CMS;
using AdvantShop.Configuration;
using AdvantShop.Core.Services.Catalog;
using AdvantShop.Core.Services.Landing.Forms;

namespace AdvantShop.ViewModel.ProductDetails
{
    public class ProductDetailsViewModel : BaseProductViewModel
    {
        public ProductDetailsViewModel()
        {
            FinalDiscount = new Discount();
            ShowWishlist = SettingsDesign.WishListVisibility;
            ShowTabsInProductQuickView = SettingsCatalog.ShowTabsInProductQuickView;
            ShowRelatedProductInProductQuickView = SettingsCatalog.ShowRelatedProductInProductQuickView;
            ShowShippingsInProductQuickView = SettingsCatalog.ShowShippingsInProductQuickView;
        }

        public Product Product { get; set; }

        public Offer Offer { get; set; } 

        public List<BreadCrumbs> BreadCrumbs { get; set; }

        public bool IsAdmin { get; set; }
        
        public string Availble { get; set; }

        public bool IsAvailable { get; set; }

        // Vadim_Dyl_394482551: реальное наличие на складе (без подмены «под заказ»)
        public bool IsReallyAvailable { get; set; }

        // Vadim_Dyl_394482551: товар только под заказ (нет остатка или нет цены)
        public bool IsPreOrderOnly { get; set; }

        // Vadim_Dyl_394482551: цена по запросу (нулевая цена в каталоге)
        public bool IsPriceOnRequest { get; set; }

        public bool IsAvailableForPurchase { get; set; }
        public bool IsAvailableForPurchaseOnCredit { get; set; }
        public bool IsAvailableForPurchaseOnBuyOneClick { get; set; }

        public string Shippings { get; set; }

        public int FirstPaymentId { get; set; }

        public float FirstPayment { get; set; }

        public string FirstPaymentPrice { get; set; }

        public float FirstPaymentMinPrice { get; set; }
        public float? FirstPaymentMaxPrice { get; set; }
        public string CreditButtonText { get; set; }
        public float MinimumOrderPrice { get; set; }

        public bool ShowAddButton { get; set; }

        public bool ShowPreOrderButton { get; set; }

        public bool ShowCreditButton { get; set; }

        public bool ShowBuyOneClick { get; set; }
        public bool ShowMarketplaceButton { get; set; }
        public SettingsDesign.eCartAddTypeButton CartAddTypeButton { get; set; }

        public float FinalPrice { get; set; }

        public Discount FinalDiscount { get; set; }

        public string PreparedPrice { get; set; }

        public string BonusPrice { get; set; }
        
        public bool AllowReviews { get; set; }
        public string ReviewsCount { get; set; }
        public int ReviewsCountInt { get; set; }
        public int AllReviewsCountInt { get; set; }
        public bool AllowAddReviews { get; set; }
        public bool UseStandartReviews { get; set; }

        public List<PropertyValue> ProductProperties { get; set; }

        public List<PropertyValue> BriefProperties { get; set; }

        public bool RatingReadOnly { get; set; }

        public SettingsDesign.eShowShippingsInDetails ShowShippingsMethods { get; set; }

        public bool RenderShippings { get; set; }
        
        public bool ShowBriefDescription { get; set; }

        public bool ShowDescription { get; set; }

        public bool HasCustomOptions { get; set; }

        public List<GiftModel> Gifts { get; set; }

        public List<MicrodataOffer> MicrodataOffers { get; set; }

        public MicrodataAggregateOffer MicrodataAggregateOffer { get; set; }

        public int? ColorId { get; set; }

        public int? SizeId { get; set; }

        public string PreOrderButtonText { get; set; }

        public bool AllowBuyOutOfStockProducts { get; set; }

        public bool HidePrice { get; set; }

        public string TextInsteadOfPrice { get; set; }
        public int? LandingId { get; set; }
        public bool HideShipping { get; set; }
        public bool? ShowLeadButton { get; set; }
        public int? BlockId { get; set; }
        public bool? ShowVideo { get; set; }

        public string ReturnUrl { get; set; }
        public bool UseHistoryApiForBack { get; set; }
        public LpButton LpButton { get; set; }

        public bool ShowButton2 { get; set; }
        public LpButton LpButton2 { get; set; }
        public string DescriptionMode { get; set; }
        public bool ProductDetails { get; set; }
        
        public float MinAmount { get; set; }

        public string AmountPriceString { get; set; }

        [Obsolete]
        public bool ShowAvailableLable { get; set; }
        
        public bool LpShowPrice { get; set; }
        public bool ShowAvaliableLabelInProduct { get; set; }
        public bool ShowNotAvaliableLabelInProduct { get; set; }

        public bool AllowProductTabs { get; set; }
        public List<ProductTabsLink> ProductTabsLinks { get; set; }

        public SizeChartViewModel SizeChart { get; set; }

        private float? _weight;
        private string _weightUnits;

        public float Weight
        {
            get
            {
                if (_weight != null) return _weight.Value;
                
                (_weight, _weightUnits) = Offer.GetWeightAndUnits();
                return _weight ?? 0;
            }
        }
        
        public string WeightFormatted => Weight.ToString("0.###");

        public string WeightUnits
        {
            get
            {
                if (_weightUnits != null) return _weightUnits;
                
                (_weight, _weightUnits) = Offer.GetWeightAndUnits();
                return _weightUnits;
            }
        }

        public bool ProductPageAsQuickView => SettingsDesign.OnePageCatalog || SettingsCatalog.QuickViewAsProductPage;

        public bool? IsQuickView { get; set; }
        
        public bool ShowTabsInProductQuickView { get; set; }
        
        public bool ShowRelatedProductInProductQuickView { get; set; }
        
        public bool ShowShippingsInProductQuickView { get; set; }
        
        public bool ShowWishlist { get; set; }
    }

    public class MicrodataOffer
    {
        public string Name { get; set; }
        public string Price { get; set; }
        public bool Available { get; set; }
        public int? ColorId { get; set; }
        public int? SizeId { get; set; }
        public string Currency { get; set; }
    }

    public class MicrodataAggregateOffer
    {
        public string HighPrice { get; set; }
        public string LowPrice { get; set; }
        public string Currency { get; set; }
    }

    public class ProductTabsLink
    {
        public string Title { get; set; }
        public string TabId { get; set; }
    }
}