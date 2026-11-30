namespace AdvantShop.ViewModel.Common
{
    /// <summary>
    /// Vadim_Dyl_381073705: точка продаж для блока «Магазины» в шапке.
    /// Источник данных — Catalog.Warehouse (админка «Настройки → Склады»), витрина /shops.
    /// </summary>
    public sealed class StorePointViewModel
    {
        public string Name { get; set; }

        public string Address { get; set; }

        public string Phone { get; set; }

        public string PhoneHref { get; set; }

        public string UrlPath { get; set; }
    }
}
