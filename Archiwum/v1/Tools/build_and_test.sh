#!/bin/bash
# build, then play all scenarios
S="$1"; /c/dev/Game/Tools/unity.sh Wyrwa.EditorTools.Setup.${2:-BuildWindows} "$(cygpath -w "$S")\\build.log" | grep -E "error|WYRWA|exit" | cut -c1-240; grep -q "build Succeeded" "$S/build.log" && timeout 100 /c/dev/Game/Tools/selftest.sh "$S"
