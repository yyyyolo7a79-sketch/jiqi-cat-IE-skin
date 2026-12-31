#!/usr/bin/env bash
set -euo pipefail

# Build and install the 60fps animated classicui patch for Fcitx5 (jiqi-cat)
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
FCITX5_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
WORK_DIR="${XDG_CACHE_HOME:-$HOME/.cache}/fcitx5-jiqi-cat-build"
THEME_DST="${XDG_DATA_HOME:-$HOME/.local/share}/fcitx5/themes/jiqi-cat"
BACKUP_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/fcitx5/jiqi-cat-backup"

# 1. Detect installed fcitx5 version
if command -v fcitx5 >/dev/null 2>&1; then
  VER="$(fcitx5 --version | grep -oE '[0-9]+\.[0-9]+\.[0-9]+' | head -n1)"
else
  echo "Error: fcitx5 not found in PATH." >&2
  exit 1
fi
echo "[info] Detected fcitx5 version: ${VER}"

# 2. Locate installed libclassicui.so
LIBCLASSICUI=""
for cand in \
  /usr/lib/fcitx5/libclassicui.so \
  /usr/lib64/fcitx5/libclassicui.so \
  /usr/lib/x86_64-linux-gnu/fcitx5/libclassicui.so \
  /usr/lib/aarch64-linux-gnu/fcitx5/libclassicui.so; do
  if [[ -f "$cand" ]]; then
    LIBCLASSICUI="$cand"
    break
  fi
done
if [[ -z "$LIBCLASSICUI" ]]; then
  echo "Error: Could not locate libclassicui.so." >&2
  exit 1
fi
echo "[info] Target addon library: ${LIBCLASSICUI}"

# 3. Install theme assets
mkdir -p "$(dirname "$THEME_DST")"
rm -rf "$THEME_DST"
cp -r "$FCITX5_DIR/theme/jiqi-cat" "$THEME_DST"
echo "[ok] Installed theme assets to ${THEME_DST}"

# 4. Clone matching fcitx5 tag and apply patch
mkdir -p "$WORK_DIR"
if [[ ! -d "$WORK_DIR/fcitx5-src" ]]; then
  git clone --depth 1 --branch "$VER" https://github.com/fcitx/fcitx5.git "$WORK_DIR/fcitx5-src"
else
  git -C "$WORK_DIR/fcitx5-src" fetch --depth 1 origin tag "$VER" || true
  git -C "$WORK_DIR/fcitx5-src" checkout -f "$VER"
  git -C "$WORK_DIR/fcitx5-src" reset --hard "$VER"
fi

git -C "$WORK_DIR/fcitx5-src" apply --check "$SCRIPT_DIR/fcitx5-jiqi-cat.patch"
git -C "$WORK_DIR/fcitx5-src" apply "$SCRIPT_DIR/fcitx5-jiqi-cat.patch"

# 5. Configure and build ONLY the classicui module
YOGA_OPT=""
if pkg-config --exists yoga 2>/dev/null || [[ -f /usr/lib/libyogacore.so ]] || [[ -f /usr/lib64/libyogacore.so ]]; then
  YOGA_OPT="-DUSE_SYSTEM_YOGA=ON"
fi

cmake -B "$WORK_DIR/build" -S "$WORK_DIR/fcitx5-src" -G Ninja \
  -DCMAKE_BUILD_TYPE=Release \
  -DCMAKE_INSTALL_PREFIX=/usr \
  -DCMAKE_SKIP_BUILD_RPATH=ON \
  -DENABLE_TEST=OFF -DENABLE_DOC=OFF \
  -DENABLE_ENCHANT=OFF -DENABLE_PRESAGE=OFF \
  -DENABLE_EMOJI=OFF -DENABLE_DATA=OFF \
  -DENABLE_COVERAGE=OFF ${YOGA_OPT}

ninja -C "$WORK_DIR/build" classicui

# 6. Back up original libclassicui.so (first run only) and install atomically
mkdir -p "$BACKUP_DIR"
if [[ ! -f "$BACKUP_DIR/libclassicui.so.orig" ]]; then
  cp "$LIBCLASSICUI" "$BACKUP_DIR/libclassicui.so.orig"
  echo "[ok] Backed up stock libclassicui.so to $BACKUP_DIR/libclassicui.so.orig"
fi

sudo install -m 755 "$WORK_DIR/build/bin/libclassicui.so" "${LIBCLASSICUI}.new"
sudo mv -f "${LIBCLASSICUI}.new" "$LIBCLASSICUI"
echo "[ok] Installed animated libclassicui.so"

# 7. Restart fcitx5 cleanly (supports KDE Plasma 6 Wayland and generic desktops)
if [[ "${XDG_CURRENT_DESKTOP:-}" == *KDE* ]] && [[ "${XDG_SESSION_TYPE:-}" == "wayland" ]] && command -v kwriteconfig6 >/dev/null 2>&1; then
  qdbus6 org.fcitx.Fcitx5 /controller org.fcitx.Fcitx.Controller1.Exit 2>/dev/null || true
  sleep 0.5
  kwriteconfig6 --file kwinrc --group Wayland --key InputMethod --type path --notify ""
  sleep 0.5
  kwriteconfig6 --file kwinrc --group Wayland --key InputMethod --type path --notify "/usr/share/applications/org.fcitx.Fcitx5.desktop"
  echo "[ok] Respawned fcitx5 via KWin Wayland"
else
  fcitx5 -rd >/dev/null 2>&1 || true
  echo "[ok] Restarted fcitx5"
fi

echo ""
echo "Done! Open Fcitx5 Settings -> Addons -> Classic User Interface and select '极其猫条·星眠轻摇 (jiqi-cat)'."
