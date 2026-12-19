## 大列表

### Audio Playback

| 阶段   | 内容                                       | 验收标准                                                     | 估时   |
| ------ | ------------------------------------------ | ------------------------------------------------------------ | ------ |
| **M0** | 建 `Audio` 项目、接口、Null 引擎、工厂探测 | 应用启动，日志显示"BASS 可用/不可用+原因"                    | 0.5 天 |
| **M1** | BassEngine + 播放 WAV/FLAC                 | 控制台小程序能对 `data/source` 里的文件播放、暂停、seek      | 1 天   |
| **M2** | 接进 `PlayerBarViewModel`                  | 选中文件→加载；播放/暂停/停止；进度条拖动；时间文本正确      | 1–2 天 |
| **M3** | 格式与错误处理                             | WAV 16/24/32f、AIFF、MP3、FLAC、OGG、M4A 全通；坏文件弹 toast | 1 天   |
| **M4** | 体验细节                                   | 循环、播完归零、快速连续切换不炸、设备切换/拔插不崩          | 1 天   |
| **M5** | 打包                                       | Win 安装包 + macOS .app（dylib 签名+公证）冷启动出声         | 1 天   |

| 需求           | ManagedBass                                                  |
| -------------- | ------------------------------------------------------------ |
| 初始化         | `Bass.Init(deviceId, sampleRate, DeviceInitFlags.Default)`   |
| 打开文件       | `Bass.CreateStream(path, 0, 0, BassFlags.Float | BassFlags.Prescan)` |
| 播放/暂停/停止 | `ChannelPlay` / `ChannelPause` / `ChannelStop`               |
| 时长           | `ChannelBytes2Seconds(h, ChannelGetLength(h, PositionFlags.Bytes))` |
| 位置           | `ChannelBytes2Seconds(h, ChannelGetPosition(h, PositionFlags.Bytes))` |
| seek           | `ChannelSetPosition(h, ChannelSeconds2Bytes(h, seconds))`    |
| 音量           | `ChannelSetAttribute(h, ChannelAttribute.Volume, v)`         |
| 循环           | 打开时带 `BassFlags.Loop`，或 `ChannelFlags` 切换            |
| 播完事件       | `ChannelSetSync(h, SyncFlags.End, 0, cb)`                    |
| 变速变调       | `BassFx.TempoCreate` + `ChannelAttribute.Tempo/Pitch`（第二阶段） |

### Backlog

- [ ] 自动播放、循环播放、选择循环节循环播放

- [ ] 批量编辑metadata

- [ ] 添加标签时显示已有标签列表

- [x] BUG-按目录过滤/采样率筛选后 清除筛选 按钮未出现，且清除筛选按钮未清除目录过滤条件

- [x] BUG-点击TreeView按目录筛选/查看资料库会导致“没有找到符合要求的资产”。

- [x] 从硬盘读取做异步

- [x] 搜索栏缺一个一键清除输入内容按钮

- [x] 扫描时如果报错，报错信息可能会填满整个窗口，导致Overlay无法关闭。

- [x] 读取时如果报错，没有任何警告，会静默报错。需要有一个界面右下方的toast，或是发送系统通知告知用户遇到了错误。

- [x] 指针化Artwork字段。

- [x] 本地化框架

- [x] 后台进程列表面板(扫描、查重)

- [x] 后台任务面板：取消按钮配色应对齐设计稿（实心 `OnSurface` 圆底 + 深色 `×`），当前为半透明底（`OnSurfaceVariantPaleBrush`）+ 浅色图标。

- [x] UI设计（设计稿 `MainWindow.html`，MVP 实施方案见 `AGENTS.md`）

  Tags面板有一些bug

  - [x] 新tag的+号和Tag是错位的。
  - [x] 左上角的14x14浅红色圆底和`×`没对上。
  - [x] 圆底和`×`出现的逻辑不对。现在是鼠标悬浮在圆形红底上的时候红底消失，不悬浮的时候出现。`×`无论鼠标是否悬浮都会出现。正确的表现应该是：没有鼠标悬浮的时候红底和`×`都不可见。当鼠标悬浮在某个标签chips上的时候，那个标签上的红底和`×`可见。
  - [x] 圆底和`×`似乎被剪裁到Chip 列表内部了。这个图形需要能超出这个边界显示。
  - [x] DataGrid上方的空间显示当前筛选使用了哪些tag。旁边的重置筛选点一下清除筛选tag

  功能补充

  - [x] TextBlock Text属性本地化
  - [x] `×`出现在左上角还是右上角取决于当前操作系统。如果是macOS和Linux那就在左上角，如果在Windows上。

  FileList面板

- [x] 变动列宽以后存不上

- [x] 评分字段表现有点问题，需要修复

- [x] FileListGrid上方的筛选标签显示区域在有标签和没有标签情况下的高度不一致，导致元素跳动。需要修复一下。

- [x] toast面板

- [ ] 偏好设置/控制面板

- [x] 编辑Meta信息时，每次输入都会关闭选中的文件

### Post-MVP TODO

- [ ] **目录别名系统**：新增 `directory_aliases` 表，存储「实际路径 → 别名」映射。用户在目录树中为任意目录设置别名，不修改文件系统中的名字。如果文件系统路径已被移动/删除，GUI 将在目录树中置灰该目录，切换图标为带问号的文件夹（`FolderMissing`），并提示用户「找不到文件夹」。

- [ ] **主题自定义**：用户可导入/导出配色方案 JSON。官方配色为 `MainWindow.html` 中的 Material 3 暗色 token 集（约 85 个颜色变量）。

- [ ] **平台图标集切换**：macOS 使用 SF Symbol，Windows 使用 Segoe Fluent 图标字体，Linux 使用 Material Symbols。MVP 阶段统一使用 Material Symbols，通过 `IIconProvider` 接口留好切换接口。

- [ ] **高分辨率波形渲染**（Roadmap #9）

- [ ] **Tag 语义颜色**：当前从名称 hash 生成颜色，Post-MVP 改为按语义自动分类生成颜色。

- [ ] **macOS 原生对话框语言**：`StorageProvider.OpenFolderPickerAsync` 等原生系统对话框（`NSOpenPanel`）的语言不受 .NET `CultureInfo` 控制，取决于 app bundle 的 `.lproj` 本地化目录和系统语言偏好。需在发布为 macOS `.app` bundle 时配置 `CFBundleLocalizations` 并包含 `zh_CN.lproj/` 目录，才能使原生文件选择对话框跟随 app 语言。

- [ ] 按项目分类的收藏夹

- [ ] 删除tag的`×`在Linux上根据桌面环境不同可变。在设置中如果是Linux环境，提供修改标题栏按钮的位置。

- [ ] 自定义DataGrid显示的列

- [ ] TagTreeView需要优化

- [ ] toast出现消失动画

- [ ] View可detached，自定义布局