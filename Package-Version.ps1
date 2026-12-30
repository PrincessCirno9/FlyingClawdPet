[CmdletBinding()]
param([string]$Commit = 'HEAD')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $revision = git rev-parse --verify "$Commit^{commit}"
    if ($LASTEXITCODE -ne 0) { throw 'Invalid release commit' }
    $app = Get-Item -LiteralPath '.\FlyingClawd.exe'
    $setup = Get-Item -LiteralPath '.\installer\FlyingClawd-Setup.exe'
    $version = [Reflection.AssemblyName]::GetAssemblyName($app.FullName).Version.ToString(3)
    $tag = "v$version"
    if (!(Select-String -LiteralPath 'Project.cs' -SimpleMatch ('const string Version = "' + $version + '";') -Quiet)) {
        throw 'Rebuild after changing Project.Version'
    }
    foreach ($item in $app, $setup) {
        if ($item.VersionInfo.FileVersion -ne "$version.0" -or $item.VersionInfo.CompanyName -ne 'PrincessCirno9') {
            throw "Unexpected version or publisher in $item"
        }
    }
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setup.FullName))
    $stream = $assembly.GetManifestResourceStream('FlyingClawd.exe')
    try { $embedded = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
    finally { $stream.Dispose() }
    if ($embedded -ne (Get-FileHash $app.FullName).Hash) { throw 'Installer payload does not match the application' }
    if (git tag --list $tag) { throw "Tag $tag already exists. Increment Project.Version before packaging." }
    $out = Join-Path $PSScriptRoot "dist\$tag"
    if (Test-Path -LiteralPath $out) { throw "Existing package folder $out" }
    New-Item -ItemType Directory -Path $out | Out-Null
    $name = "FlyingClawdPet-$tag-Setup.exe"
    Copy-Item -LiteralPath $setup.FullName -Destination (Join-Path $out $name)
    Copy-Item -LiteralPath $app.FullName -Destination $out
    & (Join-Path $PSScriptRoot 'Sign-Update.ps1') -Installer (Join-Path $out $name)
    $digest = (Get-FileHash -LiteralPath (Join-Path $out $name)).Hash.ToLowerInvariant()
    $sigHash = (Get-FileHash -LiteralPath (Join-Path $out "$name.sig")).Hash.ToLowerInvariant()
    @("$digest  $name", "$sigHash  $name.sig") | Set-Content -LiteralPath (Join-Path $out 'SHA256SUMS.txt') -Encoding ascii
    git tag -a $tag $revision -m "FlyingClawdPet $tag" -m "Windows installer SHA-256 $digest" -m "Application SHA-256 $embedded"
    if ($LASTEXITCODE -ne 0) { throw 'Tag creation failed' }
    Write-Output "$tag $revision $digest"
}
finally { Pop-Location }
