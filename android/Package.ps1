# Run from PowerShell 7 on Windows with .NET 10 for Android, JDK 21 and SDK 36.
param(
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [string]$JavaSdk = $env:JAVA_HOME,
    [string]$Keys = "$env:LOCALAPPDATA\SynapseBuild\signing",
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'The signing password is protected with Windows DPAPI. Use PowerShell 7 on Windows.' }
$tools = Join-Path $AndroidSdk 'build-tools\36.0.0'
$project = Join-Path $PSScriptRoot 'App\Synapse.Android.csproj'
$build = Join-Path $PSScriptRoot 'App\bin\Release\net10.0-android36.0'
$unsigned = Join-Path $build 'io.github.tastewd.synapse.apk'
$aligned = Join-Path $build 'synapse-aligned.apk'
$target = Join-Path (Split-Path $PSScriptRoot) 'Synapse-Android.apk'
$env:JAVA_HOME = $JavaSdk
$env:PATH = "$JavaSdk\bin;$env:PATH"
if (!$SkipBuild) {
    dotnet build $project -c Release "-p:AndroidSdkDirectory=$AndroidSdk" "-p:JavaSdkDirectory=$JavaSdk" -m:2
    if ($LASTEXITCODE) { throw 'Android build failed.' }
}
if (!(Test-Path -LiteralPath $unsigned -PathType Leaf)) { throw 'Unsigned APK is missing.' }
& "$tools\zipalign.exe" -f -P 16 4 $unsigned $aligned
if ($LASTEXITCODE) { throw 'APK alignment failed.' }
New-Item -ItemType Directory -Force -Path $Keys | Out-Null
$store = Join-Path $Keys 'synapse.p12'
$protected = Join-Path $Keys 'pass.dpapi'
if (!(Test-Path $protected) -and !(Test-Path $store)) {
    $secret = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    ConvertTo-SecureString $secret -AsPlainText -Force | ConvertFrom-SecureString | Set-Content -LiteralPath $protected
}
$env:SYNAPSE_SIGNING_PASSWORD = Get-Content -LiteralPath $protected | ConvertTo-SecureString | ConvertFrom-SecureString -AsPlainText
try {
    if (!(Test-Path $store)) {
        & "$JavaSdk\bin\keytool.exe" -genkeypair -storetype PKCS12 -keystore $store -alias synapse -keyalg RSA -keysize 3072 -validity 10000 -dname "CN=Synapse Android" -storepass:env SYNAPSE_SIGNING_PASSWORD -noprompt
        if ($LASTEXITCODE) { throw 'Key creation failed.' }
    }
    $apk = Join-Path $build 'Synapse-Android.apk'
    & "$tools\apksigner.bat" sign --ks $store --ks-key-alias synapse --ks-pass env:SYNAPSE_SIGNING_PASSWORD --v4-signing-enabled false --out $apk $aligned
    if ($LASTEXITCODE) { throw 'Signing failed.' }
    & "$tools\apksigner.bat" verify --verbose --print-certs $apk
    if ($LASTEXITCODE) { throw 'Signature verification failed.' }
    & "$tools\zipalign.exe" -c -P 16 4 $apk
    if ($LASTEXITCODE) { throw 'Alignment verification failed.' }
    Copy-Item -LiteralPath $apk -Destination $target
    Get-FileHash -LiteralPath $target
} finally {
    Remove-Item Env:SYNAPSE_SIGNING_PASSWORD -ErrorAction SilentlyContinue
}
