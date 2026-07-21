# PostToolUse hook: after an Edit/Write, remind to update tests when a backend
# (.cs under CraftNow.API) file changed. Claude Code pipes the tool event as
# JSON on stdin; we read tool_input.file_path from it.
$raw = [Console]::In.ReadToEnd()
if ([string]::IsNullOrWhiteSpace($raw)) { exit 0 }

try {
    $f = ($raw | ConvertFrom-Json).tool_input.file_path
} catch {
    exit 0
}

if ($f -match '\.cs$' -and $f -match 'CraftNow\.API') {
    Write-Host '[hook] Backend .cs changed - update tests/ per .claude/rules/testing.md'
}
exit 0
