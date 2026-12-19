import copy, json, statistics
import sim

cfg = json.load(open("economy_v9_draft.json", encoding="utf-8"))

# Build calibrated config C: designer's HP+Yield+Blade chase (capped 1~3 hits) + mild valueMult
c = copy.deepcopy(cfg)
c["grassModes"]["C_calibrated_chase"] = {
    "desc": "融合方案：草质升HP(同级1刀/越1级2-3刀封顶)+单棵产量(1->2)+轻度品质溢价(1->1.6)；割草工仅吃基础1草且不暴击",
    "oneHit": False,
    "regrow": [130, 118, 106, 95, 85],
    "valueMult": [1.0, 1.15, 1.30, 1.45, 1.65],
    "yield": [1.0, 1.2, 1.45, 1.7, 2.0],
    "hp": [10, 32, 65, 105, 150],
    "critLine": False,
    "atkLine": True
}
c["grassModes"]["A_calibrated"] = {
    "desc": "方案A校准版：一刀秒+金草暴击，回调再生周期至真实供需区间",
    "oneHit": True,
    "regrow": [135, 115, 98, 82, 68],
    "valueMult": [1.0, 1.20, 1.42, 1.68, 2.0],
    "yield": [1, 1, 1, 1, 1],
    "hp": [1, 1, 1, 1, 1],
    "critLine": True,
    "atkLine": False
}
# Calibrate wages (x4.2 -> ~16-20% of revenue before talent), truck unlock 35% + coef 0.20 cap 18
for r in c["helpers"]["roles"].values():
    r["wage"] = round(r["wage"] * 4.2)
c["truck"]["unlockPct"] = 35
c["truck"]["gemCoef"] = 0.20
c["truck"]["gemCap"] = 18
# Helper mower only gets base 1 grass/tuft (player mowing gets full high-tier yield!)
orig_hm = sim.Sim._helper_mower
def hm_patched(self, u, g, spd, H):
    if u["carry"]:
        return orig_hm(self, u, g, spd, H)
    plot = self.best_plot()
    if not plot or plot["ready"] < 1:
        u["busy"] = 3.0; return
    carry = 4 + g["lv"]  # 5..9 grass, low-speed补漏
    k = min(3, self.kill_ticks(min(g["lv"], 6))) if not self.m["oneHit"] else 1
    rate = 0.85 * (1 + (g["lv"] - 1) * 0.22) / k
    got = self.harvest(plot, carry)  # 1 tuft -> 1 grass for helper (no bonus yield)
    self.daily["grassHelper"] += got
    u["carry"] = "grass"; u["amt"] = got
    u["busy"] = got / rate + 2 * self.dist("plot%d" % plot["id"], "trough_sheep") / spd
sim.Sim._helper_mower = hm_patched

# Also cap player kill_ticks at 3 (soft armor / never >3 ticks = 0.66s) and nudge player to upgrade blade if k>=2
orig_kt = sim.Sim.kill_ticks
def kt_capped(self, atk_lv):
    return min(3, orig_kt(self, atk_lv))
sim.Sim.kill_ticks = kt_capped

for mk in ["A_calibrated", "C_calibrated_chase"]:
    runs = [sim.Sim(c, mk, s).run(12) for s in range(6)]
    agg = sim.aggregate(runs)
    print(f"\n=== {mk} ===")
    print("day   rev  wage wage%    net net/min comp% gLv  spent gems sup/dem  starve readyW machIdle mowed/hlp/eat")
    for d in agg:
        wp = d['wages'] / d['revenue'] * 100 if d['revenue'] else 0
        print(f"{int(d['day']):>3} {d['revenue']:>6.0f} {d['wages']:>5.0f} {wp:>4.1f} {d['net']:>6.0f} {d['netPerMin']:>7.0f} {d['completion']:>5.1f} {d['grassLv']:>3.1f}"
              f" {d['spentCum']:>6.0f} {d['gemsCum']:>4.0f} {d['supply']:>4.0f}/{d['demand']:<4.0f} {d['starvePct']:>6.1f} {d['readyWaitPct']:>6.1f}"
              f" {d['machIdlePct']:>8.1f}  {d['grassMowed']:>4.0f}/{d['grassHelper']:>4.0f}/{d['grassEaten']:>4.0f}")
    print("reach50/75/100:", sim.first_day(runs, "completion", 50), sim.first_day(runs, "completion", 75), sim.first_day(runs, "completion", 99.9))
    d75 = [next((x for x in r.days if x["completion"] >= 75), None) for r in runs]
    print("at 75% -> days:", [x["day"] for x in d75], "net:", [x["net"] for x in d75], "net/min:", [x["netPerMin"] for x in d75], "gems:", [x["gemsCum"] for x in d75])
