[CmdletBinding()]
param([ValidateSet('local','live','rollback','tamper')][string]$Mode = 'local')
$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot
$root = Join-Path $env:TEMP ('flyingclawd-tests\upgrade-' + [guid]::NewGuid().ToString('N'))
$target = Join-Path $root 'FlyingClawd'
New-Item -ItemType Directory -Path $target | Out-Null
Write-Output $root
$exe = Join-Path $target 'FlyingClawd.exe'
$un = Join-Path $target 'uninstall.exe'
$ini = Join-Path $target 'settings.ini'
$installer = Join-Path $project 'installer\FlyingClawd-Setup.exe'
$version = [Reflection.AssemblyName]::GetAssemblyName($installer).Version.ToString(3)
Copy-Item $installer "$root\setup.exe"
if ($Mode -ne 'live') { Copy-Item "$installer.sig" "$root\setup.exe.sig" }
$fake = (Get-Content (Join-Path $project 'Project.cs') -Raw).Replace('Version = "' + $version + '"', 'Version = "1.0.2"')
Set-Content "$root\Project.cs" $fake -Encoding utf8
Push-Location $project
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /define:UPGRADE_TEST /target:exe /main:FlyingClawd.UpgradeClient /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:art.txt,art.txt /resource:LICENSE,LICENSE /resource:update-public-key.txt,update.pub "/out:$exe" Fly.cs Pet.cs Activity.cs Scene.cs Spring.cs AgentPets.cs Dialogue.cs Tray.cs "$root\Project.cs" Language.cs Updates.cs OneClick.cs Support.cs PetCard.cs tests\UpgradeClient.cs
    if ($LASTEXITCODE -ne 0) { throw 'Failed to compile disposable client' }
    Copy-Item $exe $un
    $baseline = (Get-FileHash $exe).Hash
    $expected = (Get-FileHash .\FlyingClawd.exe).Hash
    $expectedUn = (Get-FileHash $installer).Hash
} finally { Pop-Location }
@('quiet=1','autoUpdate=0','hat0=crown','language=en') | Set-Content $ini -Encoding ascii
$settings = (Get-FileHash $ini).Hash
$oldDebug = $env:CLAWD_DEBUG
$oldTest = $env:CLAWD_TEST
$oldConfig = $env:CLAUDE_CONFIG_DIR
$env:CLAWD_DEBUG = '1'
$env:CLAWD_TEST = Split-Path $root -Leaf
$env:CLAUDE_CONFIG_DIR = Join-Path $root 'fake'
$lock = $null
try {
    if ($Mode -eq 'rollback') { $lock = [IO.File]::Open($un, 'Open', 'Read', 'Read') }
    & $exe $Mode "v$version"
    if ($LASTEXITCODE -ne 0) { throw 'Client rejected update' }
    if ($Mode -eq 'tamper') {
        if ((Get-FileHash $exe).Hash -ne $baseline) { throw 'Old installation changed' }
        return
    }
    $until = (Get-Date).AddSeconds(35)
    do {
        Start-Sleep -Milliseconds 250
        $child = @(Get-Process FlyingClawd -ErrorAction SilentlyContinue | Where-Object Path -eq $exe)
        $helper = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^[0-9a-f]{32}$' -and $_.Path -like "$root\*" })
        if ($Mode -eq 'rollback' -and (Test-Path "$root\restored") -and !$helper) { break }
        if ($Mode -ne 'rollback' -and $child -and !$helper) { break }
    } while ((Get-Date) -lt $until)
    if ($Mode -eq 'rollback') {
        if (!(Test-Path "$root\restored") -or (Get-FileHash $exe).Hash -ne $baseline) { throw 'Rollback failed' }
        'PASS locked uninstaller caused restore and old app restart'
    } else {
        if ($child.Count -ne 1 -or $helper -or (Get-FileHash $exe).Hash -ne $expected -or (Get-FileHash $un).Hash -ne $expectedUn) {
            if (Test-Path "$root\update-error.txt") { Get-Content "$root\update-error.txt" }
            throw 'Replacement or restart failed'
        }
        "PASS $version started, PID $($child[0].Id), both installed binaries match"
    }
    if ((Get-FileHash $ini).Hash -ne $settings -or (Test-Path "$root\fake\settings.json")) { throw 'Settings changed' }
    'PASS preserved settings and language without writing Claude hooks'
} finally {
    if ($lock) { $lock.Dispose() }
    foreach ($p in @(Get-Process FlyingClawd -ErrorAction SilentlyContinue | Where-Object Path -eq $exe)) {
        Stop-Process -InputObject $p
        [void]$p.WaitForExit(3000)
    }
    $env:CLAWD_DEBUG = $oldDebug
    $env:CLAWD_TEST = $oldTest
    $env:CLAUDE_CONFIG_DIR = $oldConfig
}
