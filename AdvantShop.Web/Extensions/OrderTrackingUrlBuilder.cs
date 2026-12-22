using System;
using System.Linq;

namespace AdvantShop.Extensions
{
    // Vadim_Dyl_398266929: T-26/T-27 — ссылка «Отследить» рядом с трек-номером в ЛК.
    // Только российские сервисы, без внешних API и синхронизации:
    // 1) приоритет — TrackingUrl способа доставки из админки (шаблон с {0} — подставляется трек-номер);
    // 2) иначе сервис определяется по фактическому названию службы, сохранённому в заказе
    //    (Order.ArchivedShippingName: «СДЭК пункт выдачи (пункты выдачи)», «Почта России (...)», «Деловые Линии»).
    // Для сервисов без подтверждённого GET-параметра — ссылка на их страницу отслеживания (номер копируется кнопкой).
    // Нераспознанные службы — без ссылки (возвращаем null).
    public static class OrderTrackingUrlBuilder
    {
        private sealed class Rule
        {
            public string[] Keywords;
            public string UrlTemplate;
        }

        private static readonly Rule[] Rules =
        {
            new Rule { Keywords = new[] { "сдэк", "cdek" }, UrlTemplate = "https://www.cdek.ru/ru/tracking?order_id={0}" },
            new Rule { Keywords = new[] { "почта россии", "ems" }, UrlTemplate = "https://www.pochta.ru/tracking?barcode={0}" },
            new Rule { Keywords = new[] { "деловые линии", "dellin" }, UrlTemplate = "https://www.dellin.ru/tracking/" },
            new Rule { Keywords = new[] { "байкал" }, UrlTemplate = "https://www.baikalsr.ru/tools/tracking/" },
            new Rule { Keywords = new[] { "энергия" }, UrlTemplate = "https://nrg-tk.pro/client/tracking/" },
            new Rule { Keywords = new[] { "желдорэкспедиция" }, UrlTemplate = "https://www.jde.ru/online/tracking.html" },
            new Rule { Keywords = new[] { "тк кит", "tk-kit" }, UrlTemplate = "https://tk-kit.ru/tracking" },
            new Rule { Keywords = new[] { "pony" }, UrlTemplate = "https://www.ponyexpress.ru/tracking/" },
        };

        public static string Build(string shippingName, string trackNumber, string methodTrackingUrl = null)
        {
            var track = NormalizeTrack(trackNumber);
            if (track.Length == 0)
                return null;

            if (!string.IsNullOrWhiteSpace(methodTrackingUrl))
                return methodTrackingUrl.Trim().Replace("{0}", Uri.EscapeDataString(track));

            var name = (shippingName ?? string.Empty).ToLowerInvariant();
            if (name.Length == 0)
                return null;

            var rule = Rules.FirstOrDefault(r => r.Keywords.Any(k => name.Contains(k)));
            return rule == null ? null : rule.UrlTemplate.Replace("{0}", Uri.EscapeDataString(track));
        }

        private static string NormalizeTrack(string trackNumber)
        {
            if (string.IsNullOrWhiteSpace(trackNumber))
                return string.Empty;

            return new string(trackNumber.Where(c => !char.IsWhiteSpace(c)).ToArray());
        }
    }
}
