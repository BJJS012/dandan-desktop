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
  $keyFile=if(Test-Path "$PSScriptRoot/PublicKey.cs"){"$PSScriptRoot/PublicKey.cs"}else{"$PSScriptRoot/ReleaseKey.cs"}
  if(!([IO.File]::ReadAllText($keyFile).Contains([Convert]::ToBase64String($rsa.ExportCspBlob($false))))){throw 'Unexpected signer'}
  $file=Get-Item -LiteralPath $Exe
  $build=$file.VersionInfo.FilePrivatePart
  if($file.VersionInfo.ProductName -ne '蛋蛋鼠桌宠' -or $build -lt 1 -or $file.Length -gt 33554432){throw 'Invalid binary'}
  if(!$Notes -or ($Notes -split "\r?\n").Count -gt 4 -or $Notes.Length -gt 76){throw 'Notes required (up to 76 characters, four lines)'}
  $null=New-Item -ItemType Directory -Force -Path $Out
  $zipPath=Join-Path $Out 'Dandan.zip'
  $manifest=Join-Path $Out 'latest.txt'
  if((Test-Path $zipPath) -or (Test-Path $manifest)){throw 'Choose an empty output directory for each release'}
  $utf=[Text.UTF8Encoding]::new($false)
  $hash=(Get-FileHash -LiteralPath $file.FullName).Hash
  $zip=[IO.Compression.ZipFile]::Open($zipPath,[IO.Compression.ZipArchiveMode]::Create,$utf)
  try {
    $files=[ordered]@{'蛋蛋鼠桌宠.exe'=$file.FullName;'玩法.txt'="$PSScriptRoot/docs/玩法.txt";'LICENSE.txt'="$PSScriptRoot/LICENSE"}
    foreach($name in $files.Keys){
      $entry=$zip.CreateEntry("蛋蛋鼠桌宠/$name",[IO.Compression.CompressionLevel]::Optimal)
      $entry.LastWriteTime=[DateTimeOffset]::new(2026,1,1,0,0,0,[TimeSpan]::Zero)
      $stream=$entry.Open()
      try {$stream.Write([IO.File]::ReadAllBytes($files[$name]))} finally {$stream.Dispose()}
    }
  } finally {$zip.Dispose()}
  $archive=Get-Item -LiteralPath $zipPath
  if($archive.Length -gt 33554432){throw 'ZIP too large'}
  $zipHash=(Get-FileHash -LiteralPath $zipPath).Hash
  $msg=$utf.GetBytes((@("DanDan.Windows.2",$build,$file.Length,$hash,$archive.Length,$zipHash,$Notes) -join [char]10))
  $sig=$rsa.SignData($msg,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
  [IO.File]::WriteAllText($manifest,[Convert]::ToBase64String($msg)+'.'+[Convert]::ToBase64String($sig),$utf)
  Write-Output "v1.0.$build  $zipHash"
} finally {$rsa.Dispose()}
