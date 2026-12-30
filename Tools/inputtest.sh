#!/bin/bash
P=$(cd "$(dirname "$0")/.." && pwd)
# only the windowed mouse and keyboard test (about 10 s)
W=$(cygpath -w "$1"); rm -f "$1"/st_input/*.png; timeout 60 "$P"/${WYRWA_BUILD:-Build/Windows}/Wyrwa.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -selftest "$W\\st_input" -plan input -logFile "$W\\st_input.log" >/dev/null 2>&1; echo "exit $?"; grep -E "SELFTEST|No button|Exception" "$1/st_input.log" | grep -v "^UnityEngine"
