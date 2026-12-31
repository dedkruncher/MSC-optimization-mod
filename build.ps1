param(
    [string]$GameManaged = $env:MSC_MANAGED,
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($GameManaged)) {
    throw "Set MSC_MANAGED or pass -GameManaged pointing to mysummercar_Data\Managed."
}

$GameManaged = [System.IO.Path]::GetFullPath($GameManaged)
$loaderDll = Join-Path $GameManaged "MSCLoader.dll"
$unityDll = Join-Path $GameManaged "UnityEngine.dll"

if (-not (Test-Path -LiteralPath $loaderDll -PathType Leaf)) {
    throw "MSCLoader.dll not found: $loaderDll"
}
if (-not (Test-Path -LiteralPath $unityDll -PathType Leaf)) {
    throw "UnityEngine.dll not found: $unityDll"
}

$msbuild = Get-Command "msbuild.exe" -ErrorAction SilentlyContinue
if ($null -eq $msbuild) { $msbuild = Get-Command "msbuild" -ErrorAction SilentlyContinue }
if ($null -eq $msbuild) {
    throw "MSBuild not found. Install Visual Studio Build Tools with .NET Framework 3.5 targeting support."
}

try {
    $loaderAssembly = [System.Reflection.Assembly]::ReflectionOnlyLoadFrom($loaderDll)
    $loaderVersion = $loaderAssembly.GetName().Version.ToString()
    Write-Host "MSCLoader assembly: $loaderVersion"
    if ($loaderVersion -ne "1.4.2.410") {
        Write-Warning "Expected MSCLoader API 1.4.2.410; found $loaderVersion. Runtime compatibility is unverified."
    }
}
catch {
    Write-Warning "Could not read MSCLoader version: $($_.Exception.Message)"
}

$project = Join-Path $PSScriptRoot "MSCOptimizationMod.csproj"
$env:MSC_MANAGED = $GameManaged
Write-Host "Building MSC Optimization Mod ($Configuration)..."
& $msbuild.Source $project "/t:Clean;Build" "/p:Configuration=$Configuration" "/p:MSCManaged=$GameManaged" "/verbosity:minimal"
if ($LASTEXITCODE -ne 0) { throw "MSBuild failed with exit code $LASTEXITCODE." }

$outputDll = Join-Path $PSScriptRoot "bin\$Configuration\MSCOptimizationMod.dll"
if (-not (Test-Path -LiteralPath $outputDll -PathType Leaf)) {
    throw "Build output DLL was not found: $outputDll"
}

Write-Host "BUILD SUCCEEDED: $outputDll" -ForegroundColor Green
Write-Host "Copy this DLL into the MSCLoader Mods folder. In-game behavior still needs testing."
