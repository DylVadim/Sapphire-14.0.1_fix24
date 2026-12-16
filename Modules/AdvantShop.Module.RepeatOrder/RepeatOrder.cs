using AdvantShop.Core.Modules;
using AdvantShop.Core.Modules.Interfaces;
using System.Collections.Generic;
using System.Globalization;

namespace AdvantShop.Module.RepeatOrder
{
    public class RepeatOrder : IModule, IAdminModuleSettings, IModuleBundles
    {
        public static string ModuleName
        {
            get
            {
                return CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "ru" ? "Повторный заказ" : "Repeat order";
            }
        }

        string IModule.ModuleName { get { return ModuleName; } }

        public static string ModuleStringId { get { return "RepeatOrder"; } }

        string IModule.ModuleStringId { get { return ModuleStringId; } }

        public bool IsMobileAdminReady => false;

        public List<ModuleSettingTab> AdminSettings
        {
            get
            {
                return new List<ModuleSettingTab>
                {
                    new ModuleSettingTab
                    {
                        Title = "Обратная связь",
                        Controller = "RepeatOrderAdmin",
                        Action = "Feedback"
                    }
                };
            }
        }

        public bool CheckAlive() { return true; }

        public bool InstallModule() { return Service.RepeatOrderService.Install(); }

        public bool UninstallModule() { return Service.RepeatOrderService.UnInstall(); }

        public bool UpdateModule() { return Service.RepeatOrderService.Update(); }

        #region IModuleBundles

        public List<string> GetCssBundles()
        {
            return null;
        }

        public List<string> GetJsBundles()
        {
            return new List<string>() { "~/modules/repeatorder/content/scripts/client-script.js?" + Service.RepeatOrderSettings.Version };
        }

        #endregion
    }
}
