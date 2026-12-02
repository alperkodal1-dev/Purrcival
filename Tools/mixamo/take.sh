#!/bin/sh
# İndirilenler'deki en yeni .fbx'i Builds/mixamo/<Karakter>/<Klip>.fbx olarak taşır (Chrome indirmeleri adıyla düşer).
# sh Tools/mixamo/take.sh <Karakter> <Klip>
R=C:/Users/halp2/Documents/GitHub/Purrcival
F=$(ls -t /c/Users/halp2/Downloads/*.fbx 2>/dev/null | head -1)
[ -z "$F" ] && { echo "YOK"; exit 1; }
[ "$(stat -c %Y "$F")" -lt "$(( $(date +%s) - 180 ))" ] && { echo "ESKI: $F"; exit 1; }
mkdir -p "$R/Builds/mixamo/$1"; mv "$F" "$R/Builds/mixamo/$1/$2.fbx" && echo "$1/$2 <- $(basename "$F") $(stat -c %s "$R/Builds/mixamo/$1/$2.fbx")"
