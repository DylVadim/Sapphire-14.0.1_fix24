namespace AdvantShop.Module.DaData.Models.Settings
{
    public class SettingsModel
    {
        public string ApiKey { get; set; }
        public string SecretKey { get; set; }

        public bool GetZoneByIP { get; set; }
        public bool SuggestAddressInClient { get; set; }
        public bool SuggestAddressInAdmin { get; set; }
        public bool SuggestFullNameInClient { get; set; }

        public int GenderCustomerFieldId { get; set; }
        public string MaleCustomerFieldValue { get; set; }
        public string FemaleCustomerFieldValue { get; set; }

        public int PassportIssuedByCustomerFieldId { get; set; }

        public string Version { get; set; }
        public bool Geocoder { get; set; }
        public bool UseCleanAddressForContact { get; set; }
        public string[] CountryCodesOfSuggest { get; set; }
    }
}
