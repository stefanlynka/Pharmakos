#!/usr/bin/env bash
# Run board.py draft on each spec in turn, surviving ComfyUI crashes.
#
#   Tools/Art/supervise_drafts.sh <log> <spec>[+<spec>...] [<spec>...]
#
# Each argument after the log is one step (join specs drafted together with +). A step is rerun
# until it exits 0; drafting skips images that already exist, so a rerun picks up where the crash
# left it, or after a minute when ComfyUI was busy with another job. ComfyUI's webui.sh restarts it after a ROCm abort, but an abort sometimes hangs the
# process instead: if ComfyUI hasn't answered for 3 minutes, the hung main.py is killed and
# webui.sh started again in the background (output in Claude/Art/comfyui.log).
# BOARD_ARGS adds options to every draft call, e.g. BOARD_ARGS="--root Claude/Art/restyle --count 4".
cd "$(dirname "$0")/../.." || exit 1
LOG="$1"; shift
URL="${COMFYUI_URL:-http://192.168.1.73:8188}"
alive() { curl -s -m 5 -o /dev/null "$URL/queue"; }
revive() {
  for i in $(seq 36); do alive && return 0; sleep 5; done
  echo "*** ComfyUI silent for 3 min at $(date +%T): killing and restarting it ***"
  pkill -9 -f 'ComfyUI/main.py'; sleep 5
  pgrep -f 'webui.sh' >/dev/null || (cd ~/comfyui && nohup ./webui.sh >> "$OLDPWD/Claude/Art/comfyui.log" 2>&1 &)
  for i in $(seq 60); do alive && return 0; sleep 5; done
  echo "*** ComfyUI did not come back ***"; return 1
}
for step in "$@"; do
  IFS=+ read -ra specs <<< "$step"
  for try in $(seq 30); do
    echo "=== $step (try $try) $(date +%T)"
    python3 -u Tools/Art/board.py draft "${specs[@]}" $BOARD_ARGS && break
    # A crash, or ComfyUI busy with someone else's job (board.py won't queue behind it): wait, then go again.
    sleep 60
    revive || exit 1
  done
done
echo "exit 0"
