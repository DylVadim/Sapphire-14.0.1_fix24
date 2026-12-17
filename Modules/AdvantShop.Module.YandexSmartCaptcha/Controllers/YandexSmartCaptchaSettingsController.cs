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
                // Vadim_Dyl_381073705: секретный ключ не отдаём в браузер, только признак наличия.
                ServerKey = string.Empty,
                ServerKeySet = !string.IsNullOrWhiteSpace(YandexSmartCaptchaSettings.ServerKey),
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

            // Vadim_Dyl_381073705: пустое поле не затирает сохранённый ключ.
            if (model.ClearServerKey)
            {
                YandexSmartCaptchaSettings.ServerKey = string.Empty;
            }
            else if (!string.IsNullOrWhiteSpace(model.ServerKey))
            {
                YandexSmartCaptchaSettings.ServerKey = model.ServerKey.Trim();
            }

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
