#!/bin/bash
# Hoja de contactos de una o varias tomas: un fotograma cada $PASO segundos (por defecto 1), en revision/<toma>.jpg
# Uso: bash hoja.sh [-p paso] toma1 toma2 ...
cd "$(dirname "$0")/.." || exit 1
PASO=1; COLS=5; ANCHO=384
if [ "$1" = "-p" ]; then PASO=$2; shift 2; fi
mkdir -p revision
for t in "$@"; do
  f="tomas/$t.mp4"; [ -f "$f" ] || { echo "falta $f"; continue; }
  d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$f")
  n=$(python -c "import math;print(max(1,math.ceil($d/$PASO)))" 2>/dev/null || py -3.12 -c "import math;print(max(1,math.ceil($d/$PASO)))")
  filas=$(( (n + COLS - 1) / COLS ))
  ffmpeg -v error -y -i "$f" -vf "fps=1/$PASO:start_time=0.2,scale=$ANCHO:-1,tile=${COLS}x${filas}" -frames:v 1 -q:v 3 "revision/$t.jpg"
  echo "$t  ${d}s  -> revision/$t.jpg"
done
