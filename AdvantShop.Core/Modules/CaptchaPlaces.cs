using System.Linq;
using AdvantShop.Core.Modules.Interfaces;

namespace AdvantShop.Core.Modules
{
    /// <summary>
    /// Проверка, включена ли внешняя капча (модуль) для конкретного места.
    /// </summary>
    public static class CaptchaPlaces
    {
        public static bool IsEnabled(string place)
        {
            var modules = AttachedModules.GetModuleInstances<ICaptchaPlaceProvider>();
            return modules != null && modules.Any(m => m.IsPlaceEnabled(place));
        }
    }
}
