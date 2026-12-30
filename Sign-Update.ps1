[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Installer,
    [string]$Container = 'FlyingClawdPet.Release.PrincessCirno9.v1'
)
$ErrorActionPreference = 'Stop'
$path = (Resolve-Path -LiteralPath $Installer).Path
if ((Get-Item -LiteralPath $path).VersionInfo.CompanyName -ne 'PrincessCirno9') { throw 'Unexpected publisher' }
$provider = [Security.Cryptography.CspParameters]::new(24)
$provider.KeyContainerName = $Container
$provider.Flags = [Security.Cryptography.CspProviderFlags]::UseExistingKey
$key = [Security.Cryptography.RSACryptoServiceProvider]::new($provider)
try {
    $expected = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'update-public-key.txt') -Raw).Trim()
    if ([Convert]::ToBase64String($key.ExportParameters($false).Modulus) -cne $expected) {
        throw 'The local signing key does not match the public key embedded in the app.'
    }
    $bytes = [IO.File]::ReadAllBytes($path)
    $signature = $key.SignData($bytes, 'SHA256')
    if (!$key.VerifyData($bytes, 'SHA256', $signature)) { throw 'Signature verification failed' }
    [IO.File]::WriteAllBytes("$path.sig", $signature)
}
finally { $key.Dispose() }
