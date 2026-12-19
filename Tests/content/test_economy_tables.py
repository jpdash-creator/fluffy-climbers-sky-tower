"""Run from the repo root:  python -m unittest discover -s Tests/content -v

ECO-2: the economy tables the game reads at run time are Content/economy/*.json. This checks that they validate, that the Resources copies are identical, and that the tables that exist a second
time in the store product list (Assets/_Game/Services/Payments/ProductCatalog.cs: gem packs, subscription plans) carry the same numbers."""
import json
import os
import re
import sys
import unittest

TOOLS = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Tools", "content_cli"))
sys.path.insert(0, TOOLS)
import content  # noqa: E402
import sync_economy  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def economy(name):
    with open(os.path.join(ROOT, "Content", "economy", name + ".json"), encoding="utf-8") as f:
        return json.load(f)


def product_catalog_source():
    with open(os.path.join(ROOT, "Assets", "_Game", "Services", "Payments", "ProductCatalog.cs"), encoding="utf-8") as f:
        return f.read()


class EconomyTables(unittest.TestCase):
    def test_every_economy_table_validates(self):
        errors = []
        content.validate_economy_tables(errors)
        self.assertEqual([], errors)

    def test_resources_copies_are_identical(self):
        self.assertEqual([], sync_economy.problems())

    def test_gem_packs_match_the_store_products(self):
        src = product_catalog_source()
        rows = re.findall(r"new GemPackPrice\(\w+, (\d+), ([\d.]+), ([\d.]+)\)", src)
        self.assertEqual(9, len(rows))
        packs = economy("gem_packs")
        self.assertEqual([(int(g), float(u), float(p)) for g, u, p in rows], [(x["gems"], x["usdList"], x["usdPromo"]) for x in packs])

    def test_subscription_plans_match_the_store_products(self):
        src = product_catalog_source()
        ids = {"SubWeekly": "weekly", "SubWeeklyPlus": "weekly_plus", "SubMonthly": "monthly", "SubMonthlyPremium": "monthly_premium"}
        rows = re.findall(r'new ProductDef\((Sub\w+), ProductKind\.Subscription, "([^"]+)", ([\d.]+), [\d.]+, (\d+), \d+, (\d+),', src)
        self.assertEqual(4, len(rows))
        store = {ids[c]: (name, float(usd), int(gems), int(days)) for c, name, usd, gems, days in rows}
        for plan in economy("subscriptions"):
            self.assertEqual(store[plan["id"]], (plan["name"], plan["priceUsd"], plan["instantGems"], plan["days"]), plan["id"])

    def test_pinned_owner_numbers(self):
        """The numbers of the economy docs (27, 22, 26): a change in a file must be an owner decision, so it fails here first."""
        prices = {t["rarity"]: (t["coins"], t["gems"]) for t in economy("hero_prices")["tiers"]}
        self.assertEqual({"Common": (20000, 400), "Uncommon": (60000, 1200), "Rare": (180000, 3600), "Epic": (400000, 10000), "Legendary": (1000000, 25000)}, prices)
        chests = {c["kind"]: c for c in economy("chests")["chests"]}
        self.assertEqual((400, 4000, 2000, 3000, 1), tuple(chests["iron"][k] for k in ("price", "priceTen", "minCoins", "maxCoins", "powerUps")))
        self.assertEqual((1500, 15000, 7500, 10500, 3), tuple(chests["gold"][k] for k in ("price", "priceTen", "minCoins", "maxCoins", "powerUps")))
        self.assertEqual([("Common", 50), ("Uncommon", 30), ("Rare", 20)], [(t["rarity"], t["weight"]) for t in chests["iron"]["tiers"]])
        self.assertEqual([("Rare", 60), ("Epic", 30), ("Legendary", 10)], [(t["rarity"], t["weight"]) for t in chests["gold"]["tiers"]])
        self.assertEqual([("Common", 50), ("Uncommon", 40), ("Rare", 10)], [(t["rarity"], t["weight"]) for t in economy("bundle_cards")["tiers"]])


if __name__ == "__main__":
    unittest.main()
