#requires -Version 7
param([string]$SigningKey = $env:KARGONOMI_UPDATE_KEY)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$project = Split-Path $PSScriptRoot
$root = Split-Path $project
$csproj = "$project/KargonomiDesktop.csproj"
$publish = "$root/artifacts/publish"
$release = "$root/artifacts/release"
$version = ([xml](Get-Content $csproj -Raw)).SelectSingleNode('//Version').InnerText
foreach ($folder in $publish, $release) { if (Test-Path $folder) { Remove-Item $folder -Recurse -Force } }
New-Item -ItemType Directory $release | Out-Null

dotnet publish $csproj -c Release -p:BundleRuntime=true -o $publish --nologo

$key = $null
if ($SigningKey) {
    $key = [Security.Cryptography.ECDsa]::Create()
    $key.ImportFromPem((Get-Content $SigningKey -Raw))
    @{ Update = @{ PublicKey = [Convert]::ToBase64String($key.ExportSubjectPublicKeyInfo()) } } | ConvertTo-Json | Set-Content "$publish/appsettings.json"
}

# Üçüncü taraf lisansları
Copy-Item "$root/LICENSE" "$publish/LICENSE.txt"
$notices = [Text.StringBuilder]::new()
function Add-Notice($name, $license, $folder) {
    $file = Get-ChildItem $folder -File | Where-Object { [regex]::IsMatch($_.Name, '^licen[cs]e', 'IgnoreCase, CultureInvariant') } | Select-Object -First 1
    [void]$notices.AppendLine("$name ($license)").AppendLine($(if ($file) { Get-Content $file -Raw })).AppendLine()
}
$npm = Get-Content "$project/WebUI/package-lock.json" -Raw | ConvertFrom-Json -AsHashtable
foreach ($item in $npm.packages.GetEnumerator() | Where-Object { $_.Key -and -not ($_.Value['dev'] -or $_.Value['devOptional'] -or $_.Value['optional']) } | Sort-Object Key) {
    Add-Notice "$($item.Key -replace '^.*node_modules/') $($item.Value.version)" $item.Value.license "$project/WebUI/$($item.Key)"
}
$nuget = Get-Content "$publish/Kargonomi.Desktop.deps.json" -Raw | ConvertFrom-Json -AsHashtable
$cache = @((Get-Content "$project/obj/project.assets.json" -Raw | ConvertFrom-Json -AsHashtable).packageFolders.Keys)[0]
foreach ($item in $nuget.libraries.GetEnumerator() | Where-Object { $_.Value.type -eq 'package' } | Sort-Object Key) {
    $folder = Join-Path $cache $item.Value.path
    $spec = [xml](Get-Content (Get-Item "$folder/*.nuspec").FullName -Raw)
    $license = foreach ($tag in 'license', 'licenseUrl') { $spec.SelectSingleNode("//*[local-name()='$tag']")?.InnerText }
    Add-Notice $item.Key (($license | Where-Object { $_ }) -join ' ') $folder
}
[void]$notices.AppendLine('.NET Runtime (MIT) https://github.com/dotnet/runtime/blob/main/LICENSE.TXT')
Set-Content "$publish/THIRD-PARTY-NOTICES.txt" $notices.ToString()

$compiler = "$cache/tools.innosetup/7.1.1/tools/ISCC.exe"
$signature = Get-AuthenticodeSignature $compiler
if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Pyrsys B\.V\.') { throw 'Inno Setup imzası geçersiz.' }
& $compiler /Qp "/DAppVersion=$version" "/DSourceDir=$publish" "/DOutputDir=$release" "$PSScriptRoot/Kargonomi.iss"
Compress-Archive "$publish/*" "$release/Kargonomi-Portable.zip"

if ($key) {
    $setup = Get-Item "$release/Kargonomi-Setup.exe"
    $manifest = [ordered]@{ version = $version; file = $setup.Name; size = $setup.Length; sha256 = (Get-FileHash $setup).Hash.ToLowerInvariant() } | ConvertTo-Json
    $bytes = [Text.Encoding]::UTF8.GetBytes($manifest)
    [IO.File]::WriteAllBytes("$release/update-manifest.json", $bytes)
    [IO.File]::WriteAllText("$release/update-manifest.json.sig", [Convert]::ToBase64String($key.SignData($bytes, 'SHA256')))
}
$sums = Get-ChildItem $release -File | ForEach-Object { "$((Get-FileHash $_).Hash.ToLowerInvariant())  $($_.Name)" }
Set-Content "$release/SHA256SUMS.txt" $sums
Get-ChildItem $release | Select-Object Name, Length
