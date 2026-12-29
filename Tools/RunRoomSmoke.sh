#!/usr/bin/env bash
set -euo pipefail
if [[ "${1:-}" == latency ]]; then
    if [[ $# -lt 2 || $# -gt 3 || ! -x "$2" || ! -f "$2" || ( ${3:-match} != match && ${3:-match} != credits ) ]]; then
        echo "사용법: bash Tools/RunRoomSmoke.sh latency /path/to/toxiproxy-server-linux-amd64 [match|credits]"
        exit 2
    fi
    proxy="$(realpath "$2")"
else
    count="${1:-16}"
    [[ "$count" =~ ^([2-9]|1[0-6])$ ]] || { echo "2~16 사이의 프로세스 수를 지정하세요."; exit 2; }
    mode="${2:-room}"
    if [[ "$mode" != room && "$mode" != match && "$mode" != credits && ( "$mode" != devices || "$count" != 2 ) ]]; then
        echo "기본 검사는 2~16, 설치 코인 대전은 2~16 credits, 장치 검사는 2 devices, 모의 온라인 대전은 2~16 match를 지정하세요."
        exit 2
    fi
    if [[ "$mode" == match ]]; then
        echo "온라인 방 모의 시험 · 로컬 TCP $count개 프로세스 · 시험용 좌표와 가속 시계 · UGS·Relay·Unity 물리 미사용"
    fi
fi
cd "$(dirname "$0")/.."
data="${UNITY_EDITOR_DATA:-/workspace/Unity/6000.0.75f1/Editor/Data}"
mono="$data/MonoBleedingEdge"
work="$(mktemp -d)"
trap 'rm -f "$work/RoomSmoke.exe" "$work/port"; rmdir "$work"' EXIT
if [[ -n "${WPTT_CHECKS_DLL:-}" ]]; then
    launch=(dotnet "$WPTT_CHECKS_DLL")
else
    args=(-noconfig -nostdlib -nologo -target:exe -langversion:9 -warn:4)
    for lib in "$mono"/lib/mono/4.5/{mscorlib,System,System.Core,System.Numerics,System.Numerics.Vectors}.dll; do
        args+=("-r:$lib")
    done
    src=Assets/_Project/Scripts
    "$data/NetCoreRuntime/dotnet" "$data/DotNetSdkRoslyn/csc.dll" "${args[@]}" "-out:$work/RoomSmoke.exe" \
        Tools/RoomSmoke.cs Tools/DeviceSmoke.cs Tools/MatchSmoke.cs Tools/CreditSmoke.cs "$src"/Network/{IRoomTransport,LocalPair,Room*,LoopbackTransport,RunnerPose}.cs \
        "$src"/{Building/Rules/*,Devices/Logic/*,Scoring/ScoreRules,Platform/RoomInvite}.cs
    launch=("$mono/bin/mono" "$work/RoomSmoke.exe")
fi
if [[ "${1:-}" == latency ]]; then
    python3 -B Tools/ToxiproxySmoke.py "$proxy" --mode "${3:-match}" "${launch[@]}"
    exit 0
fi
"${launch[@]}" "$count" 0 "$work/port" "$mode" &
pids=("$!")
for attempt in {1..200}; do
    [[ -s "$work/port" ]] && break
    sleep .02
done
[[ -s "$work/port" ]] || { echo "포트 준비 실패"; wait "${pids[0]}"; exit 1; }
port="$(cat "$work/port")"
for ((i=1; i<count; i++)); do
    "${launch[@]}" "$count" "$i" "$port" "$mode" &
    pids+=("$!")
done
result=0
for pid in "${pids[@]}"; do wait "$pid" || result=1; done
exit "$result"
