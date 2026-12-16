using System;
using System.Web.Mvc;
using AdvantShop.Web.Infrastructure.Controllers;
using AdvantShop.Module.RepeatOrder.Service;
using AdvantShop.Module.RepeatOrder.Models;
using Newtonsoft.Json;

namespace AdvantShop.Module.RepeatOrder.Controllers
{
    public class RepeatOrderAdminController : ModuleAdminController
    {
        #region PROMO Feedback

        public ActionResult Feedback()
        {
            return PartialView("~/modules/" + RepeatOrder.ModuleStringId + "/Views/Admin/_Feedback.cshtml", JsonConvert.SerializeObject(new FeedbackModel(Customers.CustomerContext.CurrentCustomer)));
        }

        [HttpPost]
        public JsonResult Feedback(FeedbackModel feedback)
        {
            if (string.IsNullOrEmpty(feedback.Message))
            {
                return Json(new { success = false, msg = "Заполните поле 'Сообщение'" });
            }

            try
            {
                Core.Modules.ModulesService.SendModuleMail(Guid.Empty, "Обратная связь. " + RepeatOrder.ModuleName, GenerateHtmlMessage(feedback), Service.RepeatOrderSettings.PromoHelpEmail, true);
                return Json(new { success = true, msg = "Сообщение отправлено" });
            }
            catch (Exception ex)
            {
                Diagnostics.Debug.Log.Error(ex);
                return Json(new { success = false, msg = "Ошибка при отправке сообщения. см. лог ошибок" });
            }
        }

        private string GenerateHtmlMessage(FeedbackModel feedback)
        {
            var mailBody = "<b>Сообщение:</b><br />" + feedback.Message + "<br /><br />";
            mailBody += string.Format("<b>URL магазина:</b> {0}<br/> <b>ФИО:</b> {1}<br/> <b>Почта администратора:</b> {2}<br/> <b>Телефон:</b> {3}",
                Configuration.SettingsMain.SiteUrl,
                feedback.Name,
                feedback.Email,
                feedback.Phone);
            return mailBody;
        }

        #endregion

        #region banners data
        public ActionResult GetPromoContentBannersData()
        {
            var bannersData = RepeatOrderService.GetPromoContentBannersData();
            if (!bannersData.BannersSettingsActive || (string.IsNullOrEmpty(bannersData.FirstBannerImage) && string.IsNullOrEmpty(bannersData.SecondBannerImage) && string.IsNullOrEmpty(bannersData.ThirdBannerImage)))
                return new EmptyResult();

            bannersData.Host = RepeatOrderSettings.CrmPromoUrl + "/";

            return PartialView("~/modules/" + RepeatOrder.ModuleStringId + "/Views/Admin/_BannersData.cshtml", bannersData);
        }

        #endregion
    }
}
