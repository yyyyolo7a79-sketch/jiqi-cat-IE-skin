#!/usr/bin/env bash
set -euo pipefail

BACKUP="${XDG_DATA_HOME:-$HOME/.local/share}/fcitx5/jiqi-cat-backup/libclassicui.so.orig"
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

if [[ -f "$BACKUP" ]]; then
  sudo install -m 755 "$BACKUP" "${LIBCLASSICUI}.restore"
  sudo mv -f "${LIBCLASSICUI}.restore" "$LIBCLASSICUI"
  echo "[ok] Restored stock libclassicui.so from backup."
else
  echo "Backup not found at $BACKUP. Please reinstall your distro's fcitx5 package (e.g. sudo pacman -S fcitx5)." >&2
  exit 1
fi

if [[ "${XDG_CURRENT_DESKTOP:-}" == *KDE* ]] && [[ "${XDG_SESSION_TYPE:-}" == "wayland" ]] && command -v kwriteconfig6 >/dev/null 2>&1; then
  qdbus6 org.fcitx.Fcitx5 /controller org.fcitx.Fcitx.Controller1.Exit 2>/dev/null || true
  sleep 0.5
  kwriteconfig6 --file kwinrc --group Wayland --key InputMethod --type path --notify ""
  sleep 0.5
  kwriteconfig6 --file kwinrc --group Wayland --key InputMethod --type path --notify "/usr/share/applications/org.fcitx.Fcitx5.desktop"
else
  fcitx5 -rd >/dev/null 2>&1 || true
fi

echo "[ok] Restored stock Fcitx5 ClassicUI."
