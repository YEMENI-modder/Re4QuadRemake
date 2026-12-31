#!/usr/bin/env bash
# bash shot.sh [English|Arabic|Portuguese] [Dark|Light|Pink] [game file to open ...]   pictures of the windows go to shots/
K="$(cd "$(dirname "$0")" && pwd)"; L="${1:-English}"; T="${2:-Dark}"; shift $(( $# < 2 ? $# : 2 ))
F=(); for f in "$@"; do F+=("$(realpath "$f")"); done
mkdir -p "$K/shots"
bash "$K/run_test.sh" "$K/Shot.cs" "$K/shots" "$L" "$T" "${F[@]}"
ls "$K/shots"
