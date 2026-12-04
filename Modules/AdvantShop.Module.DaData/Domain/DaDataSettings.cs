using System;
using System.Linq;
using AdvantShop.Core.Modules;
using AdvantShop.Trial;

namespace AdvantShop.Module.DaData.Domain
{
    public class DaDataSettings
    {
        public static string ApiKey
        {
            get
            {
                var apiKey = ModuleSettingsProvider.GetSettingValue<string>("ApiKey", DaData.ModuleId);
                return TrialService.IsTrialEnabled && string.IsNullOrWhiteSpace(apiKey)
                    ? AdvantshopApiKey
                    : apiKey;
            }
        }

        public static string ViewApiKey
        {
            get => ModuleSettingsProvider.GetSettingValue<string>("ApiKey", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("ApiKey", value, DaData.ModuleId);
        }

        public static string SecretKey
        {
            get
            {
                var secretKey = ModuleSettingsProvider.GetSettingValue<string>("SecretKey", DaData.ModuleId);
                return TrialService.IsTrialEnabled && string.IsNullOrWhiteSpace(secretKey)
                    ? AdvantshopSecretKey
                    : secretKey;
            }
        }

        public static string ViewSecretKey
        {
            get => ModuleSettingsProvider.GetSettingValue<string>("SecretKey", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("SecretKey", value, DaData.ModuleId);
        }

        public static bool GetZoneByIP
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("GetZoneByIP", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("GetZoneByIP", value, DaData.ModuleId);
        }

        public static bool SuggestAddressInClient
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("SuggestAddressInClient", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("SuggestAddressInClient", value, DaData.ModuleId);
        }

        public static bool SuggestAddressInAdmin
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("SuggestAddressInAdmin", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("SuggestAddressInAdmin", value, DaData.ModuleId);
        }

        public static bool SuggestFullNameInClient
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("SuggestFullNameInClient", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("SuggestFullNameInClient", value, DaData.ModuleId);
        }

        public static int GenderCustomerFieldId
        {
            get => ModuleSettingsProvider.GetSettingValue<int>("GenderCustomerFieldId", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("GenderCustomerFieldId", value, DaData.ModuleId);
        }

        public static string MaleCustomerFieldValue
        {
            get => ModuleSettingsProvider.GetSettingValue<string>("MaleCustomerFieldValue", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("MaleCustomerFieldValue", value, DaData.ModuleId);
        }

        public static string FemaleCustomerFieldValue
        {
            get => ModuleSettingsProvider.GetSettingValue<string>("FemaleCustomerFieldValue", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("FemaleCustomerFieldValue", value, DaData.ModuleId);
        }

        public static int PassportIssuedByCustomerFieldId
        {
            get => ModuleSettingsProvider.GetSettingValue<int>("PassportIssuedByCustomerFieldId", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("PassportIssuedByCustomerFieldId", value, DaData.ModuleId);
        }

        public static bool Geocoder
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("Geocoder", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("Geocoder", value, DaData.ModuleId);
        }
        
        public static string[] CountryCodesOfSuggest
        {
            get => ModuleSettingsProvider.GetSettingValue<string>("CountryCodesOfSuggest", DaData.ModuleId)
                                        ?.Split(new string[] { ";" }, StringSplitOptions.RemoveEmptyEntries).ToArray() ?? Array.Empty<string>();
            set => ModuleSettingsProvider.SetSettingValue("CountryCodesOfSuggest", string.Join(";", value ?? Array.Empty<string>()), DaData.ModuleId);
        }

        public static bool UseCleanAddressForContact
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("UseCleanAddressForContact", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("UseCleanAddressForContact", value, DaData.ModuleId);
        }

        private static string AdvantshopApiKey =>
            ModuleSettingsProvider.GetSettingValue<string>("AdvantshopApiKey", DaData.ModuleId);

        private static string AdvantshopSecretKey =>
            ModuleSettingsProvider.GetSettingValue<string>("AdvantshopSecretKey", DaData.ModuleId);
        
        public static bool EnableLog
        {
            get => ModuleSettingsProvider.GetSettingValue<bool>("EnableLog", DaData.ModuleId);
            set => ModuleSettingsProvider.SetSettingValue("EnableLog", value, DaData.ModuleId);
        }
    }
}
