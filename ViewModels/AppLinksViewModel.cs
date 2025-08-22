using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RadialLauncher.Models;
using RadialLauncher.Services;

namespace RadialLauncher.ViewModels
{
    public partial class AppLinksViewModel : ViewModelBase
    {
    public ObservableCollection<AppLinkViewModel> Links { get; }

        public AppLinksViewModel()
        {
            Links = new ObservableCollection<AppLinkViewModel>(SettingsService.config!.Apps.Select(a => new AppLinkViewModel(a)));
        }
    }
}
