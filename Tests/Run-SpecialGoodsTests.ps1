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
$outputDirectory = Join-Path $projectDirectory 'Temp/SpecialGoodsChecks'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null

# Compile the current DTO definitions, not a duplicate maintained in the tests.
$source = Get-Content (Join-Path $projectDirectory 'Assets/FarmingIsland/Scripts/Data/GameData.cs') -Raw -Encoding UTF8
$blocks = @()
foreach ($className in @('MonetizationProgressData', 'ToolProgressData', 'ToolLevelProgressData')) {
    $match = [regex]::Match($source, '(?m)^    public class ' + $className + '\b')
    if (!$match.Success) { throw "Missing production DTO $className" }
    $start = $source.IndexOf('{', $match.Index)
    $depth = 1
    $end = $start + 1
    while ($end -lt $source.Length -and $depth -gt 0) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    if ($depth -ne 0) { throw "Invalid production DTO $className" }
    $blocks += $source.Substring($match.Index, $end - $match.Index)
}
$dtoFile = Join-Path $outputDirectory 'ActualSaveDtos.cs'
$dtoSource = "using System.Collections.Generic;`nusing UnityEngine;`nnamespace CryingSnow.FarmingIsland {`n" + ($blocks -join "`n") + "`n}"
[IO.File]::WriteAllText($dtoFile, $dtoSource, [Text.UTF8Encoding]::new($false))
$sourcePaths = @(
    'Assets/FarmingIsland/Scripts/Data/SpecialGoodsCatalog.cs',
    'Assets/FarmingIsland/Scripts/Tools/SpecialGoodsProgression.cs',
    'Assets/FarmingIsland/Scripts/Integrations/GamePush/SpecialGoodsPurchaseRecovery.cs',
    'Assets/FarmingIsland/Scripts/Tools/ToolType.cs',
    'Assets/FarmingIsland/Scripts/Tools/ToolUpgradeDatabase.cs',
    'Assets/FarmingIsland/Scripts/Tools/ToolProgression.cs',
    'Assets/FarmingIsland/Scripts/Localization/LocalizedString.cs',
    'Assets/FarmingIsland/Scripts/Economy/CoreResourceCatalog.cs',
    'Tests/SpecialGoodsTests.cs',
    'Tests/SpecialGoodsTestSupport.cs'
) | ForEach-Object { Join-Path $projectDirectory $_ }
$output = Join-Path $outputDirectory 'SpecialGoodsTests.exe'
& $runtime $compiler /nologo /target:exe /nostdlib /nowarn:0649 `
    "/r:$framework/mscorlib.dll" "/r:$framework/System.dll" "/r:$framework/System.Core.dll" `
    "/r:$framework/System.Web.Extensions.dll" "/out:$output" $dtoFile @sourcePaths
if ($LASTEXITCODE -ne 0) { throw 'Special goods tests failed to compile.' }
& $output
if ($LASTEXITCODE -ne 0) { throw 'Special goods tests failed.' }
