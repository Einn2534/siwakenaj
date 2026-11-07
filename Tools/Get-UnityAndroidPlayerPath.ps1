$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$versionFile = Join-Path $project 'ProjectSettings/ProjectVersion.txt'
$version = (Select-String -LiteralPath $versionFile -Pattern '^m_EditorVersion: (.+)$').Matches.Groups[1].Value.Trim()
$installed = (& unity --format json editors --installed | Out-String) | ConvertFrom-Json
$editor = $installed.data | Where-Object version -eq $version | Select-Object -First 1
if (!$editor) { throw "Install Unity $version with Android Build Support." }
Join-Path (Split-Path -Parent $editor.location) 'Data/PlaybackEngines/AndroidPlayer'
