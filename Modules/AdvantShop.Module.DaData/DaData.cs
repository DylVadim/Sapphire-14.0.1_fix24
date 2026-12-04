using System;
using System.Collections.Generic;
using System.Globalization;
using AdvantShop.Core.Modules;
using AdvantShop.Core.Modules.Interfaces;
using AdvantShop.Core.UrlRewriter;
using AdvantShop.Customers;
using AdvantShop.Module.DaData.Domain;
using AdvantShop.Module.DaData.Services;
using AdvantShop.Repository;

namespace AdvantShop.Module.DaData
{
    public class DaData : IModule, IAdminModuleSettings, ISuggestions, ICustomerChange, IContactChange, IGeoIp, IGeocoder
    {
        #region Module methods

        public static string ModuleId
        {
            get { return "DaData"; }
        }

        public string ModuleStringId
        {
            get { return ModuleId; }
        }

        public string ModuleName
        {
            get
            {
                switch (CultureInfo.CurrentCulture.TwoLetterISOLanguageName)
                {
                    case "ru":
                        return "DaData";

                    case "en":
                        return "DaData";

                    default:
                        return "DaData";
                }
            }
        }

        public bool CheckAlive()
        {
            return ModulesRepository.IsInstallModule(ModuleId);
        }

        public bool InstallModule()
        {
            DaDataSettings.GetZoneByIP = true;
            DaDataSettings.SuggestAddressInClient = true;
            DaDataSettings.SuggestAddressInAdmin = true;
            DaDataSettings.Geocoder = true;
            return true;
        }

        public bool UninstallModule()
        {
            return true;
        }

        public bool UpdateModule()
        {
            if (!ModuleSettingsProvider.IsSqlSettingExist("GetZoneByIP", ModuleId))
                DaDataSettings.GetZoneByIP = true;

            return true;
        }

        #endregion

        #region IAdminModuleSettings

        public bool IsMobileAdminReady => true;

        public List<ModuleSettingTab> AdminSettings
        {
            get
            {
                return new List<ModuleSettingTab>()
                {
                    new ModuleSettingTab()
                    {
                        Title = "Настройки",
                        Controller = "DaDataSettings",
                        Action = "Settings",
                        IsAdaptive = true,
                    }
                };
            }
        }

        #endregion

        #region ISuggestions

        public bool SuggestAddressInAdmin
        {
            get { return DaDataSettings.SuggestAddressInAdmin; }
        }

        public bool SuggestAddressInClient
        {
            get { return DaDataSettings.SuggestAddressInClient; }
        }

        public bool SuggestFullNameInClient
        {
            get { return DaDataSettings.SuggestFullNameInClient; }
        }

        public string SuggestAddressUrl
        {
            get { return UrlService.GetUrl("module/dadata/getAddressSuggestions"); }
        }

        public string SuggestFullNameUrl
        {
            get { return UrlService.GetUrl("module/dadata/getFullnameSuggestions"); }
        }
        public string SuggestCompanyNameUrl
        {
            get { return UrlService.GetUrl("module/dadata/getCompanyNameSuggestions"); }
        }
        public string SuggestBankNameUrl
        {
            get { return UrlService.GetUrl("module/dadata/getBankNameSuggestions"); }
        }

        public void ProcessCheckoutAddress(CheckoutAddressQueryModel address)
        {
            if (!DaDataSettings.SuggestAddressInClient)
                return;
            DaDataService.ProcessCheckoutAddress(address);
        }

        public void ProcessAddress(SuggestAddressQueryModel model, bool inAdminPart)
        {
            if ((inAdminPart && !DaDataSettings.SuggestAddressInAdmin) || (!inAdminPart && !DaDataSettings.SuggestAddressInClient))
                return;
            DaDataService.ProcessAddress(model);
        }

        public void GetSuggestionsHtmlAttributes(int customerFieldId, Dictionary<string, object> htmlAttributes, CustomerFieldAssignment fieldAssignment, string onSelectFunc)
        {
            DaDataService.GetSuggestionsHtmlAttributes(customerFieldId, htmlAttributes, fieldAssignment, onSelectFunc);
        }

        #endregion

        #region ICustomerChange

        public void Add(Customer customer)
        {
            DaDataService.SetCustomerGender(customer, false);
        }

        public void Update(Customer customer) { }

        public void Delete(Guid customerId) { }

        #endregion

        #region Implementation of IContactChange

        void IContactChange.Add(CustomerContact contact)
        {
            if (DaDataSettings.UseCleanAddressForContact)
                DaDataService.CleanContact(contact);
            else
                DaDataService.SetContactDadataSuggest(contact);
        }

        void IContactChange.Update(CustomerContact contact)
        {
            if (DaDataSettings.UseCleanAddressForContact)
                DaDataService.CleanContact(contact);
            else
                DaDataService.SetContactDadataSuggest(contact);
        }

        void IContactChange.Delete(Guid contactId)
        {
            //
        }

        #endregion
        
        #region IGeoIp

        public IpZone GetIpZone(string ip)
        {
            if (!DaDataSettings.GetZoneByIP)
                return null;
            return DaDataService.GetIpZone(ip);
        }

        public List<IpZone> GetIpZonesAutocomplete(string q, bool inAdminPart)
        {
            if ((inAdminPart && !DaDataSettings.SuggestAddressInAdmin) || (!inAdminPart && !DaDataSettings.SuggestAddressInClient))
                return null;
            return DaDataService.GetIpZonesAutocomplete(q);
        }

        public void OnSetZone(IpZone zone)
        {
            if (!DaDataSettings.SuggestAddressInClient)
                return;
            DaDataService.SetZoneZip(zone);
        }

        #endregion

        #region IGeocoder

        public GeocoderMetaData Geocode(string address)
        {
            if (!DaDataSettings.Geocoder)
                return default;
            
            return DaDataService.Geocode(address);
        }

        public ReverseGeocoderData ReverseGeocode(Point point)
        {
            if (!DaDataSettings.Geocoder)
                return default;
            
            return DaDataService.ReverseGeocode(point);
        }

        #endregion IGeocoder
    }
}