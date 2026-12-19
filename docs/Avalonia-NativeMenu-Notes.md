# Avalonia NativeMenu on macOS 踩坑笔记

> 本文档记录 Avalonia `NativeMenu` / `NativeMenuItem` 在 macOS 上的已知坑位与正确用法。
> 项目实现参考：`src/GUI/Views/MainWindow.axaml.cs`、`src/GUI/App.axaml.cs`。

## 核心坑：绑定拿不到 DataContext

`NativeMenu`/`NativeMenuItem` 不在普通视觉/逻辑控件树里，`Header="{Binding ...}"` 这类依赖 `Window.DataContext` 的绑定很容易拿不到上下文；严重时不是单个菜单项为空，而是整组 native menu 不显示。

**对策**：菜单内容尽量在 code-behind 中直接设置，不要依赖 XAML 绑定。

## 动态菜单文案（如语言切换）

需要动态菜单文案时，优先在 code-behind 中缓存 `NativeMenuItem` 引用，订阅 `LocalizationService.Instance.PropertyChanged`，在 `PropertyName == "Item[]"` 时手动刷新 `Header`。

## XAML 挂载点 + code-behind 填充

如果菜单内容放到 code-behind，XAML 中仍建议保留一个空的 `<NativeMenu.Menu><NativeMenu /></NativeMenu.Menu>` 挂载点，让 Avalonia 在加载窗口时建立 native menu 导出路径；code-behind 再通过 `NativeMenu.GetMenu(this) ?? new NativeMenu()` 复用/创建菜单并填充内容。

## API 用法

- 子菜单通过 `NativeMenuItem.Menu = childNativeMenu` 设置；添加项可用 `NativeMenu.Add(item)`。
- 窗口级菜单最后用 `NativeMenu.SetMenu(this, menu)` 重新挂回窗口。
- 参数化命令通过 `NativeMenuItem.CommandParameter` 传参。`NativeMenuItem` 没有 DataContext，不能依赖 XAML 绑定，需在 code-behind 直接设置。

## DataContext 时机

`DataContext` 可能在 `MainWindow` 构造之后才赋值（当前由 `App.axaml.cs` 创建窗口并设置 `DataContext`），所以菜单命令绑定也应在 `DataContextChanged` 后刷新，例如把 `NativeMenuItem.Command` 设为 `MainWindowViewModel.CleanOrphanedArtworkCommand`。

## ⚠️ 禁止在 `Opened` 事件中调用 `SetMenu` 或设置 `Command`

原因：

- 构造函数执行时原生窗口不存在，`SetMenu` 只是写附加属性，原生构建被推迟；到 `Opened` 时原生窗口已存在，`SetMenu` 会立即触发完整的 `NSMenu` 重建。
- 同帧内多次 `SetMenu`（即使设的是同一个 managed 对象）会导致原生菜单构建冲突，整组菜单消失。
- 设置 `NativeMenuItem.Command` 时 Avalonia 会订阅 `CanExecuteChanged` 并评估 `CanExecute`，内部可能触发跨线程 UI 访问（`System.InvalidOperationException: The calling thread cannot access this object because a different thread owns it.`）。该异常在 `Opened` 事件中会被静默吞掉，导致事件处理中断、后续菜单初始化未执行，菜单不显示。
- 这是一类"薛定谔 bug"：断点或 try-catch 会改变线程调度时序，影响复现概率。加 try-catch 后异常被吞掉但不阻断执行流，菜单可能"恢复正常"。

**正确做法**：

- `SetMenu` 只在构造阶段（所有 `NativeMenuItem` 添加完毕后）调用一次；
- `Command` 只通过 `DataContextChanged` 事件设置；
- `Opened` 中仅刷新 `Header`。

参看 `src/GUI/Views/MainWindow.axaml.cs` 的实现。

## NativeMenu 架构模式（见 `MainWindow.axaml.cs`）

- 窗口级只需要**一个** `NativeMenu` 作为 0 级根容器。
- 1 级 `NativeMenuItem`（菜单栏可见项）直接加到根容器；为其 `Menu` 属性赋一个新的 `NativeMenu`（子菜单容器），往里加 `NativeMenuItem` 形成下拉子菜单。

## Application 级 NativeMenu 的 AXAML 定义与 code-behind 访问

- `x:Name` 在 `NativeMenuItem` 上不可用——它不是 `Control`，没有 `Name` 属性，XAML 编译器不会生成代码隐藏字段。Avalonia 报错：`Unable to resolve suitable regular or attached property Name on type Avalonia.Controls.NativeMenuItem`。
- `Application` 类没有 `FindName()` 方法（只有 `FindResource()`），无法通过名称查找 AXAML 中定义的元素。
- **正确做法**：AXAML 中定义 `<NativeMenu>` 结构（不使用 `x:Name`），code-behind 中通过 `NativeMenu.GetMenu(this)` 获取菜单，再用 `menu.ToList()` 按索引访问子项来缓存 `NativeMenuItem` 引用。
- **顺序差异**：Application 级菜单中，AXAML 定义的项出现在 macOS 系统项（Services、Hide、Show All、Quit）**之前**；而 code-behind 中 `NativeMenu.Add()` 追加的项出现在系统项**之后**。若需要自定义项在顶部，应使用 AXAML 定义。

## 验证方式

macOS 菜单栏验证不能只看 `dotnet build`；需要实际运行 GUI 检查菜单栏。使用 `osascript` 读取菜单栏会需要系统"辅助访问"权限，权限不足会报 `"osascript"不允许辅助访问。(-1719)`。

推荐使用 cua-driver 的 `get_window_state` + `click` 等操作验证（不受辅助访问权限限制），详见 AGENTS.md「AI 助手工具说明」。
