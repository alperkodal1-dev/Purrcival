#!/bin/sh
# İndirilenler'e adı <desen> içeren yeni .fbx düşene kadar bekler (en çok 90 sn), sonra take.sh ile taşır.
# sh Tools/mixamo/wait_take.sh <Karakter> <Klip> "<desen>"
for i in $(seq 1 30); do
  F=$(ls -t /c/Users/halp2/Downloads/*.fbx 2>/dev/null | head -1)
  case "$F" in *"$3"*) [ $(( $(date +%s) - $(stat -c %Y "$F") )) -lt 150 ] && break;; esac
  sleep 3
done
sh "$(dirname "$0")/take.sh" "$1" "$2"
