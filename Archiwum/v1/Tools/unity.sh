#!/bin/sh
# Usage: unity.sh <method> <log>   runs an editor method without opening the window
"/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -quit -projectPath 'C:\dev\Game' -executeMethod "$1" -logFile "$2"; echo "exit $?"
grep -E "error CS|Shader error|WYRWA|MESH|Exception|Missing" "$(cygpath "$2")" | sort -u | head -60
