using System.Linq;
using System.Web.Mvc;
using AdvantShop.Customers;
using AdvantShop.Module.DaData.Domain;
using AdvantShop.Module.DaData.Handlers.Settings;
using AdvantShop.Module.DaData.Models.Settings;
using AdvantShop.Repository;
using AdvantShop.Web.Infrastructure.Controllers;
using AdvantShop.Web.Infrastructure.Filters;

namespace AdvantShop.Module.DaData.Controllers
{
    public class DaDataSettingsController : ModuleAdminController
    {
        [ChildActionOnly]
        public ActionResult Settings()
        {
            return PartialView("~/Modules/DaData/Views/Admin/_Settings.cshtml");
        }

        [HttpGet]
        public JsonResult GetSettings()
        {
            return Json(new SettingsModel()
            {
                ApiKey = DaDataSettings.ViewApiKey,
                SecretKey = DaDataSettings.ViewSecretKey,
                GetZoneByIP = DaDataSettings.GetZoneByIP,
                SuggestAddressInClient = DaDataSettings.SuggestAddressInClient,
                SuggestAddressInAdmin = DaDataSettings.SuggestAddressInAdmin,
                SuggestFullNameInClient = DaDataSettings.SuggestFullNameInClient,
                UseCleanAddressForContact = DaDataSettings.UseCleanAddressForContact,
                GenderCustomerFieldId = DaDataSettings.GenderCustomerFieldId,
                MaleCustomerFieldValue = DaDataSettings.MaleCustomerFieldValue,
                FemaleCustomerFieldValue = DaDataSettings.FemaleCustomerFieldValue,
                PassportIssuedByCustomerFieldId = DaDataSettings.PassportIssuedByCustomerFieldId,
                Geocoder = DaDataSettings.Geocoder,
                CountryCodesOfSuggest = DaDataSettings.CountryCodesOfSuggest,
            });
        }

        [HttpPost, ValidateJsonAntiForgeryToken]
        public JsonResult SaveSettings(SettingsModel model)
        {
            DaDataSettings.ViewApiKey = model.ApiKey ?? string.Empty;
            DaDataSettings.ViewSecretKey = model.SecretKey ?? string.Empty;
            DaDataSettings.GetZoneByIP = model.GetZoneByIP;
            DaDataSettings.SuggestAddressInClient = model.SuggestAddressInClient;
            DaDataSettings.SuggestAddressInAdmin = model.SuggestAddressInAdmin;
            DaDataSettings.SuggestFullNameInClient = model.SuggestFullNameInClient;
            DaDataSettings.UseCleanAddressForContact = model.UseCleanAddressForContact;
            DaDataSettings.GenderCustomerFieldId = model.GenderCustomerFieldId;
            DaDataSettings.MaleCustomerFieldValue = model.MaleCustomerFieldValue ?? string.Empty;
            DaDataSettings.FemaleCustomerFieldValue = model.FemaleCustomerFieldValue ?? string.Empty;
            DaDataSettings.PassportIssuedByCustomerFieldId = model.PassportIssuedByCustomerFieldId;
            DaDataSettings.Geocoder = model.Geocoder;
            DaDataSettings.CountryCodesOfSuggest = model.CountryCodesOfSuggest;

            return JsonOk();
        }

        public JsonResult GetSettingsFormData()
        {
            var customerFields = CustomerFieldService.GetCustomerFields(false);

            var customerFieldsText = customerFields
                .Where(x => x.FieldType == CustomerFieldType.Text || x.FieldType == CustomerFieldType.TextArea).Select(
                    cf => new
                    {
                        cf.Id,
                        cf.Name
                    }).ToList();
            
            customerFieldsText.Insert(0, new {Id = 0, Name = "Не выбрано"});

            var countryCodes = CountryService.GetAllCountries()
                                             .Select(x => new
                                              {
                                                  label = x.Name,
                                                  value = x.Iso2
                                              })
                                             .ToList();
            
            return Json(new
            {
                customerFieldsSelect = customerFields.Where(x => x.FieldType == CustomerFieldType.Select).Select(cf => new
                {
                    cf.Id,
                    cf.Name,
                    Values = CustomerFieldService.GetCustomerFieldValues(cf.Id).OrderBy(cfv => cfv.SortOrder).Select(cfv => cfv.Value).Distinct()
                }).ToList(),
                customerFieldsText,
                countryCodes
            });
        }

        public JsonResult SetCustomersGender()
        {
            new SetCustomersGenderHandler().Execute();
            return Json(new { result = true });
        }
    }
}
