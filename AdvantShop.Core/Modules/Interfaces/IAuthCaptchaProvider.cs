namespace AdvantShop.Core.Modules.Interfaces
{
    /// <summary>
    /// Провайдер альтернативной капчи для входа (вместо BotDetect).
    /// Реализуется модулем; ядро (AuthCaptchaHandler) использует его порог и проверку токена.
    /// </summary>
    public interface IAuthCaptchaProvider
    {
        /// <summary>Включена ли капча входа в модуле (модуль активен и настроен).</summary>
        bool IsEnabled { get; }

        /// <summary>Сколько попыток входа разрешено без капчи (0 — капча требуется сразу).</summary>
        int MaxAttempts { get; }
    }
}
