using System.Collections.Generic;

namespace AdvantShop.Module.YandexSmartCaptcha.Models.Settings
{
    public class SettingsModel
    {
        public bool Enabled { get; set; }
        public string ClientKey { get; set; }
        public string ServerKey { get; set; }

        public bool InCheckout { get; set; }
        public bool InRegistration { get; set; }
        public bool InSmsConfirmation { get; set; }
        public bool InPreOrder { get; set; }
        public bool InGiftCertificate { get; set; }
        public bool InFeedback { get; set; }
        public bool InReviews { get; set; }
        public bool InBuyInOneClick { get; set; }
        public bool InOtherPages { get; set; }

        public bool InLogin { get; set; }

        /// <summary>Пороги попыток по местам: ключ — place, значение — число попыток (0 = сразу).</summary>
        public Dictionary<string, int> Attempts { get; set; }
    }
}
