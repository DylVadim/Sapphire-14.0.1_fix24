using System.Web.Mvc;
using AdvantShop.Module.YandexSmartCaptcha.Domain;
using AdvantShop.Web.Infrastructure.Controllers;

namespace AdvantShop.Module.YandexSmartCaptcha.Controllers
{
    /// <summary>
    /// Клиентский эндпоинт: отдаёт публичную конфигурацию (site key, флаги и пороги мест). Секрет не отдаётся.
    /// URL: /module/yandexsmartcaptcha/getConfig
    /// </summary>
    public class YandexSmartCaptchaController : ModuleController
    {
        public JsonResult GetConfig()
        {
            return Json(new
            {
                enabled = YandexSmartCaptchaSettings.Enabled,
                siteKey = YandexSmartCaptchaSettings.ClientKey,
                login = YandexSmartCaptchaSettings.InLogin,
                loginAttempts = YandexSmartCaptchaSettings.GetAttempts(YandexSmartCaptchaSettings.PlaceLogin),
                places = new
                {
                    registration = Place(YandexSmartCaptchaSettings.PlaceRegistration),
                    checkout = Place(YandexSmartCaptchaSettings.PlaceCheckout),
                    sms = Place(YandexSmartCaptchaSettings.PlaceSms),
                    preorder = Place(YandexSmartCaptchaSettings.PlacePreOrder),
                    gift = Place(YandexSmartCaptchaSettings.PlaceGift),
                    feedback = Place(YandexSmartCaptchaSettings.PlaceFeedback),
                    reviews = Place(YandexSmartCaptchaSettings.PlaceReviews),
                    buyinoneclick = Place(YandexSmartCaptchaSettings.PlaceBuyInOneClick),
                    other = Place(YandexSmartCaptchaSettings.PlaceOther),
                }
            }, JsonRequestBehavior.AllowGet);
        }

        private static object Place(string key)
        {
            return new
            {
                enabled = YandexSmartCaptchaSettings.IsEnabled(key),
                attempts = YandexSmartCaptchaSettings.GetAttempts(key),
            };
        }
    }
}
