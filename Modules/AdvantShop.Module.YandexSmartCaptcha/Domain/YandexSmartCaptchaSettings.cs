using AdvantShop.Core.Modules;

namespace AdvantShop.Module.YandexSmartCaptcha.Domain
{
    /// <summary>
    /// Настройки модуля Яндекс SmartCaptcha. Хранятся в БД ([Settings].[ModuleSettings]),
    /// поэтому переживают обновления платформы и смену шаблона.
    /// </summary>
    public static class YandexSmartCaptchaSettings
    {
        // Ключи «мест» (совпадают с ключами на клиенте).
        public const string PlaceRegistration = "registration";
        public const string PlaceCheckout = "checkout";
        public const string PlaceSms = "sms";
        public const string PlacePreOrder = "preorder";
        public const string PlaceGift = "gift";
        public const string PlaceFeedback = "feedback";
        public const string PlaceReviews = "reviews";
        public const string PlaceBuyInOneClick = "buyinoneclick";
        public const string PlaceOther = "other";
        public const string PlaceLogin = "login";

        public const int DefaultLoginAttempts = 3;

        private static string ModuleName
        {
            get { return YandexSmartCaptcha.ModuleId; }
        }

        /// <summary>Общий выключатель модуля.</summary>
        public static bool Enabled
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("Enabled", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("Enabled", value, ModuleName); }
        }

        /// <summary>Клиентский ключ (публичный), префикс ysc1_.</summary>
        public static string ClientKey
        {
            get { return ModuleSettingsProvider.GetSettingValue<string>("ClientKey", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("ClientKey", value ?? string.Empty, ModuleName); }
        }

        /// <summary>Серверный ключ (секрет), префикс ysc2_.</summary>
        public static string ServerKey
        {
            get { return ModuleSettingsProvider.GetSettingValue<string>("ServerKey", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("ServerKey", value ?? string.Empty, ModuleName); }
        }

        // #region Флаги «где проверять»

        public static bool InCheckout
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InCheckout", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InCheckout", value, ModuleName); }
        }

        public static bool InRegistration
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InRegistration", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InRegistration", value, ModuleName); }
        }

        public static bool InSmsConfirmation
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InSmsConfirmation", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InSmsConfirmation", value, ModuleName); }
        }

        public static bool InPreOrder
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InPreOrder", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InPreOrder", value, ModuleName); }
        }

        public static bool InGiftCertificate
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InGiftCertificate", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InGiftCertificate", value, ModuleName); }
        }

        public static bool InFeedback
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InFeedback", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InFeedback", value, ModuleName); }
        }

        public static bool InReviews
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InReviews", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InReviews", value, ModuleName); }
        }

        public static bool InBuyInOneClick
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InBuyInOneClick", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InBuyInOneClick", value, ModuleName); }
        }

        public static bool InOtherPages
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InOtherPages", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InOtherPages", value, ModuleName); }
        }

        public static bool InLogin
        {
            get { return ModuleSettingsProvider.GetSettingValue<bool>("InLogin", ModuleName); }
            set { ModuleSettingsProvider.SetSettingValue("InLogin", value, ModuleName); }
        }

        // #endregion

        /// <summary>Включена ли проверка для места (по флагу).</summary>
        public static bool IsEnabled(string place)
        {
            switch (place)
            {
                case PlaceRegistration: return InRegistration;
                case PlaceCheckout: return InCheckout;
                case PlaceSms: return InSmsConfirmation;
                case PlacePreOrder: return InPreOrder;
                case PlaceGift: return InGiftCertificate;
                case PlaceFeedback: return InFeedback;
                case PlaceReviews: return InReviews;
                case PlaceBuyInOneClick: return InBuyInOneClick;
                case PlaceOther: return InOtherPages;
                case PlaceLogin: return InLogin;
                default: return false;
            }
        }

        /// <summary>
        /// Сколько попыток разрешено без капчи. 0 — капча требуется сразу.
        /// Для входа — обратная совместимость со старым ключом LoginFailedAttempts.
        /// </summary>
        public static int GetAttempts(string place)
        {
            var value = ModuleSettingsProvider.GetSettingValue<int>("Attempts_" + place, ModuleName);

            if (place == PlaceLogin && value == 0)
            {
                var legacy = ModuleSettingsProvider.GetSettingValue<int>("LoginFailedAttempts", ModuleName);
                if (legacy > 0)
                    return legacy;
            }

            return value;
        }

        public static void SetAttempts(string place, int value)
        {
            ModuleSettingsProvider.SetSettingValue("Attempts_" + place, value < 0 ? 0 : value, ModuleName);
        }
    }
}
