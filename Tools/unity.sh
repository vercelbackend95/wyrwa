#!/bin/bash
# Usage: unity.sh <method> <log> [more editor arguments]   runs an editor method without opening the window, in the project this script belongs to
P=$(cd "$(dirname "$0")/.." && pwd)
"/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -quit -projectPath "$(cygpath -w "$P")" -executeMethod "$1" -logFile "$2" "${@:3}"; echo "exit $?"
grep -E "error CS|Shader error|WYRWA|MESH|Exception|Missing" "$(cygpath "$2")" | sort -u | head -60
