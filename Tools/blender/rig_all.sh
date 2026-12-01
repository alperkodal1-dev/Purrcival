#!/bin/sh
# Meshy T-poz karakterlerini otomatik iskeletler (auto_rig.py), CatKnight.fbx animasyonlarını aktarır → Resources/Models/{Ad}.fbx
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
R=C:/Users/halp2/Documents/GitHub/Purrcival
A="Idle=PurrcivalRig|PurrcivalRig|Idle:0.8,Run=PurrcivalRig|PurrcivalRig|Run:0.8,Attack=PurrcivalRig|PurrcivalRig|Attack:0.85,Cast=PurrcivalRig|PurrcivalRig|Cast,Hit=PurrcivalRig|PurrcivalRig|Hit,Death=PurrcivalRig|PurrcivalRig|Death,Victory=PurrcivalRig|PurrcivalRig|Victory,Interact=PurrcivalRig|PurrcivalRig|Interact"
mkdir -p "$R/Builds/meshy/rig"
for n in "$@"; do
  "$B" -b --python "$R/Tools/blender/auto_rig.py" -- "$R/Builds/meshy/$n.glb" "$R/Assets/KediSovalye/Resources/Models/CatKnight.fbx" "$R/Assets/KediSovalye/Resources/Models/$n.fbx" "$R/Builds/meshy/rig/$n" "$A" > "$R/Builds/meshy/rig/$n.log" 2>&1
  if [ -f "$R/Assets/KediSovalye/Resources/Models/$n.fbx" ]; then echo "$n TAMAM"; else echo "$n HATA"; tail -3 "$R/Builds/meshy/rig/$n.log"; fi
  rm -f "$R/Assets/KediSovalye/Resources/Props/$n.glb"   # karakterin prop kopyası gereksiz
done
echo BITTI
