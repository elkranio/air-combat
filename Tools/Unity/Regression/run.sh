#!/usr/bin/env bash
set -euo pipefail

usage() {
    cat <<'HELP'
Usage: bash Tools/Unity/Regression/run.sh [--build-player] [--keep-project]
Set UNITY_EDITOR to the path to Unity.exe to override the Unity Hub installation.
HELP
}

build_player=false
keep_project=false
for option in "$@"; do
    case "$option" in
        --build-player) build_player=true ;;
        --keep-project) keep_project=true ;;
        -h|--help) usage; exit 0 ;;
        *) usage >&2; exit 2 ;;
    esac
done

script_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
root=$(git -C "$script_dir" rev-parse --show-toplevel)
cd -- "$root"
root=$(pwd -P)
version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')
unity=$(cygpath -au "${UNITY_EDITOR:-C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe}")
if [[ ! -x "$unity" ]]; then
    printf 'Unity %s not found at %s. Set UNITY_EDITOR.\n' "$version" "$unity" >&2
    exit 2
fi

work="$root/Library/Regression"
mkdir -p -- "$work"
work=$(cd -- "$work" && pwd -P)
if [[ "$work" != "$root/Library/Regression" ]]; then
    printf 'The regression output directory resolves outside Library/Regression.\n' >&2
    exit 2
fi
run=$(mktemp -d "$work/arch01.XXXXXXXX")
project="$run/project"
logs="$run/results"
mkdir -- "$project" "$logs"

cleanup() {
    local status=$?
    if [[ -d "$project" && "$keep_project" == false ]]; then
        local resolved
        resolved=$(cd -- "$project" && pwd -P)
        if [[ "$resolved" == "$work"/arch01.????????/project && "$resolved" == "$project" ]]; then
            rm -rf -- "$resolved"
        else
            printf 'Skipped cleanup of an unexpected project path: %s\n' "$resolved" >&2
        fi
    fi
    printf 'Regression results: %s\n' "$logs"
    return "$status"
}
trap cleanup EXIT

# Snapshot the current worktree, including local non-ignored additions. Archive
# files by value. Unity never opens the original project for these tests.
git ls-files -z --cached --others --exclude-standard -- Assets Packages ProjectSettings \
    Tools/Airshow/AIRSHOW05/03-staircase/reference.json > "$run/source-files"
sort -zu "$run/source-files" | while IFS= read -r -d '' path; do
    if [[ -f "$path" ]]; then
        printf '%s\0' "$path"
    fi
done | tar -chf - --null -T - | tar -xf - -C "$project"

mkdir -p -- "$project/Assets/Arch01Regression/Editor"
cp -- "$script_dir"/Editor/*.cs "$project/Assets/Arch01Regression/Editor/"
touch -- "$project/.arch01-regression-project"
git rev-parse HEAD > "$logs/revision.txt"
git status --porcelain=v1 > "$logs/worktree-status.txt"

export TRIDENT_REGRESSION_OUTPUT
TRIDENT_REGRESSION_OUTPUT=$(cygpath -aw "$logs")
unity_project=$(cygpath -aw "$project")

unity_run() {
    local name=$1 method=$2
    shift 2
    local logfile="$logs/$name.log"
    printf 'Running %s\n' "$name"
    if ! MSYS2_ARG_CONV_EXCL='*' "$unity" -batchmode -nographics -projectPath "$unity_project" \
        -executeMethod "$method" -logFile "$(cygpath -aw "$logfile")" "$@"; then
        if [[ -f "$logfile" ]]; then
            tail -n 40 -- "$logfile" >&2
        fi
        exit 1
    fi
}

unity_run play AirCombat.ArchSmoke.Run
grep -q '^ARCH ALL PASS' "$logs/play.log"
test "$(grep -c '^ARCH PASS ' "$logs/play.log")" -eq 20
unity_run editor AirCombat.ArchAuthoringProbe.Run -quit
grep -q '^ARCH F02 authored menu contracts PASS' "$logs/editor.log"
grep -q '^ARCH EDITOR AUDITS PASS' "$logs/editor.log"
unity_run render-profiles AirCombat.ArchRenderProbe.Run
grep -q '^ARCH RENDER PASS' "$logs/render-profiles.log"

if [[ "$build_player" == true ]]; then
    unity_run player AirCombat.ArchSmoke.BuildWindows -quit
    grep -q '^ARCH build Succeeded:' "$logs/player.log"
fi
printf 'ARCH01 regression passed.\n'
