param([Parameter(Mandatory = $true)][string] $MigrationScript)
$ErrorActionPreference = 'Stop'
# The template regression rolls back both fixture rows and the forward migration.
$template = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'EmployeeDepartmentsUpgrade.sql'))
$migration = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $MigrationScript)).TrimStart([char]0xFEFF)
$script = $template.Replace(':r "$(MigrationScript)"', $migration)
$tempFile = Join-Path ([IO.Path]::GetTempPath()) ('department-upgrade-' + [guid]::NewGuid() + '.sql')
try {
    [IO.File]::WriteAllText($tempFile, $script, [Text.UTF8Encoding]::new($false))
    & sqlcmd -S localhost -d EmployeePayroll_Acceptance_20261210_1a2604f -E -C -b -f 65001 -i $tempFile
    if ($LASTEXITCODE -ne 0) { throw 'Forward upgrade regression failed; open SQL transaction was rolled back on disconnect.' }
} finally {
    Remove-Item -LiteralPath $tempFile
}
