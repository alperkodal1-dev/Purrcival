#!/bin/sh
# Uygulama içi tarayıcı indirmeleri İndirilenler'e <uuid>.tmp adıyla düşer: en yeni .tmp/.fbx dosyasını
# boyutu durulunca karakter klasörüne klip adıyla taşır. sh Tools/mixamo/grab_latest.sh <Karakter> <Klip>
R=C:/Users/halp2/Documents/GitHub/Purrcival
D=/c/Users/halp2/Downloads
mkdir -p "$R/Builds/mixamo/$1"
F=""; last=-1
for i in $(seq 1 30); do
  F=$(ls -t "$D"/*.tmp "$D"/*.fbx 2>/dev/null | head -1)
  if [ -n "$F" ] && [ "$(stat -c %Y "$F")" -ge "$(( $(date +%s) - 120 ))" ]; then
    s=$(stat -c %s "$F"); [ "$s" = "$last" ] && [ "$s" -gt 1000 ] && break; last=$s
  fi
  timeout 1 tail -f /dev/null 2>/dev/null
done
if [ -n "$F" ] && head -c 18 "$F" | grep -q "Kaydara FBX"; then mv "$F" "$R/Builds/mixamo/$1/$2.fbx" && echo "$1/$2 TAMAM $(stat -c %s "$R/Builds/mixamo/$1/$2.fbx")"; else echo "$1/$2 YOK"; fi
