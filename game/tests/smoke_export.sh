#!/bin/bash
# Runs the smoke runs against the EXPORTED game instead of the project folder. An export converts resources and
# compiles scripts, and that can break what the editor runs fine (2026-11-27: every map lost its towers). So before
# an APK goes onto a phone: export the "Testpaket" preset (the game plus tests/) as a pack and play it headless.
# Usage (Git Bash, from game/):  GODOT=/path/to/godot_console.exe tests/smoke_export.sh
# Exit code 0 only when both runs pass.
set -u
cd "$(dirname "$0")/.."
: "${GODOT:?set GODOT to the Godot console binary}"

# The export caches converted resources by the resource file alone: after a change to a resource's script it would
# pack the stale conversion again (seen with the tower fix), so the cache goes first.
rm -rf .godot/exported
mkdir -p build/testpaket
pack="$(pwd -W 2>/dev/null || pwd)/build/testpaket/game.pck"
rm -f "$pack"
# The Android export plugin may start an adb server that keeps the console starter's output alive, so the starter does
# not return although the pack is long written (2026-12-12: five minutes without CPU, B-1814). The pack is the result:
# wait for it in the background, call it done once its size has stood still for a few seconds, and end the export
# process that THIS script started (not the adb server, which may serve a device).
"$GODOT" --headless --path . --export-pack Testpaket "$pack" > build/testpaket/export.log 2>&1 &
export_pid=$!
last_size=-1
still=0
for _ in $(seq 1 ${EXPORT_WAIT_SECONDS:-300}); do
	sleep 1
	size=$(stat -c %s "$pack" 2>/dev/null || echo 0)
	if [ "$size" -gt 0 ] && [ "$size" = "$last_size" ]; then still=$((still + 1)); else still=0; fi
	last_size=$size
	kill -0 "$export_pid" 2>/dev/null || break
	[ "$still" -ge 5 ] && { kill "$export_pid" 2>/dev/null; break; }
done
# Out of time without a finished pack: end the export instead of waiting on it for ever.
if kill -0 "$export_pid" 2>/dev/null; then kill "$export_pid" 2>/dev/null; fi
wait "$export_pid" 2>/dev/null
if [ ! -s "$pack" ]; then
	echo "export failed, see build/testpaket/export.log"
	exit 1
fi

# From its own folder, so nothing can fall back to the project's files.
cd build/testpaket
failed=0
for scene in smoke_screens smoke_writing smoke_level; do
	# smoke_level runs with a fixed frame time: the same game time per frame however loaded the machine is (B-1816).
	# The other two smokes wait for real frames and turn red with it (smoke_screens: the second back press), so no.
	fps=""
	[ "$scene" = smoke_level ] && fps="--fixed-fps 60"
	"$GODOT" --headless $fps --main-pack game.pck "res://tests/$scene.tscn" > "$scene.log" 2>&1
	code=$?
	echo "$scene: exit $code, $(grep -c '^TURM' "$scene.log") log lines, $(grep -c 'ABWEICHUNG\|SCRIPT ERROR' "$scene.log") deviations or script errors"
	[ "$code" -ne 0 ] && failed=1
	# The exit code alone is not proof: a run that closed the app early ends with 0 too. Only the closing line counts.
	grep -q 'fertig, 0 Abweichungen' "$scene.log" || { echo "$scene: no closing line with 0 deviations"; failed=1; }
	grep -q 'SCRIPT ERROR' "$scene.log" && failed=1
done
# The phone shows which version is installed only if the export plugin stamped the package.
grep -qE 'version [0-9]{4}-[0-9]{2}-[0-9]{2} ' smoke_screens.log || { echo "package without build stamp (addons/build_version)"; failed=1; }
exit $failed
