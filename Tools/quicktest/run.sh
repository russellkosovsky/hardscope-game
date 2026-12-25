#!/bin/sh
# Runs an NUnit test assembly in seconds, without Unity, for logic that touches no engine objects (Vector2, Mathf and the like are fine).
#   Tools/quicktest/run.sh Hardscope.Trackpad.Tests ["regex on test names"]
cd "$(dirname "$0")/../.." || exit 1; ASM=${1:?test assembly name}; shift
E=/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Resources/Scripting; D=.swarm/quicktest; mkdir -p $D
python3 -I Tools/compile.py --dll $D "$ASM" | grep -E "FAIL|error|LINT" && exit 1
CSC=$(ls $E/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll); NU=$(ls Library/PackageCache/com.unity.ext.nunit*/net*/unity-custom/nunit.framework.dll | head -1); RT=$(ls -d $E/DotNetSdk/shared/Microsoft.NETCore.App/* | tail -1)
if [ ! -f $D/run.dll ] || [ Tools/quicktest/Program.cs -nt $D/run.dll ]; then
  $E/DotNetSdk/dotnet exec $CSC -nologo -out:$D/run.dll -r:$NU $(ls $RT/System.*.dll $RT/netstandard.dll $RT/mscorlib.dll | grep -v Native | sed 's/^/-r:/') Tools/quicktest/Program.cs || exit 1
  echo "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$(basename $RT)\"}}}" > $D/run.runtimeconfig.json
fi
exec $E/DotNetSdk/dotnet exec $D/run.dll "$D/$ASM.dll" "$PWD/$D;$E/Managed/UnityEngine;$(dirname "$NU")" "$@"
