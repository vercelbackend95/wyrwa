#!/bin/bash
# slot.sh <kind> <count> <command...>   at most <count> commands of one kind run at a time on this computer
K="$1"; N="$2"; shift 2; D="$TEMP/wyrwa_slots"; D=$(cygpath "$D"); mkdir -p "$D"; T0=$SECONDS
while :; do for i in $(seq 1 $N); do L="$D/$K$i"; if mkdir "$L" 2>/dev/null; then trap 'rmdir "$L"' EXIT; [ $((SECONDS-T0)) -gt 2 ] && echo "(waited $((SECONDS-T0)) s for a free slot)"; "$@"; exit $?; fi; [ -n "$(find "$L" -maxdepth 0 -mmin +9 2>/dev/null)" ] && rmdir "$L" 2>/dev/null; done; sleep 1; done
