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

function Invoke-Tool([string]$Path, [string[]]$Arguments) {
    & $Path @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Path terminó con el código $LASTEXITCODE."
    }
}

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

function Read-Git([string[]]$Arguments) {
    $lines = @(& git -C $root @Arguments)
    if ($LASTEXITCODE -ne 0) {
        throw "Git terminó con el código $LASTEXITCODE."
    }

    return $lines
}

function Get-TaggedVersion {
    if (@(Read-Git @('status', '--porcelain')).Count -gt 0) {
        throw 'Hay cambios sin guardar en Git. Haz el commit antes de generar la versión.'
    }

    $tags = @(Read-Git @('tag', '--points-at', 'HEAD') | Where-Object { $_ -clike 'v*' })
    if ($tags.Count -eq 0) {
        throw 'El último commit no tiene una etiqueta de versión, como v1.4.2.'
    }

    if ($tags.Count -gt 1) {
        throw "El último commit tiene varias etiquetas de versión: $($tags -join ', '). Deja solo una."
    }

    if ($tags[0] -cnotmatch '^v((0|[1-9]\d{0,3})\.(0|[1-9]\d{0,3})\.(0|[1-9]\d{0,3}))$') {
        throw "La etiqueta $($tags[0]) no tiene la forma vmayor.menor.corrección, como v1.4.2."
    }

    return $Matches[1]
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
