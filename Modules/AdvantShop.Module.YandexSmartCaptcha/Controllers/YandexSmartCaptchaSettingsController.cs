using System.Collections.Generic;
using System.Web.Mvc;
using AdvantShop.Module.YandexSmartCaptcha.Domain;
using AdvantShop.Module.YandexSmartCaptcha.Models.Settings;
using AdvantShop.Web.Infrastructure.Controllers;
using AdvantShop.Web.Infrastructure.Filters;

namespace AdvantShop.Module.YandexSmartCaptcha.Controllers
{
    public class YandexSmartCaptchaSettingsController : ModuleAdminController
    {
        private static readonly string[] Places =
        {
            YandexSmartCaptchaSettings.PlaceCheckout,
            YandexSmartCaptchaSettings.PlaceRegistration,
            YandexSmartCaptchaSettings.PlaceSms,
            YandexSmartCaptchaSettings.PlacePreOrder,
            YandexSmartCaptchaSettings.PlaceGift,
            YandexSmartCaptchaSettings.PlaceFeedback,
            YandexSmartCaptchaSettings.PlaceReviews,
            YandexSmartCaptchaSettings.PlaceBuyInOneClick,
            YandexSmartCaptchaSettings.PlaceOther,
            YandexSmartCaptchaSettings.PlaceLogin,
        };

        [ChildActionOnly]
        public ActionResult Settings()
        {
            return PartialView("~/Modules/YandexSmartCaptcha/Views/Admin/_Settings.cshtml");
        }

        [HttpGet]
        public JsonResult GetSettings()
        {
            var attempts = new Dictionary<string, int>();
            foreach (var place in Places)
                attempts[place] = YandexSmartCaptchaSettings.GetAttempts(place);

            return Json(new SettingsModel
            {
                Enabled = YandexSmartCaptchaSettings.Enabled,
                ClientKey = YandexSmartCaptchaSettings.ClientKey,
                ServerKey = YandexSmartCaptchaSettings.ServerKey,
                InCheckout = YandexSmartCaptchaSettings.InCheckout,
                InRegistration = YandexSmartCaptchaSettings.InRegistration,
                InSmsConfirmation = YandexSmartCaptchaSettings.InSmsConfirmation,
                InPreOrder = YandexSmartCaptchaSettings.InPreOrder,
                InGiftCertificate = YandexSmartCaptchaSettings.InGiftCertificate,
                InFeedback = YandexSmartCaptchaSettings.InFeedback,
                InReviews = YandexSmartCaptchaSettings.InReviews,
                InBuyInOneClick = YandexSmartCaptchaSettings.InBuyInOneClick,
                InOtherPages = YandexSmartCaptchaSettings.InOtherPages,
                InLogin = YandexSmartCaptchaSettings.InLogin,
                Attempts = attempts,
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateJsonAntiForgeryToken]
        public JsonResult SaveSettings(SettingsModel model)
        {
            model = model ?? new SettingsModel();

            YandexSmartCaptchaSettings.Enabled = model.Enabled;
            YandexSmartCaptchaSettings.ClientKey = model.ClientKey;
            YandexSmartCaptchaSettings.ServerKey = model.ServerKey;
            YandexSmartCaptchaSettings.InCheckout = model.InCheckout;
            YandexSmartCaptchaSettings.InRegistration = model.InRegistration;
            YandexSmartCaptchaSettings.InSmsConfirmation = model.InSmsConfirmation;
            YandexSmartCaptchaSettings.InPreOrder = model.InPreOrder;
            YandexSmartCaptchaSettings.InGiftCertificate = model.InGiftCertificate;
            YandexSmartCaptchaSettings.InFeedback = model.InFeedback;
            YandexSmartCaptchaSettings.InReviews = model.InReviews;
            YandexSmartCaptchaSettings.InBuyInOneClick = model.InBuyInOneClick;
            YandexSmartCaptchaSettings.InOtherPages = model.InOtherPages;
            YandexSmartCaptchaSettings.InLogin = model.InLogin;

            foreach (var place in Places)
            {
                var value = 0;
                if (model.Attempts != null && model.Attempts.ContainsKey(place))
                    value = model.Attempts[place];
                YandexSmartCaptchaSettings.SetAttempts(place, value);
            }

            return JsonOk();
        }
    }
}
