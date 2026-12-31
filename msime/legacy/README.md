# 极其猫条 · 星眠轻摇｜水杉旧版客户端

**[下载水杉皮肤 v1.2.0（横竖排合一 ZIP）](../downloads/jiqi-cat-v1.2.0-windows-legacy.zip?raw=1)** · [返回版本选择](../README.md)

本包适用于支持 `schema_version = 2`、`base = "canvas"` 且能按 `layouts` 筛选挂件的旧版 Windows 水杉客户端，并非所有旧版本都支持。横排时左边是猫头、右边是摇动的尾巴；竖排时猫头从左上方探出，不需要手动换肤。

**如果水杉客户端是 0.9.0，请改用 [v1.3.1 双款包](../README.md)。** 两个包都包含 `jiqi-cat`，不要把文件夹合并或覆盖安装。

![旧版水杉横排、竖排及猫头工具栏模拟预览](preview.png)

## 安装

1. 解压 ZIP，得到一个 `jiqi-cat` 文件夹。若下载的是整个仓库，取 `msime/legacy/skins/jiqi-cat` 即可。
2. 打开水杉的皮肤目录。旧版默认位置为 `%LOCALAPPDATA%\metasequoiaime\skins\`，如果改过数据位置，请以客户端设置为准。
3. 如果已有同名文件夹，先将它移到皮肤目录之外备份。再复制完整的 `jiqi-cat` 文件夹，确认 `skins\jiqi-cat\skin.toml` 和 `skins\jiqi-cat\assets\` 均存在。
4. 打开水杉设置中的皮肤列表，刷新后选择「极其猫条·星眠轻摇」。在中文模式下输入 `jiqimao`，先不按空格，再分别检查横排和竖排。

如果猫头重叠，说明客户端可能未按布局筛选挂件。请先确认客户端版本，再按[版本选择表](../README.md)换包。需要恢复时，先切回默认皮肤，移走新安装的文件夹，再放回备份并刷新。

## 验证范围

皮肤清单通过了旧版 Windows 水杉源码（提交 `568fa08`）中的 `test_shipped_skins` 检查。上图是模拟预览，未对所有旧版客户端做实机验证。
