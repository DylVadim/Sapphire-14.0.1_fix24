using AdvantShop.Core.Modules;

namespace AdvantShop.Module.RepeatOrder.Service
{
    public class RepeatOrderSettings
    {
        public static readonly int Version = 0; //версия для скриптов

        public static string ModuleID = RepeatOrder.ModuleStringId;

        public static string PromoHelpEmail
        {
            get { return ModuleSettingsProvider.GetSettingValue<string>("PromoHelpEmail", ModuleID); }
            set { ModuleSettingsProvider.SetSettingValue("PromoHelpEmail", value, ModuleID); }
        }

        public static bool SetDefaultSettings()
        {
            PromoHelpEmail = "help@promo-z.ru";
            return true;
        }

        public static bool RemoveSettings()
        {
            return true;
        }
        
        public static string CrmPromoUrl
        {
            get { return ModuleSettingsProvider.GetSettingValue<string>("CrmPromoUrl", ModuleID)?.TrimEnd('/'); }
            set { ModuleSettingsProvider.SetSettingValue("CrmPromoUrl", value, ModuleID); }
        }
    }
}
