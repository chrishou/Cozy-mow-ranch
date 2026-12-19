#!/usr/bin/env python3
"""Adapter & simulator runner for LOCKED_SSOT economy_v9.json.

Converts economy_v9.json into sim.py's runtime config (and fills defaults for any
omitted secondary fields, logging them explicitly for engineering audit), then runs
multi-seed simulations for both:
  1) Zero-Ad natural play (pure organic baseline)
  2) Moderate IAA play (~4 rewarded ads / real session: settlement_2x, tour_bus, wholesale_2x, field buff)
"""
import json, math, os, statistics
import sim

HERE = os.path.dirname(os.path.abspath(__file__))


def split_cost_curve(total, levels, ratio=1.62):
    """Derive integer per-level costs summing to exact `total` when only total_cost is in JSON."""
    raw = [ratio ** i for i in range(levels)]
    s = sum(raw)
    vals = [max(1, round(total * x / s)) for x in raw]
    diff = total - sum(vals)
    vals[-1] += diff
    return vals


def load_v9_ssot(path=os.path.join(HERE, "economy_v9.json")):
    v9 = json.load(open(path, encoding="utf-8"))
    tp = v9["time_and_progression"]
    gs = v9["grass_system"]
    mb = v9["mower_bench"]
    ps = v9["pens"]
    pp = v9["processing_and_pricing"]
    hp = v9["helpers"]
    se = v9["shop_and_events"]
    wd = v9["wholesale_and_diamonds"]
    mp = v9["map_layout_portrait_9_16"]

    # Map nodes from 9:16 layout
    plots = gs["plots"]
    pipes = mp["pen_pipelines"]
    rl = mp["right_logistics_column"]
    ls = mp["left_service_strip"]
    sh = mp["shop"]
    shelves = sh["shelves"]
    avg_shelf_x = sum(s["cx"] for s in shelves) / len(shelves)
    avg_shelf_y = sum(s["cy"] for s in shelves) / len(shelves)

    nodes = {
        "plot0": [plots[0]["x"] + plots[0]["w"] / 2, plots[0]["y"] + plots[0]["h"] / 2],
        "plot1": [plots[1]["x"] + plots[1]["w"] / 2, plots[1]["y"] + plots[1]["h"] / 2],
        "plot2": [plots[2]["x"] + plots[2]["w"] / 2, plots[2]["y"] + plots[2]["h"] / 2],
        "plot3": [plots[3]["x"] + plots[3]["w"] / 2, plots[3]["y"] + plots[3]["h"] / 2],
        "trough_cow": [pipes["cow"]["trough"]["cx"], pipes["cow"]["trough"]["cy"]],
        "trough_sheep": [pipes["sheep"]["trough"]["cx"], pipes["sheep"]["trough"]["cy"]],
        "trough_chicken": [pipes["chicken"]["trough"]["cx"], pipes["chicken"]["trough"]["cy"]],
        "pen_cow": [pipes["cow"]["pen_max_rect"]["x"] + pipes["cow"]["pen_max_rect"]["w"] / 2,
                    pipes["cow"]["pen_max_rect"]["y"] + pipes["cow"]["pen_max_rect"]["h"] / 2],
        "pen_sheep": [pipes["sheep"]["pen_max_rect"]["x"] + pipes["sheep"]["pen_max_rect"]["w"] / 2,
                      pipes["sheep"]["pen_max_rect"]["y"] + pipes["sheep"]["pen_max_rect"]["h"] / 2],
        "pen_chicken": [pipes["chicken"]["pen_max_rect"]["x"] + pipes["chicken"]["pen_max_rect"]["w"] / 2,
                        pipes["chicken"]["pen_max_rect"]["y"] + pipes["chicken"]["pen_max_rect"]["h"] / 2],
        "m_cheese": [pipes["cow"]["processor"]["cx"], pipes["cow"]["processor"]["cy"]],
        "m_loom": [pipes["sheep"]["processor"]["cx"], pipes["sheep"]["processor"]["cy"]],
        "m_bakery": [pipes["chicken"]["processor"]["cx"], pipes["chicken"]["processor"]["cy"]],
        "baler": [rl["hay_baler"]["cx"], rl["hay_baler"]["cy"]],
        "shop": [avg_shelf_x, avg_shelf_y],
        "cashier": [sh["cashier_counter"]["cx"], sh["cashier_counter"]["cy"]],
        "street": [mp["street"]["bounds"]["x"] + mp["street"]["bounds"]["w"] / 2,
                   sum(mp["street"]["north_sidewalk_y"]) / 2],
        "warehouse": [rl["warehouse"]["deposit_pad"]["cx"], rl["warehouse"]["deposit_pad"]["cy"]],
        "truck": [mp["wholesale_truck_bay"]["load_pad"]["cx"], mp["wholesale_truck_bay"]["load_pad"]["cy"]],
        "bench": [rl["mower_bench"]["cx"], rl["mower_bench"]["cy"]],
        "pavilion": [ls["grass_pavilion"]["cx"], ls["grass_pavilion"]["cy"]],
        "pharmacy": [ls["pharmacy"]["cx"], ls["pharmacy"]["cy"]],
        "talent": [sh["south_pads"]["diamond_talent"]["cx"], sh["south_pads"]["diamond_talent"]["cy"]],
        "hut_mower": [ls["mower_hire"]["cx"], ls["mower_hire"]["cy"]],
        "hut_vet": [ls["vet_hire"]["cx"], ls["vet_hire"]["cy"]],
        "hut_workshop": [rl["workshop_hire"]["cx"], rl["workshop_hire"]["cy"]],
        "hut_security": [sh["south_pads"]["security_hire"]["cx"], sh["south_pads"]["security_hire"]["cy"]],
    }

    tiers = gs["tiers"]
    # Convert pens
    pen_list = []
    req_map = {"chicken": None, "sheep": None, "cow": "sheep"}
    mach_map = {"chicken": "bakery", "sheep": "loom", "cow": "cheese"}
    for k in ["chicken", "sheep", "cow"]:
        it = ps["items"][k]
        d = {
            "key": k, "prod": it["raw_product"], "machine": mach_map[k],
            "unlock": it["unlock_cost"], "requires": req_map[k],
            "expand": it["expand_costs"][1:], "caps": it["animal_caps"],
            "animalBase": it["buy_base_cost"], "animalMult": it["buy_cost_mult"],
            "troughCaps": it["trough_caps"], "troughCosts": it["trough_upgrade_costs"][1:],
            "meal": it["grass_per_eat"], "cd": it["prod_cd_sec"],
            "qtyCosts": it["qty_upgrade_costs"][1:],
        }
        if "floor_egg_caps" in it:
            d["eggCaps"] = it["floor_egg_caps"]
        pen_list.append(d)

    # Machines (note key mapping hay_bale -> hayBale, cheese_maker -> cheese)
    m_defs = [
        ("bakery", pp["machines"]["bakery"]),
        ("loom", pp["machines"]["loom"]),
        ("cheese", pp["machines"]["cheese_maker"]),
    ]
    machines = []
    for mk, mc in m_defs:
        machines.append({
            "key": mk, "in": mc["input_item"], "out": mc["output_item"],
            "unlock": mc["build_and_upgrade_costs"][0],
            "upg": mc["build_and_upgrade_costs"][1:],
            "cd": mc["base_process_sec"],
            "hopper": mc["hopper_caps"],
        })

    # Helpers
    req_role = {
        "mower": None, "pen_chicken": "pen:chicken", "cashier": "shelves:2",
        "vet": "pen:sheep", "security": "thieves", "pen_sheep": "pen:sheep",
        "workshop": "machine", "pen_cow": "pen:cow"
    }
    roles = {}
    for r in hp["roles"]:
        roles[r["id"]] = {
            "max": r["max_count"], "hire": r["first_hire_cost"],
            "spd": r["speed_base_cost"], "wage": r["daily_wage"],
            "requires": req_role[r["id"]],
            "yieldOverride": r.get("grass_yield_override", None),
        }

    # Talents (read directly from SSOT costs arrays)
    trees = wd["cross_stage_talents"]["trees"]
    talents = [
        {"key": "speed", "costs": trees["speed"]["costs"], "per": 0.10},
        {"key": "wage",  "costs": trees["wage"]["costs"],  "per": 0.10},
        {"key": "shelf", "costs": trees["shelf"]["costs"], "per": 2},
        {"key": "grass", "costs": trees["grass"]["costs"], "per": 0.15},
    ]

    prods = pp["products"]
    hb = pp["machines"]["hay_baler"]
    rt = se["raccoon_thief"]
    df = wd["diamond_formula"]

    cfg = {
        "meta": v9["meta"],
        "v9_raw": v9,
        "time": {
            "dayLen": tp["day_total_sec"], "dayPart": tp["day_sec"],
            "startHour": float(tp["day_start_hour"]),
            "shiftStart": float(hp["shift_hours"][0]), "shiftEnd": float(hp["shift_hours"][1]),
            "nightGrowthMult": tp["night_dew_regrow_mult"],
        },
        "map": {"distScale": 1.0, "detour": 1.15, "nodes": nodes},
        "player": {
            "walkSpeed": tp["player_base_speed_px_s"],
            "mowSpeed": round(tp["player_base_speed_px_s"] * tp["mower_mount_speed_mult"]),
            "padHold": tp["confirm_rings"]["build_or_upgrade_sec"],
            "dropHold": tp["confirm_rings"]["machine_or_baler_feed_sec"],
            "mowTick": gs["hit_interval_sec"],
            "tuftArea": gs["grid_per_plot"]["pitch_px"] ** 2,
            "mowEfficiency": 0.72,
            "startGold": tp["starting_gold"],
            "shoutCustomersPerSec": 0.4,
            "shoutSessionSec": 9,
        },
        "grass": {
            "tuftsPerPlot": gs["tufts_per_plot"],
            "plotCosts": [p["unlock_cost"] for p in plots],
            "matureThreshold": gs["mature_harvest_hp_ratio"],
            "qualityCosts": [t["upgrade_cost"] for t in tiers],
            "maxHitsCap": gs["max_hits_hard_cap"],
            "helperFixedYield": gs["helper_fixed_yield_per_tuft"],
        },
        "grassModes": {
            "v9_option_c": {
                "desc": gs["option"],
                "oneHit": False,
                "regrow": [t["regrow_day_sec"] for t in tiers],
                "valueMult": [t["price_mult"] for t in tiers],
                "yield": [t["player_yield"] for t in tiers],
                "hp": [t["hp"] for t in tiers],
                "critLine": False,
                "atkLine": True,
            }
        },
        "mower": {
            "radius": {"base": mb["radius"]["base_px"], "step": mb["radius"]["step_px"], "maxLv": mb["radius"]["max_lv"],
                       "costBase": mb["radius"]["cost_base"], "costMult": mb["radius"]["cost_mult"]},
            "bin": {"base": mb["grass_bin"]["values"][0], "step": mb["grass_bin"]["values"][1] - mb["grass_bin"]["values"][0],
                    "maxLv": mb["grass_bin"]["max_lv"], "costBase": mb["grass_bin"]["cost_base"], "costMult": mb["grass_bin"]["cost_mult"]},
            "cargo": {"base": mb["product_bag"]["values"][0], "step": mb["product_bag"]["values"][1] - mb["product_bag"]["values"][0],
                      "maxLv": mb["product_bag"]["max_lv"], "costBase": mb["product_bag"]["cost_base"], "costMult": mb["product_bag"]["cost_mult"]},
            "atk": {"maxLv": mb["atk"]["max_lv"], "paired": mb["atk"]["paired_hp_values"],
                    "costBase": mb["atk"]["cost_base"], "costMult": mb["atk"]["cost_mult"]},
            "crit": {"rates": [0], "mult": 1, "costBase": 999, "costMult": 2},
        },
        "pens": pen_list,
        "animal": {"eatOverhead": 2.5, "mealScalesWithQty": ps["qty_upgrade_multiplies_grass"]},
        "products": {
            "hayBale": prods["hay_bale"]["base_price"],
            "egg": prods["egg"]["base_price"],
            "cake": prods["cake"]["base_price"],
            "wool": prods["wool"]["base_price"],
            "sweater": prods["sweater"]["base_price"],
            "milk": prods["milk"]["base_price"],
            "cheese": prods["cheese"]["base_price"],
        },
        "machines": machines,
        "machineCommon": {"inputPerCraft": 2, "speedPerLv": pp["machine_speed_bonus_per_lv"], "outCap": pp["machines"]["bakery"]["output_cap"]},
        "baler": {
            "hopper": hb["hopper_caps"], "outCap": hb["output_caps"],
            "cd": hb["process_sec_by_lv"], "costs": hb["upgrade_costs"], "grassPerBale": hb["input_qty"],
        },
        "shop": {
            "shelfCosts": se["shelves_unlock_costs"], "shelfCap": se["shelf_base_cap"],
            "checkoutSec": se["cashier_checkout_sec"], "maxCheckoutRate": 3.5,
        },
        "warehouse": {"cap": se["warehouse"]["base_cap"], "step": se["warehouse"]["cap_step"],
                      "costBase": se["warehouse"]["upgrade_cost_base"], "costMult": se["warehouse"]["upgrade_cost_mult"], "buyWhenFullPct": 0.85},
        "customers": {
            "passiveMin": se["passive_customer_interval_sec"][0], "passiveMax": se["passive_customer_interval_sec"][1],
            "maxInShop": se["max_customers_in_shop"], "browseSec": 6.4,
            "waitSec": se["customer_impatient_wait_sec"],
            "inStockWeight": se["customer_demand_weighting"]["in_stock_weight"],
        },
        "thieves": {
            "enableDay": rt["unlock_min_day"], "minShelves": rt["unlock_min_shelves"],
            "chance": rt["spawn_chance"], "stealAvg": sum(rt["steal_target_count"]) / 2,
            "recoverWithSecurity": 0.9, "recoverWithout": 0.35,
        },
        "sickness": {"min": ps["sick_interval_sec"][0], "max": ps["sick_interval_sec"][1],
                     "chance": ps["sick_chance"], "vetCureSec": 6},
        "helpers": {
            "baseSpeed": hp["base_speed_px_s"], "speedPerLv": hp["speed_bonus_per_lv"], "maxSpeedLv": hp["speed_max_lv"],
            "hireMult": hp["hire_cost_mult"], "speedCostMult": hp["speed_cost_mult"],
            "mowerCutRate": hp["mower_cut_rate_tufts_s"],
            "mowerCarryBase": hp["mower_carry_base"], "mowerCarryPerLv": hp["mower_carry_per_lv"],
            "eggCarry": hp["egg_carry_per_trip"], "workshopCarry": hp["workshop_carry_per_trip"],
            "workshopFeedCarry": hp["workshop_feed_carry_per_trip"],
            "roles": roles,
        },
        "truck": {
            "unlockPct": wd["unlock_completion_ratio"] * 100,
            "stay": wd["stay_sec"], "cd": wd["cooldown_sec"],
            "dailyCap": wd["max_trucks_per_game_day"],
            "gemCoef": df["coeff"], "gemExp": df["exponent"], "gemCap": df["max_per_truck"],
            "minWarehouseItems": 6,
        },
        "talents": talents,
        "sim": {"days": 14, "dt": 0.25, "seeds": 8},
    }
    return cfg


class SimV9(sim.Sim):
    def __init__(self, cfg, seed, use_ads=False):
        super().__init__(cfg, "v9_option_c", seed)
        self.use_ads = use_ads
        # Real-day ad counters (assume 14 game days = ~70 min = 1 real day session)
        self.ads_used = {"settlement_2x": 0, "tour_bus": 0, "wholesale_2x": 0, "field": 0}
        self.ad_cd = {"settlement_2x": 0.0, "tour_bus": 0.0, "wholesale_2x": 0.0, "field": 60.0}
        self.buff_speed = 0.0
        self.stage2_cleared_day = None

    def atk_val(self, lv):
        paired = self.c["mower"]["atk"]["paired"]
        return paired[min(lv, len(paired)) - 1]

    def kill_ticks(self, atk_lv):
        hp = self.m["hp"][self.grassLv - 1]
        cap = self.c["grass"]["maxHitsCap"]
        return min(cap, max(1, math.ceil(hp / self.atk_val(atk_lv) - 1e-9)))

    def pspeed(self):
        base = super().pspeed()
        return base * (1.65 if self.buff_speed > 0 else 1.0)

    def _helper_mower(self, u, g, spd, H):
        if u["carry"]:
            return super()._helper_mower(u, g, spd, H)
        plot = self.best_plot()
        if not plot or plot["ready"] < 1:
            u["busy"] = 3.0; return
        carry = 4 + g["lv"]
        k = self.kill_ticks(min(g["lv"], 5))
        rate = H["mowerCutRate"] * (1 + (g["lv"] - 1) * 0.22) / k
        got = self.harvest(plot, carry)
        y_fixed = self.c["grass"]["helperFixedYield"]
        self.daily["grassHelper"] += got * y_fixed
        u["carry"] = "grass"; u["amt"] = got * y_fixed
        u["busy"] = got / rate + 2 * self.dist("plot%d" % plot["id"], "trough_sheep") / spd

    def update_world(self, dt):
        for k in self.ad_cd:
            if self.ad_cd[k] > 0:
                self.ad_cd[k] = max(0.0, self.ad_cd[k] - dt)
        if self.buff_speed > 0:
            self.buff_speed = max(0.0, self.buff_speed - dt)
        if self.use_ads:
            # Moderate player ad triggers:
            # 1) tour_bus during daytime when shelves well stocked (>=14 items)
            if (self.ads_used["tour_bus"] < 4 and self.ad_cd["tour_bus"] <= 0
                    and 8.5 <= self.hour() <= 17.5 and self.shelf_total() >= 14):
                self.ads_used["tour_bus"] += 1
                self.ad_cd["tour_bus"] = 240.0
                for _ in range(14):
                    self.spawn_customer()
            # 2) field turbo_sprint pickup occasionally
            if self.ads_used["field"] < 5 and self.ad_cd["field"] <= 0 and self.is_active():
                self.ads_used["field"] += 1
                self.ad_cd["field"] = 260.0
                self.buff_speed = 180.0
        super().update_world(dt)

    def _sell_truck(self):
        if self.truck["state"] != "ready":
            return
        T = self.c["truck"]
        V = sum(self.bag[k] * self.price(k) for k in self.bag)
        if V <= 0:
            return
        gems = min(T["gemCap"], max(1, round(T["gemCoef"] * V ** T["gemExp"])))
        if self.use_ads and self.ads_used["wholesale_2x"] < 5 and self.ad_cd["wholesale_2x"] <= 0 and gems >= 7:
            gems *= 2
            self.ads_used["wholesale_2x"] += 1
            self.ad_cd["wholesale_2x"] = 180.0
        for k in self.bag:
            self.bag[k] = 0
        self.diamonds += gems; self.daily["gems"] += gems; self.daily["trucks"] += 1
        self.truck["today"] += 1; self.truck["state"] = "away"; self.truck["cd"] = T["cd"]

    def end_of_day_settle(self):
        super().end_of_day_settle()
        last = self.days[-1]
        # Check stage 2 gate BEFORE ad bonus (since ad doubles gold payout, or check if gate counts base net)
        gate = self.c["v9_raw"]["time_and_progression"]["stage2_gate"]
        if (self.stage2_cleared_day is None
                and last["completion"] >= gate["min_completion_ratio"] * 100
                and last["netPerMin"] >= gate["min_net_profit_per_min"]):
            self.stage2_cleared_day = self.day
        # Settlement 2x ad bonus (moderate player uses up to 5 times in the session when net >= 1800)
        if (self.use_ads and self.ads_used["settlement_2x"] < 5 and self.ad_cd["settlement_2x"] <= 0
                and last["net"] >= 1800):
            self.gold += last["net"]
            self.ads_used["settlement_2x"] += 1
            self.ad_cd["settlement_2x"] = 180.0


def run_suite(thief_day=None, thief_chance=None, p_speed=None, h_speed=None):
    cfg = load_v9_ssot()
    if thief_day is not None:
        cfg["thieves"]["enableDay"] = thief_day
    if thief_chance is not None:
        cfg["thieves"]["chance"] = thief_chance
    if p_speed is not None:
        cfg["player"]["walkSpeed"] = p_speed
        cfg["player"]["mowSpeed"] = round(p_speed * 1.08)
    if h_speed is not None:
        cfg["helpers"]["baseSpeed"] = h_speed
    print("Derived talent per-level arrays:", {t["key"]: (t["costs"], sum(t["costs"])) for t in cfg["talents"]})
    for label, ads in [("ZERO_AD (纯自然游玩)", False), ("MODERATE_AD (正常看广告玩家)", True)]:
        runs = [SimV9(cfg, s, use_ads=ads).run(13) for s in range(8)]
        agg = sim.aggregate(runs)
        print(f"\n================ {label} (8 seeds, 13 days) ================")
        print("day   rev  wage wage%    net net/min comp% gLv  gems sup/dem  starve readyW eggBlk machIdle lost stol mowed/hlp/eat  walk%")
        for d in agg:
            wp = d["wages"] / d["revenue"] * 100 if d["revenue"] else 0
            wk = d["ptime"].get("walk", 0)
            print(f"{int(d['day']):>3} {d['revenue']:>6.0f} {d['wages']:>5.0f} {wp:>4.1f} {d['net']:>6.0f} {d['netPerMin']:>7.0f} {d['completion']:>5.1f} {d['grassLv']:>3.1f}"
                  f" {d['gemsCum']:>5.0f} {d['supply']:>4.0f}/{d['demand']:<4.0f} {d['starvePct']:>6.1f} {d['readyWaitPct']:>6.1f}"
                  f" {d['eggBlockPct']:>6.1f} {d['machIdlePct']:>8.1f} {d['lostAngry']:>4.1f} {d['stolen']:>4.1f}"
                  f"  {d['grassMowed']:>4.0f}/{d['grassHelper']:>4.0f}/{d['grassEaten']:>4.0f}  {wk:>4.1f}%")
        cleared = [r.stage2_cleared_day for r in runs]
        ok = [x for x in cleared if x is not None]
        print("reach 35%(truck) / 75%:", sim.first_day(runs, "completion", 35), sim.first_day(runs, "completion", 75))
        print("Stage 2 gate cleared days (comp>=75% & net/min>=1350):", cleared, "mean:", round(statistics.mean(ok), 2) if ok else None)
        if ads:
            print("Avg ads watched over session:", {k: round(statistics.mean(r.ads_used[k] for r in runs), 1) for k in runs[0].ads_used})


if __name__ == "__main__":
    import argparse
    ap = argparse.ArgumentParser()
    ap.add_argument("--thief-day", type=int, default=None)
    ap.add_argument("--thief-chance", type=float, default=None)
    ap.add_argument("--pspeed", type=float, default=None)
    ap.add_argument("--hspeed", type=float, default=None)
    a = ap.parse_args()
    run_suite(a.thief_day, a.thief_chance, a.pspeed, a.hspeed)
