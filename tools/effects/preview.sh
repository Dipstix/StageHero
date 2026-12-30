#!/bin/sh
# Draws test pictures of the effects without the game. See Assets/Editor/Stage/Preview.cs:
#   UNITY='C:/.../Editor/Unity.exe' EFFECT_SHOTS=shots.txt tools/effects/preview.sh
cd "$(dirname "$0")" || exit 1
sh ./shapes.sh || exit 1
"${UNITY:?Set UNITY to the path of Unity.exe}" -batchmode -projectPath . -executeMethod Preview.Run -logFile preview.log
grep -E "^EFFECT|Shader error|Shader warning|error CS|Exception" preview.log | sort -u | head -40
