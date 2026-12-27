param([int]$Seed=-1)
. "$PSScriptRoot/common.ps1"
$options='--bots'
if($Seed -ge 0){$options+=" --seed=$Seed"}
Start-ClubWindow $options
