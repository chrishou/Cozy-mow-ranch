#!/usr/bin/env python3
"""Cozy Mow Ranch — headless economy simulator (sim1).

按秒推进的无画面经营模拟：草地再生 / 动物 / 加工机 / 打包机 / 货架顾客 / 雇员 / 采购车 / 天赋，
玩家用一套"普通玩家"启发式 AI（最便宜可买优先 + 需求优先级任务循环）。

用法:
  python sim.py                       # 跑配置里所有草地方案，输出 out/ 下报告
  python sim.py --mode A_oneHit_crit --days 10 --seeds 3
"""
import argparse, json, math, os, random, statistics
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))


class Sim:
    def __init__(self, cfg, mode_key, seed, policy="cheapest"):
        self.c = cfg
        self.mk = mode_key
        self.m = cfg["grassModes"][mode_key]
        self.rng = random.Random(seed)
        self.policy = policy
        T = cfg["time"]
        self.dayLen, self.dayPart = T["dayLen"], T["dayPart"]
        self.dt = cfg["sim"]["dt"]
        self.t = (T["startHour"] - 6) / 14 * self.dayPart  # time within day
        self.day = 1
        self.abs_t = 0.0
        self.settled = False
        # economy
        self.gold = cfg["player"]["startGold"]
        self.pending_cash = 0.0
        self.diamonds = 0
        self.talents = {t["key"]: 0 for t in cfg["talents"]}
        # grass
        G = cfg["grass"]
        self.grassLv = 1
        self.plots = []
        for i in range(4):
            self.plots.append({"id": i, "unlocked": i == 0, "ready": float(G["tuftsPerPlot"]), "grow": deque()})
        self.G = 0.0  # global growth accumulator (fraction of a full regrow)
        # mower
        self.mower = {"radius": 1, "bin": 1, "cargo": 1, "atk": 1, "crit": 1}
        # pens
        self.pens = {}
        for p in cfg["pens"]:
            pen = {"cfg": p, "unlocked": p["unlock"] == 0, "level": 0, "troughLv": 0, "qty": 1,
                   "trough": 16.0 if p["unlock"] == 0 else 0.0, "animals": [], "eggs": 0}
            if pen["unlocked"]:
                self._spawn_animal(pen); self._spawn_animal(pen)
            self.pens[p["key"]] = pen
        # machines
        self.machines = {}
        for mc in cfg["machines"]:
            self.machines[mc["key"]] = {"cfg": mc, "unlocked": False, "level": 1, "hopper": 0, "out": 0, "timer": 0.0}
        self.baler = {"level": 1, "hopper": 0.0, "out": 0, "timer": 0.0}
        # shop
        self.shelvesUnlocked = 1
        self.shelf = {k: 0 for k in cfg["products"]}
        self.warehouse = {k: 0 for k in cfg["products"]}
        self.whLevel = 1
        self.customers = []
        self.queue = deque()
        self.checkoutTimer = 0.0
        self.passiveTimer = 9.5
        # helpers
        H = cfg["helpers"]
        self.helpers = {k: {"count": 0, "lv": 1, "units": []} for k in H["roles"]}
        # truck
        self.truck = {"state": "away", "cd": 8.0, "stay": 0.0, "today": 0}
        # player
        P = cfg["player"]
        self.pos = "pen_chicken"
        self.bin = 0.0
        self.bag = {k: 0 for k in cfg["products"]}
        self.steps = deque()
        self.cur = None
        self.curLeft = 0.0
        self.curCat = "idle"
        # stats
        self.daily = self._new_daily()
        self.days = []
        self.events = []
        self.spentTotal = 0
        self.milestones = {}

    # ------------------------------------------------------------------ helpers
    def _new_daily(self):
        return {"revenue": 0.0, "lostAngry": 0, "customers": 0, "stockoutWant": 0, "thiefStolen": 0,
                "ptime": {}, "animalT": 0.0, "starveT": 0.0, "readyWaitT": 0.0, "eggBlockT": 0.0, "sickT": 0.0,
                "machT": 0.0, "machIdleT": 0.0, "machBlockT": 0.0, "queueSum": 0.0, "activeT": 0.0,
                "grassMowed": 0.0, "grassHelper": 0.0, "grassEaten": 0.0, "hayMade": 0, "gems": 0, "trucks": 0,
                "spent": 0.0}

    def hour(self):
        if self.t <= self.dayPart:
            return 6 + self.t / self.dayPart * 14
        return 20 + (self.t - self.dayPart) / (self.dayLen - self.dayPart) * 10

    def is_active(self):  # animals / customers
        return self.t < self.dayPart

    def on_shift(self):
        h = self.hour()
        return self.c["time"]["shiftStart"] <= h < self.c["time"]["shiftEnd"]

    def dist(self, a, b):
        N = self.c["map"]["nodes"]
        (x1, y1), (x2, y2) = N[a], N[b]
        return math.hypot(x1 - x2, y1 - y2) * self.c["map"]["distScale"] * self.c["map"]["detour"]

    def pspeed(self):
        return self.c["player"]["walkSpeed"] * (1 + self.talents["speed"] * 0.10)

    def hspeed(self, role):
        H = self.c["helpers"]
        return H["baseSpeed"] * (1 + (self.helpers[role]["lv"] - 1) * H["speedPerLv"])

    def bin_cap(self):
        b = self.c["mower"]["bin"]; return b["base"] + (self.mower["bin"] - 1) * b["step"]

    def cargo_cap(self):
        b = self.c["mower"]["cargo"]; return b["base"] + (self.mower["cargo"] - 1) * b["step"]

    def bag_count(self):
        return sum(self.bag.values())

    def radius(self):
        r = self.c["mower"]["radius"]; return r["base"] + (self.mower["radius"] - 1) * r["step"]

    @staticmethod
    def atk_of(lv):
        return 10 + (lv - 1) * 16 + (lv - 1) ** 1.65 * 8

    def kill_ticks(self, atk_lv):
        if self.m["oneHit"]:
            return 1
        hp = self.m["hp"][self.grassLv - 1]
        return max(1, math.ceil(hp / self.atk_of(atk_lv) - 1e-9))

    def tuft_yield(self, crit=True):
        y = self.m["yield"][self.grassLv - 1]
        if crit and self.m["critLine"]:
            cr = self.c["mower"]["crit"]
            y *= 1 + cr["rates"][self.mower["crit"] - 1] * (cr["mult"] - 1)
        return y

    def regrow(self):
        return self.m["regrow"][self.grassLv - 1]

    def price(self, k):
        return self.c["products"][k] * self.m["valueMult"][self.grassLv - 1]

    def shelf_cap_total(self):
        return self.shelvesUnlocked * (self.c["shop"]["shelfCap"] + self.talents["shelf"] * 2)

    def shelf_total(self):
        return sum(self.shelf.values())

    def wh_cap(self):
        W = self.c["warehouse"]; return W["cap"] + (self.whLevel - 1) * W["step"]

    def wh_total(self):
        return sum(self.warehouse.values())

    def _spawn_animal(self, pen):
        S = self.c["sickness"]
        pen["animals"].append({"state": "hungry", "cd": 0.0, "sick": self.rng.uniform(S["min"], S["max"])})

    def unlocked_products(self):
        ks = ["hayBale"]
        for p in self.pens.values():
            if p["unlocked"]:
                ks.append(p["cfg"]["prod"])
        for m in self.machines.values():
            if m["unlocked"]:
                ks.append(m["cfg"]["out"])
        return ks

    def wages(self):
        s = sum(g["count"] * self.c["helpers"]["roles"][k]["wage"] for k, g in self.helpers.items())
        return round(s * (1 - self.talents["wage"] * 0.10))

    def completion(self):
        cur = sum(1 for p in self.plots if p["id"] > 0 and p["unlocked"])
        cur += self.grassLv - 1
        cur += self.baler["level"] - 1
        for k, p in self.pens.items():
            if k != "chicken" and p["unlocked"]:
                cur += 1
            cur += p["level"] + (p["qty"] - 1)
        for m in self.machines.values():
            if m["unlocked"]:
                cur += 1 + (m["level"] - 1)
        cur += self.shelvesUnlocked - 1
        cur += sum(1 for g in self.helpers.values() if g["count"] > 0)
        return min(100.0, cur / 48 * 100)

    def farm_score(self):
        s = 0.0
        for k, p in self.pens.items():
            if p["unlocked"]:
                s += (0 if k == "chicken" else 2) + p["level"] * 1.5 + (p["qty"] - 1) * 1.2
        for m in self.machines.values():
            if m["unlocked"]:
                s += 2 + (m["level"] - 1) * 1.5
        return s

    def ready_total(self):
        return sum(p["ready"] for p in self.plots if p["unlocked"])

    def harvest(self, plot, n):
        n = min(n, plot["ready"])
        if n <= 0:
            return 0.0
        plot["ready"] -= n
        g = plot["grow"]
        if g and abs(g[-1][0] - self.G) < 1e-9:
            g[-1][1] += n
        else:
            g.append([self.G, n])
        return n

    def best_plot(self):
        ps = [p for p in self.plots if p["unlocked"]]
        return max(ps, key=lambda p: p["ready"]) if ps else None

    # ------------------------------------------------------------------ upgrade catalogue
    def available_upgrades(self):
        c = self.c
        ups = []
        # plots
        for p in self.plots:
            if not p["unlocked"] and (p["id"] == 0 or self.plots[p["id"] - 1]["unlocked"]):
                ups.append(("plot", c["grass"]["plotCosts"][p["id"]], f"plot{p['id']}", lambda p=p: p.update(unlocked=True)))
        if self.grassLv < 5:
            ups.append(("grass", c["grass"]["qualityCosts"][self.grassLv], "pavilion", self._up_grass))
        if self.baler["level"] < 3:
            ups.append(("baler", c["baler"]["costs"][self.baler["level"]], "baler", lambda: self.baler.update(level=self.baler["level"] + 1)))
        for k, pen in self.pens.items():
            pc = pen["cfg"]
            if not pen["unlocked"]:
                if pc["requires"] and not self.pens[pc["requires"]]["unlocked"]:
                    continue
                ups.append(("penUnlock", pc["unlock"], "pen_" + k, lambda pen=pen: self._unlock_pen(pen)))
                continue
            if pen["level"] < 2:
                ups.append(("penExpand", pc["expand"][pen["level"]], "pen_" + k, lambda pen=pen: pen.update(level=pen["level"] + 1)))
            if len(pen["animals"]) < pc["caps"][pen["level"]]:
                cost = round(pc["animalBase"] * pc["animalMult"] ** (len(pen["animals"]) - 1))
                ups.append(("animal", cost, "pen_" + k, lambda pen=pen: self._spawn_animal(pen)))
            if pen["troughLv"] < 2:
                ups.append(("trough", pc["troughCosts"][pen["troughLv"]], "trough_" + k, lambda pen=pen: pen.update(troughLv=pen["troughLv"] + 1)))
            if pen["qty"] < 4:
                ups.append(("qty", pc["qtyCosts"][pen["qty"] - 1], "pen_" + k, lambda pen=pen: pen.update(qty=pen["qty"] + 1)))
        for k, m in self.machines.items():
            mc = m["cfg"]
            src = [p for p in self.pens.values() if p["cfg"]["machine"] == k][0]
            if not m["unlocked"]:
                if src["unlocked"]:
                    ups.append(("machine", mc["unlock"], "m_" + k, lambda m=m: m.update(unlocked=True)))
            elif m["level"] < 3:
                ups.append(("machineUp", mc["upg"][m["level"] - 1], "m_" + k, lambda m=m: m.update(level=m["level"] + 1)))
        if self.shelvesUnlocked < 6:
            ups.append(("shelf", c["shop"]["shelfCosts"][self.shelvesUnlocked], "shop", lambda: setattr(self, "shelvesUnlocked", self.shelvesUnlocked + 1)))
        # mower bench
        M = c["mower"]
        lines = ["radius", "bin", "cargo"] + (["atk"] if self.m["atkLine"] else []) + (["crit"] if self.m["critLine"] else [])
        for ln in lines:
            mx = M[ln]["maxLv"] if "maxLv" in M[ln] else len(M[ln]["rates"])
            if self.mower[ln] < mx:
                cost = round(M[ln]["costBase"] * M[ln]["costMult"] ** (self.mower[ln] - 1))
                ups.append(("mower_" + ln, cost, "bench", lambda ln=ln: self.mower.update({ln: self.mower[ln] + 1})))
        # helpers
        H = c["helpers"]
        for rk, rc in H["roles"].items():
            g = self.helpers[rk]
            if not self._helper_allowed(rc["requires"]):
                continue
            node = {"mower": "hut_mower", "vet": "hut_vet", "workshop": "hut_workshop", "cashier": "cashier",
                    "security": "hut_security"}.get(rk, rk)
            if g["count"] < rc["max"]:
                ups.append(("hire_" + rk, round(rc["hire"] * H["hireMult"] ** g["count"]), node, lambda rk=rk: self._hire(rk)))
            if g["count"] > 0 and g["lv"] < H["maxSpeedLv"]:
                ups.append(("hspd_" + rk, round(rc["spd"] * H["speedCostMult"] ** (g["lv"] - 1)), node,
                            lambda g=g: g.update(lv=g["lv"] + 1)))
        W = c["warehouse"]
        if self.wh_total() >= self.wh_cap() * W["buyWhenFullPct"]:
            ups.append(("warehouse", round(W["costBase"] * W["costMult"] ** (self.whLevel - 1)), "warehouse",
                        lambda: setattr(self, "whLevel", self.whLevel + 1)))
        return ups

    def _helper_allowed(self, req):
        if req is None:
            return True
        if req.startswith("pen:"):
            return self.pens[req[4:]]["unlocked"]
        if req.startswith("shelves:"):
            return self.shelvesUnlocked >= int(req.split(":")[1])
        if req == "thieves":
            return self.thieves_enabled()
        if req == "machine":
            return any(m["unlocked"] for m in self.machines.values())
        return True

    def thieves_enabled(self):
        T = self.c["thieves"]
        return self.day >= T["enableDay"] and self.shelvesUnlocked >= T["minShelves"]

    def _up_grass(self):
        self.grassLv += 1

    def _unlock_pen(self, pen):
        pen["unlocked"] = True
        pen["trough"] = 16.0
        self._spawn_animal(pen); self._spawn_animal(pen)

    def _hire(self, rk):
        g = self.helpers[rk]
        g["count"] += 1
        g["units"].append({"busy": 0.0, "carry": None, "amt": 0.0, "task": None, "pos": None})

    # ------------------------------------------------------------------ world update
    def update_world(self, dt):
        active = self.is_active()
        night = not active
        # grass growth
        mult = (1 + self.talents["grass"] * 0.15) * (self.c["time"]["nightGrowthMult"] if night else 1.0)
        self.G += dt * mult / self.regrow()
        th = self.c["grass"]["matureThreshold"]
        for p in self.plots:
            g = p["grow"]
            while g and self.G - g[0][0] >= th:
                p["ready"] += g.popleft()[1]
        # animals
        S = self.c["sickness"]
        vet_on = self.helpers["vet"]["count"] > 0 and self.on_shift()
        for k, pen in self.pens.items():
            if not pen["unlocked"]:
                continue
            pc = pen["cfg"]
            meal = pc["meal"] * (pen["qty"] if self.c["animal"]["mealScalesWithQty"] else 1)
            eggCap = pc["eggCaps"][pen["level"]] + (pen["qty"] - 1) * 2 if "eggCaps" in pc else 0
            for a in pen["animals"]:
                if not active:
                    continue
                self.daily["animalT"] += dt
                if a["state"] == "sick":
                    self.daily["sickT"] += dt
                    if vet_on:
                        a["cure"] = a.get("cure", S["vetCureSec"]) - dt
                        if a["cure"] <= 0:
                            a["state"] = "hungry"; a.pop("cure", None)
                    continue
                a["sick"] -= dt
                if a["sick"] <= 0:
                    a["sick"] = self.rng.uniform(S["min"], S["max"])
                    if self.rng.random() < S["chance"]:
                        a["state"] = "sick"; continue
                if a["state"] == "hungry":
                    if k == "chicken" and pen["eggs"] >= eggCap:
                        self.daily["eggBlockT"] += dt
                    elif pen["trough"] >= meal:
                        pen["trough"] -= meal
                        self.daily["grassEaten"] += meal
                        a["state"] = "producing"; a["cd"] = pc["cd"] + self.c["animal"]["eatOverhead"]
                    else:
                        self.daily["starveT"] += dt
                elif a["state"] == "producing":
                    a["cd"] -= dt
                    if a["cd"] <= 0:
                        if k == "chicken":
                            pen["eggs"] = min(eggCap, pen["eggs"] + pen["qty"])
                            a["state"] = "hungry"
                        else:
                            a["state"] = "ready"
                elif a["state"] == "ready":
                    self.daily["readyWaitT"] += dt
        # machines (run 24h)
        MC = self.c["machineCommon"]
        for m in self.machines.values():
            if not m["unlocked"]:
                continue
            if active:
                self.daily["machT"] += dt
            if m["hopper"] >= MC["inputPerCraft"] and m["out"] < MC["outCap"]:
                m["timer"] += dt * (1 + (m["level"] - 1) * MC["speedPerLv"])
                if m["timer"] >= m["cfg"]["cd"]:
                    m["timer"] = 0.0; m["hopper"] -= MC["inputPerCraft"]; m["out"] += 1
            else:
                m["timer"] = 0.0
                if active:
                    if m["out"] >= MC["outCap"]:
                        self.daily["machBlockT"] += dt
                    else:
                        self.daily["machIdleT"] += dt
        # baler
        B = self.c["baler"]; bl = self.baler["level"] - 1
        if self.baler["hopper"] >= B["grassPerBale"] and self.baler["out"] < B["outCap"][bl]:
            self.baler["timer"] += dt
            if self.baler["timer"] >= B["cd"][bl]:
                self.baler["timer"] = 0.0; self.baler["hopper"] -= B["grassPerBale"]; self.baler["out"] += 1
                self.daily["hayMade"] += 1
        # customers
        self.update_customers(dt, active)
        # helpers
        self.update_helpers(dt)
        # truck
        self.update_truck(dt)
        if active:
            self.daily["activeT"] += dt
            self.daily["queueSum"] += len(self.queue) * dt

    def spawn_customer(self):
        C = self.c["customers"]
        if len(self.customers) >= C["maxInShop"]:
            return
        T = self.c["thieves"]
        if self.thieves_enabled() and self.shelf_total() > 0 and self.rng.random() < T["chance"]:
            steal = min(self.shelf_total(), int(T["stealAvg"] + self.rng.random()))
            sec = self.helpers["security"]["count"] > 0 and self.on_shift()
            rec = T["recoverWithSecurity"] if sec else T["recoverWithout"]
            for _ in range(steal):
                ks = [k for k, v in self.shelf.items() if v > 0]
                if not ks:
                    break
                k = self.rng.choice(ks)
                if self.rng.random() > rec:
                    self.shelf[k] -= 1; self.daily["thiefStolen"] += 1
            return
        unl = self.unlocked_products()
        instock = [k for k in unl if self.shelf[k] > 0]
        oos = [k for k in unl if self.shelf[k] == 0]
        if instock and (not oos or self.rng.random() < C["inStockWeight"]):
            want = self.rng.choice(instock)
        else:
            want = self.rng.choice(oos or unl)
        sc = self.farm_score()
        maxPct = min(300, round(140 + sc * 14)); baseQty = 1 + int(sc // 4.5)
        pct = 100 + self.rng.random() * (maxPct - 100)
        qty = max(1, min(6, round(baseQty * pct / 100)))
        self.customers.append({"state": "browse", "t": C["browseSec"], "want": want, "qty": qty, "got": 0, "wait": C["waitSec"]})
        self.daily["customers"] += 1

    def update_customers(self, dt, active):
        C = self.c["customers"]
        if active:
            self.passiveTimer -= dt
            if self.passiveTimer <= 0:
                self.passiveTimer = self.rng.uniform(C["passiveMin"], C["passiveMax"])
                self.spawn_customer()
        for cu in list(self.customers):
            if cu["state"] == "browse":
                cu["t"] -= dt
                if cu["t"] <= 0:
                    cu["state"] = "seek"
            if cu["state"] in ("seek", "wait"):
                take = min(cu["qty"] - cu["got"], self.shelf[cu["want"]])
                if take > 0:
                    self.shelf[cu["want"]] -= take; cu["got"] += take
                if cu["got"] >= cu["qty"]:
                    cu["state"] = "queue"; self.queue.append(cu)
                else:
                    if cu["state"] == "seek":
                        self.daily["stockoutWant"] += 1
                    cu["state"] = "wait"; cu["wait"] -= dt
                    if cu["wait"] <= 0:
                        if cu["got"] > 0:
                            cu["state"] = "queue"; self.queue.append(cu)
                        else:
                            self.daily["lostAngry"] += 1; self.customers.remove(cu)
        # checkout
        S = self.c["shop"]
        g = self.helpers["cashier"]
        rate = (1.0 if (self.cur and self.cur.get("type") == "cashier") else 0.0)
        if g["count"] > 0 and (self.on_shift() or self.queue):
            rate += g["count"] * (1 + (g["lv"] - 1) * 0.28)
        rate = min(S["maxCheckoutRate"], rate)
        if self.queue and rate > 0:
            self.checkoutTimer += dt * rate
            while self.queue and self.checkoutTimer >= S["checkoutSec"]:
                self.checkoutTimer -= S["checkoutSec"]
                cu = self.queue.popleft()
                pay = cu["got"] * self.price(cu["want"])
                self.pending_cash += pay; self.daily["revenue"] += pay
                if cu in self.customers:
                    self.customers.remove(cu)
        elif not self.queue:
            self.checkoutTimer = 0.0

    def update_truck(self, dt):
        T = self.c["truck"]
        if self.completion() < T["unlockPct"]:
            return
        tr = self.truck
        if tr["state"] == "away":
            tr["cd"] -= dt
            if tr["cd"] <= 0:
                tr["state"] = "ready"; tr["stay"] = T["stay"]
        else:
            tr["stay"] -= dt
            if tr["stay"] <= 0:
                tr["state"] = "away"; tr["cd"] = T["cd"]

    # ------------------------------------------------------------------ helpers AI
    def deliver_product(self, k, n):
        """pen helper delivery: machine -> shelf -> warehouse. returns destination node."""
        pen = [p for p in self.pens.values() if p["cfg"]["prod"] == k]
        if pen:
            m = self.machines[pen[0]["cfg"]["machine"]]
            cap = m["cfg"]["hopper"][m["level"] - 1]
            if m["unlocked"] and m["hopper"] < cap:
                put = min(n, cap - m["hopper"]); m["hopper"] += put; n -= put
        room = self.shelf_cap_total() - self.shelf_total()
        if n > 0 and room > 0:
            put = min(n, room); self.shelf[k] += put; n -= put
        if n > 0:
            put = min(n, self.wh_cap() - self.wh_total()); self.warehouse[k] += put

    def update_helpers(self, dt):
        if not self.on_shift():
            return
        H = self.c["helpers"]
        for rk, g in self.helpers.items():
            if rk in ("cashier", "vet", "security") or g["count"] == 0:
                continue
            spd = self.hspeed(rk)
            for u in g["units"]:
                if u["busy"] > 0:
                    u["busy"] -= dt
                    continue
                # finish previous task -> start new
                if rk == "mower":
                    self._helper_mower(u, g, spd, H)
                elif rk.startswith("pen_"):
                    self._helper_pen(u, rk[4:], g, spd, H)
                elif rk == "workshop":
                    self._helper_workshop(u, spd, H)

    def _helper_mower(self, u, g, spd, H):
        if u["carry"]:  # deliver
            amt = u["amt"]
            pens = [p for p in self.pens.values() if p["unlocked"]]
            low = sorted(pens, key=lambda p: p["trough"] / p["cfg"]["troughCaps"][p["troughLv"]])
            for p in low:
                cap = p["cfg"]["troughCaps"][p["troughLv"]]
                give = min(amt, cap - p["trough"]); p["trough"] += give; amt -= give
                if amt <= 0:
                    break
            if amt > 0:
                bcap = self.c["baler"]["hopper"][self.baler["level"] - 1]
                give = min(amt, bcap - self.baler["hopper"]); self.baler["hopper"] += give
            u["carry"] = None; u["amt"] = 0
            return
        plot = self.best_plot()
        if not plot or plot["ready"] < 1:
            u["busy"] = 3.0; return
        carry = 5 + 2 * g["lv"]
        y = self.tuft_yield(crit=False)
        need = carry / y
        k = self.kill_ticks(min(g["lv"], 6)) if not self.m["oneHit"] else 1
        rate = H["mowerCutRate"] * (1 + (g["lv"] - 1) * 0.28) / k
        got = self.harvest(plot, need)
        self.daily["grassHelper"] += got * y
        cut_t = got / rate if rate > 0 else 5
        travel = 2 * self.dist("plot%d" % plot["id"], "trough_sheep") / spd
        u["carry"] = "grass"; u["amt"] = got * y
        u["busy"] = cut_t + travel

    def _helper_pen(self, u, key, g, spd, H):
        pen = self.pens[key]
        if u["carry"]:
            self.deliver_product(u["carry"], u["amt"])
            u["carry"] = None; u["amt"] = 0
            return
        if not pen["unlocked"]:
            u["busy"] = 3; return
        prod = pen["cfg"]["prod"]
        if key == "chicken":
            if pen["eggs"] > 0:
                n = min(pen["eggs"], H["eggCarry"]); pen["eggs"] -= n
                u["carry"] = prod; u["amt"] = n
        else:
            rd = [a for a in pen["animals"] if a["state"] == "ready"]
            if rd:
                rd[0]["state"] = "hungry"; u["carry"] = prod; u["amt"] = pen["qty"]
        if u["carry"]:
            m = self.machines[pen["cfg"]["machine"]]
            dest = ("m_" + m["cfg"]["key"]) if m["unlocked"] else "shop"
            u["busy"] = 1.0 + 2 * self.dist("pen_" + key, dest) / spd
        else:
            u["busy"] = 1.5

    def _helper_workshop(self, u, spd, H):
        if u["carry"]:
            k, amt = u["carry"], u["amt"]
            if u["task"] == "feed":
                m = u["target"]; cap = m["cfg"]["hopper"][m["level"] - 1]
                put = min(amt, cap - m["hopper"]); m["hopper"] += put; amt -= put
                self.warehouse[k] += amt
            else:
                room = self.shelf_cap_total() - self.shelf_total()
                if room > 0:
                    self.shelf[k] += amt
                elif self.wh_total() < self.wh_cap():
                    self.warehouse[k] += amt
                else:
                    self.bag_overflow = getattr(self, "bag_overflow", 0) + amt
            u["carry"] = None; u["amt"] = 0; u["task"] = None
            return
        ready = [m for m in self.machines.values() if m["unlocked"] and m["out"] > 0]
        room_ok = self.shelf_total() < self.shelf_cap_total() or self.wh_total() < self.wh_cap()
        if ready and room_ok:
            m = ready[0]; m["out"] -= 1
            u["carry"] = m["cfg"]["out"]; u["amt"] = H["workshopCarry"]; u["task"] = "shelf"
            u["busy"] = 1.0 + (self.dist("m_" + m["cfg"]["key"], "shop") + self.dist("hut_workshop", "m_" + m["cfg"]["key"])) / spd
            return
        if self.baler["out"] > 0 and room_ok:
            self.baler["out"] -= 1
            u["carry"] = "hayBale"; u["amt"] = 1; u["task"] = "shelf"
            u["busy"] = 1.0 + (self.dist("hut_workshop", "baler") + self.dist("baler", "shop")) / spd
            return
        for m in self.machines.values():
            if m["unlocked"] and m["hopper"] < m["cfg"]["hopper"][m["level"] - 1] * 0.6 and self.warehouse[m["cfg"]["in"]] > 0:
                n = min(H["workshopFeedCarry"], self.warehouse[m["cfg"]["in"]])
                self.warehouse[m["cfg"]["in"]] -= n
                u["carry"] = m["cfg"]["in"]; u["amt"] = n; u["task"] = "feed"; u["target"] = m
                u["busy"] = 1.0 + (self.dist("hut_workshop", "warehouse") + self.dist("warehouse", "m_" + m["cfg"]["key"])) / spd
                return
        u["busy"] = 2.0

    # ------------------------------------------------------------------ player AI
    def travel(self, to, cat="walk"):
        return {"type": "travel", "to": to, "cat": cat}

    def act(self, dur, fn, cat):
        return {"type": "act", "dur": dur, "fn": fn, "cat": cat}

    def decide(self):
        P = self.c["player"]
        hold = P["dropHold"]
        ups = self.available_upgrades()
        # 1. buy upgrades (cheapest first)
        if ups:
            cheapest = min(ups, key=lambda u: u[1])
            if self.gold >= cheapest[1]:
                return [self.travel(cheapest[2]), self.act(P["padHold"], lambda u=cheapest: self._buy(u), "buy")]
            if self.gold + self.pending_cash >= cheapest[1] and self.pending_cash > 0:
                return [self.travel("cashier"), self.act(0.3, self._collect_cash, "cashier")]
        # talents
        tl = [(t, t["costs"][self.talents[t["key"]]]) for t in self.c["talents"] if self.talents[t["key"]] < len(t["costs"])]
        if tl:
            t, cost = min(tl, key=lambda x: x[1])
            if self.diamonds >= cost:
                return [self.travel("talent"), self.act(P["padHold"], lambda t=t, cost=cost: self._buy_talent(t, cost), "buy")]
        # 2. checkout if no cashier helper
        if self.queue and self.helpers["cashier"]["count"] == 0:
            return [self.travel("cashier"), {"type": "cashier", "max": 20, "cat": "cashier"}]
        # 3. truck
        T = self.c["truck"]
        if (self.truck["state"] == "ready" and self.truck["today"] < T["dailyCap"] and self.truck["stay"] > 12
                and self.wh_total() >= T["minWarehouseItems"]):
            return [self.travel("warehouse"), self.act(0.5, self._take_wh_for_truck, "truck"), self.travel("truck"),
                    self.act(0.5, self._sell_truck, "truck")]
        # 4. critical trough
        hungry_crit = [p for p in self.pens.values() if p["unlocked"] and p["trough"] < p["cfg"]["meal"] * 2]
        if hungry_crit and (self.bin >= 4 or self.ready_total() >= 3):
            return self._plan_mow_feed()
        # 5. deposit raw into machines
        for k, m in self.machines.items():
            raw = m["cfg"]["in"]; cap = m["cfg"]["hopper"][m["level"] - 1]
            if m["unlocked"] and self.bag[raw] >= 2 and m["hopper"] < cap - 1:
                return [self.travel("m_" + k), self.act(hold + 0.3, lambda m=m: self._machine_visit(m), "machine")]
        # 6. stock shelves
        sellable = sum(v for k, v in self.bag.items())
        if sellable > 0 and self.shelf_total() < self.shelf_cap_total():
            return [self.travel("shop"), self.act(0.8, self._stock, "stock")]
        # 7. collect machine outputs
        if self.bag_count() < self.cargo_cap():
            for k, m in self.machines.items():
                if m["unlocked"] and m["out"] >= 2:
                    return [self.travel("m_" + k), self.act(0.4, lambda m=m: self._machine_visit(m), "machine")]
        # 8. collect pens
        if self.bag_count() < self.cargo_cap():
            for k, pen in self.pens.items():
                if not pen["unlocked"]:
                    continue
                n = pen["eggs"] if k == "chicken" else sum(1 for a in pen["animals"] if a["state"] in ("ready",))
                sick = any(a["state"] == "sick" for a in pen["animals"])
                if (k == "chicken" and n >= 3) or (k != "chicken" and n >= 1) or sick:
                    return [self.travel("pen_" + k), self.act(1.2, lambda pen=pen: self._collect_pen(pen), "collect")]
        # 9. bag full & nothing to do -> warehouse
        if self.bag_count() >= self.cargo_cap() and self.shelf_total() >= self.shelf_cap_total():
            return [self.travel("warehouse"), self.act(1.15, self._deposit_wh, "warehouse")]
        # 10. troughs low
        low = [p for p in self.pens.values() if p["unlocked"] and p["trough"] < p["cfg"]["troughCaps"][p["troughLv"]] * 0.5]
        if low and (self.bin >= 4 or self.ready_total() >= 5):
            return self._plan_mow_feed()
        # 11. shout when shelves stocked
        if self.is_active() and self.hour() < 19.5 and self.shelf_total() >= 4 and len(self.customers) < 6:
            return [self.travel("street"), {"type": "shout", "dur": P["shoutSessionSec"], "cat": "shout"}]
        # 12. bale surplus grass / pick hay
        bcap = self.c["baler"]["hopper"][self.baler["level"] - 1]
        if self.baler["out"] >= 3 and self.bag_count() < self.cargo_cap():
            return [self.travel("baler"), self.act(0.4, self._collect_hay, "collect")]
        if self.baler["hopper"] < bcap * 0.6 and self.ready_total() >= 10:
            return self._plan_mow_feed(to_baler=True)
        return [self.act(1.5, lambda: None, "idle")]

    def _plan_mow_feed(self, to_baler=False):
        steps = []
        if self.bin < self.bin_cap() * 0.6:
            plot = self.best_plot()
            if plot and plot["ready"] >= 1:
                steps += [self.travel("plot%d" % plot["id"]), {"type": "mow", "plot": plot, "max": 25, "cat": "mow"}]
        steps.append({"type": "feedall", "to_baler": to_baler, "cat": "feed"})
        return steps

    def _buy(self, up):
        kind, cost, node, fn = up
        if self.gold < cost:
            return
        # still valid?
        self.gold -= cost; self.daily["spent"] += cost; self.spentTotal += cost
        fn()
        key = kind if not kind.startswith(("hire_", "hspd_", "mower_")) else kind
        if kind in ("penUnlock", "machine", "plot", "grass") or kind.startswith("hire_"):
            tag = f"{kind}@{node}" if kind in ("penUnlock", "machine", "plot") else (f"grassLv{self.grassLv}" if kind == "grass" else kind)
            if tag not in self.milestones:
                self.milestones[tag] = round(self.day + self.t / self.dayLen, 2)

    def _buy_talent(self, t, cost):
        if self.diamonds >= cost:
            self.diamonds -= cost; self.talents[t["key"]] += 1

    def _collect_cash(self):
        self.gold += self.pending_cash; self.pending_cash = 0.0

    def _machine_visit(self, m):
        raw = m["cfg"]["in"]; cap = m["cfg"]["hopper"][m["level"] - 1]
        put = min(self.bag[raw] - self.bag[raw] % 2, cap - m["hopper"])
        if put > 0:
            self.bag[raw] -= put; m["hopper"] += put
        take = min(m["out"], self.cargo_cap() - self.bag_count())
        if take > 0:
            m["out"] -= take; self.bag[m["cfg"]["out"]] += take

    def _stock(self):
        order = ["cheese", "sweater", "cake", "milk", "wool", "hayBale", "egg"]
        for k in order:
            # raw goods with an unlocked machine stay in bag for processing unless overflow
            while self.bag[k] > 0 and self.shelf_total() < self.shelf_cap_total():
                self.bag[k] -= 1; self.shelf[k] += 1
        if self.pending_cash > 0 and False:
            pass

    def _collect_pen(self, pen):
        k = pen["cfg"]["key"]
        for a in pen["animals"]:
            if a["state"] == "sick":
                a["state"] = "hungry"
        space = self.cargo_cap() - self.bag_count()
        prod = pen["cfg"]["prod"]
        if k == "chicken":
            n = min(space, pen["eggs"]); pen["eggs"] -= n; self.bag[prod] += n
        else:
            for a in pen["animals"]:
                if a["state"] == "ready" and space >= 1:
                    n = min(space, pen["qty"]); self.bag[prod] += n; space -= n; a["state"] = "hungry"

    def _collect_hay(self):
        n = min(self.baler["out"], self.cargo_cap() - self.bag_count())
        self.baler["out"] -= n; self.bag["hayBale"] += n

    def _deposit_wh(self):
        for k in self.bag:
            put = min(self.bag[k], self.wh_cap() - self.wh_total())
            self.bag[k] -= put; self.warehouse[k] += put

    def _take_wh_for_truck(self):
        space = self.cargo_cap() - self.bag_count()
        for k in sorted(self.warehouse, key=lambda k: -self.c["products"][k]):
            n = min(space, self.warehouse[k]); self.warehouse[k] -= n; self.bag[k] += n; space -= n

    def _sell_truck(self):
        if self.truck["state"] != "ready":
            return
        T = self.c["truck"]
        V = sum(self.bag[k] * self.price(k) for k in self.bag)
        if V <= 0:
            return
        gems = min(T["gemCap"], max(1, round(T["gemCoef"] * V ** T["gemExp"])))
        for k in self.bag:
            self.bag[k] = 0
        self.diamonds += gems; self.daily["gems"] += gems; self.daily["trucks"] += 1
        self.truck["today"] += 1; self.truck["state"] = "away"; self.truck["cd"] = T["cd"]

    def _feed_all_steps(self, to_baler):
        """expand feedall into concrete travel/act steps based on current bin."""
        steps = []
        pens = [p for p in self.pens.values() if p["unlocked"]]
        pens.sort(key=lambda p: p["trough"] / p["cfg"]["troughCaps"][p["troughLv"]])
        if not to_baler:
            for p in pens:
                cap = p["cfg"]["troughCaps"][p["troughLv"]]
                if p["trough"] < cap * 0.9:
                    steps += [self.travel("trough_" + p["cfg"]["key"]),
                              self.act(0.3, lambda p=p: self._feed(p), "feed")]
        steps += [self.travel("baler"), self.act(self.c["player"]["dropHold"] + 0.2, self._to_baler, "feed")]
        return steps

    def _feed(self, p):
        cap = p["cfg"]["troughCaps"][p["troughLv"]]
        give = min(self.bin, cap - p["trough"]); p["trough"] += give; self.bin -= give

    def _to_baler(self):
        bcap = self.c["baler"]["hopper"][self.baler["level"] - 1]
        give = min(self.bin, bcap - self.baler["hopper"]); self.baler["hopper"] += give; self.bin -= give
        n = min(self.baler["out"], self.cargo_cap() - self.bag_count())
        self.baler["out"] -= n; self.bag["hayBale"] += n

    def step_player(self, dt):
        P = self.c["player"]
        while dt > 1e-9:
            if self.cur is None:
                if not self.steps:
                    self.steps.extend(self.decide())
                self.cur = self.steps.popleft()
                ty = self.cur["type"]
                if ty == "travel":
                    self.curLeft = self.dist(self.pos, self.cur["to"]) / self.pspeed() if self.pos != self.cur["to"] else 0.0
                elif ty == "act":
                    self.curLeft = self.cur["dur"]
                elif ty == "shout":
                    self.curLeft = self.cur["dur"]
                elif ty == "cashier":
                    self.curLeft = self.cur["max"]
                    self._collect_cash()
                elif ty == "mow":
                    self.curLeft = self.cur["max"]
                elif ty == "feedall":
                    self.steps.extendleft(reversed(self._feed_all_steps(self.cur["to_baler"])))
                    self.cur = None
                    continue
            cat = self.cur["cat"]
            use = min(dt, self.curLeft)
            pt = self.daily["ptime"]; pt[cat] = pt.get(cat, 0.0) + use
            ty = self.cur["type"]
            done = False
            if ty == "mow":
                plot = self.cur["plot"]
                M = self.c["player"]
                r = self.radius()
                v = M["mowSpeed"] * (1 + self.talents["speed"] * 0.1)
                k = self.kill_ticks(self.mower["atk"])
                circle = math.pi * r * r / M["tuftArea"]
                kill_rate = circle / (k * M["mowTick"])
                frac = plot["ready"] / self.c["grass"]["tuftsPerPlot"]
                sweep = 2 * r * v / M["tuftArea"] * frac
                rate = min(kill_rate, sweep) * M["mowEfficiency"]
                y = self.tuft_yield()
                need = (self.bin_cap() - self.bin) / y
                got = self.harvest(plot, min(need, rate * use))
                self.bin += got * y; self.daily["grassMowed"] += got * y
                if self.bin >= self.bin_cap() - 1e-6 or plot["ready"] < 0.5:
                    done = True
            elif ty == "shout":
                if self.is_active():
                    self.shout_acc = getattr(self, "shout_acc", 0.0) + use * P["shoutCustomersPerSec"]
                    while self.shout_acc >= 1:
                        self.shout_acc -= 1; self.spawn_customer()
            elif ty == "cashier":
                self._collect_cash()
                if not self.queue:
                    done = True
            self.curLeft -= use
            dt -= use
            if self.curLeft <= 1e-9 or done:
                if ty == "travel":
                    self.pos = self.cur["to"]
                elif ty == "act":
                    res = self.cur["fn"]()
                    if isinstance(res, list):
                        self.steps.extendleft(reversed(res))
                elif ty == "cashier":
                    self._collect_cash()
                self.cur = None

    # ------------------------------------------------------------------ main loop
    def end_of_day_settle(self):
        w = self.wages()
        take = min(self.gold, w); self.gold -= take
        rest = w - take; self.pending_cash = max(0.0, self.pending_cash - rest)
        d = self.daily
        rec = {
            "day": self.day, "revenue": round(d["revenue"]), "wages": w, "net": round(d["revenue"] - w),
            "netPerMin": round((d["revenue"] - w) / (self.dayLen / 60), 1),
            "completion": round(self.completion(), 1), "grassLv": self.grassLv,
            "gold": round(self.gold + self.pending_cash), "spentCum": round(self.spentTotal),
            "gemsDay": d["gems"], "gemsCum": self.diamonds + self._talent_spent(), "trucks": d["trucks"],
            "talentLv": sum(self.talents.values()),
            "customers": d["customers"], "lostAngry": d["lostAngry"], "stolen": d["thiefStolen"],
            "animals": sum(len(p["animals"]) for p in self.pens.values() if p["unlocked"]),
            "helpers": sum(g["count"] for g in self.helpers.values()),
            "supply": round(self.supply_per_min()), "demand": round(self.demand_per_min()),
            "grassMowed": round(d["grassMowed"]), "grassHelper": round(d["grassHelper"]), "grassEaten": round(d["grassEaten"]),
            "hayMade": d["hayMade"],
            "starvePct": self._pct(d["starveT"], d["animalT"]), "readyWaitPct": self._pct(d["readyWaitT"], d["animalT"]),
            "eggBlockPct": self._pct(d["eggBlockT"], d["animalT"]), "sickPct": self._pct(d["sickT"], d["animalT"]),
            "machIdlePct": self._pct(d["machIdleT"], d["machT"]), "machBlockPct": self._pct(d["machBlockT"], d["machT"]),
            "avgQueue": round(d["queueSum"] / d["activeT"], 2) if d["activeT"] else 0,
            "ptime": {k: round(v / self.dayLen * 100, 1) for k, v in sorted(d["ptime"].items())},
            "mower": dict(self.mower),
        }
        self.days.append(rec)
        self.daily = self._new_daily()

    def _talent_spent(self):
        s = 0
        for t in self.c["talents"]:
            s += sum(t["costs"][: self.talents[t["key"]]])
        return s

    @staticmethod
    def _pct(a, b):
        return round(a / b * 100, 1) if b else 0.0

    def supply_per_min(self):
        """白天成熟草产出潜力（草/分）：已解锁地块全部按时收割的理论上限。"""
        n = sum(self.c["grass"]["tuftsPerPlot"] for p in self.plots if p["unlocked"])
        period = self.regrow() * self.c["grass"]["matureThreshold"] / (1 + self.talents["grass"] * 0.15)
        return n * self.tuft_yield() / period * 60

    def demand_per_min(self):
        s = 0.0
        for p in self.pens.values():
            if p["unlocked"]:
                pc = p["cfg"]
                meal = pc["meal"] * (p["qty"] if self.c["animal"]["mealScalesWithQty"] else 1)
                s += len(p["animals"]) * meal / (pc["cd"] + self.c["animal"]["eatOverhead"]) * 60
        return s

    def run(self, days):
        dt = self.dt
        while self.day <= days:
            self.update_world(dt)
            self.step_player(dt)
            self.t += dt; self.abs_t += dt
            if self.t >= self.dayPart and not self.settled:
                self.end_of_day_settle(); self.settled = True
            if self.t >= self.dayLen:
                self.t -= self.dayLen; self.day += 1; self.settled = False; self.truck["today"] = 0
        return self


def aggregate(runs):
    """average per-day numeric fields across seeds."""
    days = len(runs[0].days)
    out = []
    for i in range(days):
        recs = [r.days[i] for r in runs]
        agg = {}
        for k, v in recs[0].items():
            if isinstance(v, (int, float)):
                agg[k] = round(statistics.mean(r[k] for r in recs), 1)
            elif k == "ptime":
                keys = set().union(*(r["ptime"].keys() for r in recs))
                agg[k] = {kk: round(statistics.mean(r["ptime"].get(kk, 0) for r in recs), 1) for kk in sorted(keys)}
        out.append(agg)
    return out


def first_day(runs, field, thr):
    res = []
    for r in runs:
        d = next((x["day"] for x in r.days if x[field] >= thr), None)
        res.append(d)
    ok = [x for x in res if x is not None]
    return (round(statistics.mean(ok), 1) if ok else None, len(ok), len(res))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--config", default=os.path.join(HERE, "economy_v9_draft.json"))
    ap.add_argument("--mode", default=None)
    ap.add_argument("--days", type=int, default=None)
    ap.add_argument("--seeds", type=int, default=None)
    ap.add_argument("--out", default=os.path.join(HERE, "out"))
    ap.add_argument("--tag", default="sim_result")
    ap.add_argument("--set", action="append", default=[], help="override, e.g. truck.gemCoef=0.25")
    ap.add_argument("--wage-mult", type=float, default=None)
    ap.add_argument("--regrow-mult", type=float, default=None)
    ap.add_argument("--price-mult", type=float, default=None)
    ap.add_argument("--quiet", action="store_true")
    a = ap.parse_args()
    cfg = json.load(open(a.config, encoding="utf-8"))
    for s in a.set:
        path, val = s.split("=", 1)
        node = cfg
        keys = path.split(".")
        for k in keys[:-1]:
            node = node[k]
        node[keys[-1]] = json.loads(val)
    if a.wage_mult:
        for r in cfg["helpers"]["roles"].values():
            r["wage"] = round(r["wage"] * a.wage_mult)
    if a.regrow_mult:
        for m in cfg["grassModes"].values():
            m["regrow"] = [round(x * a.regrow_mult, 1) for x in m["regrow"]]
    if a.price_mult:
        for k in cfg["products"]:
            cfg["products"][k] = round(cfg["products"][k] * a.price_mult, 1)
    days = a.days or cfg["sim"]["days"]
    seeds = a.seeds or cfg["sim"]["seeds"]
    modes = [a.mode] if a.mode else list(cfg["grassModes"].keys())
    os.makedirs(a.out, exist_ok=True)
    result = {}
    for mk in modes:
        runs = [Sim(cfg, mk, s).run(days) for s in range(seeds)]
        agg = aggregate(runs)
        ms = {}
        for r in runs:
            for k, v in r.milestones.items():
                ms.setdefault(k, []).append(v)
        result[mk] = {
            "days": agg,
            "reach50": first_day(runs, "completion", 50),
            "reach75": first_day(runs, "completion", 75),
            "reach100": first_day(runs, "completion", 99.9),
            "milestones": {k: (round(statistics.mean(v), 2), len(v)) for k, v in sorted(ms.items(), key=lambda kv: statistics.mean(kv[1]))},
            "perSeedDay75": [next((x for x in r.days if x["completion"] >= 75), None) for r in runs],
        }
        print(f"\n=== {mk} ({seeds} seeds, {days} days) {' '.join(a.set)} wage×{a.wage_mult or 1} regrow×{a.regrow_mult or 1} ===")
        print("day   rev  wage wage%    net net/min comp% gLv  spent gems sup/dem  starve readyW eggBlk sick machIdle cust lost stol helpers")
        for d in agg:
            wp = d['wages'] / d['revenue'] * 100 if d['revenue'] else 0
            print(f"{int(d['day']):>3} {d['revenue']:>6.0f} {d['wages']:>5.0f} {wp:>4.1f} {d['net']:>6.0f} {d['netPerMin']:>7.0f} {d['completion']:>5.1f} {d['grassLv']:>3.1f}"
                  f" {d['spentCum']:>6.0f} {d['gemsCum']:>4.0f} {d['supply']:>4.0f}/{d['demand']:<4.0f} {d['starvePct']:>6.1f} {d['readyWaitPct']:>6.1f}"
                  f" {d['eggBlockPct']:>6.1f} {d['sickPct']:>4.1f} {d['machIdlePct']:>8.1f} {d['customers']:>4.0f} {d['lostAngry']:>4.1f} {d['stolen']:>4.1f} {d['helpers']:>5.1f}")
            if not a.quiet:
                print("      ptime:", d['ptime'])
        print("reach50/75/100 (meanDay, n_reached, n):", result[mk]["reach50"], result[mk]["reach75"], result[mk]["reach100"])
        print("per-seed day75:", [x["day"] if x else None for x in result[mk]["perSeedDay75"]])
        if not a.quiet:
            print("milestones:", result[mk]["milestones"])
    json.dump(result, open(os.path.join(a.out, a.tag + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
