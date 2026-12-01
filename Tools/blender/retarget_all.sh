#!/bin/sh
# Meshy iskeletli karakterlere animasyon aktarır → Resources/Models/{Ad}.fbx
# Kediler: CatKnight.fbx klipleri; fareler/porsuklar: Aldric.fbx (ağır şövalye) klipleri.
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
R=C:/Users/halp2/Documents/GitHub/Purrcival
M=$R/Assets/KediSovalye/Resources/Models
for n in "$@"; do
  case "$n" in
    Villager_*|CatGuard) src=$M/CatKnight.fbx; clips="Idle,Run,Attack,Cast,Hit,Death,Victory,Interact";;
    *) src=$M/Aldric.fbx; clips="Idle,Run,Attack,Cast,Hit,Death,Victory";;
  esac
  "$B" -b --python "$R/Tools/blender/retarget_meshy.py" -- "$R/Builds/meshy/mrig/$n.fbx" "$src" "$M/$n.fbx" "$clips" > "$R/Builds/meshy/mrig/$n.log" 2>&1
  if grep -q "^DONE" "$R/Builds/meshy/mrig/$n.log"; then echo "$n TAMAM"; else echo "$n HATA"; grep -E "Error|Traceback" "$R/Builds/meshy/mrig/$n.log" | head -2; fi
done
echo BITTI
