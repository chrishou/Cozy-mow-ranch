$ErrorActionPreference = 'Continue'
Set-Location d:\Project\tuanjie\Cozy-mow-ranch\Tools\EconomySim
$runs = @(
  @{tag='s_regrow2'; args=@('--regrow-mult','2')},
  @{tag='s_regrow3'; args=@('--regrow-mult','3')},
  @{tag='s_regrow4'; args=@('--regrow-mult','4')},
  @{tag='s_wage5'; args=@('--wage-mult','5')},
  @{tag='s_gem025'; args=@('--set','truck.gemCoef=0.25')},
  @{tag='s_price125'; args=@('--price-mult','1.25')}
)
foreach ($r in $runs) {
  python sim.py --days 14 --seeds 6 --quiet --tag $r.tag @($r.args) *> "out\$($r.tag).txt"
}
"done"
