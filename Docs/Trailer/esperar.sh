#!/bin/bash
# Espera a que una toma termine de escribirse y saca su hoja de contactos: esperar.sh <nombre> [col] [fil]
f="$(dirname "$0")/tomas/$1.mp4"; t0=$(date +%s)
sleep 6
while true; do
  s1=$(stat -c %s "$f" 2>/dev/null || echo 0); sleep 5; s2=$(stat -c %s "$f" 2>/dev/null || echo 0)
  m=$(( $(date +%s) - $(stat -c %Y "$f" 2>/dev/null || echo 0) ))
  if [ "$s1" = "$s2" ] && [ "$s1" != "0" ] && [ $m -lt 600 ] && [ $(stat -c %Y "$f") -ge $t0 ]; then break; fi
  if [ $(( $(date +%s) - t0 )) -gt 400 ]; then echo TIMEOUT; break; fi
done
bash "$(dirname "$0")/ver.sh" "$f" "${2:-4}" "${3:-2}"
