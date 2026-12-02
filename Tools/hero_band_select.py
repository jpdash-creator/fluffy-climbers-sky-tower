#!/usr/bin/env python3
"""Row selection of the hero rules (owner 2026-11-28, docs/44 section 13): table rows and the roll pool of the five active lines from the MEASURED FI table.

Input   Tests/Simulation/hero_gen/fi_cells.csv  (HeroFiCellsTests, HERO_FI=1): key "launchTenths/speed/control/wall" -> safe-jump share per level. FI = key / anchor (Momo Common) per level.
Rules   the ranges of HeroIndex (one band per stat); the mean FI over every level must be inside 0.95..1.05 for every upper tier AT HOME and WITH THE REGION PENALTY (HeroRegionPenalty), level 15 of
        Region 1 within 0.02 more, no level more than 0.10 outside. The Commons are fixed rows: FI 1.00 +- 0.005.
Pool    EVERY combination of launch x control x wall in the ranges that passes the gate is in the pool (the table row first), so each copy rolls its own numbers from a large pool.
Modes   --keys      print every key (home and penalised) that has to be measured (feed it to HERO_FI_KEYS)
        --select    write heroes_new.csv / variants_new.csv from the table; exit 1 when a key is not measured, a Common fails, a table row fails or a tier has no passing row
        --apply     --select, then replace the active rows of heroes.csv and all of variants.csv (nothing is written when anything fails: no old row can survive silently)
Then run Tools/hero_table_gen.py.
"""
import argparse
import csv
import os
import sys

NL = chr(10)
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GEN = os.path.join(ROOT, "Tests", "Simulation", "hero_gen")
CELLS = os.path.join(GEN, "fi_cells.csv")
LINES = ["momo", "forestgirl", "beachotter", "candygirl", "monk"]
SUFFIX = ["", "_u", "_r", "_e", "_l"]

# the five Common rows (fixed): launch tenths, speed, control, wall hundredths
COMMONS = {"momo": (192, 9, 29, 77), "forestgirl": (192, 9, 28, 75), "beachotter": (192, 9, 28, 78), "candygirl": (192, 9, 28, 79), "monk": (192, 9, 28, 76)}
ANCHOR = COMMONS["momo"]

# the ranges of HeroIndex (index = tier, entry 0 unused)
LAUNCH = [None, (202, 211), (217, 221), (222, 230), (230, 230)]   # Legendary 23.0 since owner Final Bugs 4
SPEED = [None, 10, 10, 11, 11]
CONTROL = [None, (30, 30), (31, 31), (33, 33), (34, 35)]
MOMO_CONTROL = [None, (30, 30), (31, 31), (33, 33), (35, 36)]
WALL_PCT = [None, (5, 10), (10, 15), (15, 20), (20, 25)]
PENALTY = [0, 7, 5, 10, 10]    # HeroRegionPenalty.PointsByRarity

WIN_COMMON = (0.995, 1.005)
WIN = (0.95, 1.05)                  # away from home: every upper tier
WIN_LEGENDARY_HOME = (0.95, 1.05)   # HeroIndex.FiWindowMax: the same as every upper tier
L15_EXTRA = 0.025   # HeroIndex.Level15Extra (owner 2026-12-02: was 0.02)
LEVEL_OUT = 0.10

# Momo's table rows are the owner's example (2026-11-28); the other lines take the same launch and control with their own wall at the same percent
TABLE = {1: (211, 10, 30), 2: (219, 10, 31), 3: (226, 11, 33), 4: (230, 11, None)}
TABLE_WALL_PCT = {1: 8, 2: 14, 3: 18, 4: 22}
MOMO_WALL = {1: 83, 2: 88, 3: 91, 4: 94}


def home_window(tier):
    return WIN_LEGENDARY_HOME if tier == 4 else WIN


def band_value(common, pct):
    return (common * (100 + pct) + 50) // 100


def reduce_stat(stat, common, tier):
    cut = (common * PENALTY[tier] + 50) // 100
    return max(stat - cut, min(stat, common))


def away(row, line, tier):
    return tuple(reduce_stat(s, c, tier) for s, c in zip(row, COMMONS[line]))


def key_of(row):
    return "%d/%d/%d/%d" % row


def control_range(line, tier):
    return (MOMO_CONTROL if line == "momo" else CONTROL)[tier]


def grid(line, tier):
    wall = COMMONS[line][3]
    lo, hi = control_range(line, tier)
    for l in range(LAUNCH[tier][0], LAUNCH[tier][1] + 1):
        for c in range(lo, hi + 1):
            for w in range(band_value(wall, WALL_PCT[tier][0]), band_value(wall, WALL_PCT[tier][1]) + 1):
                yield (l, SPEED[tier], c, w)


def table_row(line, tier):
    l, s, c = TABLE[tier]
    if c is None:
        c = control_range(line, tier)[0]
    w = MOMO_WALL[tier] if line == "momo" else band_value(COMMONS[line][3], TABLE_WALL_PCT[tier])
    return (l, s, c, w)


def all_keys():
    keys = {key_of(v) for v in COMMONS.values()}
    for line in LINES:
        for tier in range(1, 5):
            for row in grid(line, tier):
                keys.add(key_of(row))
                keys.add(key_of(away(row, line, tier)))
    return sorted(keys)


class Table:
    def __init__(self, path):
        lines = open(path, encoding="utf-8").read().split(NL)
        self.levels = lines[1].strip().split(",")[1:]
        self.cells = {}
        for ln in lines[2:]:
            if ln.strip():
                f = ln.strip("\r").split(",")
                self.cells[f[0]] = [float(x) if x else float("nan") for x in f[1:]]
        self.l15 = self.levels.index("lvl_001_15")

    def full(self, key):
        v = self.cells.get(key)
        return v is not None and all(x == x for x in v)

    def stats(self, key):
        """mean FI, FI of level 15, lowest level FI, highest level FI."""
        a = self.cells[key_of(ANCHOR)]
        f = [v / m for v, m in zip(self.cells[key], a)]
        return sum(f) / len(f), f[self.l15], min(f), max(f)

    def why(self, key, win):
        mean, f15, lo, hi = self.stats(key)
        if not (win[0] <= mean <= win[1]):
            return "mean %.4f" % mean
        if not (win[0] - L15_EXTRA <= f15 <= win[1] + L15_EXTRA):
            return "level 15 %.3f" % f15
        if lo < win[0] - LEVEL_OUT or hi > win[1] + LEVEL_OUT:
            return "level range %.3f..%.3f" % (lo, hi)
        return None


def record(tab, row, win):
    mean, f15, lo, hi = tab.stats(key_of(row))
    dev = max(0.0, win[0] - lo, hi - win[1])
    return "%.3f" % f15, "%.3f" % mean, "%.3f" % dev


def select(tab):
    missing = [k for k in all_keys() if not tab.full(k)]
    if missing:
        sys.exit("%d keys are not measured on every level (first: %s): run HERO_FI with --keys" % (len(missing), ", ".join(missing[:5])))
    fails = []
    heroes = [("id", "line", "tier", "launchTenths", "speed", "control", "wall", "fi15", "mean75", "maxdev", "attempts", "status", "away")]
    variants = [("id", "variant", "launchTenths", "speed", "control", "wall", "fi15", "mean75", "maxdev", "attempt", "away")]
    for line in LINES:
        com = COMMONS[line]
        win = (1.0, 1.0) if line == "momo" else WIN_COMMON
        why = None if line == "momo" else tab.why(key_of(com), WIN_COMMON)
        if why:
            fails.append("Common %s %s: %s" % (line, key_of(com), why))
        f15, mean, dev = record(tab, com, (1.0, 1.0))
        heroes.append((line, line, 0) + com + (f15, mean, dev, 1, "OK", mean))
        for tier in range(1, 5):
            hid = line + SUFFIX[tier]
            passing, rejected = [], []
            for row in grid(line, tier):
                home_why = tab.why(key_of(row), home_window(tier))
                away_why = tab.why(key_of(away(row, line, tier)), WIN)
                if home_why or away_why:
                    rejected.append((row, "home " + home_why if home_why else "away " + away_why))
                else:
                    passing.append(row)
            print("%-14s pool %3d of %3d%s" % (hid, len(passing), len(passing) + len(rejected),
                                              "" if not rejected else "  rejected: " + "; ".join("%s %s" % (key_of(r), w) for r, w in rejected[:3]) + (" ..." if len(rejected) > 3 else "")))
            first = table_row(line, tier)
            if first not in passing:
                reason = dict(rejected).get(first, "not in the ranges")
                fails.append("table row %s %s: %s" % (hid, key_of(first), reason))
                continue
            f15, mean, dev = record(tab, first, home_window(tier))
            heroes.append((hid, line, tier) + first + (f15, mean, dev, 1, "OK", record(tab, away(first, line, tier), WIN)[1]))
            for n, row in enumerate([r for r in passing if r != first], 1):
                f15, mean, dev = record(tab, row, home_window(tier))
                variants.append((hid, n) + row + (f15, mean, dev, 1, record(tab, away(row, line, tier), WIN)[1]))
    if fails:
        sys.exit("NOT applied:" + NL + NL.join(fails))
    return heroes, variants


def write(path, rows):
    with open(path, "w", newline="") as f:
        csv.writer(f, lineterminator=NL).writerows(rows)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--keys", action="store_true")
    ap.add_argument("--select", action="store_true")
    ap.add_argument("--apply", action="store_true")
    ap.add_argument("--csv", default=CELLS)
    a = ap.parse_args()
    if a.keys:
        print(NL.join(all_keys()))
        return
    if not (a.select or a.apply):
        ap.error("choose --keys, --select or --apply")
    heroes, variants = select(Table(a.csv))
    write(os.path.join(GEN, "heroes_new.csv"), heroes)
    write(os.path.join(GEN, "variants_new.csv"), variants)
    if a.apply:
        old = list(csv.DictReader(open(os.path.join(GEN, "heroes.csv"))))
        cols = list(heroes[0])
        keep = [[r.get(c) or "" for c in cols] for r in old if r["line"] not in LINES]   # inactive lines: data only
        write(os.path.join(GEN, "heroes.csv"), heroes + keep)
        write(os.path.join(GEN, "variants.csv"), variants)
        os.remove(os.path.join(GEN, "heroes_new.csv"))
        os.remove(os.path.join(GEN, "variants_new.csv"))
        print("applied: %d active rows, %d variants, %d inactive rows kept" % (len(heroes) - 1, len(variants) - 1, len(keep)))


if __name__ == "__main__":
    main()
