param([string]$UnityEditorDirectory)
$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
if (!$UnityEditorDirectory) {
    $versionLine = Get-Content (Join-Path $projectDirectory 'ProjectSettings/ProjectVersion.txt') | Select-Object -First 1
    $version = $versionLine.Split(' ')[1]
    $UnityEditorDirectory = "C:/Program Files/Unity/Hub/Editor/$version/Editor"
}
$runtime = Join-Path $UnityEditorDirectory 'Data/NetCoreRuntime/dotnet.exe'
$compiler = Join-Path $UnityEditorDirectory 'Data/DotNetSdkRoslyn/csc.dll'
$framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$outputDirectory = Join-Path $projectDirectory 'Temp/OrderBoardChecks'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$output = Join-Path $outputDirectory 'OrderBoardRulesTests.exe'
& $runtime $compiler /nologo /target:exe /nostdlib `
    "/r:$framework/mscorlib.dll" "/r:$framework/System.dll" `
    "/out:$output" `
    (Join-Path $projectDirectory 'Assets/FarmingIsland/Scripts/Orders/OrderBoardRules.cs') `
    (Join-Path $projectDirectory 'Tests/OrderBoardRulesTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Order board tests failed to compile.' }
& $output
if ($LASTEXITCODE -ne 0) { throw 'Order board tests failed.' }
