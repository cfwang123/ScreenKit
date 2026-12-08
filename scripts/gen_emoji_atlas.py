"""用网页同款 emoji.woff2（Noto Color Emoji）生成 Assets/emoji-atlas.png。

图集 40 列、每格 64px，顺序与 symbol-data.tsv 里 cat=e 的 img 列一致。
用法：python -X utf8 scripts/gen_emoji_atlas.py [字体路径]
字体默认取 ScreenKit/bin/Release/net48/web/emoji.woff2（帮助→安装功能里下载）。
"""
import os
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TSV = os.path.join(ROOT, "ScreenKit", "Infrastructure", "symbol-data.tsv")
OUT = os.path.join(ROOT, "ScreenKit", "Assets", "emoji-atlas.png")
CHROME = [
    os.environ.get("CHROME_PATH", ""),
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
]
COLS, CELL = 40, 64


def find_chrome():
    for p in CHROME:
        if p and os.path.isfile(p):
            return p
    raise SystemExit("找不到 Chrome，请设置 CHROME_PATH")


def find_font():
    if len(sys.argv) > 1:
        return sys.argv[1]
    for p in (
        os.path.join(ROOT, "ScreenKit", "bin", "Release", "net48", "web", "emoji.woff2"),
        os.path.join(ROOT, "ScreenKit", "Web", "emoji.woff2"),
    ):
        if os.path.isfile(p):
            return p
    raise SystemExit("找不到 emoji.woff2，请先安装 emoji 字体或传入路径")


def emoji_rows():
    rows = []
    with open(TSV, encoding="utf-8") as f:
        for line in f:
            p = line.rstrip("\n").split("\t")
            if len(p) >= 9 and p[1] == "e" and p[8].isdigit():
                rows.append((int(p[8]), p[0]))
    rows.sort()
    if not rows:
        raise SystemExit("symbol-data.tsv 里没有 emoji")
    if rows[-1][0] != len(rows) - 1:
        raise SystemExit("img 列不连续，请重新运行 gen_symbol_data.py")
    return rows


def main():
    font = os.path.abspath(find_font())
    chrome = find_chrome()
    rows = emoji_rows()
    nrows = (len(rows) + COLS - 1) // COLS
    cells = []
    for i in range(nrows * COLS):
        cells.append("<span>%s</span>" % (rows[i][1] if i < len(rows) else ""))
    fonturl = "file:///" + font.replace("\\", "/")
    body = "".join(cells)
    html = f"""<!doctype html>
<html><head><meta charset="utf-8"><style>
@font-face {{ font-family:"SK Emoji"; src:url("{fonturl}") format("woff2"); font-display:block; }}
html,body {{ margin:0; padding:0; background:transparent; }}
.g {{ display:grid; grid-template-columns:repeat({COLS},{CELL}px); grid-auto-rows:{CELL}px;
      width:{COLS * CELL}px; height:{nrows * CELL}px; font-family:"SK Emoji"; font-size:53px; }}
.g span {{ display:flex; align-items:center; justify-content:center;
           width:{CELL}px; height:{CELL}px; line-height:1; }}
</style></head><body><div class="g">{body}</div></body></html>"""
    profile = tempfile.mkdtemp(prefix="sk-emoji-")
    page = os.path.join(profile, "atlas.html")
    with open(page, "w", encoding="utf-8", newline="\n") as f:
        f.write(html)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    args = [
        chrome, "--headless=new", "--disable-gpu", "--hide-scrollbars",
        "--force-device-scale-factor=1", "--allow-file-access-from-files",
        f"--window-size={COLS * CELL},{nrows * CELL}",
        "--default-background-color=00000000", "--virtual-time-budget=10000",
        f"--user-data-dir={profile}", f"--screenshot={OUT}",
        "file:///" + page.replace("\\", "/"),
    ]
    subprocess.run(args, check=True)
    print("emoji", len(rows), "atlas", f"{COLS * CELL}x{nrows * CELL}", "->", OUT)


if __name__ == "__main__":
    main()

