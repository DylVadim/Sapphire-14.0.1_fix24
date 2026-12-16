using System;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Text;
using AdvantShop.Core.Modules;
using AdvantShop.Diagnostics;
using AdvantShop.Module.RepeatOrder.Models;
using Newtonsoft.Json;

namespace AdvantShop.Module.RepeatOrder.Service
{
    public class RepeatOrderService
    {
        public static bool CreateTables()
        {
            var created = true;


            return created;
        }

        public static bool Install()
        {
            return RepeatOrderSettings.SetDefaultSettings() && Update();
        }

        public static bool UnInstall()
        {
            return RepeatOrderSettings.RemoveSettings();
        }

        public static bool Update()
        {
            if (string.IsNullOrWhiteSpace(RepeatOrderSettings.CrmPromoUrl))
                RepeatOrderSettings.CrmPromoUrl = "http://crm.promo-z.ru";
            
            return true;
        }

        #region other functions


        #endregion


        #region Banners Promo
        public static BannersSettingsModel GetPromoContentBannersData()
        {
            try
            {
                var url = $"{RepeatOrderSettings.CrmPromoUrl}/PromoContentClient/GetBannersData";

                using (var webClient = new WebClient())
                {
                    webClient.Encoding = Encoding.UTF8;

                    var response = webClient.DownloadString(url);
                    return JsonConvert.DeserializeObject<BannersSettingsModel>(response);
                }
            }
            catch (Exception ex)
            {
                Debug.Log.Error(ex);
                return null;
            }
        }

        #endregion
    }
}
