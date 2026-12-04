using System.Collections.Generic;
using System.Linq;
using AdvantShop.Core.Common.Extensions;
using AdvantShop.Helpers;
using Dadata.Model;

namespace AdvantShop.Module.DaData.Services.Suggestions
{
    public static class SuggestModelExtensions
    {
        public static string RegionFullName(this Address data)
        {
            if (data == null || data.region.IsNullOrEmpty())
                return string.Empty;
            if (data.region_with_type.IsNotEmpty() && data.region_with_type.Contains("Чувашия")) // Чувашия приходит в region_type
                return "Чувашская Республика";
            switch (data.region_type_full)
            {
                case "город":
                    return data.region;
                case "автономный округ":
                    if (data.region.Contains("Ханты-Мансийский"))
                        return "Ханты-Мансийский АО - Югра"; // region: Ханты-Мансийский Автономный округ - Югра
                    return string.Format("{0} {1}", data.region, data.region_type);
                case "автономная область":
                    return string.Format("{0} АО", data.region); // region: Еврейская, region_type_full: Аобл
                case "республика":
                    if (data.region.Contains("Якутия")) // region: Саха /Якутия/
                        return "Республика Саха (Якутия)";
                    if (data.region.Contains("Чувашия")) // region: Чувашская Республика - Чувашия
                        return "Чувашская Республика";
                    if (data.region == "Крым")
                        return "Республика Крым";
                    return data.region.EndsWith("ская")
                        ? string.Format("{0} {1}", data.region, data.region_type_full)
                        : string.Format("{0} {1}", data.region_type_full, data.region);
                case "область":
                    if (data.region.Contains("Кузбасс")) // region: Кемеровская область - Кузбасс
                        return "Кемеровская область";
                    return string.Format("{0} {1}", data.region, data.region_type_full);
                default:
                    return string.Format("{0} {1}", data.region, data.region_type_full);
            }
        }

        public static string GetArea(this Address data, bool withAreaType = false)
        {
            return data.city.IsNotEmpty() && data.settlement.IsNotEmpty()
                ? data.city
                : data.area.IsNotEmpty()
                    ? StringHelper.AggregateStrings(" ", data.area, withAreaType ? data.area_type_full : null)
                    : "";
        }

        public static string GetCitySettlement(this Address data, bool withSettlementType = false)
        {
            return data.settlement.IsNullOrEmpty() 
                ? data.city 
                : (data.settlement.IsNotEmpty() && withSettlementType ? data.settlement_type + " " : string.Empty) + data.settlement;
        }

        //public static string GetUniqueCitySettlement(this Address data, IList<Suggestion<Address>> suggestions)
        //{
        //    bool hasSameNames = suggestions.Count(s => s.data.region == data.region && s.data.city == data.city && s.data.settlement == data.settlement) > 1;
        //    return data.GetCitySettlement(hasSameNames && data.area.IsNullOrEmpty()) +
        //        (hasSameNames && data.area.IsNotEmpty() ? string.Format(", {0} {1}", data.area, data.area_type_full) : string.Empty);
        //}
    }
}
