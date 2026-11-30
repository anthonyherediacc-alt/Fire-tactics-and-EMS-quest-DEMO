param([switch]$Local)
$ErrorActionPreference='Stop'
$unity=(Get-Command unity).Source
if($Local){
    $project=(Resolve-Path (Join-Path $PSScriptRoot '../EMS-Quest-Preview')).Path
    $output=(Resolve-Path (Join-Path $PSScriptRoot '../../outputs/EMS-Quest-Preview-0.17.0')).Path
    $driverNames=@('role-flow-checks.cs','station-role-presentation.cs','test/victim-handoff.cs')
}else{
    $project=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    $output=Join-Path $project 'Temp/EMSVerification/Station3'
    $driverNames=@('station-role-flow.cs','station-role-presentation.cs','station-victim-handoff.cs')
}
New-Item -ItemType Directory -Path $output -Force | Out-Null
$receipts=@((Join-Path $project 'Temp/EMSVerification/Station3RoleFlow.txt'),
    (Join-Path $output 'Station-role-presentation.txt'),(Join-Path $output 'Victim-handoff-checks.txt'))
for($idx=0;$idx -lt $receipts.Count;$idx++){
    $path=$receipts[$idx]
    $prior=if(Test-Path -LiteralPath $path){(Get-Item -LiteralPath $path).LastWriteTimeUtc}else{[datetime]::MinValue}
    $driver=Join-Path $PSScriptRoot $driverNames[$idx]
    $result=& $unity command script eval_file --project-path $project --caller plugin --skill unity-cli --format json -- --file $driver
    if($LASTEXITCODE -ne 0){throw ($result -join [Environment]::NewLine)}
    $session=($result -join [Environment]::NewLine)|ConvertFrom-Json
    if(!$session.success -or !$session.data.result.success){throw ($result -join [Environment]::NewLine)}
    $until=[datetime]::UtcNow.AddMinutes(2)
    do{
        if((Test-Path -LiteralPath $path) -and (Get-Item -LiteralPath $path).LastWriteTimeUtc -gt $prior){break}
        if([datetime]::UtcNow -ge $until){throw "No fresh receipt at $path. Open the Quest scene in Play Mode."}
        Start-Sleep -Milliseconds 400
    }while($true)
    $lines=Get-Content -LiteralPath $path
    if($Local -and $idx -eq 0){Copy-Item -LiteralPath $path -Destination (Join-Path $output 'Role-flow-checks.txt')}
    $failures=@($lines|Where-Object { $_ -like 'FAIL *' })
    $passed=@($lines|Where-Object { $_ -like 'PASS *' }).Count
    if($failures){throw ($failures -join [Environment]::NewLine)}
    if(!$passed){throw "The receipt has no passed checks at $path"}
    "$($driverNames[$idx]) passed $passed checks"
}
