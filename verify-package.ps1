param([switch]$ConnectedCheck)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$package=Join-Path $PSScriptRoot 'RUENIT-0.21.1-win-x64.zip'
if(!(Get-Content "$package.sha256" -Raw).StartsWith((Get-FileHash $package).Hash)){throw 'Package checksum mismatch'}
$online=[System.Net.NetworkInformation.NetworkInterface]::GetIsNetworkAvailable()
if(!$ConnectedCheck -and $online){throw 'Use a disconnected test VM. Do not disconnect the host.'}
if(!$ConnectedCheck -and (Get-Command dotnet.exe -ErrorAction SilentlyContinue)){
 $installed=& dotnet.exe --list-sdks
 if($installed){throw 'Use a guest without an SDK'}
}
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Use a standard non-elevated session'}
$run=Join-Path $PSScriptRoot ('Test '+[char]0x042F+' '+[guid]::NewGuid().ToString('N').Substring(0,8))
New-Item $run -ItemType Directory | Out-Null
$bin=Join-Path $run 'RUENIT'
[System.IO.Compression.ZipFile]::ExtractToDirectory($package,$bin)
Copy-Item "$PSScriptRoot/fixtures","$PSScriptRoot/tests" $run -Recurse
New-Item "$run/artifacts" -ItemType Directory | Out-Null
$log="$run/artifacts/verification.txt"
"Network available=$online connected check=$ConnectedCheck" | Set-Content $log
$env:DOTNET_ROOT_X64=$env:DOTNET_ROOT="$run/no-runtime"
foreach($task in 'RUENIT --test','RUENIT --review','Note --check','Pad --check','RUENIT --flow'){
 $parts=$task.Split(' ')
 $proc=Start-Process -FilePath "$bin/$($parts[0]).exe" -ArgumentList $parts[1] -WorkingDirectory $run -WindowStyle Hidden -PassThru
 if(!$proc.WaitForExit(60000)){$proc.Kill();throw 'Test timeout'}
 "$task exit=$($proc.ExitCode)" | Tee-Object -FilePath $log -Append
 if($proc.ExitCode -ne 0){throw 'Test failure. Check RU and EN layouts and logs.'}
}
$events=Get-Content "$run/artifacts/managed-network.txt","$run/artifacts/socket-check.txt"
if(!$events -or ($events -match '(matches|errors|events)=[1-9]')){throw 'Review network evidence'}
if(!$ConnectedCheck -and [System.Net.NetworkInformation.NetworkInterface]::GetIsNetworkAvailable()){throw 'Network became available'}
"See $run/artifacts"
