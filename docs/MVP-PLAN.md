# MVP UI 重做实施方案

> **状态：进行中**（2026-07-07 起实施）
> 设计 mockup：根目录 `MainWindow.html`（自定义 Material 3 暗色主题）
> 决策来源：思谦 2026-07-06

## 架构新增

| # | 文件 | 说明 |
|---|---|---|
| 1 | `src/GUI/Services/IIconProvider.cs` | 图标服务接口。枚举 `AppIcon`（Play、Pause、SkipPrev、SkipNext、Search、Settings、Folder、FolderOpen、FolderMissing、AudioFile、Star、StarFilled、VolumeUp、Add、Remove、ChevronRight、ExpandMore 等）；方法 `GetGlyph(AppIcon)` 返回字体 glyph 字符串 |
| 2 | `src/GUI/Services/MaterialSymbolsIconProvider.cs` | 保留的备选实现：返回 Material Symbols 字体的 glyph。已不再作为默认 Provider，保留用于未来图标集切换功能测试。**勿删**（见 AGENTS.md Known Issues） |
| 2b | `src/GUI/Services/FluentUiIconProvider.cs` | 默认 Provider：返回 Fluent UI System Icons 字体的 glyph。Regular + Filled 双字体，`GetFontFamily(AppIcon)` 按图标返回对应字体 |
| 3 | `src/GUI/Services/IconService.cs` | 静态工厂 `IIconProvider Instance`，默认返回 `FluentUiIconProvider` |
| 4 | `src/GUI/Assets/Fonts/FluentSystemIcons-Regular.ttf` + `FluentSystemIcons-Filled.ttf` | Fluent UI System Icons 字体文件（Regular + Filled）。`MaterialSymbolsOutlined.ttf` 保留，勿删 |

## NuGet 新增

- `Avalonia.Controls.DataGrid`（版本与 Avalonia 主包一致）

## 实施顺序

按照依赖关系，从底层到上层依次实施：

### Phase 1 — Core 层（数据库 + 模型）

| # | 文件 | 改动 |
|---|---|---|
| 1 | `src/Core/Database.cs` | 新增 `GetDirectoryTree()`（从 `directory` 字段提取所有唯一目录路径，按 `/` 拆分构建层级树）；新增 `GetKeywordCounts()`（返回 `Dictionary<string, int>`，每个 keyword 的文件计数） |
| 2 | `src/Core/AudioMetadataReader.cs` | 补充读取 `Scene`、`Take` 字段（ATL 路径待确认，可能 `bext.scene` / `ixml.USER.SCENE` 等）；补充 `Originator` 映射 |

### Phase 2 — 模型 & 服务层

| # | 文件 | 改动 |
|---|---|---|
| 3 | `src/GUI/Models/DirectoryNode.cs` | 新模型：`Name`、`Path`、`Children`（`ObservableCollection<DirectoryNode>`）、`FileCount`、`IsExpanded`、`IsMissing`（Post-MVP）、`Alias`（Post-MVP） |
| 4 | `src/GUI/ViewModels/TagTreeViewModel.cs` → `TagTreeNode` | 扩展 `Count` 属性（`int`）和 `Color` 属性（从 Name hash 生成 brush） |
| 5 | `src/GUI/Services/SyncChannel.cs` | 新增：`GlobalSearchText`、`FileList`（`ObservableCollection<AudioFileMeta>?` 引用，供 Prev/Next 导航）、`SelectedIndex` |
| 6 | `src/GUI/Services/IIconProvider.cs` | 新建 |
| 7 | `src/GUI/Services/MaterialSymbolsIconProvider.cs` | 新建 |
| 8 | `src/GUI/Services/IconService.cs` | 新建 |
| 9 | `src/GUI/Converters/ValueConverters.cs` | 新增 `FileSizeConverter`（字节→"47.2 MB"）、`DurationShortConverter`（`m:ss` 无帧）、`RatingToStarsListConverter`（`uint`→`bool[5]`，用于星星图标绑定） |

### Phase 3 — ViewModel 层

| # | 文件 | 改动 |
|---|---|---|
| 10 | `src/GUI/ViewModels/TagTreeViewModel.cs` | 新增 `DirectoryNodes` 集合；`LoadData()` 同时加载目录树和标签计数；每个 tag 名称 hash 生成 `Color`；`OnSelectedNodeChanged` 支持目录节点（设置 `FilterDirectory`） |
| 11 | `src/GUI/ViewModels/FileListViewModel.cs` | 新增 `FileCount` 属性（`Files.Count`）；`FilterDirectory` 属性；过滤栏预置 SR/Dur 选项列表 |
| 12 | `src/GUI/ViewModels/MetadataPanelViewModel.cs` | 暴露 BWF 字段：`Originator`、`Scene`、`Take`、`Note`；新增 `FileSize`（`new FileInfo(CurrentFile.Path).Length`）、`FormatString`（`$"{Type} / {编码}"`）；新增 `HasArtwork` 属性（`ArtworkFingerprint != null`）；新增 `ArtworkBitmap`（`byte[]→Bitmap` 转换）；新增 `AddTagCommand` |
| 13 | `src/GUI/ViewModels/PlayerBarViewModel.cs` | 新增 `SkipPrevCommand`、`SkipNextCommand`（基于 `SyncChannel.FileList` 和 `SelectedIndex`）；新增 `PositionText`、`DurationText`、`RemainingText`；新增 `IsPlaying` 切换显示播放/暂停图标；**移除 `StopCommand`** |
| 14 | `src/GUI/ViewModels/MainWindowViewModel.cs` | 新增 `GlobalSearchText` 属性（透传到 `SyncChannel`）；`OpenSettingsCommand`（占位）；`RequestScan` 入口保留 |

### Phase 4 — View 层

| # | 文件 | 改动 |
|---|---|---|
| 15 | `src/GUI/Views/MainWindow.axaml` | 完全重写。布局见下方「MainWindow 新布局」 |
| 16 | `src/GUI/Views/MainWindow.axaml.cs` | 新搜索框事件处理；菜单中新增「扫描目录」项；移除原 ScanButton 点击处理 |
| 17 | `src/GUI/Views/FileListView.axaml` | 完全重写为 DataGrid。列：音频图标+文件名、Dur、SR、Ch、Rating（5个星星图标）、Tags（芯片列表）。过滤栏：结果计数、Dur 下拉、SR 下拉、排序按钮 |
| 18 | `src/GUI/Views/TagTreeView.axaml` | 完全重写。上部「Directory」区域（`TreeView` 层级目录树），下部「Tags」区域（`ListBox`，每项=色块圆点+名称+计数）。不选目录=全部文件 |
| 19 | `src/GUI/Views/MetadataPanelView.axaml` | 完全重写。5 区块：①文件头部（文件名+路径）② Tech Info 网格 ③ Tags 芯片+添加按钮 ④ BWF/iXML 键值对（仅字段有值时显示对应行）⑤ Artwork 封面图（仅 `HasArtwork` 时显示） |
| 20 | `src/GUI/Views/PlayerBarView.axaml` | 完全重写。双层：上=波形占位区（固定文字"波形预览即将上线"）下=Transport（⏮ ●▶ ⏭）+ 文件名+时间 + 音量滑块 |
| 21 | `src/GUI/Views/ScanProgressView.axaml` | 保持不变（功能完备） |

### Phase 5 — 本地化

| # | 文件 | 改动 |
|---|---|---|
| 22 | `src/GUI/Assets/Locale.resx` | 新增 key：`WaveformPlaceholder`、`InfoSection`、`TagsSection`、`BwfMetadataSection`、`ArtworkSection`、`DirectorySection`、`FileSizeLabel`、`FormatLabel`、`NoArtwork`、`AddTagTooltip`、`SortByName`、`SortByDuration`、`FilterAll` 等 |
| 23 | `src/GUI/Assets/Locale.en.resx` | 同上，英文值 |

## MainWindow 新布局

```
┌──────────────────────────────────────────────────────────────────────┐
│  HEADER (h=40)                                                       │
│  ┌─────────────────────────────────────────────────────────────────┐ │
│  │  Resonance         🔍 Search files, tags...              ⚙️    │ │
│  └─────────────────────────────────────────────────────────────────┘ │
├──────────────┬────────────────────────────┬──────────────────────────┤
│ SIDEBAR 16%  │  MAIN LIST 55%             │  INSPECTOR 29%           │
│              │  ┌───────────────────────┐ │  ┌───────────────────┐   │
│ DIRECTORY    │  │ Filter Bar            │ │  │ filename.wav      │   │
│ ▼ Sound Lib  │  │ 57 Results | Dur:All  │ │  │ /path/to/file     │   │
│   ▼ Ambience │  │ SR:96k | Sort:Name ↓  │ │  ├───────────────────┤   │
│     Urban    │  ├───────────────────────┤ │  │ TECH INFO (grid)  │   │
│   ▶ Nature   │  │ DataGrid Rows         │ │  │ Dur | SR | Bit    │   │
│   ▶ SFX      │  │ ♫ rain.wav 3:42 48k  │ │  │ Ch  | Fmt | Size  │   │
│   ▶ Music    │  │ ♫ birds.wav 1:05 96k ←│ │  ├───────────────────┤   │
│              │  │ ♫ boom.wav  0:04 96k  │ │  │ TAGS (chips)      │   │
│ TAGS         │  │ ♫ step.wav  0:01 48k  │ │  │ [+ Add Tag]       │   │
│ 🟢 Atmosph..│  │ ♫ whoosh.wav 0:02 96k │ │  ├───────────────────┤   │
│ 🔴 Impact 89│  │                       │ │  │ BWF/iXML Metadata  │   │
│ 🟡 Loop   57│  │                       │ │  │ Desc | Originator  │   │
│ 🟣 Weapon203│  │                       │ │  │ Scene | Take | Note│   │
│ 🟠 Foley 316│  │                       │ │  ├───────────────────┤   │
│              │  │                       │ │  │ ARTWORK (if exist)│   │
│              │  └───────────────────────┘ │  └───────────────────┘   │
├──────────────┴────────────────────────────┴──────────────────────────┤
│  FOOTER — 双层                                                        │
│  ┌──────────────────────────────────────────────────────────────────┐│
│  │  WAVEFORM PLACEHOLDER (h=48) — "波形预览即将上线"                 ││
│  └──────────────────────────────────────────────────────────────────┘│
│  ┌──────────────────────────────────────────────────────────────────┐│
│  │  ⏮  ●▶  ⏭  │  filename.wav            │  🔈 ━━━━━━━━●━━━━     ││
│  │              │  0:22.40 / 1:05.32      │                        ││
│  └──────────────────────────────────────────────────────────────────┘│
│  (scan progress overlay — 覆盖内容区，半透明遮罩，保留不动)          │
└──────────────────────────────────────────────────────────────────────┘
```

## 关键设计决策（已确认）

- **DataGrid**：MVP 使用 `Avalonia.Controls.DataGrid`，先实现功能再考虑样式自定义
- **目录树数据源**：使用 `AudioFileMeta.Directory` 字段（绝对路径），按路径分隔符构建层级
- **Prev/Next 导航**：通过 `SyncChannel` 维护 `FileList` 引用和 `SelectedIndex`
- **Artwork 转换**：在 `MetadataPanelVM` 中直接 `byte[]` → `Bitmap`，不单独建 Converter
- **搜索框**：提升到全局 Header，绑定 `MainWindowVM.GlobalSearchText`
- **扫描按钮**：从工具栏移除，收入数据库菜单（`NativeMenu`）
- **Tag 颜色**：MVP 从名称 hash 生成；Post-MVP 改为语义生成
- **图标**：默认使用 Fluent UI System Icons（Regular + Filled 双字体），通过 `IIconProvider` 留好切换接口。MaterialSymbolsIconProvider 保留为备选
- **Stop 按钮**：移除，Transport 改为 `Prev + Play/Pause + Next`
- **波形预览**：MVP 显示占位文字，真正波形渲染留到 Roadmap #9
- **Ch 列（Post-MVP）**：MVP 仅显示 `Channels` int 数字（1/2）；`5.1`、`7.1.4` 等多声道布局需要 Core 层 `AudioMetadataReader` 增加 ATL `ChannelLayout` 字段读取后再展示（决策：思谦 2026-08-07）
