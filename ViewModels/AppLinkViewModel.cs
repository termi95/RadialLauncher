using RadialLauncher.Models;

namespace RadialLauncher.ViewModels
{
    public class AppLinkViewModel : AppLink
    {
        public AppLinkViewModel() { }

        public AppLinkViewModel(AppLink src)
        {
            Name = src.Name;
            Path = src.Path;
            Args = src.Args;
            Icon = src.Icon;
            Hotkey = src.Hotkey;
        }

        public bool IsIconSet { get { return !string.IsNullOrEmpty(Icon); } }
        public bool IsArgsSet { get { return !string.IsNullOrEmpty(Args); } }
    }
}
