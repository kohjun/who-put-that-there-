#!/usr/bin/env bash
# GitHub Linux 러너와 로컬에서 같은 검사 순서를 사용한다. 계정 인증이 필요 없다.
set -euo pipefail
cd "$(dirname "$0")/../.."
python3 -B -m unittest discover -s Tools/CI -p 'test_*.py'
(
    # 여러 SDK가 설치된 러너에서도 이 폴더의 global.json으로 .NET 8을 선택한다.
    cd Tools/CI
    dotnet restore Checks.csproj --locked-mode
    dotnet build Checks.csproj --no-restore --configuration Release
)
export WPTT_CHECKS_DLL="$PWD/Tools/CI/bin/Release/net8.0/Checks.dll"
dotnet "$WPTT_CHECKS_DLL"
dotnet "$WPTT_CHECKS_DLL" balance
dotnet "$WPTT_CHECKS_DLL" kinetic
bash Tools/RunRoomSmoke.sh 2
bash Tools/RunRoomSmoke.sh 16
bash Tools/RunRoomSmoke.sh 2 devices
bash Tools/RunRoomSmoke.sh 2 match
bash Tools/RunRoomSmoke.sh 16 match
bash Tools/RunRoomSmoke.sh 2 credits
bash Tools/RunRoomSmoke.sh 16 credits
