using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using GUI.Models;
using GUI.Services;
using GUI.ViewModels;

namespace GUI.Views;

public partial class MainWindow : Window
{
    NativeMenu _rootNativeMenu = null!;

    IReadOnlyList<AppMenuItem> _topLevelMenuItems = null!;
    readonly List<AppMenuItem> _allMenuItems = [];
    readonly Dictionary<AppMenuItem, NativeMenuItem> _nativeItems = [];
    readonly Dictionary<AppMenuItem, MenuItem> _windowsItems = [];

    /// <summary>Toast 之间的垂直间距（设计稿未规定，取 12px）。</summary>
    const double ToastGap = 12;

    /// <summary>量不到实际高度时的兜底高度，等于设计稿 Toast 高度。</summary>
    const double ToastFallbackHeight = 80;

    /// <summary>Toast 视图表（ViewModel → 视图），用于排布位置、计算高度与移除。</summary>
    readonly Dictionary<ToastMessageViewModel, ToastMessageView> _toastViews = [];

    ObservableCollection<ToastMessageViewModel>? _toasts;

    /// <summary>防止 LayoutUpdated → ArrangeToasts → 触发布局 → LayoutUpdated 的递归。</summary>
    bool _arrangingToasts;

    public MainWindow()
    {
        InitializeComponent();
        InitializeMenuModel();
        InitializeNativeMenu();
        InitializeWindowsMenuBar();
        UpdateMenuHeaders();
        UpdateMenuCommands();

        DataContextChanged += (_, _) =>
        {
            UpdateMenuCommands();
            AttachToastHost();
        };
        LocalizationService.Instance.PropertyChanged += OnLocalizationChanged;
        InitializeToastHost();
        SizeChanged += (_, e) =>
        {
            //Console.WriteLine($"[Window SizeChanged] Width={e.NewSize.Width:F1}, Height={e.NewSize.Height:F1}");
            // 测试代码
        };
        Opened += (_, _) =>
        {
            UpdateMenuHeaders();
        };
        Closed += (_, _) => LocalizationService.Instance.PropertyChanged -= OnLocalizationChanged;
    }

    /// <summary>
    /// 收集菜单模型：MainMenuDefinition 是 macOS 与 Windows 两端菜单的唯一内容来源。
    /// </summary>
    void InitializeMenuModel()
    {
        _topLevelMenuItems = MainMenuDefinition.Build();

        foreach (AppMenuItem item in _topLevelMenuItems)
        {
            CollectMenuItems(item);
        }
    }

    void CollectMenuItems(AppMenuItem item)
    {
        _allMenuItems.Add(item);

        if (item.Children is null) return;

        foreach (AppMenuItem child in item.Children)
        {
            CollectMenuItems(child);
        }
    }

    void InitializeNativeMenu()
    {
        _rootNativeMenu = NativeMenu.GetMenu(this) ?? [];

        foreach (AppMenuItem definition in _topLevelMenuItems)
        {
            _rootNativeMenu.Add(CreateNativeMenuItem(definition));
        }

        NativeMenu.SetMenu(this, _rootNativeMenu);
    }

    NativeMenuItem CreateNativeMenuItem(AppMenuItem definition)
    {
        if (definition.IsSeparator)
        {
            return new NativeMenuItem { Header = "-" };
        }

        NativeMenuItem item = new();

        if (definition.Children is not null)
        {
            NativeMenu subMenu = [];

            foreach (AppMenuItem child in definition.Children)
            {
                subMenu.Add(CreateNativeMenuItem(child));
            }

            item.Menu = subMenu;
        }

        _nativeItems[definition] = item;
        return item;
    }

    /// <summary>
    /// 非 macOS 端（Windows/Linux）：把同一份菜单模型渲染为行内菜单栏（原生 App 风格）。
    /// 默认收起；点击汉堡按钮后展开并隐藏汉堡按钮与搜索框；
    /// 焦点/指针离开菜单（点击菜单外区域、Esc、窗口失活）时自动收起并恢复。
    /// </summary>
    void InitializeWindowsMenuBar()
    {
        if (OperatingSystem.IsMacOS()) return;

        foreach (AppMenuItem definition in _topLevelMenuItems)
        {
            WindowsMenuBar.Items.Add(CreateWindowsMenuItem(definition));
        }

        WindowsMenuButton.Click += (_, _) => SetWindowsMenuBarVisible(true);

        // 子菜单 popup 关闭后，若指针已不在菜单栏上，则整体收起。
        // 用 Post 延迟一帧，兼容「鼠标从数据库移到 Debug」等连续浏览场景。
        WindowsMenuBar.Closed += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!WindowsMenuBar.IsPointerOver)
                {
                    SetWindowsMenuBarVisible(false);
                }
            });
        };

        // 点击菜单栏外区域（无 popup 打开时）直接收起
        PointerPressed += OnWindowPointerPressed;

        // 窗口失活时收起
        Deactivated += (_, _) => SetWindowsMenuBarVisible(false);
    }

    void SetWindowsMenuBarVisible(bool visible)
    {
        // 平台守卫：窗口级事件（Deactivated 等）在 macOS 上也会走到这里，
        // 直接设置 IsVisible 会覆盖 XAML 中 OnPlatform 的初始值导致汉堡按钮误显示。
        if (OperatingSystem.IsMacOS()) return;

        WindowsMenuBar.IsVisible = visible;
        SearchBorder.IsVisible = !visible;
        WindowsMenuButton.IsVisible = !visible;

        if (visible)
        {
            // 延迟一帧等待布局完成，让键盘焦点进入菜单栏（Win32 行为：可方向键导航、Esc 关闭）
            Dispatcher.UIThread.Post(() => WindowsMenuBar.Focus());
        }
    }

    void OnWindowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!WindowsMenuBar.IsVisible) return;

        Point position = e.GetPosition(WindowsMenuBar);
        bool insideMenuBar = position.X >= 0 && position.Y >= 0
                             && position.X <= WindowsMenuBar.Bounds.Width
                             && position.Y <= WindowsMenuBar.Bounds.Height;

        if (!insideMenuBar)
        {
            SetWindowsMenuBarVisible(false);
        }
    }

    Control CreateWindowsMenuItem(AppMenuItem definition)
    {
        if (definition.IsSeparator)
        {
            return new Separator();
        }

        MenuItem item = new();

        if (definition.Children is not null)
        {
            foreach (AppMenuItem child in definition.Children)
            {
                item.Items.Add(CreateWindowsMenuItem(child));
            }
        }

        _windowsItems[definition] = item;
        return item;
    }

    /// <summary>
    /// Toast 宿主的常驻设置：条目高度可能因文案换行在布局后变化，布局更新时重排一次，
    /// 保证多条 Toast 之间不会重叠。
    /// </summary>
    void InitializeToastHost()
    {
        ToastHost.LayoutUpdated += (_, _) =>
        {
            if (_arrangingToasts) return;
            ArrangeToasts(animate: true);
        };

        AttachToastHost();
    }

    /// <summary>绑定（或切换）当前 ViewModel 的 Toast 集合，并把已有 Toast 补齐。</summary>
    void AttachToastHost()
    {
        if (_toasts is not null)
        {
            _toasts.CollectionChanged -= OnToastsChanged;
        }

        _toasts = (DataContext as MainWindowViewModel)?.Toasts;

        if (_toasts is not null)
        {
            _toasts.CollectionChanged += OnToastsChanged;
        }

        ToastHost.Children.Clear();
        _toastViews.Clear();

        if (_toasts is null) return;

        for (int i = 0; i < _toasts.Count; i++)
        {
            CreateToastView(_toasts[i], i, animate: false);
        }

        ArrangeToasts(animate: false);
    }

    void OnToastsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewItems is not null:
                for (int i = 0; i < e.NewItems.Count; i++)
                {
                    if (e.NewItems[i] is ToastMessageViewModel added)
                    {
                        CreateToastView(added, e.NewStartingIndex + i, animate: true);
                    }
                }

                ArrangeToasts(animate: true);
                break;

            case NotifyCollectionChangedAction.Remove when e.OldItems is not null:
                foreach (object item in e.OldItems)
                {
                    if (item is ToastMessageViewModel removed)
                    {
                        RemoveToastView(removed);
                    }
                }

                ArrangeToasts(animate: true);
                break;

            case NotifyCollectionChangedAction.Reset:
                ToastHost.Children.Clear();
                _toastViews.Clear();
                break;
        }
    }

    /// <summary>创建一条 Toast 的视图并挂到宿主上；animate 为 false 时直接摆好不做进场动画。</summary>
    void CreateToastView(ToastMessageViewModel viewModel, int index, bool animate)
    {
        ToastMessageView view = new() { DataContext = viewModel };

        _toastViews[viewModel] = view;

        if (index < 0 || index > ToastHost.Children.Count) index = ToastHost.Children.Count;
        ToastHost.Children.Insert(index, view);

        // 先量一次：宽度固定（与 Toast 同宽），高度取决于文案行数，量完才能算出下方 Toast 的新位置
        view.Measure(new Size(ToastHost.Width, double.PositiveInfinity));

        if (!animate)
        {
            SetWithoutTransitions(view, () =>
            {
                view.Opacity = 1;
                view.Margin = default;
            });
            return;
        }

        // 新 Toast：从上方 8px 处淡入，再由 ArrangeToasts 推到目标位置（Margin 过渡负责非线性缓动）
        SetWithoutTransitions(view, () =>
        {
            view.Opacity = 0;
            view.Margin = new Thickness(0, -8, 0, 0);
        });

        Dispatcher.UIThread.Post(() => view.Opacity = 1, DispatcherPriority.Render);
    }

    /// <summary>淡出后从宿主移除；其余 Toast 的位置由随后的 ArrangeToasts 平滑上移。</summary>
    void RemoveToastView(ToastMessageViewModel viewModel)
    {
        if (!_toastViews.Remove(viewModel, out ToastMessageView? view)) return;

        view.Opacity = 0;
        DispatcherTimer.RunOnce(() => ToastHost.Children.Remove(view), TimeSpan.FromMilliseconds(200));
    }

    /// <summary>
    /// 按 <see cref="MainWindowViewModel.Toasts"/> 的顺序自上而下排布：每条 Toast 用 Margin.Top 定位，
    /// Margin 的过渡动画（见 ToastMessageView 的 Transitions）让位置变化表现为先快后慢的移动。
    /// </summary>
    void ArrangeToasts(bool animate)
    {
        if (_toasts is null) return;

        _arrangingToasts = true;

        try
        {
            double offset = 0;

            foreach (ToastMessageViewModel viewModel in _toasts)
            {
                if (!_toastViews.TryGetValue(viewModel, out ToastMessageView? view)) continue;

                double height = view.Bounds.Height > 0 ? view.Bounds.Height : view.DesiredSize.Height;
                if (height <= 0) height = ToastFallbackHeight;

                Thickness target = new(0, offset, 0, 0);

                if (animate)
                {
                    if (view.Margin != target) view.Margin = target;
                }
                else
                {
                    SetWithoutTransitions(view, () => view.Margin = target);
                }

                offset += height + ToastGap;
            }
        }
        finally
        {
            _arrangingToasts = false;
        }
    }

    /// <summary>临时摘掉 Transitions 再改属性，用于「不要动画」的初始摆位。</summary>
    static void SetWithoutTransitions(AvaloniaObject target, Action action)
    {
        if (target is not Animatable animatable)
        {
            action();
            return;
        }

        Transitions? transitions = animatable.Transitions;
        animatable.Transitions = null;
        try
        {
            action();
        }
        finally
        {
            animatable.Transitions = transitions;
        }
    }

    void UpdateMenuCommands()
    {
        MainWindowViewModel? vm = DataContext as MainWindowViewModel;

        foreach (AppMenuItem definition in _allMenuItems)
        {
            if (definition.CommandKind == CommandKind.None) continue;

            ICommand? command = ResolveCommand(definition.CommandKind, vm);
            if (command is null) continue;

            if (_nativeItems.TryGetValue(definition, out NativeMenuItem? nativeItem))
            {
                nativeItem.Command = command;
                nativeItem.CommandParameter = definition.CommandParameter;
            }

            if (_windowsItems.TryGetValue(definition, out MenuItem? windowsItem))
            {
                windowsItem.Command = command;
                windowsItem.CommandParameter = definition.CommandParameter;
            }
        }
    }

    ICommand? ResolveCommand(CommandKind kind, MainWindowViewModel? vm) => kind switch
    {
        CommandKind.ScanFolder => new ScanFolderCommand(this),
        CommandKind.CleanOrphanedArtwork => vm?.CleanOrphanedArtworkCommand,
        CommandKind.OpenDatabaseFolder => vm?.OpenDatabaseFolderCommand,
        CommandKind.OpenSettings => vm?.OpenSettingsCommand,
        CommandKind.SuccessToast => vm?.PopUpToastCommand,
        CommandKind.WarningToast => vm?.PopUpToastCommand,
        CommandKind.ErrorToast => vm?.PopUpToastCommand,
        CommandKind.SwitchEnglish => vm?.SwitchCultureCommand,
        CommandKind.SwitchChinese => vm?.SwitchCultureCommand,
        _ => null,
    };

    void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Item[]")
        {
            UpdateMenuHeaders();
        }
    }

    void UpdateMenuHeaders()
    {
        LocalizationService localization = LocalizationService.Instance;

        foreach (AppMenuItem definition in _allMenuItems)
        {
            if (definition.IsSeparator) continue;

            string header = definition.HeaderKey is not null
                ? localization[definition.HeaderKey]
                : definition.Header ?? string.Empty;

            if (_nativeItems.TryGetValue(definition, out NativeMenuItem? nativeItem))
            {
                nativeItem.Header = header;
            }

            if (_windowsItems.TryGetValue(definition, out MenuItem? windowsItem))
            {
                windowsItem.Header = header;
            }
        }
    }

    /// <summary>Alt 已按下且尚未被组合键使用；释放时若仍有效则激活菜单栏（Win32 行为）。</summary>
    bool _altMenuActivationPending;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // 仅记录 Alt 按下，不立即展开：等 KeyUp 确认期间没有组合键才激活
        if (OperatingSystem.IsWindows() &&
            e.Key is Key.LeftAlt or Key.RightAlt &&
            e.KeyModifiers == KeyModifiers.Alt)
        {
            _altMenuActivationPending = true;
            return;
        }

        // 仅 Alt 修饰下按了其他键 → 该次 Alt 已用于组合键，取消激活资格；
        // 不设 Handled，让未来的 Alt+字母快捷键照常处理
        if (OperatingSystem.IsWindows() && e.KeyModifiers == KeyModifiers.Alt)
        {
            _altMenuActivationPending = false;
        }

        if (e.Key == Key.Escape && WindowsMenuBar.IsVisible)
        {
            SetWindowsMenuBarVisible(false);
            e.Handled = true;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        // 单独按下 Alt（期间没有其他键）后释放 → 激活菜单栏
        if (e.Key is Key.LeftAlt or Key.RightAlt && _altMenuActivationPending)
        {
            _altMenuActivationPending = false;
            SetWindowsMenuBarVisible(true);
        }
    }

    public async void TriggerScanFolderPicker()
    {
        if (DataContext is not MainWindowViewModel vm) return;

        IReadOnlyList<IStorageFolder> folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = LocalizationService.Instance["SelectAudioDirectory"],
            AllowMultiple = false,
        });

        if (folders.Count > 0)
        {
            string path = folders[0].Path.LocalPath;
            vm.RequestScan(path);
        }
    }

    sealed class ScanFolderCommand : ICommand
    {
        readonly MainWindow _window;
#pragma warning disable CS0067
        public event EventHandler? CanExecuteChanged;
#pragma warning restore CS0067

        public ScanFolderCommand(MainWindow window)
        {
            _window = window;
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            _window.TriggerScanFolderPicker();
        }
    }
}
