"""用 emoji.woff2（Noto Color Emoji 子集）生成 Assets/emoji.ttf。

WPF 的 GlyphTypeface 只认 SFNT（ttf/otf），不支持 WOFF2 容器，所以这里把同源
woff2 解成 ttf 随程序发布；字形、颜色（COLR v1 / CPAL）完全一致，只是换了容器。
运行时由 Infrastructure/EmojiFont.cs 直接遍历 COLR 图层自绘，不再需要位图图集。

用法：python -X utf8 scripts/gen_emoji_font.py [woff2 路径]
字体默认取 ScreenKit/bin/Release/net48/web/emoji.woff2（帮助→安装功能里下载）。
依赖：fonttools（读取 woff2 还需要 brotli）。
"""
import os
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "ScreenKit", "Assets", "emoji.ttf")


def find_font():
    if len(sys.argv) > 1:
        return sys.argv[1]
    for p in (
        os.path.join(ROOT, "ScreenKit", "bin", "Release", "net48", "web", "emoji.woff2"),
        os.path.join(ROOT, "ScreenKit", "Web", "emoji.woff2"),
        os.path.join(ROOT, "ScreenKit", "bin", "Release", "net48", "web", "emoji.ttf"),
    ):
        if os.path.isfile(p):
            return p
    raise SystemExit("找不到 emoji.woff2，请先安装 emoji 字体或传入路径")


def main():
    src = os.path.abspath(find_font())
    f = TTFont(src, recalcBBoxes=False, recalcTimestamp=False)
    for tag in ("COLR", "CPAL", "cmap"):
        if tag not in f:
            raise SystemExit("字体缺少 %s，无法自绘彩色字形" % tag)
    f.flavor = None
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    f.save(OUT)
    size = os.path.getsize(OUT)
    upem = f["head"].unitsPerEm
    cmap = f.getBestCmap()
    print("emoji.ttf %d bytes (woff2 %d), upem=%d, cmap=%d, glyphs=%d"
          % (size, os.path.getsize(src), upem, len(cmap), f["maxp"].numGlyphs))
    print("->", OUT)


if __name__ == "__main__":
    main()
