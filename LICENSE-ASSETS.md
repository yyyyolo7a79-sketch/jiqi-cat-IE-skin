# 分层许可与美术素材版权声明 / Dual-Layer License & Asset Notice

本仓库采用**代码与美术素材分层授权**机制，以便开源社区自由复用技术代码，同时清晰界定角色原设与非商业同人美术资产的权利边界。

---

## 1. 自研源码与构建脚本 — MIT License

除第 2 节列出的上游开源衍生组件与第 3 节列出的美术素材外，本仓库中自研及 AI 辅助编写的源代码、皮肤打包脚本、外挂程序源码与诊断工具均遵循根目录 [`LICENSE`](LICENSE)（**MIT License**），包括但不限于：

- `sogou/src/`、`qq/src/`、`baidu/src/`（皮肤生成、打包与回归校验脚本）
- `microsoft-pinyin/src/`、`microsoft-pinyin/diagnostic/`（微软拼音外挂悬浮层源码与独立诊断工具）
- `wetype/src/`（微信输入法外挂悬浮层源码）
- `msime/` 中的皮肤配置模板与说明文档

在保留版权与许可声明的前提下，欢迎自由学习、修改、参考和复用上述纯代码实现。

---

## 2. 上游开源衍生组件 — 沿用原上游协议

以下目录基于第三方开源输入法组件进行二次修改，**不适用 MIT 覆盖，继续严格遵循其原上游开源协议**：

- **`weasel/`**：基于 [Rime Weasel 0.18.0](https://github.com/rime/weasel) 修改，整体继续遵循 **GNU General Public License v3.0（GPL v3）**，详见 [`weasel/LICENSE.txt`](weasel/LICENSE.txt) 与 [`weasel/构建说明.md`](weasel/构建说明.md)。
- **`fcitx5/patch/`**：针对 [Fcitx5](https://github.com/fcitx/fcitx5) `classicui` 的源码补丁，遵循上游 Fcitx5 对应开源许可（LGPL 2.1+）。

---

## 3. 角色原设声明与猫条美术素材 — 仅限非商业同人共享（不在 MIT 范围内）

### 3.1 角色原设致谢
- 本系列「极其猫条 · 星眠」所采用的 **Gemini 猫娘（蓝紫渐变长发、双丸子头、四角星发卡、粉黄异瞳、猫耳）** 经典角色设定，其**原创角色设计归属于 B 站同人画师 ZipZipPipe（胖次狐）**（主页：https://space.bilibili.com/4168597 ，出自《大 AI 和小 AI 们》系列原设）。
- 本仓库中的猫条基础原图（`qq/src/source.png`）来源于网络社区流传的、基于上述 Gemini 猫娘原设创作的长条猫二次创作梗图，**并非本仓库维护者原始手绘**；仓库内其余动画拆件、雪碧图（`sprites.png`）、高清重绘素材（`fcitx5/hd-assets/`）、预览动图（`*.gif` / `*.png`）以及内嵌上述美术素材的成品皮肤包与可执行程序（`.ssf`、`.qpys`、`.bps`、`.exe` 等）均基于此进行拆分制作与社区贡献者共创。

### 3.2 非商业使用与社区联动边界
上述美术素材以及内嵌该素材的成品安装包 / 可执行程序**不在 MIT 商业授权范围内**，遵循中文 AI 娘同人社区通行的**署名-非商业共享原则（参考 CC BY-NC-SA 4.0 精神）**：

- **允许**：个人免费下载使用、非商业学习交流、保留原设及本仓库署名的社区非商业二创、移植与开源桌搭工具联动。
- **禁止**：任何形式的商业售卖、付费合集打包、商业广告/带货使用、去掉原设署名二次分发，或对角色/素材进行独占性版权或商标抢注。
- 如需在纯 MIT / 商业项目中复用本仓库的外挂引擎或打包代码，请移除并替换为自有合规美术素材。

### 3.3 商标与权利人联系兜底
- Google / Gemini、Microsoft / Windows、Sogou、QQ、Baidu、WeType 等品牌名称与标识归其各自权利人所有。本项目为非官方粉丝二次创作，与任何科技或输入法厂商无隶属、代言或商业合作关系。
- 若角色原设作者（ZipZipPipe）或任何相关权利人对本仓库中的素材署名方式、非商业展示或分发存在任何调整或下架诉求，请直接通过本仓库 [GitHub Issues](https://github.com/yyyyolo7a79-sketch/jiqi-cat-IE-skin/issues) 联系，我们将在第一时间积极配合处理。

---

## English Summary

- **Original code & build scripts**: Licensed under the [MIT License](LICENSE).
- **Upstream copyleft derivatives**: `weasel/` remains under **GNU GPL v3** ([`weasel/LICENSE.txt`](weasel/LICENSE.txt)); `fcitx5/patch/` follows upstream Fcitx5 license terms.
- **Character art, sprite sheets & bundled binaries**: **Excluded from MIT.** The iconic Gemini cat-girl character design originates from artist **ZipZipPipe（胖次狐）** (https://space.bilibili.com/4168597). The base long-cat image (`qq/src/source.png`) is a community-circulated fan derivative of that design, not original artwork by the repository maintainer. All art assets and compiled/packaged skins containing them are strictly for **free, non-commercial personal use and community fan-art collaboration** with proper attribution (no commercial resale or redistribution). Rights holders may contact us via GitHub Issues for prompt attribution updates or removal.
