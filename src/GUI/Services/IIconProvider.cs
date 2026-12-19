using Avalonia.Media;

namespace GUI.Services;

public enum AppIcon
{
    Play,
    Pause,
    SkipPrev,
    SkipNext,
    Search,
    Settings,
    Folder,
    FolderOpen,
    FolderMissing,
    AudioFile,
    Star,
    StarFilled,
    StarHalfFilled,
    VolumeUp,
    Add,
    Remove,
    SwapVert,
    MusicNote,
    CollapsedTreeNode,
    ExpandedTreeNode,
    Menu,
    Close,
    Warning,
    CheckmarkCircle,
    ExclamationCircle,
}

public interface IIconProvider
{
    string GetGlyph(AppIcon icon);
    FontFamily GetFontFamily(AppIcon icon);
}
