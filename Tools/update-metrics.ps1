$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$readmePath = Join-Path $root "README.md"
$projects = @("PathfinderQuest", "PathfinderQuest.Tests")

$rows = @()
foreach ($project in $projects) {
	$projectDir = Join-Path $root $project
	$files = Get-ChildItem $projectDir -Recurse -File -Filter *.cs |
		Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }

	$lineCount = 0
	$nonBlankCount = 0
	$byteCount = 0
	foreach ($file in $files) {
		$lines = [System.IO.File]::ReadAllLines($file.FullName)
		$lineCount += $lines.Length
		$nonBlankCount += ($lines | Where-Object { $_.Trim().Length -gt 0 }).Count
		$byteCount += $file.Length
	}

	$rows += New-Object PSObject -Property @{
		Project = $project
		Files = $files.Count
		Lines = $lineCount
		NonBlank = $nonBlankCount
		Bytes = $byteCount
	}
}

$totalFiles = ($rows | Measure-Object -Property Files -Sum).Sum
$totalLines = ($rows | Measure-Object -Property Lines -Sum).Sum
$totalNonBlank = ($rows | Measure-Object -Property NonBlank -Sum).Sum
$totalBytes = ($rows | Measure-Object -Property Bytes -Sum).Sum

$tableLines = @(
	"| Project | `.cs` files | Lines | Non-blank lines | Size (KB) |",
	"| --- | ---: | ---: | ---: | ---: |"
)
foreach ($row in $rows) {
	$tableLines += ("| ``{0}`` | {1} | {2} | {3} | {4:N1} |" -f $row.Project, $row.Files, $row.Lines, $row.NonBlank, ($row.Bytes / 1024.0))
}
$tableLines += ("| **Total** | **{0}** | **{1}** | **{2}** | **{3:N1}** |" -f $totalFiles, $totalLines, $totalNonBlank, ($totalBytes / 1024.0))
$table = $tableLines -join "`n"

$text = [System.IO.File]::ReadAllText($readmePath)
$nl = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
$table = $table.Replace("`n", $nl)

$startMarker = "<!-- CODE_METRICS_START -->"
$endMarker = "<!-- CODE_METRICS_END -->"
$startIndex = $text.IndexOf($startMarker, [System.StringComparison]::Ordinal)
if ($startIndex -ge 0) {
	$endIndex = $text.IndexOf($endMarker, $startIndex, [System.StringComparison]::Ordinal)
	if ($endIndex -lt 0) {
		throw "README.md has CODE_METRICS_START without CODE_METRICS_END."
	}
	$before = $text.Substring(0, $startIndex + $startMarker.Length)
	$after = $text.Substring($endIndex)
	$updated = $before + $nl + $table + $nl + $after
} else {
	$section = "## Code Metrics$nl$nl$startMarker$nl$table$nl$endMarker$nl$nl"
	$licenseHeading = "## License"
	$licenseIndex = $text.IndexOf($licenseHeading, [System.StringComparison]::Ordinal)
	if ($licenseIndex -lt 0) {
		$updated = $text.TrimEnd() + $nl + $nl + $section
	} else {
		$updated = $text.Substring(0, $licenseIndex) + $section + $text.Substring($licenseIndex)
	}
}

[System.IO.File]::WriteAllText($readmePath, $updated, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Updated code metrics in README.md:"
Write-Output $table
