#!/bin/sh
# Compiles the effects and puts them where the mod takes them from. Needs the Unity editor of ProjectSettings/ProjectVersion.txt:
#   UNITY='C:/.../Editor/Unity.exe' tools/effects/build.sh
cd "$(dirname "$0")" || exit 1
sh ./shapes.sh || exit 1
"${UNITY:?Set UNITY to the path of Unity.exe}" -batchmode -nographics -projectPath . -executeMethod Build.Run -logFile build.log
code=$?
grep -E "^EFFECT|Shader error|Shader warning|error CS" build.log | sort -u
[ $code = 0 ] || { echo "It did not work. See tools/effects/build.log."; exit $code; }
cp Out/stagehero.effects ../../src/StageHero/Look/Effects.bundle && ls -l ../../src/StageHero/Look/Effects.bundle
