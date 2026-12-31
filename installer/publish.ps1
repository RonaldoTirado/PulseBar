param([switch]$Preview)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false

trap {
    [Console]::Error.WriteLine("No se publicó la versión. $($_.Exception.Message)")
    exit 1
}

$env:PSModulePath = Join-Path $PSHOME 'Modules'
$env:GH_PROMPT_DISABLED = '1'
$root = Split-Path $PSScriptRoot
$branch = 'develop'

. (Join-Path $PSScriptRoot 'common.ps1')

function Read-GitHub([string[]]$Arguments) {
    $json = & gh @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "GitHub terminó con el código $LASTEXITCODE."
    }

    return ($json -join "`n") | ConvertFrom-Json
}

function Assert-ReadyToPublish {
    Assert-CleanTree
    if ((Read-Git @('branch', '--show-current')) -cne $branch) {
        throw "La rama actual no es $branch."
    }

    Invoke-Tool 'git' @('-C', $root, 'fetch', '--quiet', '--tags', 'origin', $branch)
    if ((Read-Git @('rev-parse', 'HEAD')) -cne (Read-Git @('rev-parse', "origin/$branch"))) {
        throw "Tus commits y los de GitHub no coinciden. Sincronízalos antes, por ejemplo con: git push origin $branch"
    }
}

function Get-PreviousTag([string]$HeadTag) {
    $start = if ($HeadTag) { 'HEAD^' } else { 'HEAD' }

    return Read-Git @('describe', '--tags', '--abbrev=0', '--match', 'v*', $start)
}

function Get-NextVersion([string]$Previous, [string[]]$Subjects) {
    $major, $minor, $patch = $Previous.Split('.') | ForEach-Object { [int]$_ }

    if (@($Subjects -cmatch '^[a-z]+(\([^)]*\))?!: ').Count -gt 0) {
        return "$($major + 1).0.0"
    }

    if (@($Subjects -cmatch '^feat(\([^)]*\))?: ').Count -gt 0) {
        return "$major.$($minor + 1).0"
    }

    if (@($Subjects -cmatch '^(fix|perf)(\([^)]*\))?: ').Count -gt 0) {
        return "$major.$minor.$($patch + 1)"
    }

    throw "No hay nada que publicar: desde la versión $Previous no hay commits feat, fix ni perf."
}

function Get-Section([string]$Title, [string]$Pattern, [string[]]$Subjects) {
    $items = @(foreach ($subject in $Subjects) {
        if ($subject -cmatch $Pattern) {
            $text = $Matches['text']
            "- $($text.Substring(0, 1).ToUpperInvariant())$($text.Substring(1))"
        }
    })

    if ($items.Count -gt 0) {
        return "## $Title`n`n$($items -join "`n")`n"
    }
}

function Get-Notes([string[]]$Subjects) {
    $sections = @(
        Get-Section 'Cambios incompatibles' '^[a-z]+(\([^)]*\))?!: (?<text>.+)$' $Subjects
        Get-Section 'Novedades' '^feat(\([^)]*\))?: (?<text>.+)$' $Subjects
        Get-Section 'Correcciones y mejoras' '^(fix|perf)(\([^)]*\))?: (?<text>.+)$' $Subjects
    )

    return $sections -join "`n"
}

function Find-Release([string]$Tag) {
    $releases = Read-GitHub @('release', 'list', '--limit', '1000', '--json', 'tagName,isDraft')

    return $releases | Where-Object { $_.tagName -ceq $Tag }
}

function Assert-Uploaded([string]$Tag, [string[]]$Files) {
    $assets = (Read-GitHub @('release', 'view', $Tag, '--json', 'assets')).assets
    foreach ($file in $Files) {
        $name = Split-Path $file -Leaf
        $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
        $asset = $assets | Where-Object { $_.name -ceq $name }
        if ($asset.digest -cne "sha256:$hash") {
            throw "La huella de $name en GitHub no coincide. La publicación quedó como borrador."
        }
    }
}

function Publish-Release([string]$Tag, [string]$Version, [string]$Notes, [bool]$HasDraft) {
    $setup = Join-Path $root "artifacts\pulsebar-setup-$Version.exe"
    $files = @($setup, "$setup.sha256")
    $notesFile = Join-Path $root 'artifacts\notes.md'
    [IO.File]::WriteAllText($notesFile, $Notes)

    if (-not $HasDraft) {
        Invoke-Tool 'gh' @(
            'release', 'create', $Tag, '--draft', '--verify-tag',
            '--title', "PulseBar $Version", '--notes-file', $notesFile)
    }

    Invoke-Tool 'gh' (@('release', 'upload', $Tag, '--clobber') + $files)
    Assert-Uploaded $Tag $files
    Invoke-Tool 'gh' @('release', 'edit', $Tag, '--draft=false', '--latest', '--notes-file', $notesFile)
}

Assert-ReadyToPublish
$headTag = Get-HeadTag
$previousTag = Get-PreviousTag $headTag
$subjects = @(Read-Git @('log', '--reverse', '--format=%s', "$previousTag..HEAD"))
$version = if ($headTag) {
    ConvertFrom-VersionTag $headTag
}
else {
    Get-NextVersion (ConvertFrom-VersionTag $previousTag) $subjects
}
$tag = "v$version"
$notes = Get-Notes $subjects

Write-Host "Versión anterior: $previousTag"
Write-Host "Versión nueva:    $tag`n"
Write-Host $notes

if ($Preview) {
    exit 0
}

$release = Find-Release $tag
if ($release -and -not $release.isDraft) {
    throw "La versión $version ya está publicada."
}

$removesTag = $false
try {
    if (-not $headTag) {
        Invoke-Tool 'git' @('-C', $root, 'tag', $tag)
        $removesTag = $true
    }

    Invoke-Tool 'mise' @('run', 'release')

    if ((Read-Host "`n¿Publicar $tag en GitHub? Escribe s para confirmar") -ne 's') {
        throw 'Cancelado. El instalador quedó en la carpeta artifacts.'
    }

    Invoke-Tool 'git' @('-C', $root, 'push', 'origin', "refs/tags/$tag")
    $removesTag = $false
}
finally {
    if ($removesTag) {
        & git -C $root tag --delete $tag
    }
}

Publish-Release $tag $version $notes ([bool]$release)
Write-Host "PulseBar $version está publicada."
