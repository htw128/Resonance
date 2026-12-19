using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using GUI.Services;
using GUI.ViewModels;

namespace GUI.Views;

public partial class MetadataPanelView : UserControl
{
    public MetadataPanelView()
    {
        InitializeComponent();
    }

    void OnNewTagKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MetadataPanelViewModel vm)
        {
            vm.ConfirmAddTagCommand.Execute(null);
        }
        else if (e.Key == Key.Escape && DataContext is MetadataPanelViewModel vm2)
        {
            vm2.CancelAddTagCommand.Execute(null);
        }
    }

    /// <summary>
    /// 元数据 TextBox 失去焦点时落库并刷新 FileListView。
    /// </summary>
    void OnFieldLostFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MetadataPanelViewModel vm) vm.SaveField();
    }

    /// <summary>
    /// 「添加字段」按钮点击：弹出 Flyout 显示当前隐藏的字段列表，点击后揭示。
    /// </summary>
    void ShowAddFieldFlyout(object? sender, RoutedEventArgs e) //这个不能加到ViewModel中么？axaml中用binding command
    {
        if (sender is not Button btn) return;
        if (DataContext is not MetadataPanelViewModel vm) return;
        if (btn.Tag is not string groupName) return;

        ObservableCollection<MetadataFieldVm>? group = vm.GetGroupByName(groupName);
        if (group == null) return;

        List<MetadataFieldVm> hidden = vm.GetHiddenFields(group);

        Flyout flyout = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };

        if (hidden.Count == 0)
        {
            flyout.Content = new TextBlock
            {
                Text = LocalizationService.Instance["NoHiddenFields"],
                Margin = new Thickness(8),
                FontSize = 11,
            };
        }
        else
        {
            StackPanel panel = new() { Spacing = 2 };
            foreach (MetadataFieldVm field in hidden)
            {
                MetadataFieldVm captured = field;
                Button fieldBtn = new()
                {
                    Content = field.Label,
                    FontSize = 11,
                    Padding = new Thickness(8, 4),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Cursor = new Cursor(StandardCursorType.Hand),
                };
                fieldBtn.Click += (_, _) =>
                {
                    vm.RevealFieldCommand.Execute(captured);
                    flyout.Hide();
                };
                panel.Children.Add(fieldBtn);
            }
            flyout.Content = panel;
        }

        flyout.ShowAt(btn);
    }
}
