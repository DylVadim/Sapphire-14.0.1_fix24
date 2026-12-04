using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using AdvantShop.Core.Caching;
using AdvantShop.Core.Common.Extensions;
using AdvantShop.Core.Modules.Interfaces;
using AdvantShop.Core.Services.ChangeHistories;
using AdvantShop.Core.UrlRewriter;
using AdvantShop.Customers;
using AdvantShop.Diagnostics;
using AdvantShop.Helpers;
using AdvantShop.Module.DaData.Domain;
using AdvantShop.Module.DaData.Models;
using AdvantShop.Module.DaData.Services.Suggestions;
using AdvantShop.Repository;
using Dadata;
using Dadata.Model;
using Newtonsoft.Json;

namespace AdvantShop.Module.DaData.Services
{
    public class DaDataService
    {
        private static ConcurrentDictionary<string, object> _locks = new ConcurrentDictionary<string, object>();
        
        private static T Get<T>(Func<T> func) where T : class
        {
            if (DaDataSettings.ApiKey.IsNullOrEmpty())
                return null;
            try
            {
                if (DaDataSettings.EnableLog)
                {
                    var context = System.Web.HttpContext.Current;
                    if (context != null)
                    {
                        var url = context.Request.Url.ToString();
                        var ip =  context.Request.UserHostAddress;
                        
                        Debug.Log.Warn($"dadata call {func.Method} {url} {ip}");
                    }
                    else
                    {
                        Debug.Log.Warn($"dadata call {func.Method}");
                    }
                }
                
                return func();
            }
            catch (WebException ex)
            {
                if (ex.Status == WebExceptionStatus.ProtocolError)
                {
                    var response = ex.Response as HttpWebResponse;
                    if (response != null && response.StatusCode == HttpStatusCode.Forbidden)
                    {
                        Debug.Log.Warn("DaData: check ApiKey", ex);
                        return null;
                    }
                }
                Debug.Log.Error("DaData. " + ex.Message, ex);
            }
            catch (Exception ex)
            {
                Debug.Log.Error("DaData. " + ex.Message, ex);
            }
            return null;
        }

        #region Gender

        public static bool SetCustomerGender(Customer customer, bool rewrite)
        {
            if (customer == null || DaDataSettings.GenderCustomerFieldId == 0 || string.IsNullOrEmpty(DaDataSettings.MaleCustomerFieldValue) || string.IsNullOrEmpty(DaDataSettings.FemaleCustomerFieldValue))
                return false;
            if (!rewrite && CustomerFieldService.IsCustomerFieldDefined(customer.Id, DaDataSettings.GenderCustomerFieldId))
                return false;

            customer.FirstName = ValidationHelper.DeleteSigns(customer.FirstName).Trim();
            customer.LastName = ValidationHelper.DeleteSigns(customer.LastName).Trim();
            customer.Patronymic = ValidationHelper.DeleteSigns(customer.Patronymic).Trim();

            var fullName = customer.GetFullName();
            if (string.IsNullOrEmpty(fullName))
                return false;

            var client = new SuggestClient(DaDataSettings.ApiKey);
            var result = Get(() => client.SuggestName(fullName));
            if (result != null && result.suggestions != null && result.suggestions.Count > 0 && !string.IsNullOrEmpty(result.suggestions[0].data.gender))
            {
                switch (result.suggestions[0].data.gender)
                {
                    case "MALE":
                        CustomerFieldService.AddUpdateMap(customer.Id, DaDataSettings.GenderCustomerFieldId, DaDataSettings.MaleCustomerFieldValue);
                        return true;
                    case "FEMALE":
                        CustomerFieldService.AddUpdateMap(customer.Id, DaDataSettings.GenderCustomerFieldId, DaDataSettings.FemaleCustomerFieldValue);
                        return true;
                }
            }
            return false;
        }

        #endregion

        #region Location

        public static IpZone GetIpZone(string ip)
        {
            IpZone ipZone = null;

            var lockObj = _locks.GetOrAdd(ip, key => new object());
            lock (lockObj)
            {
                ipZone = CacheManager.Get($"DadataGetIpZone_{ip}", 20, () => GetIpZoneByIp(ip));
            }
            
            if (_locks.Count > 1000)
                _locks.Clear();
            
            return ipZone;
        }

        private static IpZone GetIpZoneByIp(string ip)
        {
            var client = new IplocateClient(DaDataSettings.ApiKey);
            var result = Get(() => client.Iplocate(ip));

            if (result == null || result.location == null || result.location.data == null)
                return null;

            var addressData = result.location.data;
            City city = null;
            Region region = null;
            Repository.Country country = null;

            if (addressData.country_iso_code.IsNullOrEmpty() ||
                (country = CountryService.GetCountryByIso2(addressData.country_iso_code)) == null)
                return null;

            var zone = new IpZone
            {
                City = addressData.GetCitySettlement(),
                District = addressData.GetArea(),
                Region = addressData.RegionFullName(),
                CountryName = addressData.country.DefaultOrEmpty(),
                Zip = addressData.postal_code.DefaultOrEmpty()
            };

            if (zone.City.IsNotEmpty())
            {
                var cities = !string.IsNullOrEmpty(addressData.city)
                    ? CityService.GetCitiesByName(addressData.city)
                    : new List<City>();

                city = cities.FirstOrDefault();

                if (addressData.region.IsNotEmpty() && city != null)
                {
                    foreach (var item in cities)
                    {
                        region = RegionService.GetRegion(city.RegionId);
                        if (region != null && region.Name.Contains(addressData.region))
                        {
                            city = item;
                            break;
                        }
                    }
                }

                if (region == null && city != null)
                    region = RegionService.GetRegion(city.RegionId);
            }
            else if (addressData.region.IsNotEmpty())
            {
                // dadata возвращает отдельно название и тип региона, в addressData.region - только название
                region = RegionService.GetRegions(country.CountryId).FirstOrDefault(x => x.Name.Contains(addressData.region));
            }

            if (city != null && !CityService.IsCityInCountry(city.CityId, country.CountryId) && region != null)
                country = CountryService.GetCountry(region.CountryId);

            if (country != null)
            {
                zone.CountryId = country.CountryId;
                zone.CountryName = country.Name;
                zone.DialCode = country.DialCode;
            }

            if (region != null)
            {
                zone.RegionId = region.RegionId;
                zone.Region = region.Name;
            }

            if (city != null)
            {
                zone.City = city.Name;
                zone.CityId = city.CityId;
                if (zone.Zip.IsNullOrEmpty())
                    zone.Zip = city.Zip;
            }

            return zone;
        }

        public static List<IpZone> GetIpZonesAutocomplete(string q)
        {
            var client = new SuggestClient(DaDataSettings.ApiKey);
            var result = Get(() => client.SuggestAddress(new SuggestAddressRequest(q)
            {
                locations = GetLocationsOfSuggest(), 
                from_bound = new AddressBound("city"),
                to_bound = new AddressBound("settlement")
            }));
            if (result == null || result.suggestions == null)
                return null;

            var countries = CountryService.GetAllCountries(); // GetAllCountries - cached
            Repository.Country country = null;

            return result.suggestions
                .Where(x => x.data.city.IsNotEmpty() || x.data.settlement.IsNotEmpty())
                .Select(x => new IpZone
            {
                CountryName = x.data.country.DefaultOrEmpty(),
                CountryId = country != null && country.Name == x.data.country 
                    ? country.CountryId
                    : (country = countries.FirstOrDefault(c => c.Name == x.data.country)) != null ? country.CountryId : 0,
                Region = x.data.RegionFullName(),
                District = x.data.GetArea(),
                City = x.data.GetCitySettlement(),
                Zip = x.data.postal_code.DefaultOrEmpty()
            }).ToList();
        }

        public static void SetZoneZip(IpZone zone)
        {
            var data = GetAddressData(zone.CountryName, zone.Region, zone.District, zone.City);
            if (data != null && data.postal_code.IsNotEmpty())
                zone.Zip = data.postal_code;
        }

        private static Address GetAddressData(string country, string region, string district, string city, string street = null, string house = null)
        {
            if (country != null) // если Россия, то не нужно указывать страну, если нет, то не нужно указывать область
            {
                if (country.Equals("Россия", StringComparison.OrdinalIgnoreCase))
                    country = null;
                else
                    region = null;
            }

            var data = new List<string> { country, region, district, city, street, house }.Where(x => x.IsNotEmpty()).ToList();
            if (data.Count == 0)
                return null;

            var query = string.Join(" ", data);
            var cacheKey = "DadataAddressData_" + query;
            
            var result = CacheManager.Get(cacheKey, () =>
            {
                var client = new SuggestClient(DaDataSettings.ApiKey);
                
                // пустой список также кэшируем, чтобы в последующем не тратить на это ограничения
                return Get(() => client.SuggestAddress(new SuggestAddressRequest(query, 1)
                {
                    locations = GetLocationsOfSuggest(),
                    from_bound = new AddressBound("city"),
                    to_bound = new AddressBound(house.IsNotEmpty() || street.IsNotEmpty() ? "house" : "settlement")
                }));
            });
            
            if (result?.suggestions == null || result.suggestions.Count == 0 || result.suggestions[0].data == null)
                return null;

            return result.suggestions[0].data;
        }

        public static void ProcessCheckoutAddress(CheckoutAddressQueryModel address)
        {
            if (address == null || address.City.IsNullOrEmpty())
                return;

            var data = address.ByCity
                ? GetAddressData(address.Country, null, null, address.City)
                : GetAddressData(address.Country, address.Region, address.District, address.City, address.Street, address.House);
            
            if (data != null)
            {
                var citySettlement = data.GetCitySettlement();
                // не обрабатывать адрес, если ввели город не полностью
                if (citySettlement.ToLower() != address.City.Trim().ToLower())
                    return;

                address.Zip = data.postal_code;
                address.Country = data.country;
                address.Region = data.RegionFullName();
                address.District = data.GetArea();
                address.City = citySettlement;
                address.Street = data.street_with_type;
                address.House = data.house;
            }
        }

        public static void ProcessAddress(SuggestAddressQueryModel address)
        {
            if (address == null || address.City.IsNullOrEmpty())
                return;

            var data = address.ByCity 
                ? GetAddressData(address.Country, null, null, address.City)
                : GetAddressData(address.Country, address.Region, address.District, address.City, address.Street, address.House);
            if (data != null)
            {
                var citySettlement = data.GetCitySettlement();
                // не обрабатывать адрес, если ввели город не полностью
                if (citySettlement.ToLower() != address.City.Trim().ToLower())
                    return;

                var country = data.country.IsNotEmpty() ? CountryService.GetAllCountries().FirstOrDefault(x => x.Name == data.country) : null; // GetAllCountries - cached

                address.Zip = data.postal_code;
                address.Country = data.country;
                if (country != null)
                    address.CountryId = country.CountryId;
                address.Region = data.RegionFullName();
                address.District = data.GetArea();
                address.City = citySettlement;
                address.Street = data.street_with_type;
                address.House = data.house;
                address.Latitude = data.geo_lat;
                address.Longitude = data.geo_lon;
            }
        }

        public static List<SuggestAddressModel> GetAddressAutocomplete(SuggestAddressQueryModel model)
        {
            if (model == null || model.Q.IsNullOrEmpty() || 
                model.Region.IsNullOrEmpty() || model.City.IsNullOrEmpty() ||
                (model.Part == EAddressPart.House && model.Street.IsNullOrEmpty()))
                return null;

            var location = GetAddressData(model.Country, model.Region, model.District, model.City, street: model.Part == EAddressPart.House ? model.Street : null);
            if (location == null)
                return null;

            var client = new SuggestClient(DaDataSettings.ApiKey);
            var result = Get(() => client.SuggestAddress(new SuggestAddressRequest(model.Q)
            {
                from_bound = new AddressBound(model.Part.StrName()),
                to_bound = new AddressBound(model.Part.StrName()),
                restrict_value = true,
                locations = new Address[1] { new Address
                {
                    country_iso_code = location.country_iso_code,
                    region_fias_id = location.region_fias_id,
                    city_fias_id = location.city_fias_id,
                    settlement_fias_id = location.settlement_fias_id,
                    street_fias_id = model.Part == EAddressPart.House ? location.street_fias_id : null
                }}
            }));
            if (result == null || result.suggestions == null || !result.suggestions.Any())
                return null;

            return result.suggestions.Select(x => new SuggestAddressModel
            {
                Name = model.Part == EAddressPart.House ? x.data.house : x.value,
                Country = x.data.country.DefaultOrEmpty(),
                Region = x.data.RegionFullName(),
                District = x.data.GetArea(),
                City = x.data.GetCitySettlement(),
                Street = x.data.street_with_type.DefaultOrEmpty(),
                House = model.Part == EAddressPart.Street ? string.Empty : x.data.house.DefaultOrEmpty(),
                Zip = x.data.postal_code.DefaultOrEmpty()
            }).GroupBy(x => x.Name).Select(x => x.First()).ToList();
        }

        #endregion

        #region FullName

        private static Fullname GetFioData(string lastName, string firstName, string patronymic)
        {
            var fioParts = new List<string> { lastName, firstName, patronymic }.Where(x => x.IsNotEmpty()).ToList();
            if (!fioParts.Any())
                return new Fullname();
            var query = string.Join(" ", fioParts);
            FullnamePart? fioPart = null;
            if (fioParts.Count == 1 || firstName.IsNullOrEmpty()) // по запросам "фамилия отчество" нет подсказок
            {
                if (lastName.IsNotEmpty())
                {
                    fioPart = FullnamePart.SURNAME;
                    query = lastName;
                }
                else if (firstName.IsNotEmpty())
                {
                    fioPart = FullnamePart.NAME;
                    query = firstName;
                }
                else if (patronymic.IsNotEmpty())
                {
                    fioPart = FullnamePart.PATRONYMIC;
                    query = patronymic;
                }
            }

            var cahceKey = "DadataGenderData_" + query;
            return CacheManager.Get<Fullname>(cahceKey, () =>
            {
                var client = new SuggestClient(DaDataSettings.ApiKey);
                var result = Get(() => client.SuggestName(new SuggestNameRequest(query + " ", 1)
                {
                    parts = fioPart.HasValue ? new FullnamePart[] { fioPart.Value } : null
                }));
                if (result != null && result.suggestions != null && result.suggestions.Any())
                    return result.suggestions[0].data;
                return new Fullname();
            });
        }

        public static List<SuggestFullNameModel> GetFullNameAutocomplete(SuggestFullNameQueryModel model)
        {
            if (model.Q.IsNullOrEmpty())
                return null;

            var lastName = model.Part == EFullNamePart.LastName ? null : model.LastName;
            var firstName = model.Part == EFullNamePart.FirstName ? null : model.FirstName;
            var patronymic = model.Part == EFullNamePart.Patronymic ? null : model.Patronymic;

            FullnamePart? fioPart = null;
            switch (model.Part)
            {
                case EFullNamePart.FirstName:
                    fioPart = FullnamePart.NAME;
                    break;
                case EFullNamePart.LastName:
                    fioPart = FullnamePart.SURNAME;
                    break;
                case EFullNamePart.Patronymic:
                    fioPart = FullnamePart.PATRONYMIC;
                    break;
            }
            var client = new SuggestClient(DaDataSettings.ApiKey);
            var result = Get(() => client.SuggestName(new SuggestNameRequest(model.Q)
            {
                parts =  fioPart.HasValue ? new FullnamePart[] { fioPart.Value } : null,
                //gender = GetFioData(lastName, firstName, patronymic).gender
            }));

            if (result == null || result.suggestions == null || !result.suggestions.Any())
                return null;

            return result.suggestions.Select(x => new SuggestFullNameModel
            {
                Value = x.value,
            }).ToList();
        }

        #endregion

        #region Passport Issued By

        public static void GetSuggestionsHtmlAttributes(int customerFieldId, Dictionary<string, object> htmlAttributes, CustomerFieldAssignment fieldAssignment, string onSelectFunc)
        {
            var isCompanyNameSuggest = fieldAssignment == CustomerFieldAssignment.CompanyName || fieldAssignment == CustomerFieldAssignment.INN;
            var isBankSuggest = fieldAssignment == CustomerFieldAssignment.BIK;
            if ((customerFieldId == 0 || customerFieldId != DaDataSettings.PassportIssuedByCustomerFieldId) && !isCompanyNameSuggest && !isBankSuggest)
                return;

            Dictionary<string, object> attrs;
            if (isBankSuggest || isCompanyNameSuggest)
            {
                var url = isBankSuggest ? "module/dadata/getBankNameSuggestions" : "module/dadata/getCompanyNameSuggestions";
                attrs = new Dictionary<string, object>{
                    { "autocompleter-suggest", "true" },
                    { "autocompleter-url", UrlService.GetUrl(url) },
                    { "placeholder", fieldAssignment.Localize() },
                    { "autocomplete", "organization" },
                    { "uib-typeahead", "item.Value for item in autocompleter.find(autocompleter.ngModel.$viewValue)" },
                    { "typeahead-focus-first", "false" },
                    { "typeahead-on-select", onSelectFunc },
                    { "typeahead-template", "<a><span>{{match.model.Value}}</span></a>" }
                };
            }
            else
            {
                attrs = new Dictionary<string, object>{
                    { "autocompleter-suggest", "true" },
                    { "autocompleter-url", UrlService.GetUrl("module/dadata/getFmsUnitSuggestions") },
                    { "placeholder", "Код или название подразделения" },
                    { "autocomplete", "new-password" },
                    { "uib-typeahead", "item.Name for item in autocompleter.find(autocompleter.ngModel.$viewValue)" },
                    { "typeahead-focus-first", "false" },
                    //{ "typeahead-wait-ms", "400" },
                    { "typeahead-template", "<a><span>{{match.model.Name}}</span></a>" }
                };
            }

            foreach (var key in attrs.Keys)
            {
                htmlAttributes.TryAddValue(key, attrs[key]);
            }
            if (htmlAttributes.ContainsKey("ng-change"))
            {
                var onSelectValue = htmlAttributes.ContainsKey("typeahead-on-select")
                    ? $"{htmlAttributes["typeahead-on-select"]}; {htmlAttributes["ng-change"]}"
                    : htmlAttributes["ng-change"];
                htmlAttributes.TryAddValue("typeahead-on-select", onSelectValue);
            }
        }

        //public static List<SuggestFmsUnitModel> GetFmsUnitAutocomplete(string q)
        //{
        //    if (q.IsNullOrEmpty())
        //        return null;

        //    var client = new SuggestClient(DaDataSettings.ApiKey);
        //    var result = Get(() => client.SuggestFmsUnit(new SuggestRequest(q)));

        //    if (result == null || result.suggestions == null || !result.suggestions.Any())
        //        return null;

        //    return result.suggestions.Select(x => new SuggestFmsUnitModel
        //    {
        //        Name = x.value,
        //    }).ToList();
        //}

        public static List<SuggestCompanyNameModel> GetCompanyNameAutocomplete(string q)
        {
            if (q.IsNullOrEmpty())
                return null;

            var client = new SuggestClient(DaDataSettings.ApiKey);
            var result = Get(() => client.SuggestParty(q));

            if (result == null || result.suggestions == null || !result.suggestions.Any())
                return null;

            return result.suggestions.Select(x => new SuggestCompanyNameModel
            {
                Value = x.value,
                CompanyData = new CompanyInfoModel 
                { 
                    CompanyName = x.value,
                    INN = x.data.inn,
                    KPP = x.data.kpp,
                    OGRN = x.data.ogrn,
                    LegalAddress = x.data.address.value,
                    OKPO = x.data.okpo,
                } 
            }).ToList();
        }

        public static List<SuggestCompanyNameModel> GetBankAutocomplete(string q)
        {
            if (q.IsNullOrEmpty())
                return null;

            var client = new SuggestClient(DaDataSettings.ApiKey);
            var result = Get(() => client.SuggestBank(q));

            if (result == null || result.suggestions == null || !result.suggestions.Any())
                return null;

            return result.suggestions.Select(x => new SuggestCompanyNameModel
            {
                Value = x.value,
                BankData = new BankInfoModel
                {
                    BIK = x.data.bic,
                    BankName = x.value,
                    CorrespondentAccount = x.data.correspondent_account
                }
            }).ToList();
        }

        #endregion

        public static GeocoderMetaData Geocode(string address)
        {
            // через подсказки (бесплатные)
            var cahceKey = "Geocode_DadataAddressData_" + address;
            var result = CacheManager.Get<SuggestResponse<Address>>(cahceKey, () =>
            {
                var client = new SuggestClient(DaDataSettings.ApiKey);
                // пустой список также кэшируем, чтобы в последующем не тратить на это ограничения
                return Get(() => client.SuggestAddress(new SuggestAddressRequest(address, 1)
                {
                    to_bound = new AddressBound("house")
                }));
            });
            
            // если в подсказказ пусто, то скорее всего геокодирование ничего не даст
            if (result == null || result.suggestions == null || result.suggestions.Count == 0 || result.suggestions[0].data == null)
                return default;

            var suggestAddres = result.suggestions[0].data;

            if (suggestAddres == null)
                return default;

            if (ValidateAddressForGeocodeResult(suggestAddres))
                return CreateGeocoderMetaData(suggestAddres);

            // Геокодирование (100 запросов бесплатно)
            cahceKey = "Geocode_Clean_" + address;
            suggestAddres = CacheManager.Get<Address>(cahceKey, () =>
            {
                var client = new CleanClient(DaDataSettings.ApiKey, DaDataSettings.SecretKey);
                return Get(() => client.Clean<Address>(address));
            });

            if (suggestAddres == null)
                return default;

            if (ValidateAddressForGeocodeResult(suggestAddres))
                return CreateGeocoderMetaData(suggestAddres);

            return default;
        }

        public static ReverseGeocoderData ReverseGeocode(Point point)
        {
            var cahceKey = $"Geocode_DadataAddressData_{point.Latitude}_{point.Longitude}";
            var result = CacheManager.Get<SuggestResponse<Address>>(cahceKey, () =>
            {
                var client = new GeolocateClient(DaDataSettings.ApiKey);
                // пустой список также кэшируем, чтобы в последующем не тратить на это ограничения
                return Get(() => client.Geolocate((double)point.Latitude, (double)point.Longitude));
            });
            
            // если в подсказказ пусто, то скорее всего геокодирование ничего не даст
            if (result == null || result.suggestions == null || result.suggestions.Count == 0 || result.suggestions[0].data == null)
                return default;

            var suggestion = result.suggestions[0];
            var data = suggestion.data;
          
            var citySettlement = data.GetCitySettlement();

            var address = new ReverseGeocoderAddress
            {
                AddressString = suggestion.value,
                Zip = data.postal_code,
                Country = data.country,
                // RegionKladrId = data.region_kladr_id,
                // RegionFiasId = data.region_fias_id,
                Region = data.RegionFullName(),
                District = data.GetArea(),
                // CityKladrId = data.settlement_kladr_id ?? data.city_kladr_id,
                // CityFiasId = data.settlement_fias_id ?? data.city_fias_id,
                City = citySettlement,
                Street = data.street_with_type,
                // HomeKladrId = data.house_kladr_id,
                // HomeFiasId = data.house_fias_id,
                House = data.house,
                Structure = data.block
            };

            return new ReverseGeocoderData {Address = address};
        }

        private static GeocoderMetaData CreateGeocoderMetaData(Address address)
        {
            var geocoderMetaData = new GeocoderMetaData()
            {
                Point = new Point(
                    decimal.Parse(address.geo_lon, CultureInfo.InvariantCulture),
                    decimal.Parse(address.geo_lat, CultureInfo.InvariantCulture))
            };
            
            if (address.qc_geo == "0") geocoderMetaData.Precision = Precision.Exact;
            if (address.qc_geo == "1") geocoderMetaData.Precision = Precision.Near;
            if (address.qc_geo == "2") geocoderMetaData.Precision = Precision.Street;
            if (address.qc_geo == "3"
                || address.qc_geo == "4") geocoderMetaData.Precision = Precision.Locality;

            if (address.country.IsNotEmpty())
            {
                geocoderMetaData.Kind = Kind.Country;
                if (address.region.IsNotEmpty())
                {
                    geocoderMetaData.Kind = Kind.Province;
                    if (address.area.IsNotEmpty())
                        geocoderMetaData.Kind = Kind.Area;
                    
                    if (address.city.IsNotEmpty()
                        || address.settlement.IsNotEmpty())
                    {
                        geocoderMetaData.Kind = Kind.Locality;
                        if (address.city_district.IsNotEmpty())
                            geocoderMetaData.Kind = Kind.District;
                        
                        if (address.street.IsNotEmpty()) 
                            geocoderMetaData.Kind = Kind.Street;
                        
                        if (address.house.IsNotEmpty()
                            || address.block.IsNotEmpty())
                        {
                            geocoderMetaData.Kind = Kind.House;
                            // if (address.entrance.IsNotEmpty())
                            //     geocoderMetaData.Kind = Kind.Entrance;
                        }

                    }
                }
            }

            return geocoderMetaData;
        }

        private static bool ValidateAddressForGeocodeResult(Address address)
        {
            // координаты не определены
            if (address.qc_geo.IsNullOrEmpty()) return false;
            if (address.qc_geo == "5") return false;
            
            // нет координат
            if (address.geo_lat.IsNullOrEmpty()) return false;
            if (address.geo_lon.IsNullOrEmpty()) return false;

            return true;
        }

        public static void SetContactDadataSuggest(CustomerContact contact)
        {
            if (contact is null)
                return;

            var query = StringHelper.AggregateStrings(", ",
                contact.Country,
                contact.Region,
                contact.District,
                contact.City,
                contact.Street,
                contact.House,
                contact.Structure);
            
            if (query.IsNullOrEmpty())
                return;

            var result = Get(() =>
            {
                var cahceKey = "DadataAddressData_" + query;
                return CacheManager.Get<SuggestResponse<Address>>(cahceKey, () =>
                {
                    var client = new SuggestClient(DaDataSettings.ApiKey);

                    // пустой список также кэшируем, чтобы в последующем не тратить на это ограничения
                    return Get(() => client.SuggestAddress(new SuggestAddressRequest(query, 1)
                    {
                        locations = GetLocationsOfSuggest(), 
                    }));
                });
            });
            
            if (result == null 
                || result.suggestions == null 
                || result.suggestions.Count == 0 
                || result.suggestions[0].data == null)
                return;

            var sourseContact = CustomerService.GetCustomerContact(contact.ContactId);
            sourseContact.DadataJson = JsonConvert.SerializeObject(result.suggestions[0]);
            
            CustomerService.UpdateContact(
                sourseContact,
                trackChanges: true,
                changedBy: new ChangedBy("Dadata"),
                executeModules: false);

        }

        public static void CleanContact(CustomerContact contact)
        {
            if (contact is null)
                return;

            var query = StringHelper.AggregateStrings(", ",
                contact.Country,
                contact.Region,
                contact.District,
                contact.City,
                contact.Street,
                contact.House,
                contact.Structure);
            
            if (query.IsNullOrEmpty())
                return;

            var address = Get(() =>
            {
                var cahceKey = "DadataCleanAddress_" + query;
                return CacheManager.Get<Address>(cahceKey, () =>
                {
                    var client = new CleanClient(DaDataSettings.ApiKey, DaDataSettings.SecretKey);

                    // пустой список также кэшируем, чтобы в последующем не тратить на это ограничения
                    return Get(() => client.Clean<Address>(query));
                });
            });
            
            if (address == null)
                return;

            var suggestion = new Suggestion<Address>
            {
                value = address.result,
                unrestricted_value = address.result,
                data = address
            };
            suggestion.data.source = suggestion.data.result = null;
            var sourseContact = CustomerService.GetCustomerContact(contact.ContactId);
            sourseContact.DadataJson = JsonConvert.SerializeObject(suggestion);
            
            CustomerService.UpdateContact(
                sourseContact,
                trackChanges: true,
                changedBy: new ChangedBy("Dadata"),
                executeModules: false);

        }

        private static Address[] GetLocationsOfSuggest()
        {
            if (DaDataSettings.CountryCodesOfSuggest.Length == 0)
                return new Address[1] {new Address {country = "*"}};// * - поиск по всем странам
            else
                return DaDataSettings.CountryCodesOfSuggest
                                     .Select(c => new Address {country_iso_code = c})
                                     .ToArray();
        }
    }
}
