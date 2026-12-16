param([switch]$Init,[string]$Exe,[string]$Out,[string]$Notes,[string]$KeyFolder=(Join-Path $env:LOCALAPPDATA 'DandanSigner'))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Security
$path=Join-Path $KeyFolder 'sign.dpapi'
$rsa=[System.Security.Cryptography.RSACryptoServiceProvider]::new(3072)
$rsa.PersistKeyInCsp=$false
try {
  if($Init){
    if((Test-Path -LiteralPath $path) -or (Test-Path "$PSScriptRoot/PublicKey.cs")){throw 'Key already exists'}
    $null=New-Item -ItemType Directory -Force -Path $KeyFolder
    $enc=[Security.Cryptography.ProtectedData]::Protect($rsa.ExportCspBlob($true),$null,'CurrentUser')
    [IO.File]::WriteAllBytes($path,$enc)
    $pub=[Convert]::ToBase64String($rsa.ExportCspBlob($false))
    [IO.File]::WriteAllText("$PSScriptRoot/PublicKey.cs",'internal static class PublicKey { internal const string Blob="'+$pub+'"; }')
    return
  }
  $rsa.ImportCspBlob([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($path),$null,'CurrentUser'))
  if(!([IO.File]::ReadAllText("$PSScriptRoot/PublicKey.cs").Contains([Convert]::ToBase64String($rsa.ExportCspBlob($false))))){throw 'Unexpected signer'}
  $file=Get-Item -LiteralPath $Exe
  $build=$file.VersionInfo.FilePrivatePart
  if($file.VersionInfo.ProductName -ne '蛋蛋鼠桌宠' -or $build -lt 1 -or $file.Length -gt 33554432){throw 'Invalid binary'}
  if(!$Notes -or ($Notes -split "\r?\n").Count -gt 4 -or $Notes.Length -gt 76){throw 'Notes required (up to 76 characters, four lines)'}
  $null=New-Item -ItemType Directory -Force -Path $Out
  $dest=Join-Path $Out "$build.exe"
  $hash=(Get-FileHash -LiteralPath $Exe).Hash
  if((Test-Path $dest) -and ((Get-FileHash $dest).Hash -ne $hash)){throw 'Build number reused'}
  $utf=[Text.UTF8Encoding]::new($false)
  $msg=$utf.GetBytes((@("DanDan.Windows.1",$build,$file.Length,$hash,$Notes) -join [char]10))
  $sig=$rsa.SignData($msg,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
  Copy-Item -LiteralPath $file.FullName -Destination $dest -Force
  [IO.File]::WriteAllText((Join-Path $Out 'latest.txt'),[Convert]::ToBase64String($msg)+'.'+[Convert]::ToBase64String($sig),$utf)
  Get-FileHash $dest,(Join-Path $Out 'latest.txt') |Format-List
} finally {$rsa.Dispose()}
