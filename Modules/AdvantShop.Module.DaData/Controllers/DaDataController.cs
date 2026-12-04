using System.Web.Mvc;
using AdvantShop.Core.Modules.Interfaces;
using AdvantShop.Module.DaData.Domain;
using AdvantShop.Module.DaData.Services;
using AdvantShop.Web.Infrastructure.Controllers;

namespace AdvantShop.Module.DaData.Controllers
{
    public class DaDataController : ModuleController
    {
        public JsonResult GetAddressSuggestions(SuggestAddressQueryModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Q) || (model.InAdminPart && !DaDataSettings.SuggestAddressInAdmin) || (!model.InAdminPart && !DaDataSettings.SuggestAddressInClient))
                return Json(null, JsonRequestBehavior.AllowGet);

            var items = DaDataService.GetAddressAutocomplete(model);

            return Json(items, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetFullNameSuggestions(SuggestFullNameQueryModel model)
        {
            if (!DaDataSettings.SuggestFullNameInClient || string.IsNullOrWhiteSpace(model.Q))
                return Json(null, JsonRequestBehavior.AllowGet);

            var items = DaDataService.GetFullNameAutocomplete(model);

            return Json(items, JsonRequestBehavior.AllowGet);
        }

        //public JsonResult GetFmsUnitSuggestions(string q)
        //{
        //    return Json(DaDataService.GetFmsUnitAutocomplete(q), JsonRequestBehavior.AllowGet);
        //}

        public JsonResult GetCompanyNameSuggestions(string q)
        {
            return Json(DaDataService.GetCompanyNameAutocomplete(q), JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetBankNameSuggestions(string q)
        {
            return Json(DaDataService.GetBankAutocomplete(q), JsonRequestBehavior.AllowGet);
        }
    }
}
