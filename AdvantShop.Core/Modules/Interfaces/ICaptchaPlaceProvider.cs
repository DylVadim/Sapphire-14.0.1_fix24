namespace AdvantShop.Core.Modules.Interfaces
{
    /// <summary>
    /// Провайдер внешней капчи для конкретных мест (регистрация, checkout, отзывы и т.д.).
    /// Ядро и модули используют его, чтобы не показывать и не проверять BotDetect,
    /// когда для места подключена альтернативная капча.
    /// </summary>
    public interface ICaptchaPlaceProvider
    {
        bool IsPlaceEnabled(string place);
    }
}
