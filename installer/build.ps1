param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(0|[1-9]\d{0,3})\.(0|[1-9]\d{0,3})\.(0|[1-9]\d{0,3})$')]
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$env:PSModulePath = Join-Path $PSHOME 'Modules'
$root = Split-Path $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$pawnIoVersion = '2.2.0.0'

function Invoke-Tool([string]$Path, [string[]]$Arguments) {
    & $Path @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Path failed with exit code $LASTEXITCODE."
    }
}

function Assert-Signer([string]$Path, [string]$Signer) {
    $signature = Get-AuthenticodeSignature -LiteralPath $Path
    if ($signature.Status -ne 'Valid') {
        throw "The signature of $Path is not valid: $($signature.Status)."
    }

    $name = $signature.SignerCertificate.GetNameInfo('SimpleName', $false)
    if ($name -cne $Signer) {
        throw "$Path is signed by '$name' instead of '$Signer'."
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
        "-p:Version=$Version")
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
    throw "PawnIO is version $foundVersion instead of $pawnIoVersion."
}

if (Test-Path $artifacts) {
    Remove-Item $artifacts -Recurse -Force
}

Publish-Project 'Pulsebar.Bar' 'bar'
Publish-Project 'Pulsebar.SensorService' 'sensors'

Invoke-Tool $compiler @(
    '/Qp',
    "/DAppVersion=$Version",
    "/DPawnIoVersion=$pawnIoVersion",
    "/DPawnIoSetup=$pawnIo",
    "/DPublishFolder=$(Join-Path $artifacts 'publish')",
    "/O$artifacts",
    (Join-Path $PSScriptRoot 'pulsebar.iss'))

$setup = Get-Item (Join-Path $artifacts "pulsebar-setup-$Version.exe")
$hash = (Get-FileHash -LiteralPath $setup.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$($setup.FullName).sha256", "$hash  $($setup.Name)`n")
Write-Output "$($setup.FullName)"
Write-Output "SHA-256: $hash"
