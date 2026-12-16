using System;
using System.Linq;
using System.Web;
using AdvantShop.Configuration;
using AdvantShop.Core;
using AdvantShop.Core.Modules;
using AdvantShop.Core.Modules.Interfaces;
using AdvantShop.Core.Services.Localization;
using AdvantShop.Diagnostics;
using AdvantShop.Models.User;
using BotDetect.Web.Mvc;

namespace AdvantShop.Handlers.User
{
    public sealed class AuthCaptchaHandler
    {
        private const int MaxCountAttempts = 2;
        private const string CountAttemptsLoginSessionKey = "login_count_attempts";

        public static void ClearAttempts()
        {
            SetCountAttempts(0);
        }

        public static void Validate(AuthCaptchaModel model)
        {
            // Vadim_Dyl_381073705: модуль альтернативной капчи входа (Yandex SmartCaptcha).
            // При включённом провайдере вместо BotDetect проверяем токен через ICheckInfo;
            // при выключенном — прежний BotDetect.
            var provider = GetAuthCaptchaProvider();
            if (provider != null)
            {
                var needValidate = NeedValidate();
                AddAttempt();

                if (needValidate &&
                    !ModulesExecuter.CheckInfo(HttpContext.Current, ECheckType.Other, string.Empty, string.Empty))
                    throw new BlException(LocalizationService.GetResource("User.AuthCaptcha.Error"));

                return;
            }

            var needBotDetect = NeedValidate();
            AddAttempt();

            if (needBotDetect && !MvcCaptcha.Validate(model.CaptchaId, model.InputValue, model.CaptchaInstanceId))
                throw new BlException(LocalizationService.GetResource("User.AuthCaptcha.Error"));
        }
        
        public static bool NeedValidate()
        {
            // Vadim_Dyl_381073705: порог альтернативной капчи входа берётся из модуля.
            var provider = GetAuthCaptchaProvider();
            if (provider != null)
                return GetCountAttempts() >= provider.MaxAttempts;

            return GetCountAttempts() > MaxCountAttempts;
        }

        /// <summary>Vadim_Dyl_381073705: активен ли внешний провайдер капчи входа.</summary>
        public static bool IsExternalCaptchaEnabled
        {
            get { return GetAuthCaptchaProvider() != null; }
        }

        private static IAuthCaptchaProvider GetAuthCaptchaProvider()
        {
            var modules = AttachedModules.GetModuleInstances<IAuthCaptchaProvider>();
            return modules != null ? modules.FirstOrDefault(m => m.IsEnabled) : null;
        }
        
        private static void AddAttempt()
        {
            var countAttempts = GetCountAttempts();
            countAttempts++;
            SetCountAttempts(countAttempts);
        }

        private static int GetCountAttempts()
        {
            object sessionValue;

            try
            {
                sessionValue = HttpContext.Current.Session[CountAttemptsLoginSessionKey];
            }
            catch (Exception exception)
            {
                Debug.Log.Error(exception.Message, exception);
                throw;
            }
            
            return Convert.ToInt32(sessionValue);
        }

        private static void SetCountAttempts(int count)
        {
            HttpContext.Current.Session[CountAttemptsLoginSessionKey] = count;
        }
    }
}
