param([switch]$Verify)
. "$PSScriptRoot/common.ps1"
$ticket=Join-Path ([IO.Path]::GetTempPath()) ("club-"+[guid]::NewGuid()+".txt")
$report=Join-Path $root ('.work/four-'+[guid]::NewGuid())
$check=if($Verify){(' --verify "--report='+$report+'"')}else{''}
try {
    $hostProcess=Start-ClubWindow ('--seat=1 "--ticket='+$ticket+'"'+$check)
    $hostProcess
    $until=(Get-Date).AddSeconds(40)
    while(!(Test-Path -LiteralPath $ticket) -or (Get-Item -LiteralPath $ticket).Length -lt 66){
        if($hostProcess.HasExited -or (Get-Date) -gt $until){throw 'Хост не открыл лобби'}
        Start-Sleep -Milliseconds 200
    }
    $port,$pin=(Get-Content -LiteralPath $ticket -Raw).Trim().Split(' ')
    if($port -notmatch '^\d{1,5}$' -or $pin -notmatch '^[A-F0-9]{64}$'){throw 'Неверный ответ хоста'}
    $windows=@($hostProcess)
    foreach($seat in 2..4){
        $guest=Start-ClubWindow "--seat=$seat --port=$port --pin=$pin$check"
        $guest
        $windows += $guest
    }
} finally {
    if(Test-Path -LiteralPath $ticket){Remove-Item -LiteralPath $ticket}
}

if($Verify){
    foreach($window in $windows){
        if(!$window.WaitForExit(90000) -or $window.ExitCode -ne 0){throw "Ошибка окна $($window.Id)"}
    }
    $states=Get-Content "$report/*.txt"
    if($states.Count -ne 4 -or (Test-Path "$report/*.error")){throw "Нет четырёх отчётов в $report"}
    $seats=$states | ForEach-Object {($_ -split ' ')[0]} | Sort-Object -Unique
    $common=$states | ForEach-Object {$_ -replace '^seat=\d ',''} | Sort-Object -Unique
    if($seats.Count -ne 4 -or @($common).Count -ne 1 -or $common -notmatch 'cards=5 players=4$'){
        throw "Клиенты не согласны. См. $report"
    }
    $states
    $report
}
