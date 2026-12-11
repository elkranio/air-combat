#!/usr/bin/env bash
set -euo pipefail
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
if [[ -n "${BLENDER_EXE:-}" ]]; then exe="$BLENDER_EXE"
elif command -v blender >/dev/null 2>&1; then exe=$(command -v blender)
else
  shopt -s nullglob
  candidates=("/c/Program Files/Blender Foundation/"Blender*/blender.exe)
  if (( ${#candidates[@]} == 0 )); then echo 'Set BLENDER_EXE to blender.exe' >&2; exit 1; fi
  exe=$(printf '%s\n' "${candidates[@]}" | sort -V | tail -n 1)
fi
script="$here/build.py"
if command -v cygpath >/dev/null 2>&1; then script=$(cygpath -w "$script"); fi
"$exe" --background --factory-startup --python-exit-code 1 --python "$script" -- "$@"
