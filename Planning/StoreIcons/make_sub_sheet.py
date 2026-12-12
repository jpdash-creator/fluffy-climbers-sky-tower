import csv
from pathlib import Path
P = "com.jdlabs.fluffyclimbers.sub."
rows = [["Product ID","Name","Description","Benefit 1","Benefit 2","Benefit 3","Benefit 4","Icon file","Base plan ID","Type","Billing period","Grace period","Account hold","USD"],
 [P+"weekly","Weekly Starter","100 gems now, then gems and coins every day for 7 days.","100 gems right away","15 gems + 600 coins daily","Daily rewards for 7 days","Free power-up on day 4","weekly.png","weekly-autorenew","Auto-renewing","Weekly","3 days","30 days","1.99"],
 [P+"weekly_p","Weekly Plus","250 gems now, daily gems and coins for 7 days, and an Iron chest.","250 gems right away","20 gems + 1,000 coins daily","Free power-up every 2nd day","Iron chest on day 1","weekly_plus.png","weekly-plus-autorenew","Auto-renewing","Weekly","3 days","30 days","4.99"],
 [P+"monthly","Monthly Standard","200 gems now, then gems and coins every day for 30 days.","200 gems right away","15 gems + 600 coins daily","Daily rewards for 30 days","Free power-up every 5th day","monthly.png","monthly-autorenew","Auto-renewing","Monthly","7 days","30 days","6.99"],
 [P+"monthly_p","Monthly Premium","300 gems now, daily gems and coins for 30 days, and Gold chests.","300 gems right away","20 gems + 1,000 coins daily","Free power-up every 5th day","Gold chest on days 1 and 16","monthly_premium.png","monthly-premium-autorenew","Auto-renewing","Monthly","7 days","30 days","14.99"]]
with open(Path(__file__).resolve().parent / "subscriptions.csv", "w", newline="", encoding="utf-8-sig") as f:
    csv.writer(f).writerows(rows)
for r in rows[1:]:
    print(r[1], len(r[2]), [len(b) for b in r[3:7]])
