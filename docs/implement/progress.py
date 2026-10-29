#!/usr/bin/env python3
"""依 tasks.json、Edit Mode 測試結果與產出檔，算出每個任務的狀態並產生 progress.md。

用法（在專案根執行）：
    python3 docs/implement/progress.py [--results 測試結果.xml]

狀態不手寫，只由這支腳本算。tasks.json 有交叉引用錯誤時，結束碼為 1。
"""
import argparse
import json
import re
import sys
import xml.etree.ElementTree as ET
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
DEFAULT_RESULTS = HERE / "test-results" / "EditMode.xml"

# 優先序由高到低：第一個成立的就是任務狀態。
STATUSES = ["阻擋", "失敗", "缺產出", "待跑測試", "待手動驗收", "完成"]
STYLE = {
    "完成": "fill:#2e9b4a,color:#fff",
    "待手動驗收": "fill:#3b6fd8,color:#fff",
    "待跑測試": "fill:#d9a400,color:#000",
    "缺產出": "fill:#e07b00,color:#000",
    "失敗": "fill:#e23b3b,color:#fff",
    "阻擋": "fill:#555,color:#fff",
}
TEST_NAME = re.compile(r"^AT_([AM])(\d+)([a-z]?)(?:_to_[AM]?(\d+))?")


def known_cases():
    text = (HERE / "05-驗收案例.md").read_text(encoding="utf-8")
    return re.findall(r"^\| (AT-[AM]\d+[a-z]?) ", text, re.M)


def case_of_test(name, known):
    """測試方法名 → 它涵蓋的案例。AT_A42b 在 05 沒有獨立條目時歸到 AT-A42；AT_A74_to_A77 涵蓋 74–77。"""
    m = TEST_NAME.match(name)
    if not m:
        return []
    kind, start, suffix, end = m.groups()
    exact = f"AT-{kind}{int(start):02d}{suffix}"
    if not end:
        return [exact] if exact in known else [f"AT-{kind}{int(start):02d}"]
    return [f"AT-{kind}{n:02d}" for n in range(int(start), int(end) + 1) if f"AT-{kind}{n:02d}" in known]


def load_results(path, known):
    """回傳 ({案例: 'pass'|'fail'}, 測試總數, 失敗的測試名)；沒有結果檔時回傳 None。"""
    if not path.exists():
        return None
    outcome, total, failed = {}, 0, []
    for tc in ET.parse(path).getroot().iter("test-case"):
        name = tc.get("name", "")
        passed = tc.get("result") == "Passed"
        total += 1
        if not passed:
            failed.append(name)
        for case in case_of_test(name, known):
            if not passed:
                outcome[case] = "fail"
            else:
                outcome.setdefault(case, "pass")
    return outcome, total, failed


def validate(doc, known):
    errors = []
    phases = {p["id"] for p in doc["phases"]}
    ids = [t["id"] for t in doc["tasks"]]
    for dup in {i for i in ids if ids.count(i) > 1}:
        errors.append(f"{dup}：任務編號重複")
    for t in doc["tasks"]:
        if t["phase"] not in phases:
            errors.append(f"{t['id']}：phase {t['phase']} 不在 phases")
        errors += [f"{t['id']}：相依 {d} 不存在" for d in t["dependsOn"] if d not in ids]
        errors += [f"{t['id']}：案例 {c} 不在 05-驗收案例.md" for c in t["cases"] if c not in known]
        errors += [f"{t['id']}：手動結果 {r['case']} 不在本任務 cases" for r in t["manualResults"] if r["case"] not in t["cases"]]
    return errors


def task_status(t, results):
    """回傳 (狀態, 原因)。"""
    if t.get("blocked"):
        return "阻擋", t["blocked"]
    auto = [c for c in t["cases"] if c.startswith("AT-A")]
    manual = [c for c in t["cases"] if c.startswith("AT-M")]
    latest = {r["case"]: r["result"] for r in t["manualResults"]}

    failed = [c for c in auto if results and results[0].get(c) == "fail"]
    failed += [c for c in manual if latest.get(c) == "fail"]
    if failed:
        return "失敗", "、".join(failed)
    missing = [o for o in t["outputs"] if not (ROOT / o).exists()]
    if missing:
        return "缺產出", "、".join(Path(o).name for o in missing)
    if results is None and auto:
        return "待跑測試", "沒有測試結果檔"
    unrun = [c for c in auto if results[0].get(c) is None]
    if unrun:
        return "待跑測試", "結果檔沒有：" + "、".join(unrun)
    pending = [c for c in manual if latest.get(c) not in ("pass", "na")]
    if pending:
        return "待手動驗收", "、".join(pending)
    return "完成", ""


def render(doc, rows, results, results_path):
    shown = results_path.relative_to(ROOT) if results_path.is_relative_to(ROOT) else results_path
    counts = Counter(s for _, s, _ in rows)
    total = len(rows)
    done = counts["完成"]
    lines = [
        "# 實作進度",
        "",
        "> 本檔由 `python3 docs/implement/progress.py` 產生，不要手改。任務定義在 [tasks.json](./tasks.json)。",
        "",
    ]
    if results is None:
        lines.append(f"測試結果：找不到 `{shown}`，所有 AT-A 案例視為待跑。")
    else:
        lines.append(f"測試結果：`{shown}`，{results[1]} 個測試，失敗 {len(results[2])} 個。")
    lines += ["", f"**完成 {done}／{total}**", "", "```mermaid", "pie showData title 任務狀態"]
    lines += [f'  "{s}" : {counts[s]}' for s in STATUSES if counts[s]]
    lines += ["```", "", "## 各階段", "", "| 階段 | 進度 | 完成 |", "|------|------|------|"]
    for p in doc["phases"]:
        ps = [s for t, s, _ in rows if t["phase"] == p["id"]]
        n = sum(s == "完成" for s in ps)
        bar = "█" * round(10 * n / len(ps)) + "░" * (10 - round(10 * n / len(ps))) if ps else ""
        lines.append(f"| {p['id']} {p['name']} | `{bar}` | {n}／{len(ps)} |")

    lines += ["", "## 相依圖", "", "```mermaid", "flowchart LR"]
    for s, style in STYLE.items():
        lines.append(f"  classDef {s} {style}")
    for p in doc["phases"]:
        lines.append(f'  subgraph {p["id"]}["{p["id"]} {p["name"]}"]')
        for t, s, _ in rows:
            if t["phase"] == p["id"]:
                node = t["id"].replace("-", "_")
                lines.append(f'    {node}["{t["id"]}<br/>{t["title"]}"]:::{s}')
        lines.append("  end")
    for t, _, _ in rows:
        for d in t["dependsOn"]:
            lines.append(f'  {d.replace("-", "_")} --> {t["id"].replace("-", "_")}')
    lines += ["```", "", "## 任務", "", "| 任務 | 名稱 | 狀態 | 原因 |", "|------|------|------|------|"]
    for t, s, why in rows:
        lines.append(f"| {t['id']} | {t['title']} | {s} | {why} |")
    if results and results[2]:
        lines += ["", "## 失敗的測試", ""] + [f"- `{n}`" for n in results[2]]
    return "\n".join(lines) + "\n"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--results", type=Path, default=DEFAULT_RESULTS, help="Unity Test Runner 匯出的 NUnit XML")
    args = ap.parse_args()
    results_path = args.results.resolve()

    doc = json.loads((HERE / "tasks.json").read_text(encoding="utf-8"))
    known = known_cases()
    errors = validate(doc, known)
    results = load_results(results_path, known)
    rows = [(t, *task_status(t, results)) for t in doc["tasks"]]
    (HERE / "progress.md").write_text(render(doc, rows, results, results_path), encoding="utf-8")

    counts = Counter(s for _, s, _ in rows)
    print("完成 %d／%d　" % (counts["完成"], len(rows)) + "　".join(f"{s} {counts[s]}" for s in STATUSES if counts[s] and s != "完成"))
    for e in errors:
        print("錯誤：" + e, file=sys.stderr)
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
