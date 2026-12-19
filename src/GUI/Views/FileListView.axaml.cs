using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GUI.ViewModels;

namespace GUI.Views;

public partial class FileListView : UserControl
{
    FileListViewModel? _attachedVm;

    public FileListView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_attachedVm != null)
        {
            _attachedVm.ScrollToSelectionRequested -= OnScrollToSelectionRequested;
            _attachedVm = null;
        }

        if (DataContext is FileListViewModel vm)
        {
            _attachedVm = vm;
            vm.ScrollToSelectionRequested += OnScrollToSelectionRequested;
        }
    }

    /// <summary>
    /// 内容数据刷新后把视口滚回选中行（保留浏览位置）。
    /// Post 延迟一帧，等 DataGrid 完成集合重建与布局。
    /// </summary>
    void OnScrollToSelectionRequested()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (FileDataGrid is null) return;
            if (DataContext is FileListViewModel { SelectedFile: { } sel })
            {
                FileDataGrid.ScrollIntoView(sel, null);
            }
        });
    }

    /// <summary>
    /// 排序菜单项点击：MenuFlyout 弹出后不在 Button 可视树下，$parent 绑定不可靠，改用事件转发。
    /// </summary>
    void OnSortMenuItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string key } && DataContext is FileListViewModel vm)
            vm.SetSortCommand.Execute(key);
    }
}
