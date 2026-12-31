# 极其猫条 · 星眠轻摇｜水杉输入法

按 **Windows 水杉输入法的客户端版本** 选择安装包。表格里的 v1.3.1 和 v1.2.0 是皮肤版本号。

| 水杉客户端 | 下载 | 横竖排显示 | 安装说明 |
| --- | --- | --- | --- |
| Windows 0.9.0 | [v1.3.1 双款 ZIP](https://github.com/yyyyolo7a79-sketch/jiqi-cat-IE-skin/releases/download/msime-v1.3.1/jiqi-cat-msime-1.3.1-windows.zip) | 手动选择「猫条」或「探头」 | [0.9.0 教程](使用教程.txt) |
| 支持 `canvas` 和按布局筛选挂件的旧版 Windows 客户端 | [v1.2.0 合一 ZIP](downloads/jiqi-cat-v1.2.0-windows-legacy.zip?raw=1) | 同一款皮肤随横竖排切换造型 | [旧版教程与预览](legacy/README.md) |

**两个安装包都含 `jiqi-cat`，请勿混装。** 升级前先把已有的 `jiqi-cat` 和 `jiqi-cat-peek` 文件夹移到皮肤目录之外备份。0.9.0 用户请选 v1.3.1，使用旧版合一包可能导致两个猫头重叠。

## Windows 0.9.0：两款造型

v1.3.1 缩小了「猫条」候选框的上下留白和词间距，调整了猫头、尾巴和星芒的位置。水杉不会随横竖排自动换肤，切换排布后请按下表选择。

| 猫条 · 推荐横排 | 探头 · 推荐竖排 |
| :---: | :---: |
| <img src="skins/jiqi-cat/preview.png" alt="猫头在左、尾巴在右的横排候选框" width="391"> | <img src="skins/jiqi-cat-peek/preview.png" alt="猫头从左上角探出的竖排候选框" width="249"> |
| `jiqi-cat` | `jiqi-cat-peek` |

以上是静态示意图。两款都支持横排、竖排和深浅色模式，使用浅粉面板、紫色文字与玫红色首选词。猫头和尾巴使用 32 帧循环动图，悬浮工具栏使用静态猫头。

## Windows 0.9.0：安装与启用

1. 下载 [v1.3.1 双款 ZIP](https://github.com/yyyyolo7a79-sketch/jiqi-cat-IE-skin/releases/download/msime-v1.3.1/jiqi-cat-msime-1.3.1-windows.zip) 并**全部解压**。水杉读取的是文件夹，不是 ZIP 或搜狗的 `.ssf` 文件。
2. 在水杉 **设置 → 主题 → 外部皮肤** 中点 **打开目录**。把解压出的 `jiqi-cat` 和 `jiqi-cat-peek` 两个文件夹并排复制进去。升级前如有自定义修改，请先把旧文件夹备份到皮肤目录之外。
3. 点 **刷新皮肤**，切换到 **自定义主题**，为浅色和深色模式选择喜欢的皮肤。两种模式可以选同一款。
4. 打开记事本，切到水杉中文输入模式，输入 `jiqimao`，先不要按空格，查看候选框。

复制完成后，点「打开目录」应该能直接看到以下两层结构：

```text
皮肤目录/
├── jiqi-cat/
│   ├── skin.toml
│   ├── preview.png
│   └── assets/
└── jiqi-cat-peek/
    ├── skin.toml
    ├── preview.png
    └── assets/
```

## 升级到 0.9.0 后常见问题

- **列表里没有皮肤**：以设置页打开的目录为准。检查 `skin.toml` 是否多套了一层文件夹，不要改动两款皮肤的目录名。
- **列表里有，打字时却是默认样式**：确认已选自定义主题，并检查当前深浅色模式对应的皮肤。若设置页一直开着，请重新打开并刷新。
- **横排只有半个猫头，右边没有尾巴**：将浅色和深色模式的皮肤都改为「猫条（横排推荐）」。如果想在竖排只显示左上角的猫头，请选「探头（竖排推荐）」。
- **动图不播放**：检查 Windows「设置 → 辅助功能 → 视觉效果 → 动画效果」。可在候选框弹出后观察几秒；工具栏头像本身是静态的。

## 来源与验证

由 [Muou2023](https://github.com/Muou2023) 基于 [yyyyolo7a79-sketch 的搜狗皮肤 v1.2](../README.md) 移植。水杉移植版与搜狗版独立编号。原角色和素材权利归各自权利人。

水杉 Windows 0.9.0 自带的 `list_candidate_skins` 已识别这两款 `canvas` 皮肤，未报告加载错误。预览并非实机截图，实际显示受字号、系统缩放和客户端渲染影响。详见[水杉 0.9.0 皮肤包作者指南](https://github.com/metasequoiaime/msime/blob/windows-v0.9.0/docs/skin-packages.md)。
