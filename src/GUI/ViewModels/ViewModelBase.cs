using CommunityToolkit.Mvvm.ComponentModel;
using GUI.Services;

namespace GUI.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public LocalizationService Loc => LocalizationService.Instance;
    protected PreferencesService Prefs => PreferencesService.Instance;
}
