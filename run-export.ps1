[CmdletBinding()]
param(
    [string]$Project,
    [int]$ProcessId,
    [string]$Hmi,
    [string]$Output,
    [string]$Import,
    [switch]$Apply,
    [string]$Log
)

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectFile = Join-Path $projectRoot 'src\TiaUnifiedFaceplateExporter\TiaUnifiedFaceplateExporter.csproj'
$arguments = @('run', '--project', $projectFile, '--configuration', 'Release', '--')

if ($Project) {
    $arguments += @('--project', $Project)
}

if ($ProcessId) {
    $arguments += @('--process-id', $ProcessId)
}

if ($Hmi) {
    $arguments += @('--hmi', $Hmi)
}

if ($Output) {
    $arguments += @('--output', $Output)
}

if ($Import) {
    $arguments += @('--import', $Import)
}

if ($Apply) {
    $arguments += @('--apply')
}

if ($Log) {
    $arguments += @('--log', $Log)
}

& dotnet @arguments
$exitCode = $LASTEXITCODE

Write-Host "Press Enter to exit..."
Read-Host

exit $exitCode
