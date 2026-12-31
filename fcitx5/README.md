# 极其猫条 · 星眠轻摇｜Linux Fcitx5 版（2× 高清 2.5D 骨骼 60fps）

面向 Linux 桌面（**Wayland & X11**）的 **Fcitx5** 移植版，基于原版搜狗皮肤 v1.2 进行 **2K 高清重绘与 2.5D 分层骨骼重制**，提供**开箱静态版**和 **60fps 动态补丁版**两种使用方式。

![Fcitx5 横排动画预览：2K 高清猫头眨眼、长发摇摆、右侧摇尾与四个动态缩放转角星](preview.gif)

---

## 特性亮点

- **2× HiDPI 超清重绘 + 2.5D 分层骨骼 60fps 动图**：
  - 解决原版 `160×144` 素材在高分屏（1.5× / 1.75× / 2×）放大发虚的问题；
  - 猫头（`320×288`）支持头部呼吸摇摆、呆毛滞后弹跳、猫耳微动、两侧长发波浪摆动、自然周期性眨眼及独立闪烁星芒；
  - 猫尾（`108×288`）将猫后腿与蓬松尾巴彻底拆层，使用连续三节骨骼波浪驱动，尾尖摇摆流畅无光流涂抹感。
- **无缝矢量猫肚皮与动态转角星**：
  - 使用 Cairo 纯矢量绘制奶油粉肚皮（`#FFF4F5`）与三层边框（深紫 `#261436` / 薰衣草 `#A98AE0` / 暖黄 `#FFEAA8`），彻底消除 9 宫格缩放接缝线；
  - 还原四角压边凹弧四角星的对角交替呼吸缩放动画，以及边框边沿暖黄圆点装饰。
- **原生 Fcitx5 弹窗零妥协**：
  - 完全走 Wayland / X11 原生候选框协议，光标 100% 精准跟随；
  - 动画定时器仅在候选框弹出时运行，收起后立即停止，平时 **0% CPU 占用**；
  - 切换回其他 Fcitx5 主题时完全走官方原版逻辑，互不影响。

---

## 使用方式

### 方式一：免编译开箱即用（静态高清版）

如果你不想编译补丁，只需复制主题文件夹即可直接获得高清静态猫条皮肤：

```bash
mkdir -p ~/.local/share/fcitx5/themes
cp -r fcitx5/theme/jiqi-cat ~/.local/share/fcitx5/themes/
```

然后在 **Fcitx5 配置 → 附加组件 → 经典用户界面（Classic User Interface）** 中，将「主题」和「深色主题」均设为 **「极其猫条·星眠轻摇（`jiqi-cat`）」** 即可生效。

> 建议同时在 **Fcitx5 全局配置** 中关闭「默认启用预编辑（`PreeditEnabledByDefault=False`）」，让拼音显示在猫肚皮上半区、候选词显示在下半区，与原版双行布局一致（也能顺便减少部分 Wayland 富文本应用中的预编辑兼容问题）。

---

### 方式二：启用 60fps 动态猫头 / 摇尾 / 动态转角星（编译 `classicui` 补丁）

Fcitx5 官方 `classicui` 原生不支持精灵图动画，本目录提供了干净的源码补丁 `patch/fcitx5-jiqi-cat.patch` 与一键编译脚本（已实测环境：**Arch / CachyOS + KDE Plasma 6 Wayland + Fcitx5 5.1.25**）。

#### 1. 安装编译依赖

- **Arch / CachyOS / Manjaro**：
  ```bash
  sudo pacman -S --needed base-devel cmake ninja extra-cmake-modules wayland-protocols plasma-wayland-protocols nlohmann-json yoga
  ```
- **Ubuntu / Debian**（需安装对应开发头）：
  ```bash
  sudo apt install build-essential cmake ninja-build extra-cmake-modules wayland-protocols nlohmann-json3-dev \
    libfcitx5core-dev libfcitx5config-dev libfcitx5utils-dev libcairo2-dev libpango1.0-dev librsvg2-dev libgdk-pixbuf-2.0-dev
  ```

#### 2. 一键安装主题与 60fps 动态渲染模块

```bash
cd fcitx5/patch
./build-and-install.sh
```

脚本会自动：
1. 复制 `theme/jiqi-cat` 到 `~/.local/share/fcitx5/themes/jiqi-cat`；
2. 拉取与本机完全一致版本的 `fcitx5` 源码并打上纯净补丁；
3. 仅编译 `classicui` 插件（不编译无关组件），备份原版 `libclassicui.so` 后原子替换安装并重启 Fcitx5。

#### 3. 升级维护与一键恢复官方原版

- **系统滚动升级 `fcitx5` 后**：直接再运行一次 `./build-and-install.sh` 即可重新适配新版本。
- **随时一键还原官方原版 `classicui`**：
  ```bash
  cd fcitx5/patch
  ./restore-stock.sh
  ```

---

## 附赠：可复用的 2× 高清 APNG 素材（`hd-assets/`）

考虑到其他平台版本（搜狗、水杉、微软拼音、微信版）在高分屏下同样可能受原版 144px 分辨率限制，本目录额外附带了可直接复用的 **2× 高清 32 帧 80ms 透明 APNG**：

- `hd-assets/head_hd_2x.png`（`320×288`，32 帧，含眨眼与 2.5D 发丝摇摆）
- `hd-assets/tail_hd_2x.png`（`108×288`，32 帧，含拆层猫腿与 2.5D 独立摇尾）

欢迎作者或其他平台维护者自由选用或进一步裁切适配。

---

## 目录结构

```text
fcitx5/
├── README.md                  # 本说明文档
├── preview.gif                # 60fps 动态预览图
├── preview.png                # 静态预览图
├── theme/jiqi-cat/            # Fcitx5 主题目录（含静态回退图与 60fps 精灵图）
├── hd-assets/                 # 可复用的 2× 高清 32 帧 APNG（猫头与猫尾）
└── patch/
    ├── fcitx5-jiqi-cat.patch  # 仅包含 jiqi-cat 动图与矢量肚皮的纯净补丁
    ├── build-and-install.sh   # 自动匹配版本编译安装脚本
    └── restore-stock.sh       # 一键恢复原版 classicui 脚本
```

## 来源与致谢

由 [@MingCongChan](https://github.com/MingCongChan) 基于 [@yyyyolo7a79-sketch](https://github.com/yyyyolo7a79-sketch) 的搜狗原版皮肤 v1.2 进行高清重绘、2.5D 骨骼重制并移植至 Linux Fcitx5。原角色与原皮肤素材权利归各自权利人。
