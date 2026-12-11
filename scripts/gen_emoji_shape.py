"""用 harfbuzz 把 symbol-data.tsv 里的 emoji 组合整形成字形 id，生成 Infrastructure/emoji-shape.tsv。

运行时要画 249 个 ZWJ 组合、肤色修饰等，WPF 的 TextLine 不暴露字形索引，所以整形放在
构建期做完：查表即得 gid，没命中再退回 cmap（单码位 emoji 不需要整形）。

用法：python -X utf8 scripts/gen_emoji_shape.py [ttf 路径]
依赖：uharfbuzz、fonttools。
"""
import os
import sys

from fontTools.ttLib import TTFont
import uharfbuzz as hb

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT = os.path.join(ROOT, "ScreenKit", "Assets", "emoji.ttf")
TSV = os.path.join(ROOT, "ScreenKit", "Infrastructure", "symbol-data.tsv")
OUT = os.path.join(ROOT, "ScreenKit", "Infrastructure", "emoji-shape.tsv")


def key(text):
    return "-".join("%04X" % ord(c) for c in text)


def main():
    font_path = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else FONT)
    with open(font_path, "rb") as f:
        blob = hb.Blob(f.read())
    face = hb.Face(blob)
    font = hb.Font(face)
    tt = TTFont(font_path, lazy=True)
    cmap = tt.getBestCmap()

    rows = []
    with open(TSV, encoding="utf-8") as f:
        for line in f:
            p = line.rstrip("\n").split("\t")
            if len(p) >= 2 and p[1] == "e" and p[0]:
                rows.append(p[0])

    out = []
    single = 0
    missing = 0
    for text in dict.fromkeys(rows):
        buf = hb.Buffer()
        buf.add_str(text)
        buf.guess_segment_properties()
        hb.shape(font, buf, {"ccmp": True, "liga": True})
        infos = buf.glyph_infos
        if not infos:
            missing += 1
            continue
        gid = infos[0].codepoint
        if gid == 0:
            missing += 1
            continue
        # 单码位且等于 cmap 结果：运行时直接查 cmap，不必进表
        if len(text) in (1, 2) and ord(text[0]) in cmap and cmap[ord(text[0])] == tt.getGlyphOrder()[gid]:
            single += 1
            continue
        out.append("%s\t%d" % (key(text), gid))

    out.sort()
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("# emoji 整形表（uharfbuzz 对 Assets/emoji.ttf 整形）：码位 hex -> glyph id\n")
        for line in out:
            f.write(line + "\n")
    print("emoji-shape: %d rows (cmap-only %d, missing %d) -> %s" % (len(out), single, missing, OUT))


if __name__ == "__main__":
    main()
