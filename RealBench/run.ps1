# Run from the repository root with the five verified local inputs in artifacts/real090/input.
$ErrorActionPreference='Stop'
$root='artifacts/real090'
if(Test-Path "$root/frozen.json"){throw "Preserve the previous run. Use a fresh workspace for another run."}
$env:PYTHONUTF8='1'
$env:DOTNET_ROOT="$PWD/.sdk"
$env:DOTNET_CLI_HOME="$PWD/.home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
python RealBench/metrics.py
if($LASTEXITCODE){throw 'metrics'}
foreach($v in '0.8.0','0.9.0'){
 ./.sdk/dotnet.exe build RealBench/RealBench.csproj --configfile NuGet.Config -c Release "-p:ReleaseId=$v" -p:UseSharedCompilation=false -o "artifacts/real090/r$v" -v:q
 if($LASTEXITCODE){throw 'build'}
 Get-FileHash "artifacts/real090/r$v/Core.dll" | Format-List Hash
}
python RealBench/freeze.py
if($LASTEXITCODE){throw 'freeze'}
foreach($mode in 'source','target'){
 foreach($v in '0.8.0','0.9.0'){
   $label="$mode-$v"
   Write-Output $label
   ./.sdk/dotnet.exe "$root/r$v/RealBench.dll" $v "artifacts/RUENIT-$v/data" "$root/$mode.jsonl" "$root/$label.jsonl"
   if($LASTEXITCODE){throw "failed $label"}
 }
}
python RealBench/overlap.py
if($LASTEXITCODE){throw 'overlap'}
python RealBench/evaluate.py
if($LASTEXITCODE){throw 'evaluate'}
python RealBench/check.py
if($LASTEXITCODE){throw 'check'}
python RealBench/diagnostic.py
if($LASTEXITCODE){throw 'diagnostic'}
python RealBench/report.py
if($LASTEXITCODE){throw 'report'}
