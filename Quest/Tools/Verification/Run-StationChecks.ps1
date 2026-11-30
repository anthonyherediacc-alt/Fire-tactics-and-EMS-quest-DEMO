param([ValidateSet('All','Mission','Locomotion','Physics','Creator','Interface','Core','Art','Occupant','Dressing')][string]$Check='All')
$ErrorActionPreference='Stop'
$unity=(Get-Command unity -ErrorAction Stop).Source
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$results=Join-Path $project 'Temp/EMSVerification/Station3'
New-Item -ItemType Directory -Path $results -Force | Out-Null
$checks=@(
    @{Name='Mission'; Driver='station-mission.cs'; Receipt='Mission-playtest.txt'}
    @{Name='Locomotion'; Driver='station-locomotion.cs'; Receipt='Station-walking-test.txt'}
    @{Name='Physics'; Driver='station-physics.cs'; Receipt='Physics-checks.txt'}
    @{Name='Creator'; Driver='station-creator.cs'; Receipt='Creator-checks.txt'}
    @{Name='Interface'; Driver='station-interface.cs'; Receipt='Station-interface-test.txt'}
    @{Name='Core'; Driver='station-core.cs'; Receipt='Station-core-checks.txt'}
    @{Name='Art'; Driver='station-art.cs'; Receipt='Station-art-checks.txt'}
    @{Name='Occupant'; Driver='station-occupant.cs'; Receipt='Occupant-profile-checks.txt'}
    @{Name='Dressing'; Driver='station-dressing.cs'; Receipt='Station-dressing-view.txt'}
)
foreach($entry in $checks){
    if($Check -ne 'All' -and $Check -ne $entry.Name){continue}
    $receipt=Join-Path $results $entry.Receipt
    $prior=if(Test-Path -LiteralPath $receipt){(Get-Item -LiteralPath $receipt).LastWriteTimeUtc}else{[datetime]::MinValue}
    $driver=Join-Path $PSScriptRoot $entry.Driver
    $response=& $unity command script eval_file --project-path $project --caller plugin --skill unity-cli --format json -- --file $driver
    if($LASTEXITCODE){throw ($response -join [Environment]::NewLine)}
    $evaluation=($response -join [Environment]::NewLine) | ConvertFrom-Json
    if(!$evaluation.success -or !$evaluation.data.result.success){throw ($response -join [Environment]::NewLine)}
    $deadline=[datetime]::UtcNow.AddMinutes(3)
    do {
        if((Test-Path -LiteralPath $receipt) -and (Get-Item -LiteralPath $receipt).LastWriteTimeUtc -gt $prior){break}
        if([datetime]::UtcNow -ge $deadline){throw "Timed out waiting for $($entry.Name). Open the training scene in Play Mode and check the Unity console."}
        Start-Sleep -Milliseconds 350
    } while($true)
    $rows=Get-Content -LiteralPath $receipt
    $failed=@($rows | Where-Object {$_ -match '^FAIL '})
    if($failed.Count){throw ($failed -join [Environment]::NewLine)}
    $passed=@($rows | Where-Object {$_ -match '^PASS '}).Count
    if(!$passed){throw "No checks recorded in $receipt"}
    Write-Output "$($entry.Name) passed $passed checks"
}
