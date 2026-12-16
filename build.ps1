param([switch]$Test,[string]$Out="$PSScriptRoot\bin")
$ErrorActionPreference = 'Stop'
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$compiler = Get-ChildItem 'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll' | Sort-Object FullName -Descending | Select-Object -First 1
if(!$compiler){throw 'Install .NET SDK 8 to build'}
$Out=[System.IO.Path]::GetFullPath($Out)
New-Item -Path $Out -ItemType Directory -Force|Out-Null
Push-Location $PSScriptRoot
try {
  $argsList=@('/nologo','/nostdlib+','/optimize+','/deterministic+','/utf8output','/codepage:65001','/target:winexe','/platform:x64','/win32icon:pet.ico','/win32manifest:pet.manifest')
  foreach($ref in 'mscorlib','System','System.Core','System.Xml','System.IO.Compression','System.Runtime.Serialization','System.Drawing','System.Windows.Forms','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase','WPF\System.Xaml'){
    $f=Join-Path $fx "$ref.dll"
    if(!(Test-Path $f)){$f=Join-Path $fx 'System.Xaml.dll'}
    $argsList+="/reference:$f"
  }
  foreach($file in Get-ChildItem -LiteralPath art -Filter '*.png'){$argsList+="/resource:$($file.FullName),$($file.Name)"}
  if($Test){$argsList+=@('/define:QA','/target:exe','Proof.cs',"/out:$Out\proof.exe")}else{$argsList+="/out:$Out\蛋蛋鼠桌宠.exe"}
  if(Test-Path -LiteralPath PublicKey.cs){$argsList+='PublicKey.cs'}else{$argsList+='ReleaseKey.cs'}
  dotnet $compiler.FullName @argsList Art.cs Play.cs Pet.cs Nest.cs Closet.cs Life.cs Yard.cs Visits.cs Bond.cs Stride.cs Care.cs Errand.cs Runner.cs Journal.cs Treasure.cs Updates.cs Releases.cs
  if($LASTEXITCODE){throw 'Compilation failed'}
}finally{Pop-Location}
