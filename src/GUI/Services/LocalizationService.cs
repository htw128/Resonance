using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using OCES.Resonance.Core;

namespace GUI.Services;

public sealed class LocalizationService : ObservableObject
{
    static readonly Assembly Assembly = typeof(LocalizationService).Assembly;

    public static LocalizationService Instance { get; } = new();
    readonly ResourceManager _resourceManager;

    CultureInfo _currentCulture = CultureInfo.GetCultureInfo("zh-CN");

    public CultureInfo CurrentCulture
    {
        get => _currentCulture;
        set
        {
            string key = value.Name;
            if (key != "zh-CN" && key != "en-US")
                key = "zh-CN";

            if (!SetProperty(ref _currentCulture, CultureInfo.GetCultureInfo(key)))
                return;

            CultureInfo.CurrentCulture = _currentCulture;
            CultureInfo.CurrentUICulture = _currentCulture;
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        }
    }

    public IReadOnlyList<CultureInfo> SupportedCultures { get; }

    LocalizationService()
    {
        _resourceManager = new ResourceManager("GUI.Assets.Locale", Assembly);

        SupportedCultures = new ReadOnlyCollection<CultureInfo>(
        [
            CultureInfo.GetCultureInfo("zh-CN"),
            CultureInfo.GetCultureInfo("en-US"),
        ]);

        LoadCulturePreference();
    }

    public string this[string key]
    {
        get
        {
            try { return _resourceManager.GetString(key, _currentCulture) ?? $"<{key}>"; }
            catch (MissingManifestResourceException) { return $"<{key}>"; }
        }
    }

    public string GetFormatted(string key, params object[] args)
    {
        try { return string.Format(_currentCulture, this[key], args); }
        catch { return this[key]; }
    }

    void LoadCulturePreference()
    {
        string lang = PreferencesService.Instance.Gui.Language;
        if (lang is "zh-CN" or "en-US")
        {
            CurrentCulture = CultureInfo.GetCultureInfo(lang);
        }
    }

    public void SaveCulturePreference()
    {
        PreferencesService.Instance.Gui.Language = _currentCulture.Name;
        PreferencesManager.Save();
    }
}
