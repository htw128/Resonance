# Resonance

每一位声音设计师都值得拥有一个好用的资产管理器。

助你快速将脑子里的动静转换成DAW里的波形。

<h2 align="center">⏸️ 暂缓开发公告</h2>

> 本项目由于本人的拖拖拉拉，已经有同款产品相当成熟。如有需要开箱即用且价格合理的声音资产管理器，欢迎试用 [Soundury](https://soundury.cn)。本仓库欢迎开源社区的各位一起贡献力量，希望能够成为最好用的开源音频资产管理软件！


## 开发速记

存放位置：

### Mac

数据库： ~/Library/Application Support/Resonance/Databases
偏好设置： ~/Library/Preferences/com.oces.Resonance.json
缓存数据： ~/Library/Caches/com.oces.Resonance

### Windows 

数据库： %APPDATA%\Local\OCES\Resonance\Databases
偏好设置： %APPDATA%\Roaming\OCES\Resonance\preferences.json

### Linux

数据库： XDG_DATA_HOME
偏好设置： XDG_CONFIG_HOME/preferences.json
缓存数据： XDG_CACHE_HOME



#### 字体资源

`src/GUI/Assets/Fonts/MaterialSymbolsOutlined.ttf` 是 Material Symbols Outlined 的可变字体（variable font），内部 family name 为 `Material Symbols Outlined`。文件名特意去掉了官方导出时自带的轴信息后缀（原名 `MaterialSymbolsOutlined[FILL,GRAD,opsz,wght].ttf`），因为 Avalonia `FontFamily` 字符串用逗号分隔后备字体列表，文件名中的逗号会被误解析。

本项目随附的字体来自以下项目，各字体文件继续按照其自身许可证发布。项目根目录的 Apache License 2.0 只适用于 Resonance 自有内容，不取代这些第三方字体的许可证和署名要求。

- **Material Symbols Outlined**（`MaterialSymbolsOutlined.ttf`）来自 [Google Material Design Icons](https://github.com/google/material-design-icons)，字体元数据标注 `Copyright 2026 Google LLC. All Rights Reserved.`，采用 [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0) 发布。再分发时请保留版权声明、许可证文本及适用的 NOTICE 内容。
- **Fluent UI System Icons**（`FluentSystemIcons-Regular.ttf`、`FluentSystemIcons-Filled.ttf`）来自 [Microsoft Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons)，Copyright © 2020 Microsoft Corporation，采用 [MIT License](https://github.com/microsoft/fluentui-system-icons/blob/main/LICENSE) 发布。再分发时请保留上述版权声明和 MIT 许可证文本。
- **Hanken Grotesk**（`HankenGrotesk-Regular.ttf`、`HankenGrotesk-SemiBold.ttf`、`HankenGrotesk-Bold.ttf`）版权声明为 Copyright 2021 The Hanken Grotesk Project Authors，采用 [SIL Open Font License 1.1](https://openfontlicense.org/) 发布，许可证文本见 [`OFL-HankenGrotesk.txt`](src/GUI/Assets/Fonts/OFL-HankenGrotesk.txt)。
- **JetBrains Mono**（`JetBrainsMono-Regular.ttf`、`JetBrainsMono-Medium.ttf`、`JetBrainsMono-SemiBold.ttf`）版权声明为 Copyright 2020 The JetBrains Mono Project Authors，采用 [SIL Open Font License 1.1](https://openfontlicense.org/) 发布，许可证文本见 [`OFL-JetBrainsMono.txt`](src/GUI/Assets/Fonts/OFL-JetBrainsMono.txt)。

可变轴范围（对应 `MaterialSymbolsOutlined.codepoints` 同名字体）：

| 轴 | 范围 | 默认值 |
|---|---|---|
| FILL | 0 ~ 1 | 0（描边） |
| GRAD | -50 ~ 200 | 0 |
| opsz | 20 ~ 48 | 24 |
| wght | 100 ~ 700 | 400 |

#### 偏好设置文件

```json
{
  "version": "0.0.2",
  "database": {
    "storagePaths": []
  },
  "gui": {
    "audioEngine": {
      "sampleRate": 48000,
      "bufferSize": 512,
      "outputDevice": ""
    },
    "language": "zh-CN",
    "theme": "default(dark)",
    "columnWidths": {
      "Filename": { "width": 320, "unit": "Pixel" },
      "Duration": { "width": 93, "unit": "Pixel" },
      "SampleRate": { "width": 115, "unit": "Pixel" },
      "Channels": { "width": 90, "unit": "Pixel" },
      "Rating": { "width": 100, "unit": "Pixel" },
      "Tags": { "width": 1, "unit": "Star" }
    }
  },
  "cli": {}
}
```

**清除筛选按钮**

```c#
SelectedNode = null;
SelectedDirectoryNode = null;
this._channel.FilterCategory = null;
this._channel.FilterTag = null;
this._channel.FilterDirectory = null;
```

## 技术栈

.NET + Avaloina + SQLite + Bass from un4seen

## Roadmap

### MVP

#### 1. 文件管理与索引

-  扫描指定目录（递归）
-  支持常见格式（wav / aiff / mp3 / flac / ogg）
-  自动建立本地索引（SQLite）
-  文件变更监听（新增 / 删除 / 修改）

关键点：

-  不要只存路径，要有 **文件 hash / fingerprint**
-  SQLite 需要有索引设计（路径、tag、duration等）

#### 2. 元数据解析

-  读取基础信息：
   -  duration
   -  sample rate
   -  bit depth
   -  channels
-  读取嵌入 metadata（如果有）：
   -  BWF (Broadcast Wave)
   -  ID3（mp3）
   -  iXML（影视/游戏音频常见）
-  读取外部Meta信息（针对老声音库）

#### 3. 基础标签系统（Tagging）

-  自定义标签（多标签）
-  分类（category / type）
-  评分（rating）
-  备注（notes）

建议数据结构：

-  tag 表（多对多关系）
-  支持 tag hierarchy（后期再做）

#### 4. 搜索与过滤（核心体验）

- 文本搜索（文件名 + tag）
- 多条件过滤：
    - 时长范围
    - 采样率
    - 声道
- 排序（名称 / 时间 / rating）

建议：

SQLite FTS（全文搜索）可以直接用

#### 5. 音频预览

-  播放 / 暂停 / 停止
-  波形显示（基础版）
-  拖动播放（seek）
-  多文件快速切换试听

关键点：

-  低延迟
-  波形缓存（避免重复计算）

#### 6. UI基础结构

-  文件列表（类似 DAW browser）
-  左侧分类 / tag 树
-  右侧 metadata 面板
-  底部播放器

### 专业功能

#### 7. 高级搜索

- AND/OR/NOT
- 多tag组合查询
- 保存搜索

#### 8. 批量编辑

- 批量打标签
- 批量修改meta
- 批量重命名

#### 9.波形增强

- 高分辨率波形（精确到采样）
- RMS/peak 显示
- 多声道可视化

#### 10. 音频分析

- 自动检测 响度、Peak、tempo
- 自动生成tag

#### 11.试听增强

- 实时Pitch shift
- Time Stretch
- Loop
- A/B对比

#### 12. 拖拽到外部

- 至DAW
- 到文件系统
- 支持复制路径 / 拷贝文件

#### 13. 文件组织辅助

- 在Finder/Explore中显示
- 自动整理

#### 14. 插件系统

- Tag provider 插件
- 音频分析插件
- UI扩展

#### 15. 数据库能力增强

- 多库
- 网络库（NAS）
- SQLite 升级

#### 16. 协作/团队功能

- 共享tag
- 远程数据库

#### 17. AI功能

- 自动标签
- 相似音频搜索
- 自然语言搜索

#### 18.游戏音频支持

- Wwise/Fmod导出支持
- Event/Cue 命名辅助
