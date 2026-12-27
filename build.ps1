param([Parameter(Mandatory)][string]$Embed,[Parameter(Mandatory)][string]$Packages,[switch]$Package)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$out="$PSScriptRoot\build\PicSeek"
New-Item -ItemType Directory -Force $out,"$out\runtime","build\fixtures"|Out-Null
$refs=@('/r:System.Security.dll','/nologo','/codepage:65001','/optimize+','/platform:x64','/win32icon:src\app.ico','src\PicSeek.cs','src\Index.cs')
& "$fx\csc.exe" /target:winexe /out:build\PicSeek\PicSeek.exe @refs
if($LASTEXITCODE){throw 'compile'}
& "$fx\csc.exe" /target:exe /define:TEST /main:PicSeek.Test /out:build\Check.exe @refs tests\Check.cs
if($LASTEXITCODE){throw 'test compile'}
Copy-Item src/read.py,LICENSE,NOTICE.txt $out
Copy-Item tests/*.png build/fixtures
Copy-Item "$Embed\*.dll","$Embed\*.pyd","$Embed\python.exe","$Embed\python312.zip","$Embed\LICENSE.txt" "$out\runtime"
"python312.zip"," .".Trim(),"site-packages"|Set-Content "$out\runtime\python312._pth" -Encoding ascii
robocopy $Packages "$out\runtime\site-packages" /E /XD "__pycache__" "bin" "tests" /XF "*.pyc" "*.pem" "*.key" "direct_url.json" /NFL /NDL /NJH /NJS /NC /NS /NP | Out-Null
if($LASTEXITCODE -ge 8){throw 'dependency copy'}
& "$out\runtime\python.exe" -B tests/webp.py
if($LASTEXITCODE){throw 'WebP fixture generation failed'}
Push-Location build
try{$a=Start-Process -FilePath "$PWD\Check.exe" -Wait -WindowStyle Hidden -PassThru -RedirectStandardOutput "$PWD\tests.txt";Get-Content tests.txt;if($a.ExitCode -or !(Select-String -Path tests.txt -Pattern "PASS clear")){throw 'tests failed'}}finally{Pop-Location}
Copy-Item build/preview.png,build/scope.png,build/webp.png docs
if($Package){
    if(Get-ChildItem $out -Filter '*.dat*'){throw 'Use a clean build folder without index files'}
    New-Item -ItemType Directory -Force dist|Out-Null
    $zip="$PSScriptRoot\dist\PicSeek-Windows-x64.zip"
    if(Test-Path $zip){throw 'Choose a clean output directory'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($out,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
    (Get-FileHash $zip).Hash.ToLowerInvariant()+"  PicSeek-Windows-x64.zip"|Set-Content dist/SHA256SUMS.txt -Encoding ascii
}



