using Avalonia.Media;

namespace GUI.Services;

/// <summary>
/// 返回 Fluent UI System Icons 字体的 Unicode glyph。
/// 使用 Regular + Filled 双字体：大多数图标用 Regular，StarFilled 用 Filled。
/// 字体来源：https://github.com/microsoft/fluentui-system-icons (MIT)
/// </summary>
public class FluentUiIconProvider : IIconProvider
{
    static readonly FontFamily RegularFont =
        new("avares://GUI/Assets/Fonts/FluentSystemIcons-Regular.ttf#FluentSystemIcons-Regular");

    static readonly FontFamily FilledFont =
        new("avares://GUI/Assets/Fonts/FluentSystemIcons-Filled.ttf#FluentSystemIcons-Filled");

    public FontFamily GetFontFamily(AppIcon icon) => icon switch
    {
        AppIcon.StarFilled => FilledFont,
        _ => RegularFont,
    };

    public string GetGlyph(AppIcon icon) => icon switch
    {
        AppIcon.Play => "\uf606",              // ic_fluent_play_24_regular
        AppIcon.Pause => "\uf5a2",             // ic_fluent_pause_24_regular
        AppIcon.SkipPrev => "\uf629",          // ic_fluent_previous_24_regular
        AppIcon.SkipNext => "\uf56a",          // ic_fluent_next_24_regular
        AppIcon.Search => "\uf690",            // ic_fluent_search_24_regular
        AppIcon.Settings => "\uf6aa",          // ic_fluent_settings_24_regular
        AppIcon.Folder => "\uf419",            // ic_fluent_folder_24_regular
        AppIcon.FolderOpen => "\uf42f",        // ic_fluent_folder_open_24_regular
        AppIcon.FolderMissing => "\U000F0C61", // ic_fluent_folder_hint_20_regular（无 24px 版本，码点在 Plane 15 PUA）
        AppIcon.AudioFile => "\ueb30",         // ic_fluent_sound_wave_circle_24_regular
        AppIcon.Star => "\uf710",              // ic_fluent_star_24_regular
        AppIcon.StarFilled => "\uf719",        // ic_fluent_star_24_filled
        AppIcon.StarHalfFilled => "\uebaf",    // ic_fluent_star_half_24_regular
        AppIcon.VolumeUp => "\ueb43",          // ic_fluent_speaker_2_24_regular
        AppIcon.Add => "\uf10a",               // ic_fluent_add_24_regular
        AppIcon.Remove => "\uebd1",            // ic_fluent_subtract_24_regular
        AppIcon.SwapVert => "\uf18e",          // ic_fluent_arrow_swap_24_regular
        AppIcon.MusicNote => "\ue852",         // ic_fluent_music_note_1_24_regular
        AppIcon.CollapsedTreeNode => "\uf2b1", // ic_fluent_chevron_right_24_regular
        AppIcon.ExpandedTreeNode => "\uf2a4",  // ic_fluent_chevron_down_24_regular
        AppIcon.Menu => "\uf561",              // ic_fluent_navigation_24_regular
        AppIcon.Close => "\uf36b",             // ic_fluent_dismiss_24_regular
        AppIcon.Warning => "\uf86a",           // ic_fluent_warning_24_regular
        AppIcon.CheckmarkCircle => "\uf299",        // ic_fluent_checkmark_circle_24_regular
        AppIcon.ExclamationCircle => "\uf3f2",      // ic_fluent_error_circle_24_regular（圆圈感叹号）
        _ => string.Empty,
    };
}
