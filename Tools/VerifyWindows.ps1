#Requires -Version 5.1
[CmdletBinding()]
param([string]$UnityPath, [switch]$SkipBuild)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$versionFile = Join-Path $project 'ProjectSettings/ProjectVersion.txt'
if ((Get-Content -LiteralPath $versionFile -Raw) -notmatch 'm_EditorVersion:\s*([^\s]+)') {
    throw 'ProjectVersion.txt에서 에디터 버전을 읽지 못했습니다.'
}
$version = $Matches[1]
if (!$UnityPath) {
    $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity $version 설치 경로가 다르면 -UnityPath로 Unity.exe를 지정하세요."
}
if (Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')) {
    throw '이 프로젝트의 에디터를 닫은 뒤 실행하세요. 프로젝트 잠금 파일이 있습니다.'
}

$reports = Join-Path $project ("TestResults/" + (Get-Date -Format 'yyyyMMdd_HHmmss_fff'))
New-Item -Path $reports -ItemType Directory | Out-Null
function Invoke-UnityStage {
    param([string]$Name, [string[]]$Options)
    $log = Join-Path $reports "$Name.log"
    $parameters = @('-batchmode', '-projectPath', $project, '-buildTarget', 'Win64', '-logFile', $log) + $Options
    # Windows의 공백이 있는 경로도 단일 인수로 넘긴다.
    $quoted = foreach ($arg in $parameters) { '"' + $arg + '"' }
    Write-Host "Unity 실행 중  $Name"
    $process = Start-Process -FilePath $UnityPath -ArgumentList ($quoted -join ' ') -WorkingDirectory $project -Wait -PassThru
    if ($process.ExitCode -eq 198) { throw "Unity Hub에서 라이선스를 활성화하세요. $log" }
    if ($process.ExitCode -ne 0) { throw "$Name 실패 (종료 코드 $($process.ExitCode)). $log" }
}

function Invoke-UnityTests {
    param([string]$Mode)
    $xmlPath = Join-Path $reports "$Mode.xml"
    # Test Framework가 종료를 담당한다. -quit을 함께 쓰면 테스트가 시작 전에 중단될 수 있다.
    Invoke-UnityStage $Mode @('-runTests', '-testPlatform', $Mode, '-testResults', $xmlPath)
    if (!(Test-Path -LiteralPath $xmlPath -PathType Leaf)) { throw "테스트 결과가 없습니다. $xmlPath" }
    [xml]$xml = Get-Content -LiteralPath $xmlPath -Raw -Encoding UTF8
    $run = $xml.DocumentElement
    $total = [int]$run.GetAttribute('total')
    if ($run.Name -ne 'test-run' -or $total -lt 1 -or $run.GetAttribute('result') -ne 'Passed' -or
        [int]$run.GetAttribute('passed') -ne $total) { throw "실패 또는 미실행 테스트를 확인하세요. $xmlPath" }
    Write-Host "$Mode $total 건 통과"
}

Write-Host "검사 기록  $reports"
foreach ($step in @('Setup', 'RepeatSetup', 'Validate')) {
    $method = if ($step -eq 'Validate') { 'Validate' } else { 'Setup' }
    Invoke-UnityStage $step @('-executeMethod', "WhoPutThatThere.EditorTools.ProjectSetup.$method", '-quit')
}
Invoke-UnityTests 'EditMode'
Invoke-UnityTests 'PlayMode'
if (!$SkipBuild) {
    Invoke-UnityStage 'Windows64' @('-executeMethod', 'WhoPutThatThere.EditorTools.WindowsBuild.Create', '-quit')
    Write-Host "빌드 위치  $project\Builds\Windows64_*"
}
Write-Host "검사 완료  $reports"
