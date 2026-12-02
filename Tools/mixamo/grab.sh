#!/bin/sh
# İndirilenler'deki Mixamo FBX'ini karakter klasörüne klip adıyla taşır.
# sh Tools/mixamo/grab.sh <Karakter> <Klip> "<Mixamo dosya adı.fbx>"
R=C:/Users/halp2/Documents/GitHub/Purrcival
D=/c/Users/halp2/Downloads
mkdir -p "$R/Builds/mixamo/$1"
for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15; do
  [ -f "$D/$3" ] && [ ! -f "$D/$3.crdownload" ] && break
  timeout 1 tail -f /dev/null 2>/dev/null
done
if [ -f "$D/$3" ]; then mv "$D/$3" "$R/Builds/mixamo/$1/$2.fbx" && echo "$1/$2 TAMAM $(stat -c %s "$R/Builds/mixamo/$1/$2.fbx")"; else echo "$1/$2 YOK: $3"; fi
