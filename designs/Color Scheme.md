## 1. Surface / Background / Inverse 表面类

| XAML Key                       | M3 Role                   | 色值      | 典型用途                                                     |
| :----------------------------- | :------------------------ | :-------- | :----------------------------------------------------------- |
| `SurfaceColor`                 | `surface`                 | `#131315` | 应用默认表面/页面背景，如 Scaffold 背景                      |
| `SurfaceDimColor`              | `surfaceDim`              | `#131315` | 较暗表面，深色主题中降低亮度的背景                           |
| `SurfaceBrightColor`           | `surfaceBright`           | `#39393B` | 较亮表面，需要提升亮度的区域                                 |
| `SurfaceContainerLowestColor`  | `surfaceContainerLowest`  | `#0E0E10` | 最低层级容器，最底层背景                                     |
| `SurfaceContainerLowColor`     | `surfaceContainerLow`     | `#1B1B1D` | 低层级容器，如普通卡片                                       |
| `SurfaceContainerColor`        | `surfaceContainer`        | `#1F1F21` | 默认容器表面，如面板、卡片                                   |
| `SurfaceContainerHighColor`    | `surfaceContainerHigh`    | `#2A2A2C` | 高层级容器，如菜单、对话框                                   |
| `SurfaceContainerHighestColor` | `surfaceContainerHighest` | `#353437` | 最高层级容器，如悬浮组件、输入框背景                         |
| `SurfaceVariantColor`          | `surfaceVariant`          | `#353437` | 旧角色，用于与 surface 区分的低强调表面；M3 新方案更推荐 `surfaceContainer*` |
| `BackgroundColor`              | `background`              | `#131315` | 旧角色，等同 `surface`；M3 推荐改用 `surface`                |
| `InverseSurfaceColor`          | `inverseSurface`          | `#E4E2E4` | 反色表面，如 Snackbar 背景                                   |
| `InverseOnSurfaceColor`        | `inverseOnSurface`        | `#303032` | 反色表面上的文字/图标，如 Snackbar 文字                      |

## 2. On-Surface 表面上的文字/图标

| XAML Key                | M3 Role            | 色值      | 典型用途                                      |
| :---------------------- | :----------------- | :-------- | :-------------------------------------------- |
| `OnSurfaceColor`        | `onSurface`        | `#E4E2E4` | 表面上的主要文字/图标，高强调                 |
| `OnSurfaceVariantColor` | `onSurfaceVariant` | `#C2C6D6` | 表面上的次要文字/图标，如辅助文本、未选中图标 |
| `OnBackgroundColor`     | `onBackground`     | `#E4E2E4` | 旧角色，等同 `onSurface`                      |

## 3. Outline 轮廓/分割线

| XAML Key              | M3 Role          | 色值      | 典型用途                     |
| :-------------------- | :--------------- | :-------- | :--------------------------- |
| `OutlineColor`        | `outline`        | `#8C909F` | 输入框边框、卡片边框、分割线 |
| `OutlineVariantColor` | `outlineVariant` | `#424754` | 更低强调的轮廓、装饰性分割线 |

## 4. Primary 主色

| XAML Key                     | M3 Role                 | 色值      | 典型用途                                          |
| :--------------------------- | :---------------------- | :-------- | :------------------------------------------------ |
| `PrimaryColor`               | `primary`               | `#ADC6FF` | 高强调主色，如主要按钮、FAB、激活状态             |
| `OnPrimaryColor`             | `onPrimary`             | `#002E6A` | `primary` 上的文字/图标                           |
| `PrimaryContainerColor`      | `primaryContainer`      | `#4D8EFF` | 主色容器，如 FAB、选中项背景、填充色调按钮        |
| `OnPrimaryContainerColor`    | `onPrimaryContainer`    | `#00285D` | `primaryContainer` 上的文字/图标                  |
| `PrimaryFixedColor`          | `primaryFixed`          | `#D8E2FF` | 固定主色，跨深浅模式保持，适合品牌强调、图表      |
| `PrimaryFixedDimColor`       | `primaryFixedDim`       | `#ADC6FF` | 固定主色的暗调变体                                |
| `OnPrimaryFixedColor`        | `onPrimaryFixed`        | `#001A42` | `primaryFixed` 上的文字/图标                      |
| `OnPrimaryFixedVariantColor` | `onPrimaryFixedVariant` | `#004395` | `primaryFixed` 上的中等强调文字/图标              |
| `InversePrimaryColor`        | `inversePrimary`        | `#005AC2` | 反色表面上的主色强调，如 Snackbar 操作按钮        |
| `SurfaceTintColor`           | `surfaceTint`           | `#ADC6FF` | 高程着色，通常等于 `primary`，用于 elevation tint |

## 5. Secondary 辅助色

| XAML Key                       | M3 Role                   | 色值      | 典型用途                                              |
| :----------------------------- | :------------------------ | :-------- | :---------------------------------------------------- |
| `SecondaryColor`               | `secondary`               | `#C8C6C9` | 中强调辅助色，如 Filter Chip、次要按钮                |
| `OnSecondaryColor`             | `onSecondary`             | `#303033` | `secondary` 上的文字/图标                             |
| `SecondaryContainerColor`      | `secondaryContainer`      | `#47464A` | 次要容器，如 Navigation Bar 激活指示器、Chip 选中背景 |
| `OnSecondaryContainerColor`    | `onSecondaryContainer`    | `#B6B4B8` | `secondaryContainer` 上的文字/图标                    |
| `SecondaryFixedColor`          | `secondaryFixed`          | `#E4E1E5` | 固定次要强调色                                        |
| `SecondaryFixedDimColor`       | `secondaryFixedDim`       | `#C8C6C9` | 固定次要色的暗调变体                                  |
| `OnSecondaryFixedColor`        | `onSecondaryFixed`        | `#1B1B1E` | `secondaryFixed` 上的文字/图标                        |
| `OnSecondaryFixedVariantColor` | `onSecondaryFixedVariant` | `#47464A` | `secondaryFixed` 上的中等强调文字/图标                |

## 6. Tertiary 第三色/对比强调色

| XAML Key                      | M3 Role                  | 色值      | 典型用途                              |
| :---------------------------- | :----------------------- | :-------- | :------------------------------------ |
| `TertiaryColor`               | `tertiary`               | `#C8C6C8` | 与主色/辅色形成对比的强调色           |
| `OnTertiaryColor`             | `onTertiary`             | `#303032` | `tertiary` 上的文字/图标              |
| `TertiaryContainerColor`      | `tertiaryContainer`      | `#929092` | 对比强调容器，用于需要区分的区域      |
| `OnTertiaryContainerColor`    | `onTertiaryContainer`    | `#2A292B` | `tertiaryContainer` 上的文字/图标     |
| `TertiaryFixedColor`          | `tertiaryFixed`          | `#E4E2E4` | 固定第三强调色                        |
| `TertiaryFixedDimColor`       | `tertiaryFixedDim`       | `#C8C6C8` | 固定第三色的暗调变体                  |
| `OnTertiaryFixedColor`        | `onTertiaryFixed`        | `#1B1B1D` | `tertiaryFixed` 上的文字/图标         |
| `OnTertiaryFixedVariantColor` | `onTertiaryFixedVariant` | `#474649` | `tertiaryFixed` 上的中等强调文字/图标 |

## 7. Error 错误色

| XAML Key                | M3 Role            | 色值      | 典型用途                           |
| :---------------------- | :----------------- | :-------- | :--------------------------------- |
| `ErrorColor`            | `error`            | `#FFB4AB` | 错误文本、错误图标、错误边框       |
| `OnErrorColor`          | `onError`          | `#690005` | `error` 上的文字/图标              |
| `ErrorContainerColor`   | `errorContainer`   | `#93000A` | 错误容器背景，如错误横幅、错误卡片 |
| `OnErrorContainerColor` | `onErrorContainer` | `#FFDAD6` | `errorContainer` 上的文字/图标     |

## 快速使用原则

- **`onXxx` 必须搭配对应的 `xxx` 使用**，例如 `onPrimary` 只放在 `primary` 上，保证对比度。
- **Primary** 用于最高强调；**Secondary** 用于次要强调；**Tertiary** 用于对比强调。
- **SurfaceContainer 从 Lowest 到 Highest** 表示视觉层级/高程，深色主题中通常越高越亮。
- **`background` / `onBackground` / `surfaceVariant`** 是旧角色，M3 新方案更推荐用 `surface` / `onSurface` / `surfaceContainer*`。
- **`fixed` 系列**用于不随浅色/深色模式反转的固定强调色，适合品牌色、图表、头像等。
- **Snackbar 等反色组件**通常用 `inverseSurface` + `inverseOnSurface` + `inversePrimary`。

官方文档可参考：

- Material 3 Color roles: https://m3.material.io/styles/color/roles
- Material 3 Color system: https://m3.material.io/styles/color/system/overview
- Android Compose Material 3 颜色: https://developer.android.com/develop/ui/compose/designsystems/material3#color-scheme