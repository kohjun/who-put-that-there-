#!/usr/bin/env bash
# Linux용 Unity 6.0의 동봉 컴파일러와 Mono를 사용한다. Unity 프로젝트를 열지 않는다.
set -euo pipefail
cd "$(dirname "$0")/.."
data="${UNITY_EDITOR_DATA:-/workspace/Unity/6000.0.75f1/Editor/Data}"
mono="$data/MonoBleedingEdge"
nunit="$data/Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/nunit.framework.dll"
work="$(mktemp -d)"
trap 'rm -f "$work/LogicTests.exe" "$work/nunit.framework.dll"; rmdir "$work"' EXIT
cp "$nunit" "$work/"
args=(-noconfig -nostdlib -nologo -target:exe -langversion:9 -warn:4 "-r:$work/nunit.framework.dll")
for lib in "$mono"/lib/mono/4.5/{mscorlib,System,System.Core,System.Numerics,System.Numerics.Vectors}.dll; do
    args+=("-r:$lib")
done
src=Assets/_Project/Scripts
tests=(Tools/LogicTestRunner.cs)
for file in Assets/_Project/Tests/Editor/*Tests.cs; do
    if [[ "$file" != */SetupTests.cs ]]; then tests+=("$file"); fi
done
if [[ "${1:-}" == --measure-workshop ]]; then
    args+=(-optimize+)
    tests=(Tools/WorkshopMeasure.cs)
elif [[ "${1:-}" == --measure-devices ]]; then
    args+=(-optimize+)
    tests=(Tools/DeviceMeasure.cs)
elif [[ "${1:-}" == --measure-inputs ]]; then
    args+=(-optimize+)
    tests=(Tools/InputMeasure.cs)
elif [[ $# -gt 0 ]]; then
    echo '사용법  bash Tools/RunLogicTests.sh [--measure-workshop | --measure-devices | --measure-inputs]' >&2
    exit 2
fi
"$data/NetCoreRuntime/dotnet" "$data/DotNetSdkRoslyn/csc.dll" "${args[@]}" "-out:$work/LogicTests.exe" \
    "${tests[@]}" "$src"/Network/{IRoomTransport,LocalPair,Room*,LoopbackTransport,RunnerPose}.cs \
    "$src"/{Building/Rules/*,Devices/Logic/*,Scoring/ScoreRules,Scoring/SpecialPrize,UI/TrialText,UI/RecoveryStatus,GameModes/TrialClock,GameModes/RaceOrder,Art/RunnerMotion,Audio/EffectSamples,Audio/CeremonySound,Platform/RoomInvite,Platform/SteamParty}.cs
"$mono/bin/mono" "$work/LogicTests.exe"
