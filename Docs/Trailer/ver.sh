#!/bin/bash
# Hoja de contactos de una toma: ver.sh <video> [columnas] [filas]  -> revision/<nombre>.jpg
v="$1"; c="${2:-4}"; f="${3:-2}"; n=$((c*f))
b=$(basename "$v" .mp4); d="$(dirname "$0")/revision"; mkdir -p "$d"
dur=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$v")
ffmpeg -v error -y -i "$v" -vf "fps=$n/$dur,scale=480:-1,tile=${c}x${f}:padding=4" -frames:v 1 -q:v 4 "$d/$b.jpg"
echo "$d/$b.jpg dur=$dur"
