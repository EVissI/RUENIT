param([switch]$Package,[switch]$Flow,[switch]$Idle,[switch]$Sound,[switch]$Resources)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME="$PWD\.home"
$env:LOCALAPPDATA=$env:APPDATA=$env:DOTNET_CLI_HOME
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1'
$root=if(Test-Path .sdk/dotnet.exe){"$PWD\.sdk"}else{Split-Path (Get-Command dotnet.exe).Source}
$env:DOTNET_ROOT_X64=$env:DOTNET_ROOT=$root
$dotnet=Join-Path $root dotnet.exe
$runtime=Get-ChildItem "$root/shared/Microsoft.WindowsDesktop.App" -Directory | Where-Object Name -like '10.0.*' | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1 -ExpandProperty Name
if(!$runtime){throw 'Windows Desktop 10 required'}
New-Item -ItemType Directory artifacts -Force | Out-Null
[IO.File]::WriteAllText("$PWD/artifacts/managed-network.txt","")
foreach($file in 'audio-levels.txt','socket-check.txt'){[IO.File]::WriteAllText("$PWD/artifacts/$file","")}
function Invoke-RuenitCheck($exe,$options){
 $p=Start-Process -FilePath $exe -ArgumentList $options -PassThru -WindowStyle Hidden
 if(!$p.WaitForExit(90000)){$p.Kill();throw "Timeout $options"}
 "$([IO.Path]::GetFileName($exe)) $options exit=$($p.ExitCode)" | Tee-Object -FilePath artifacts/build.log -Append
 if($p.ExitCode){throw 'Test failed'}
}
& $dotnet build RUENIT.slnx -m:1 -c Release -p:UseSharedCompilation=false --configfile NuGet.Config -v:q "-flp:logfile=artifacts/build.log;verbosity=minimal"
if($LASTEXITCODE){throw 'Build failed'}
$out="bin/Release/net10.0-windows"
$app="$PWD/src/$out/RUENIT.exe"
foreach($arg in '--test','--logo','--review'){Invoke-RuenitCheck $app $arg}
foreach($id in 'Note','Pad'){Invoke-RuenitCheck "$PWD/$id/$out/$id.exe" '--check'}
if($Sound){Invoke-RuenitCheck $app '--sound'; Copy-Item artifacts/desktop.txt artifacts/audio-check.txt -Force}
if($Idle){Invoke-RuenitCheck $app '--idle'}
if(!$Package){return}
$base="$PWD/artifacts"
$stage="$base/stage-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory $stage | Out-Null
foreach($id in 'Note','Pad','src'){
 & $dotnet publish $id -c Release --no-restore -p:UseSharedCompilation=false -m:1 -v:q
 if($LASTEXITCODE){throw 'Publish failed'}
 Get-ChildItem "$id/$out/publish" -File | Where-Object Extension -in '.dll','.json','.exe' | Copy-Item -Destination $stage
}
Copy-Item data $stage -Recurse
Copy-Item tests/rus-contributors.txt,tests/eng-contributors.txt $stage
Copy-Item artifacts/rabbit.ico,artifacts/rabbit.svg,QUICKSTART.md,LICENSE,THIRD-PARTY-NOTICES.md $stage
foreach($part in 'host/fxr','shared/Microsoft.NETCore.App','shared/Microsoft.WindowsDesktop.App'){
 New-Item -ItemType Directory "$stage/runtime/$part" -Force | Out-Null
 Copy-Item "$root/$part/$runtime" "$stage/runtime/$part" -Recurse
}
Copy-Item "$root/LICENSE.txt","$root/ThirdPartyNotices.txt" "$stage/runtime"
$zip="$base/RUENIT-0.21.1-win-x64.zip"
$tmp=$stage+'.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$tmp,[IO.Compression.CompressionLevel]::Fastest,$false)
Move-Item $tmp $zip -Force
(Get-FileHash $zip).Hash+'  '+(Split-Path $zip -Leaf) | Set-Content "$zip.sha256" -Encoding ascii
$clean="$base/Проверка $([guid]::NewGuid().ToString('N').Substring(0,8))"
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$clean)
$env:DOTNET_ROOT=$env:DOTNET_ROOT_X64="$base/no-sdk"
"runtime $runtime, clean $(Split-Path $clean -Leaf)" | Tee-Object -FilePath artifacts/build.log -Append
Invoke-RuenitCheck "$clean/RUENIT.exe" '--review'
foreach($id in 'Note','Pad'){Invoke-RuenitCheck "$clean/$id.exe" '--check'}
if($Resources){
 $p=Start-Process -FilePath "$clean/RUENIT.exe" -ArgumentList '--resources' -PassThru -WindowStyle Hidden
 if(!$p.WaitForExit(150000)){$p.Kill();throw 'Resource test timeout'}
 "RUENIT --resources exit=$($p.ExitCode)" | Tee-Object -FilePath artifacts/build.log -Append
 if($p.ExitCode){throw 'Resource test failed'}
}
if($Flow){
 Invoke-RuenitCheck "$clean/RUENIT.exe" '--flow'
 $env:DOTNET_ROOT_X64=$env:DOTNET_ROOT=$root
 & $dotnet build tests/Journey.csproj -c Release --configfile NuGet.Config -p:UseSharedCompilation=false "-p:ProductDir=$clean" -v:q
 if($LASTEXITCODE){throw 'Journey build failed'}
 $id=[guid]::NewGuid().ToString('N')
 $logPath="$base/journey.txt"
 [IO.File]::WriteAllText($logPath,"")
 $steps=@(1,2,3,4,6,7,8,10)
 if($Sound){$steps+=5}
 foreach($step in $steps){
  & $dotnet tests/bin/Release/net10.0-windows/Journey.dll $id $step
  if($LASTEXITCODE){throw "Journey step $step failed"}
  "Journey $step exit=0" | Tee-Object -FilePath artifacts/build.log -Append
 }
}
