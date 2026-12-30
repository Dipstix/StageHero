#!/bin/sh
# Copies the shapes of the mod to where the test pictures need them, in the older C# that Unity has. build.sh and preview.sh call this.
cd "$(dirname "$0")" || exit 1
{ echo "using System; using System.Collections.Generic;"; sed 's/^namespace \(.*\);/namespace \1 {/' ../../src/StageHero/Looks/EffectShape.cs; echo "}"; } > Assets/Editor/Stage/EffectShape.g.cs
