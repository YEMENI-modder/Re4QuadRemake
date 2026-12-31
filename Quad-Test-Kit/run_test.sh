#!/usr/bin/env bash
# bash run_test.sh <source file .cs> [arguments]   compiles it against run/Re4QuadRemake.exe and starts it on a virtual screen
K="$(cd "$(dirname "$0")" && pwd)"; SRC="$(realpath "$1")"; shift; N="$(basename "$SRC" .cs)"; A=/usr/lib/mono/4.8-api
[ -f "$K/run/Re4QuadRemake.exe" ] || { echo "First: python3 build.py <project> --test"; exit 1; }
REFS=""; for r in mscorlib System System.Core System.Drawing System.Windows.Forms System.Xml System.Data; do REFS="$REFS -r:$A/$r.dll"; done
mono "$K/compiler/csc.exe" -nologo -noconfig -nostdlib -langversion:7.3 -nowarn:0618,0168,0219 $REFS -t:exe "-out:$K/run/$N.exe" "-r:$K/run/Re4QuadRemake.exe" "-r:$K/run/OpenTK.dll" "-r:$K/run/OpenTK.GLControl.dll" "-r:$K/run/Newtonsoft.Json.dll" "$SRC" || exit 1
if ! { pgrep -f "Xvfb :9" >/dev/null && [ -S /tmp/.X11-unix/X9 ]; }; then
    rm -f /tmp/.X9-lock /tmp/.X11-unix/X9
    setsid Xvfb :9 -screen 0 1920x1100x24 +extension GLX >/dev/null 2>&1 </dev/null &
    sleep 2
fi
export XDG_CONFIG_HOME="$(mktemp -d)" XDG_DATA_HOME="$(mktemp -d)"   # no settings or recovery files of an earlier run
cd "$K/run" && DISPLAY=:9 LIBGL_ALWAYS_SOFTWARE=1 timeout "${SECONDS_MAX:-110}" mono --debug "$N.exe" "$@" 2>&1 | grep -vE "Gtk|SetWindow|SendMess"
exit "${PIPESTATUS[0]}"
