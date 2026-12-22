$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")

$unity = $env:UNITY_EDITOR
if (-not $unity) {
    $unity = "C:\Program Files\Unity\Hub\Editor\2021.3.45f1c1\Editor"
}
$mono = Join-Path $unity "Data\MonoBleedingEdge\bin\mono.exe"
$mcs = Join-Path $unity "Data\MonoBleedingEdge\lib\mono\4.5\mcs.exe"
if (-not (Test-Path $mono) -or -not (Test-Path $mcs)) {
    throw "Unity's C# compiler was not found under $unity"
}

$testDir = Join-Path $env:TEMP ("tower-defense-tests-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $testDir | Out-Null
try {
    $output = Join-Path $testDir "TowerDefenseModelTests.exe"
    & $mono $mcs -langversion:latest -out:$output `
        Assets\Scripts\TowerDefense\TowerDefenseModel.cs `
        Tests\TowerDefenseModelTests.cs
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
    & $mono $output
    if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
}
finally {
    Remove-Item -LiteralPath $testDir -Recurse -Force -ErrorAction SilentlyContinue
}
