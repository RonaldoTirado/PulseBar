function Invoke-Tool([string]$Path, [string[]]$Arguments) {
    & $Path @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Path terminó con el código $LASTEXITCODE."
    }
}

function Read-Git([string[]]$Arguments) {
    $lines = @(& git -C $root @Arguments)
    if ($LASTEXITCODE -ne 0) {
        throw "Git terminó con el código $LASTEXITCODE."
    }

    return $lines
}

function Assert-CleanTree {
    if (@(Read-Git @('status', '--porcelain')).Count -gt 0) {
        throw 'Hay cambios sin guardar en Git. Haz el commit antes de generar la versión.'
    }
}

function ConvertFrom-VersionTag([string]$Tag) {
    if ($Tag -cnotmatch '^v((0|[1-9]\d{0,3})\.(0|[1-9]\d{0,3})\.(0|[1-9]\d{0,3}))$') {
        throw "La etiqueta $Tag no tiene la forma vmayor.menor.corrección, como v1.4.2."
    }

    return $Matches[1]
}

function Get-HeadTag {
    $tags = @(Read-Git @('tag', '--points-at', 'HEAD') | Where-Object { $_ -clike 'v*' })
    if ($tags.Count -gt 1) {
        throw "El último commit tiene varias etiquetas de versión: $($tags -join ', '). Deja solo una."
    }

    return $tags | Select-Object -First 1
}
