using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using AdvantShop.Core.Modules;
using AdvantShop.Core.Modules.Interfaces;
using AdvantShop.Module.YandexSmartCaptcha.Domain;
using AdvantShop.Module.YandexSmartCaptcha.Service;

namespace AdvantShop.Module.YandexSmartCaptcha
{
    /// <summary>
    /// Яндекс SmartCaptcha (невидимая). Независимый модуль.
    /// Регистрация (физ/юр) подключается через штатный интерфейс ICheckInfo,
    /// вход — через IAuthCaptchaProvider (его использует ядро вместо BotDetect).
    /// </summary>
    public class YandexSmartCaptcha : IModule, IAdminModuleSettings, ICheckInfo, IAuthCaptchaProvider, ICaptchaPlaceProvider
    {
        public static string ModuleId
        {
            get { return "YandexSmartCaptcha"; }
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
                        return "Яндекс SmartCaptcha";
                    case "en":
                        return "Yandex SmartCaptcha";
                    default:
                        return "Yandex SmartCaptcha";
                }
            }
        }

        public bool HasSettings
        {
            get { return true; }
        }

        public bool CheckAlive()
        {
            return ModulesRepository.IsInstallModule(ModuleId);
        }

        public bool InstallModule()
        {
            YandexSmartCaptchaSettings.SetAttempts(YandexSmartCaptchaSettings.PlaceRegistration, 0);
            YandexSmartCaptchaSettings.SetAttempts(YandexSmartCaptchaSettings.PlaceLogin, YandexSmartCaptchaSettings.DefaultLoginAttempts);
            YandexSmartCaptchaSettings.InRegistration = true;
            YandexSmartCaptchaSettings.InLogin = true;
            return true;
        }

        public bool UninstallModule()
        {
            return true;
        }

        public bool UpdateModule()
        {
            return true;
        }

        #region IAdminModuleSettings

        public List<ModuleSettingTab> AdminSettings
        {
            get
            {
                return new List<ModuleSettingTab>
                {
                    new ModuleSettingTab
                    {
                        Title = "Настройки",
                        Controller = "YandexSmartCaptchaSettings",
                        Action = "Settings",
                        IsAdaptive = true,
                    }
                };
            }
        }

        public bool IsMobileAdminReady
        {
            get { return true; }
        }

        #endregion

        #region IAuthCaptchaProvider

        /// <summary>Капча входа (вместо BotDetect) активна, когда модуль включён и включён вход.</summary>
        public bool IsEnabled
        {
            get { return YandexSmartCaptchaSettings.Enabled && YandexSmartCaptchaSettings.InLogin; }
        }

        /// <summary>Порог: сколько неудачных попыток входа разрешено без капчи (0 — сразу).</summary>
        public int MaxAttempts
        {
            get { return YandexSmartCaptchaSettings.GetAttempts(YandexSmartCaptchaSettings.PlaceLogin); }
        }

        #endregion

        #region ICaptchaPlaceProvider

        /// <summary>Включена ли внешняя капча для места (общий тумблер + флаг места).</summary>
        public bool IsPlaceEnabled(string place)
        {
            return YandexSmartCaptchaSettings.Enabled && YandexSmartCaptchaSettings.IsEnabled(place);
        }

        #endregion

        #region ICheckInfo

        // Vadim_Dyl_365097927: проверка капчи в местах, где платформа вызывает ModulesExecuter.CheckInfo
        // (регистрация, checkout, покупка в один клик, под заказ, feedback, отзывы, партнёры) и для входа.
        // Порог попыток (Attempts_<place>) задаёт, сколько попыток разрешено без капчи (0 — капча сразу).
        public bool CheckInfo(HttpContext currentContext, ECheckType checkType, string senderEmail,
            string senderNickname, string message = "", string phone = "")
        {
            if (currentContext == null || !YandexSmartCaptchaSettings.Enabled)
                return true;

            var path = currentContext.Request != null && currentContext.Request.Url != null
                ? currentContext.Request.Url.AbsolutePath
                : string.Empty;

            var place = ResolvePlace(checkType, path);
            if (place == null || !YandexSmartCaptchaSettings.IsEnabled(place))
                return true;

            // Для входа порог попыток считает ядро (AuthCaptchaHandler);
            // здесь только проверяем токен.
            if (place == YandexSmartCaptchaSettings.PlaceLogin)
                return YandexSmartCaptchaService.Validate(GetToken(currentContext), GetClientIp(currentContext));

            var attempts = YandexSmartCaptchaSettings.GetAttempts(place);
            var sessionKey = "YandexSmartCaptcha:attempts:" + place;
            var session = currentContext.Session;
            var count = session != null ? Convert.ToInt32(session[sessionKey] ?? 0) : attempts;

            var required = attempts <= 0 || count >= attempts;
            var token = GetToken(currentContext);

            if (required)
            {
                if (YandexSmartCaptchaService.Validate(token, GetClientIp(currentContext)))
                {
                    if (session != null)
                        session[sessionKey] = 0;
                    return true;
                }

                if (session != null)
                    session[sessionKey] = count + 1;
                return false;
            }

            if (session != null)
                session[sessionKey] = count + 1;
            return true;
        }

        private static string ResolvePlace(ECheckType checkType, string path)
        {
            var p = (path ?? string.Empty).ToLowerInvariant();

            switch (checkType)
            {
                case ECheckType.Registration:
                    return YandexSmartCaptchaSettings.PlaceRegistration;
                case ECheckType.Feedback:
                    return YandexSmartCaptchaSettings.PlaceFeedback;
                case ECheckType.ProductReviews:
                    return YandexSmartCaptchaSettings.PlaceReviews;
                case ECheckType.Order:
                    // Оформление заказа и покупка в один клик используют один ECheckType.Order.
                    return p.Contains("buyinoneclick")
                        ? YandexSmartCaptchaSettings.PlaceBuyInOneClick
                        : YandexSmartCaptchaSettings.PlaceCheckout;
                case ECheckType.CheckoutUserInfo:
                    // Покупка под заказ / данные покупателя.
                    return YandexSmartCaptchaSettings.PlacePreOrder;
                case ECheckType.Other:
                    // Разные места используют один ECheckType.Other — различаем по URL.
                    if (p.Contains("sendsmscode") || p.Contains("smsconfirmation"))
                        return YandexSmartCaptchaSettings.PlaceSms;
                    if (p.Contains("giftcertificate"))
                        return YandexSmartCaptchaSettings.PlaceGift;
                    if (p.Contains("/partners"))
                        return YandexSmartCaptchaSettings.PlaceOther;
                    return YandexSmartCaptchaSettings.PlaceLogin;
                default:
                    return null;
            }
        }

        private static string GetToken(HttpContext context)
        {
            var fromHeader = context.Request.Headers["X-Yandex-Captcha-Token"];
            if (!string.IsNullOrWhiteSpace(fromHeader))
                return fromHeader;

            // Классические POST-формы (checkout, feedback и т.п.) отправляют токен скрытым полем.
            try
            {
                var contentType = context.Request.ContentType ?? string.Empty;
                if (contentType.IndexOf("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) >= 0)
                    return context.Request.Form["YandexCaptchaToken"];
            }
            catch
            {
                // JSON-запросы читают токен только из заголовка.
            }

            return null;
        }

        private static string GetClientIp(HttpContext context)
        {
            var headers = context.Request.Headers;

            var forwarded = headers["X-Forwarded-For"];
            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var first = forwarded.Split(',')[0].Trim();
                if (!string.IsNullOrWhiteSpace(first))
                    return first;
            }

            var realIp = headers["X-Real-IP"];
            if (!string.IsNullOrWhiteSpace(realIp))
                return realIp.Trim();

            return context.Request.UserHostAddress;
        }

        #endregion
    }
}
