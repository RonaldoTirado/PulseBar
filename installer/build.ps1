$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false

trap {
    [Console]::Error.WriteLine("No se generó la versión. $($_.Exception.Message)")
    exit 1
}

$env:PSModulePath = Join-Path $PSHOME 'Modules'
$root = Split-Path $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$pawnIoVersion = '2.2.0.0'

. (Join-Path $PSScriptRoot 'common.ps1')

function Assert-Signer([string]$Path, [string]$Signer) {
    $signature = Get-AuthenticodeSignature -LiteralPath $Path
    if ($signature.Status -ne 'Valid') {
        throw "La firma de $Path no es válida: $($signature.Status)."
    }

    $name = $signature.SignerCertificate.GetNameInfo('SimpleName', $false)
    if ($name -cne $Signer) {
        throw "$Path está firmado por '$name' y no por '$Signer'."
    }
}

function Get-TaggedVersion {
    Assert-CleanTree
    $tag = Get-HeadTag
    if (-not $tag) {
        throw 'El último commit no tiene una etiqueta de versión, como v1.4.2.'
    }

    return ConvertFrom-VersionTag $tag
}

function Assert-FileVersion([string]$Path) {
    $found = (Get-Item -LiteralPath $Path).VersionInfo
    $number = "$($found.FileMajorPart).$($found.FileMinorPart).$($found.FileBuildPart)"
    if ($number -ne $version) {
        throw "$Path muestra la versión $number y no la $version."
    }
}

function Publish-Project([string]$Name, [string]$Folder) {
    Invoke-Tool 'dotnet' @(
        'publish', (Join-Path $root "src\$Name\$Name.csproj"),
        '--configuration', 'Release',
        '--runtime', 'win-x64',
        '--no-restore',
        '--output', (Join-Path $artifacts "publish\$Folder"),
        '-p:DebugType=none',
        '-p:PublishDocumentationFiles=false',
        "-p:Version=$version")
}

function Get-PublishedPackages {
    $packages = foreach ($folder in 'bar', 'sensors') {
        $file = Get-Item (Join-Path $artifacts "publish\$folder\*.deps.json")
        $libraries = (Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json).libraries
        $libraries.PSObject.Properties |
            Where-Object { $_.Value.type -in 'package', 'runtimepack' } |
            ForEach-Object { ($_.Name -creplace '^runtimepack\.', '').Replace('/', ' ') }
    }

    return $packages | Sort-Object -Unique
}

function Publish-Licenses {
    $source = Join-Path $PSScriptRoot 'licenses'
    $target = Join-Path $artifacts 'publish\licenses'
    $listed = Get-Content -LiteralPath (Join-Path $source 'licencias-de-terceros.txt') -Encoding UTF8
    $packages = @(Get-PublishedPackages)
    $missing = @($packages + "PawnIO $pawnIoVersion" | Where-Object { $listed -cnotcontains $_ })
    if ($missing.Count -gt 0) {
        throw "Faltan en licencias-de-terceros.txt: $($missing -join ', ')."
    }

    $barProject = Join-Path $root 'src\Pulsebar.Bar\Pulsebar.Bar.csproj'
    $packageRoot = (& dotnet msbuild $barProject '-getProperty:NuGetPackageRoot').Trim()
    $runtime = $packages | Where-Object { $_ -clike 'Microsoft.NETCore.App.Runtime.*' }
    $runtimeFolder = Join-Path $packageRoot $runtime.ToLowerInvariant().Replace(' ', '\')
    $hidSharp = $packages | Where-Object { $_ -clike 'HidSharp *' }
    $hidSharpFolder = Join-Path $packageRoot $hidSharp.ToLowerInvariant().Replace(' ', '\')
    $zigFolder = & mise where zig

    New-Item -ItemType Directory -Path $target | Out-Null
    Copy-Item (Join-Path $source '*') $target
    Copy-Item (Join-Path $runtimeFolder 'LICENSE.TXT') (Join-Path $target 'dotnet.txt')
    Copy-Item (Join-Path $runtimeFolder 'THIRD-PARTY-NOTICES.TXT') (Join-Path $target 'dotnet-terceros.txt')
    Copy-Item (Join-Path $hidSharpFolder 'LICENSE.txt') (Join-Path $target 'hidsharp.txt')
    Copy-Item (Join-Path $zigFolder 'LICENSE') (Join-Path $target 'zig.txt')
    Copy-Item (Join-Path $zigFolder 'lib\libc\mingw\COPYING') (Join-Path $target 'mingw-w64.txt')
}

$version = Get-TaggedVersion
Invoke-Tool 'mise' @('run', 'check')
if ((Get-TaggedVersion) -ne $version) {
    throw 'La etiqueta cambió durante las comprobaciones.'
}

$installerProject = Join-Path $PSScriptRoot 'Pulsebar.Installer.csproj'
Invoke-Tool 'dotnet' @('restore', (Join-Path $root 'pulsebar.slnx'), '--locked-mode')
$compiler = (& dotnet msbuild $installerProject '-getProperty:InnoSetupCompiler').Trim()
$compilerFolder = Split-Path $compiler
foreach ($file in 'ISCC.exe', 'ISCmplr.dll', 'ISPP.dll') {
    Assert-Signer (Join-Path $compilerFolder $file) 'Pyrsys B.V.'
}

$pawnIo = Join-Path (& mise where 'github:namazso/PawnIO.Setup') 'PawnIO_setup.exe'
Assert-Signer $pawnIo 'namazso.eu'
$foundVersion = (Get-Item -LiteralPath $pawnIo).VersionInfo.FileVersion
if ($foundVersion -ne $pawnIoVersion) {
    throw "PawnIO es la versión $foundVersion y no la $pawnIoVersion."
}

if (Test-Path $artifacts) {
    Remove-Item $artifacts -Recurse -Force
}

Publish-Project 'Pulsebar.Bar' 'bar'
Publish-Project 'Pulsebar.SensorService' 'sensors'
Publish-Licenses
if (-not (Test-Path (Join-Path $artifacts "publish\bar\Pulsebar.Taskbar.$version.dll"))) {
    throw 'Falta la biblioteca de la barra de tareas.'
}

Assert-FileVersion (Join-Path $artifacts 'publish\bar\Pulsebar.Bar.exe')
Assert-FileVersion (Join-Path $artifacts 'publish\sensors\Pulsebar.SensorService.exe')

Invoke-Tool $compiler @(
    '/Qp',
    "/DAppVersion=$version",
    "/DPawnIoVersion=$pawnIoVersion",
    "/DPawnIoSetup=$pawnIo",
    "/DPublishFolder=$(Join-Path $artifacts 'publish')",
    "/O$artifacts",
    (Join-Path $PSScriptRoot 'pulsebar.iss'))

$setup = Get-Item (Join-Path $artifacts "pulsebar-setup-$version.exe")
Assert-FileVersion $setup.FullName
$hash = (Get-FileHash -LiteralPath $setup.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$($setup.FullName).sha256", "$hash  $($setup.Name)`n")
Write-Output "$($setup.FullName)"
Write-Output "SHA-256: $hash"
