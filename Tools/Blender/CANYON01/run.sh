#!/usr/bin/env bash
set -euo pipefail
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
if [[ -n "${BLENDER_EXE:-}" ]]; then
  exe="$BLENDER_EXE"
elif command -v blender >/dev/null 2>&1; then
  exe=$(command -v blender)
else
  shopt -s nullglob
  candidates=("/c/Program Files/Blender Foundation/"Blender*/blender.exe)
  if (( ${#candidates[@]} == 0 )); then
    echo 'CANYON01: Blender not found. Set BLENDER_EXE to the full blender.exe path.' >&2
    exit 1
  fi
  # Version sort (5.0 after 4.5); use the latest installed stable folder.
  exe=$(printf '%s\n' "${candidates[@]}" | sort -V | tail -n 1)
fi
script="$here/build.py"
if command -v cygpath >/dev/null 2>&1; then script=$(cygpath -w "$script"); fi
"$exe" --background --factory-startup --python-exit-code 1 --python "$script" -- "$@"
