#!/usr/bin/env bash
# Installs what the kit needs (Ubuntu / Debian). Run once.
set -e
if command -v mono Xvfb convert >/dev/null && [ -f /usr/lib/mono/4.8-api/mscorlib.dll ]; then echo "Ready (already installed)."; exit 0; fi
S=; [ "$(id -u)" = 0 ] || S=sudo
$S apt-get update -qq || true
$S env DEBIAN_FRONTEND=noninteractive apt-get install -y -qq mono-complete xvfb libgl1 libgl1-mesa-dri libglx-mesa0 libgdiplus imagemagick procps >/dev/null
mono --version | head -1
[ -f /usr/lib/mono/4.8-api/mscorlib.dll ] && echo "Ready." || { echo "ERROR: /usr/lib/mono/4.8-api is missing."; exit 1; }
