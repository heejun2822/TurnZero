$ErrorActionPreference = 'Stop'
$workspace = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$project = Join-Path $workspace 'TurnZero'
$package = Join-Path $project 'Assets/External/HIVEMIND/CyberpunkCity/URP/CyberpunkCityURP.unitypackage'
$manifest = Get-Content -LiteralPath (Join-Path $workspace 'output/cyberpunk-city/2026-12-09/urp-package-paths.json') -Raw | ConvertFrom-Json -AsHashtable
$destination = [IO.Path]::GetFullPath((Join-Path $project 'Assets/ProjectFiles/Art/CyberpunkCity/URPSource'))
$selected = @{}
$guidMap = @{}
foreach ($entry in $manifest.GetEnumerator()) {
    if ($entry.Value -match '^Assets/HIVEMIND/CyberpunkCity/URP/Art/(.+\.(mat|shadergraph|shadersubgraph))$') {
        $relative = $Matches[1]
        $bytes = [Text.Encoding]::UTF8.GetBytes('TurnZero Cyberpunk URP ' + $entry.Key)
        $newGuid = [Convert]::ToHexString([Security.Cryptography.MD5]::HashData($bytes)).ToLowerInvariant()
        $path = [IO.Path]::GetFullPath((Join-Path $destination $relative))
        if (-not $path.StartsWith($destination + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Package path escaped the generated asset directory.'
        }
        $selected[$entry.Key] = $path
        $guidMap[$entry.Key] = $newGuid
    }
}

# Reuse the imported meshes/textures; only pipeline-specific text assets need copies.
$stream = [IO.File]::OpenRead($package)
$gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionMode]::Decompress)
$reader = [System.Formats.Tar.TarReader]::new($gzip)
$written = 0
try {
    while ($entry = $reader.GetNextEntry()) {
        $parts = $entry.Name.Split('/')
        if ($parts.Length -ne 2 -or -not $selected.ContainsKey($parts[0])) { continue }
        if ($parts[1] -ne 'asset' -and $parts[1] -ne 'asset.meta') { continue }
        $path = $selected[$parts[0]]
        if ($parts[1] -eq 'asset.meta') { $path += '.meta' }
        if (Test-Path -LiteralPath ($selected[$parts[0]] + '.meta')) {
            $existingGuid = (Select-String -LiteralPath ($selected[$parts[0]] + '.meta') -Pattern '^guid: ').Line
            if ($existingGuid -ne ('guid: ' + $guidMap[$parts[0]])) { throw "Unrelated existing asset: $path" }
        }
        $textReader = [IO.StreamReader]::new($entry.DataStream)
        $content = $textReader.ReadToEnd()
        $content = [regex]::Replace($content, '[a-f0-9]{32}', {
            param($match)
            if ($guidMap.ContainsKey($match.Value)) { return $guidMap[$match.Value] }
            return $match.Value
        })
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::WriteAllText($path, $content, [Text.UTF8Encoding]::new($false))
        $written++
    }
} finally {
    $reader.Dispose()
    $gzip.Dispose()
    $stream.Dispose()
}
$mapping = foreach ($entry in $selected.GetEnumerator()) {
    [pscustomobject]@{ source = $manifest[$entry.Key]; guid = $guidMap[$entry.Key]; path = $entry.Value.Substring($project.Length + 1).Replace('\', '/') }
}
$mapping | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $workspace 'output/cyberpunk-city/2026-12-09/urp-material-map.json')
[pscustomobject]@{ assets = $selected.Count; files = $written; destination = $destination } | ConvertTo-Json -Compress
