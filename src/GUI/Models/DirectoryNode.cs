using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GUI.Models;

public partial class DirectoryNode : ObservableObject
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public ObservableCollection<DirectoryNode> Children { get; } = new();
    public int FileCount { get; set; }

    [ObservableProperty] bool _isExpanded;

    // Post-MVP
    public bool IsMissing { get; set; }
    public string? Alias { get; set; }
}
