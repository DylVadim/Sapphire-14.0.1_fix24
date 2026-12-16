using System;
using System.IO;
using System.Net;
using System.Text;
using AdvantShop.Diagnostics;
using AdvantShop.Module.YandexSmartCaptcha.Domain;
using Newtonsoft.Json.Linq;

namespace AdvantShop.Module.YandexSmartCaptcha.Service
{
    /// <summary>
    /// Серверная проверка токена Яндекс SmartCaptcha.
    /// Документация: POST https://smartcaptcha.cloud.yandex.ru/validate
    /// </summary>
    public static class YandexSmartCaptchaService
    {
        private const string ValidateUrl = "https://smartcaptcha.cloud.yandex.ru/validate";
        private const int TimeoutMs = 3000;

        /// <summary>
        /// Проверяет токен. При любой технической ошибке (нет ключа, сеть, не-200) —
        /// пропускает пользователя (fail-open), как рекомендует Яндекс, чтобы не блокировать живых людей.
        /// </summary>
        public static bool Validate(string token, string ip)
        {
            if (string.IsNullOrWhiteSpace(token))
                return false;

            var serverKey = YandexSmartCaptchaSettings.ServerKey;
            if (string.IsNullOrWhiteSpace(serverKey))
                return true;

            try
            {
                var postData = "secret=" + Uri.EscapeDataString(serverKey)
                               + "&token=" + Uri.EscapeDataString(token)
                               + (string.IsNullOrWhiteSpace(ip) ? string.Empty : "&ip=" + Uri.EscapeDataString(ip));

                var request = (HttpWebRequest)WebRequest.Create(ValidateUrl);
                request.Method = "POST";
                request.ContentType = "application/x-www-form-urlencoded";
                request.Timeout = TimeoutMs;
                request.ReadWriteTimeout = TimeoutMs;

                var data = Encoding.UTF8.GetBytes(postData);
                request.ContentLength = data.Length;
                using (var stream = request.GetRequestStream())
                {
                    stream.Write(data, 0, data.Length);
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    var body = reader.ReadToEnd();
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        Debug.Log.Error("YandexSmartCaptcha: validate HTTP " + (int)response.StatusCode);
                        return true;
                    }

                    var json = JObject.Parse(body);
                    var status = (string)json["status"];
                    return string.Equals(status, "ok", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (WebException wex)
            {
                var status = wex.Response != null
                    ? ((HttpWebResponse)wex.Response).StatusCode.ToString()
                    : "no-response";
                Debug.Log.Error("YandexSmartCaptcha: validate request error (" + status + ")", wex);
                return true;
            }
            catch (Exception ex)
            {
                Debug.Log.Error("YandexSmartCaptcha: validate error", ex);
                return true;
            }
        }
    }
}
