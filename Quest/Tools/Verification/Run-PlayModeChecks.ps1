param([string[]]$Only)
$ErrorActionPreference='Stop'
$unity=(Get-Command unity -ErrorAction Stop).Source
$project=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$work=Join-Path $project 'Temp/EMSVerification'
New-Item -ItemType Directory -Path $work -Force | Out-Null
$tests=@(
 @('verify-flow-and-recoil.cs','flow-and-recoil-test.txt'),
 @('verify-partner.cs','partner-test.txt'),
 @('verify-guarding.cs','guarding-test.txt'),
 @('verify-bedside.cs','bedside-test.txt'),
 @('verify-fracture.cs','fracture-test.txt'),
 @('verify-diagnostic-runtime.cs','diagnostic-runtime-test.txt'),
 @('verify-tray-layout.cs','tray-layout-test.txt'),
 @('verify-treatment-fit.cs','treatment-fit-test.txt'),
 @('verify-direct-treatment.cs','direct-treatment-test.txt'),
 @('verify-grab-physics.cs','grab-physics-test.txt'),
 @('verify-reference-runtime.cs','reference-runtime-test.txt'),
 @('verify-hands-limbs.cs','hands-limbs-test.txt'),
 @('verify-airway-and-hands.cs','airway-and-hands.txt')
)
$reportPath=Join-Path $work 'equipment-verification.json'
$receipts=@()
if($Only -and (Test-Path -LiteralPath $reportPath)){$receipts=@(Get-Content -Raw -LiteralPath $reportPath | ConvertFrom-Json | Where-Object {$_.test -notin $Only})}
foreach($test in $tests){
 if($Only -and $test[0] -notin $Only){continue}
 $result=Join-Path $work $test[1]
 $prior=if(Test-Path -LiteralPath $result){(Get-Item -LiteralPath $result).LastWriteTimeUtc}else{[datetime]::MinValue}
 $response=& $unity command script eval_file --project-path $project --caller plugin --skill unity-cli --format json -- --file (Join-Path $PSScriptRoot $test[0])
 $parsed=($response -join "`n")|ConvertFrom-Json
 if(!$parsed.success -or !$parsed.data.result.success){throw ($response -join "`n")}
 $deadline=[datetime]::UtcNow.AddSeconds(90)
 do {
  Start-Sleep -Milliseconds 500
  $done=(Test-Path -LiteralPath $result) -and ((Get-Item -LiteralPath $result).LastWriteTimeUtc -gt $prior)
 }while(!$done -and [datetime]::UtcNow -lt $deadline)
 if(!$done){throw "Timed out waiting for $($test[1])"}
 $lines=Get-Content -LiteralPath $result
 $passed=@($lines|Where-Object {$_ -match '^PASS '}).Count
 $failed=@($lines|Where-Object {$_ -match '^FAIL '})
 $receipts+=@{test=$test[0];result=$test[1];passed=$passed;failed=$failed.Count;finished_utc=(Get-Item -LiteralPath $result).LastWriteTimeUtc.ToString('o')}
 Write-Output "$($test[0]): $passed passed, $($failed.Count) failed"
 if($failed.Count -gt 0){$failed|Write-Output;Write-Output 'Continuing the independent tests'}
}
$receipts|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $work 'equipment-verification.json') -Encoding utf8



if(@($receipts | Where-Object { $_.failed -gt 0 }).Count -gt 0){throw 'One or more Play Mode checks failed'}
