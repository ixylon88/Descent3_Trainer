# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = [IO.Directory]::CreateDirectory($OutputDirectory).FullName
$utf8 = [Text.UTF8Encoding]::new($false, $true)

# Render the headings, emphasis, and links used in the two notice documents.
foreach ($name in @('NOTICE', 'HINWEIS')) {
    $source = [IO.File]::ReadAllText((Join-Path $root "$name.md"), $utf8)
    $references = @{}
    $source = [regex]::Replace($source.Replace("`r`n", "`n"), '(?m)^\[([^\]\n]+)\]:[ \t]*(\S+)[ \t]*\n?', {
        param($definition)
        $references.Add($definition.Groups[1].Value, $definition.Groups[2].Value)
        ''
    })

    $paragraphs = foreach ($paragraph in ($source.Trim() -split '\n{2,}|\n(?=- )')) {
        $destinations = [Collections.Generic.List[string]]::new()
        $text = [regex]::Replace($paragraph, '\[([^\]\n]+)\](?:\(([^)\n]+)\)|\[([^\]\n]+)\])', {
            param($link)
            $caption = $link.Groups[1].Value
            $target = $link.Groups[2].Value
            if ($link.Groups[3].Success) {
                $key = $link.Groups[3].Value
                $target = $references[$key]
                if (-not $target) {
                    throw "Missing link reference [$key] in $name.md."
                }
            }
            if ($target -in @('NOTICE.md', 'HINWEIS.md')) {
                $target = [IO.Path]::ChangeExtension($target, '.txt')
                return "$caption ($target)"
            }
            if ($target -ne $caption -and -not $destinations.Contains($target)) {
                $destinations.Add($target)
            }
            $caption
        })
        $text = [regex]::Replace($text, '(?m)^#{1,6} (.+)$', {
            param($heading)
            $heading.Groups[1].Value.ToUpperInvariant()
        })
        $text = $text.Replace('**', '').Replace('`', '')
        $indent = if ($text.StartsWith('- ')) { '  ' } else { '' }
        $lines = @(
            foreach ($line in ($text -split '\n')) {
                while ($line.Length -gt 76) {
                    $breakAt = $line.LastIndexOf([char]' ', 76)
                    if ($breakAt -le $indent.Length) { break }
                    $line.Substring(0, $breakAt)
                    $line = $indent + $line.Substring($breakAt + 1)
                }
                $line
            }
            foreach ($target in $destinations) {
                "$indent$target"
            }
        )
        $lines -join "`r`n"
    }

    $notice = ($paragraphs -join "`r`n`r`n") + "`r`n"
    [IO.File]::WriteAllText((Join-Path $output "$name.txt"), $notice, $utf8)
}
