#!/usr/bin/env python3
"""Turn the stress CSV (tools/phone-stress.sh) into a markdown table. Usage: stress_report.py stress.csv > stress.md"""
import csv
import sys

rows = list(csv.DictReader(open(sys.argv[1])))
print("| height | lights | enemies | load | frames | avg ms | p50 | p95 | p99 | worst ms | >16.7 | >20 | >33 | draw CPU avg/worst ms | tick CPU avg/worst ms | battery C (before-after, max) | thermal (before-after, max) | verdict |")
print("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|")
for r in rows:
    if not r["frames"] or r["frames"] == "0":
        print(f"| {r['height']} | {r['lights']} | {r['enemies']} | {r['load']} | no summary |" + " |" * 13); continue
    avg, p95 = float(r["avg_ms"]), float(r["p95_ms"])
    # 60 fps holds when the average stays at the 16.7 ms refresh interval and the 95th percentile is no more than one missed frame
    verdict = "holds 60" if avg <= 17.2 and p95 <= 18.5 and int(r["over33"]) <= 2 else ("marginal" if avg <= 17.5 else "misses")
    print(f"| {r['height']} | {r['lights']} | {r['enemies']} | {r['load']} | {r['frames']} | {avg:.2f} | {float(r['p50_ms']):.1f} | {p95:.1f} | {float(r['p99_ms']):.1f} | {float(r['worst_ms']):.1f} | {r['over16_7']} | {r['over20']} | {r['over33']} | {r['drawcpu_avg']}/{r['drawcpu_worst']} | {r['tick_avg']}/{r['tick_worst']} | {r['batt_before']}-{r['batt_after']}, max {r['batt_max']} | {r['thermal_before']}-{r['thermal_after']}, max {r['thermal_max']} | {verdict} |")
