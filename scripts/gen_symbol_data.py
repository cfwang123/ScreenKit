# 生成符号输入面板的数据：表情、符号、数字、标点。
# 数据源：Web/tools/u-emojidata.js、u-symdata.js，加上本脚本里的标点/技术符号中文名和补充块。
# 输出：ScreenKit/Infrastructure/symbol-data.tsv（嵌入资源）。
import json
import re
import sys
import unicodedata

ROOT = "."
EMOJI_JS = ROOT + "/ScreenKit/Web/tools/u-emojidata.js"
SYM_JS = ROOT + "/ScreenKit/Web/tools/u-symdata.js"
OUT = ROOT + "/ScreenKit/Infrastructure/symbol-data.tsv"

# 每行：字符、类别(e表情 y符号 n数字 p标点)、分类中文、分类英文、中文名、英文名、关键词、序号
# ---------------------------------------------------------------- 分类（Unicode 块）
BLOCKS = [
    (0x0020, 0x007E, "ASCII 符号", "Basic Latin"),
    (0x00A0, 0x00FF, "拉丁-1 符号", "Latin-1 Supplement"),
    (0x2000, 0x206F, "常用标点", "General Punctuation"),
    (0x2070, 0x209F, "上下标", "Superscripts and Subscripts"),
    (0x20A0, 0x20CF, "货币符号", "Currency Symbols"),
    (0x2100, 0x214F, "字母式符号", "Letterlike Symbols"),
    (0x2150, 0x218F, "数字形式", "Number Forms"),
    (0x2190, 0x21FF, "箭头", "Arrows"),
    (0x2200, 0x22FF, "数学运算符", "Mathematical Operators"),
    (0x2300, 0x23FF, "杂项技术符号", "Miscellaneous Technical"),
    (0x2400, 0x243F, "控制图片", "Control Pictures"),
    (0x2440, 0x245F, "光学识别", "Optical Character Recognition"),
    (0x2460, 0x24FF, "带圈字母数字", "Enclosed Alphanumerics"),
    (0x2500, 0x257F, "制表符", "Box Drawing"),
    (0x2580, 0x259F, "方块元素", "Block Elements"),
    (0x25A0, 0x25FF, "几何形状", "Geometric Shapes"),
    (0x2600, 0x26FF, "杂项符号", "Miscellaneous Symbols"),
    (0x2700, 0x27BF, "装饰符号", "Dingbats"),
    (0x27C0, 0x27EF, "数学符号 A", "Miscellaneous Mathematical Symbols-A"),
    (0x27F0, 0x27FF, "箭头补充 A", "Supplemental Arrows-A"),
    (0x2800, 0x28FF, "盲文", "Braille Patterns"),
    (0x2900, 0x297F, "箭头补充 B", "Supplemental Arrows-B"),
    (0x2980, 0x29FF, "数学符号 B", "Miscellaneous Mathematical Symbols-B"),
    (0x2A00, 0x2AFF, "数学运算符补充", "Supplemental Mathematical Operators"),
    (0x2B00, 0x2BFF, "符号和箭头", "Miscellaneous Symbols and Arrows"),
    (0x2E00, 0x2E7F, "补充标点", "Supplemental Punctuation"),
    (0x3000, 0x303F, "中日韩符号和标点", "CJK Symbols and Punctuation"),
    (0x3200, 0x32FF, "带圈中日韩字母", "Enclosed CJK Letters and Months"),
    (0x3300, 0x33FF, "中日韩兼容字符", "CJK Compatibility"),
    (0x4DC0, 0x4DFF, "卦象", "Yijing Hexagram Symbols"),
    (0xFE10, 0xFE1F, "竖排标点", "Vertical Forms"),
    (0xFE30, 0xFE4F, "中日韩兼容形式", "CJK Compatibility Forms"),
    (0xFE50, 0xFE6F, "小写变体", "Small Form Variants"),
    (0xFF00, 0xFFEF, "全角半角", "Halfwidth and Fullwidth Forms"),
    (0x1F000, 0x1F02F, "麻将牌", "Mahjong Tiles"),
    (0x1F0A0, 0x1F0FF, "扑克牌", "Playing Cards"),
    (0x1F100, 0x1F1FF, "带圈字母数字补充", "Enclosed Alphanumeric Supplement"),
    (0x1F200, 0x1F2FF, "带圈表意文字补充", "Enclosed Ideographic Supplement"),
    (0x1F780, 0x1F7FF, "几何形状扩展", "Geometric Shapes Extended"),
    (0x1F800, 0x1F8FF, "箭头补充 C", "Supplemental Arrows-C"),
    (0x1FA00, 0x1FA6F, "棋类符号", "Chess Symbols"),
    (0x1FB00, 0x1FBFF, "遗留计算符号", "Symbols for Legacy Computing"),
]

# ---------------------------------------------------------------- 中文名（补充块）
ZH = {
    0x21: "感叹号", 0x22: "双引号", 0x23: "井号", 0x24: "美元符号", 0x25: "百分号",
    0x26: "和号", 0x27: "单引号", 0x28: "左圆括号", 0x29: "右圆括号", 0x2A: "星号",
    0x2B: "加号", 0x2C: "逗号", 0x2D: "连字符-减号", 0x2E: "句点", 0x2F: "斜杠",
    0x3A: "冒号", 0x3B: "分号", 0x3C: "小于号", 0x3D: "等号", 0x3E: "大于号",
    0x3F: "问号", 0x40: "艾特符号", 0x5B: "左方括号", 0x5C: "反斜杠", 0x5D: "右方括号",
    0x5E: "脱字符", 0x5F: "下划线", 0x60: "反引号", 0x7B: "左花括号", 0x7C: "竖线",
    0x7D: "右花括号", 0x7E: "波浪号",
    0xA1: "倒感叹号", 0xA2: "分币符号", 0xA3: "英镑符号", 0xA4: "货币符号", 0xA5: "日元符号",
    0xA6: "断竖线", 0xA7: "章节符号", 0xA8: "分音符", 0xA9: "版权符号", 0xAA: "阴性序数",
    0xAB: "左双角引号", 0xAC: "否定符号", 0xAE: "注册商标", 0xAF: "长音符", 0xB0: "度符号",
    0xB1: "正负号", 0xB2: "上标2（平方）", 0xB3: "上标3（立方）", 0xB4: "锐音符",
    0xB5: "微符号", 0xB6: "段落符号", 0xB7: "间隔号", 0xB8: "软音符", 0xB9: "上标1",
    0xBA: "阳性序数", 0xBB: "右双角引号", 0xBC: "四分之一", 0xBD: "二分之一",
    0xBE: "四分之三", 0xBF: "倒问号", 0xD7: "乘号", 0xF7: "除号",
    0x2010: "连字符", 0x2011: "不换行连字符", 0x2012: "数字线", 0x2013: "短破折号",
    0x2014: "长破折号", 0x2015: "水平线", 0x2016: "双竖线", 0x2017: "双下划线",
    0x2018: "左单引号", 0x2019: "右单引号", 0x201A: "低左单引号", 0x201B: "高左单引号",
    0x201C: "左双引号", 0x201D: "右双引号", 0x201E: "低双引号", 0x201F: "高双引号",
    0x2020: "剑标", 0x2021: "双剑标", 0x2022: "项目符号", 0x2023: "三角项目符号",
    0x2024: "两点", 0x2025: "三点", 0x2026: "省略号", 0x2027: "连字点",
    0x2030: "千分号", 0x2031: "万分号", 0x2032: "分符号", 0x2033: "秒符号", 0x2034: "三撇号",
    0x2035: "倒分符号", 0x2036: "倒秒符号", 0x2037: "倒三撇号", 0x2038: "插入符",
    0x2039: "左单角引号", 0x203A: "右单角引号", 0x203B: "参考标记", 0x203C: "双感叹号",
    0x203D: "疑问感叹号", 0x203E: "上划线", 0x203F: "下划线连接", 0x2040: "字符连接",
    0x2041: "插入符", 0x2042: "双插入符", 0x2043: "连字符项目符号", 0x2044: "分数斜杠",
    0x2045: "左方括号带角", 0x2046: "右方括号带角", 0x2047: "双问号", 0x2048: "问号感叹号",
    0x2049: "感叹问号", 0x204A: "分号（释义）", 0x204B: "段落符号", 0x204C: "黑左子弹",
    0x204D: "黑右子弹", 0x204E: "低星号", 0x204F: "反分号", 0x2050: "上连接线",
    0x2051: "双上连接线", 0x2052: "商业减号", 0x2053: "波浪线", 0x2054: "双波浪线",
    0x2055: "花标", 0x2056: "三花标", 0x2057: "四撇号", 0x2058: "四点标", 0x2059: "五点标",
    0x205A: "双点标", 0x205B: "四点冒号", 0x205C: "四点连字符", 0x205D: "垂直省略号",
    0x205E: "垂直四点",
    0x3001: "顿号", 0x3002: "句号", 0x3003: "叠字符号", 0x3004: "同上符号",
    0x3005: "叠字符号（汉字）", 0x3006: "地址标记", 0x3007: "汉字数字零",
    0x3008: "左尖括号", 0x3009: "右尖括号", 0x300A: "左双尖括号", 0x300B: "右双尖括号",
    0x300C: "左角括号", 0x300D: "右角括号", 0x300E: "左白角括号", 0x300F: "右白角括号",
    0x3010: "左黑方括号", 0x3011: "右黑方括号", 0x3012: "邮政标记", 0x3013: "下双括号",
    0x3014: "左龟甲括号", 0x3015: "右龟甲括号", 0x3016: "左白龟甲括号", 0x3017: "右白龟甲括号",
    0x3018: "左上角括号", 0x3019: "右上角括号", 0x301A: "左下角括号", 0x301B: "右下角括号",
    0x301C: "波浪破折号", 0x301D: "双引号（竖排）", 0x301E: "双引号", 0x301F: "低双引号",
    0x3020: "邮政符号", 0x3030: "波浪破折号", 0x303D: "小感叹号", 0x303E: "小两点",
    0x303F: "半填充空格",
    0x3297: "祝贺符号", 0x3299: "秘密符号", 0x32A3: "正符号",
    0x2300: "直径符号", 0x2301: "电箭头", 0x2302: "房屋", 0x2303: "上箭头",
    0x2304: "下箭头", 0x2305: "投影", 0x2306: "透视", 0x2307: "波浪线",
    0x2308: "左上限", 0x2309: "右上限", 0x230A: "左下限", 0x230B: "右下限",
    0x230C: "右下裁切", 0x230D: "左下裁切", 0x230E: "右上裁切", 0x230F: "左上裁切",
    0x2310: "反转否定号", 0x2311: "方形菱形", 0x2312: "弧", 0x2313: "分段",
    0x2314: "区段", 0x2315: "电话录音", 0x2316: "位置指示", 0x2317: "图文电视方块",
    0x2318: "命令键（关注点）", 0x2319: "反转关注点", 0x231A: "手表", 0x231B: "沙漏",
    0x231C: "左上角", 0x231D: "右上角", 0x231E: "左下角", 0x231F: "右下角",
    0x2320: "上半积分", 0x2321: "下半积分", 0x2322: "皱眉", 0x2323: "微笑",
    0x2324: "回车键", 0x2325: "选项键", 0x2326: "向右删除键", 0x2327: "清除键",
    0x2328: "键盘", 0x2329: "左尖括号", 0x232A: "右尖括号", 0x232B: "向左擦除键",
    0x232C: "苯环", 0x232D: "圆柱度", 0x232E: "全周轮廓", 0x232F: "对称",
    0x237C: "直角带向下锯齿箭头", 0x237D: "方肩开框", 0x2395: "APL 方框",
    0x23CE: "返回符号", 0x23CF: "弹出符号", 0x23DA: "接地", 0x23DB: "保险丝",
}

# 覆盖已有数据里不够准确的常见项
OVERRIDE = {}
for i in range(20):
    OVERRIDE[0x2460 + i] = "带圈数字%d" % (i + 1)
    OVERRIDE[0x2474 + i] = "带括号数字%d" % (i + 1)
    OVERRIDE[0x2488 + i] = "带点数字%d" % (i + 1)
for i in range(26):
    OVERRIDE[0x249C + i] = "带括号小写字母" + chr(ord("a") + i)
    OVERRIDE[0x24B6 + i] = "带圈大写字母" + chr(ord("A") + i)
    OVERRIDE[0x24D0 + i] = "带圈小写字母" + chr(ord("a") + i)
OVERRIDE[0x24EA] = "带圈数字0"
for i in range(10):
    OVERRIDE[0x24EB + i] = "黑底带圈数字%d" % (i + 11)
    OVERRIDE[0x24F5 + i] = "双圈数字%d" % (i + 1)
OVERRIDE[0x24FF] = "黑底带圈数字0"
OVERRIDE.update({
    0x00BC: "四分之一", 0x00BD: "二分之一", 0x00BE: "四分之三",
    0x2150: "七分之一", 0x2151: "九分之一", 0x2152: "十分之一",
    0x2153: "三分之一", 0x2154: "三分之二", 0x2155: "五分之一",
    0x2156: "五分之二", 0x2157: "五分之三", 0x2158: "五分之四",
    0x2159: "六分之一", 0x215A: "六分之五", 0x215B: "八分之一",
    0x215C: "八分之三", 0x215D: "八分之五", 0x215E: "八分之七",
    0x20A9: "韩元符号", 0x30FB: "中点",
    0xFE10: "竖排逗号", 0xFE11: "竖排顿号", 0xFE12: "竖排句号",
    0xFE13: "竖排冒号", 0xFE14: "竖排分号", 0xFE15: "竖排感叹号",
    0xFE16: "竖排问号", 0xFE17: "竖排左白龟甲", 0xFE18: "竖排右白龟甲",
    0xFE19: "竖排省略号",
    0xFE30: "竖排两点省略", 0xFE31: "竖排长破折号", 0xFE32: "竖排短破折号",
    0xFE33: "竖排下划线", 0xFE34: "竖排波浪下划线", 0xFE35: "竖排左圆括号",
    0xFE36: "竖排右圆括号", 0xFE37: "竖排左花括号", 0xFE38: "竖排右花括号",
    0xFE39: "竖排左龟甲", 0xFE3A: "竖排右龟甲", 0xFE3B: "竖排左黑方括号",
    0xFE3C: "竖排右黑方括号", 0xFE3D: "竖排左双尖括号", 0xFE3E: "竖排右双尖括号",
    0xFE3F: "竖排左尖括号", 0xFE40: "竖排右尖括号", 0xFE41: "竖排左角括号",
    0xFE42: "竖排右角括号", 0xFE43: "竖排左白角括号", 0xFE44: "竖排右白角括号",
    0xFE45: "花标", 0xFE46: "白花标", 0xFE47: "左方括号", 0xFE48: "右方括号",
    0xFE49: "上划线", 0xFE4A: "上双划线", 0xFE4B: "上波浪线", 0xFE4C: "上双波浪线",
    0xFE4D: "下划线", 0xFE4E: "下双划线", 0xFE4F: "下波浪线",
})
UNIT_ZH = {
    0x3380: "皮安", 0x3381: "纳安", 0x3382: "微安", 0x3383: "毫安", 0x3384: "千安",
    0x3385: "皮库仑", 0x3386: "纳库仑", 0x3387: "微库仑", 0x3388: "毫库仑", 0x3389: "千库仑",
    0x338A: "皮法拉", 0x338B: "纳法拉", 0x338C: "微法拉", 0x338D: "微克", 0x338E: "毫克",
    0x338F: "千克", 0x3390: "赫兹", 0x3391: "千赫兹", 0x3392: "兆赫兹", 0x3393: "吉赫兹",
    0x3394: "太赫兹", 0x3395: "微升", 0x3396: "毫升", 0x3397: "分升", 0x3398: "千升",
    0x3399: "毫巴", 0x339A: "分贝", 0x339B: "纳秒", 0x339C: "微秒", 0x339D: "毫秒",
    0x339E: "千秒", 0x339F: "兆秒", 0x33A0: "平方厘米", 0x33A1: "平方米", 0x33A2: "平方千米",
    0x33A3: "立方毫米", 0x33A4: "立方厘米", 0x33A5: "立方米", 0x33A6: "立方千米",
    0x33A7: "米每秒", 0x33A8: "米每平方秒", 0x33A9: "帕斯卡", 0x33AA: "千帕",
    0x33AB: "兆帕", 0x33AC: "吉帕", 0x33AD: "弧度", 0x33AE: "弧度每秒", 0x33AF: "弧度每平方秒",
    0x33B0: "皮秒", 0x33B1: "纳秒", 0x33B2: "微秒", 0x33B3: "毫秒", 0x33B4: "皮伏",
    0x33B5: "纳伏", 0x33B6: "微伏", 0x33B7: "毫伏", 0x33B8: "千伏", 0x33B9: "兆伏",
    0x33BA: "皮瓦", 0x33BB: "纳瓦", 0x33BC: "微瓦", 0x33BD: "毫瓦", 0x33BE: "千瓦",
    0x33BF: "兆瓦", 0x33C0: "千欧", 0x33C1: "兆欧", 0x33C2: "上午", 0x33C3: "贝克勒尔",
    0x33C4: "平方厘米（cc）", 0x33C5: "坎德拉", 0x33C6: "库仑每千克", 0x33C7: "合作公司",
    0x33C8: "分贝（AB）", 0x33C9: "戈瑞", 0x33CA: "公顷", 0x33CB: "马力",
    0x33CC: "英寸", 0x33CD: "株式会社", 0x33CE: "千米", 0x33CF: "千吨", 0x33D0: "流明",
    0x33D1: "自然对数", 0x33D2: "常用对数", 0x33D3: "勒克斯", 0x33D4: "毫巴（信）",
    0x33D5: "兆英寸", 0x33D6: "摩尔", 0x33D7: "酸碱度", 0x33D8: "下午", 0x33D9: "百万分率",
    0x33DA: "百万兆", 0x33DB: "球面度", 0x33DC: "西弗", 0x33DD: "韦伯",
    0x3371: "百帕", 0x3372: "十（da）", 0x3373: "天文单位", 0x3374: "巴",
    0x3376: "秒差距", 0x3377: "分米", 0x3378: "平方分米", 0x3379: "立方分米",
    0x337A: "国际单位",
    0x33DE: "伏特每米", 0x33DF: "安培每米", 0x33FF: "伽",
}

# 新分类（符号面板左侧）：在数据生成后统一改 cat 字段和分组名
# 单位：33xx 单位块（去掉上午/公司/年号等非单位词）、33DE/33DF/33FF、常用独立单位符号
UNIT_CPS = (
    set(range(0x3371, 0x337B))
    | (set(range(0x3380, 0x33DE)) - {0x33C2, 0x33C7, 0x33CD, 0x33D1, 0x33D2, 0x33D8})
    | {0x33DE, 0x33DF, 0x33FF, 0x00B0, 0x2103, 0x2109, 0x2126, 0x212A, 0x212B}
)
FRAC_CPS = {0x00BC, 0x00BD, 0x00BE} | set(range(0x2150, 0x2160))
CUR_CPS = set(range(0x20A0, 0x20D0)) | {0x0024, 0x00A2, 0x00A3, 0x00A4, 0x00A5}
SHAPE_WORDS = ("SQUARE", "DIAMOND", "LOZENGE", "ELLIPSE", "HEXAGON", "PENTAGON",
               "CIRCLE", "STAR", "OVAL", "CUSP", "TRIANGLE", "OCTAGON")
STAR_WORDS = ("STAR", "ASTERISK", "SPARKLE", "FLORETTE")
WEATHER_WORDS = ("SUN", "CLOUD", "RAIN", "SNOW", "UMBRELLA", "LIGHTNING", "THUNDER",
                 "FOG", "WIND", "CYCLONE", "TORNADO", "RAINBOW", "MOON", "COMET")
MATH_RANGES = ((0x2200, 0x22FF), (0x27C0, 0x27EF), (0x2980, 0x29FF), (0x2A00, 0x2AFF))
SHAPE_RANGES = ((0x2580, 0x259F), (0x25A0, 0x25FF), (0x1F780, 0x1F7FF))
PLAY_RANGES = ((0x1F000, 0x1F02F), (0x1F0A0, 0x1F0FF))
CAT_GROUPS = {
    "A": ("星形装饰", "Stars & Sparkles"),
    "w": ("天空和天气", "Sky & Weather"),
    "Z": ("星座", "Zodiac"),
}


def name_has(name, stems):
    for tok in re.split(r"[^A-Z]+", name):
        if not tok:
            continue
        for s in stems:
            if tok.startswith(s):
                return True
    return False


def reclass(cp, ch, cat):
    """返回 (新 cat, group_zh, group_en)；不改则返回 None。只动符号(y)/数字(n)。"""
    if cat not in ("y", "n"):
        return None
    name = unicodedata.name(ch, "")
    if cat == "n":
        if cp in FRAC_CPS:
            return "q", None, None
        if 0x2070 <= cp <= 0x209F or cp in (0x00B2, 0x00B3, 0x00B9):
            return "i", "上下标", "Super/Subscripts"
        if 0x2460 <= cp <= 0x24FF or 0x1F100 <= cp <= 0x1F1E5:
            if unicodedata.category(ch) == "No":
                return "o", None, None
            return "l", None, None
        return None
    if any(a <= cp <= b for a, b in PLAY_RANGES) or 0x1FA00 <= cp <= 0x1FA6F:
        return "j", None, None
    if cp in UNIT_CPS:
        return "u", "计量单位", "Units"
    if cp in CUR_CPS:
        return "c", "货币符号", "Currency Symbols"
    if 0x4DC0 <= cp <= 0x4DFF or 0x2630 <= cp <= 0x2637:
        return "b", "卦象", "Hexagrams"
    if (0x2600 <= cp <= 0x27BF or 0x2B00 <= cp <= 0x2BFF) and name_has(name, STAR_WORDS):
        return "A", "星形装饰", "Stars & Sparkles"
    if 0x2600 <= cp <= 0x27BF and "LILITH" not in name and name_has(name, WEATHER_WORDS):
        return "w", "天空和天气", "Sky & Weather"
    if (0x2460 <= cp <= 0x24FF or 0x1F100 <= cp <= 0x1F1E5
            or 0x3200 <= cp <= 0x32FF or 0x1F200 <= cp <= 0x1F2FF):
        if unicodedata.category(ch) == "No":
            return "o", None, None
        return "l", None, None
    if any(a <= cp <= b for a, b in SHAPE_RANGES):
        return "s", None, None
    if 0x2B00 <= cp <= 0x2BFF and any(w in name for w in SHAPE_WORDS):
        return "s", None, None
    if "ARROW" in name:
        return "h", None, None
    if any(a <= cp <= b for a, b in MATH_RANGES):
        return "m", None, None
    if 0x2500 <= cp <= 0x257F:
        return "d", None, None
    if 0x2300 <= cp <= 0x23FF:
        return "x", None, None
    return None


def apply_reclass(entries):
    # 给表情行固定 img 序号，复制到新分类时沿用同一个图标
    imgi = 0
    for e in entries:
        if e[1] == "e":
            e.append(imgi)
            imgi += 1
    covered = set()
    for e in entries:
        text = e[0]
        if not text:
            continue
        cp = ord(text[0])
        if e[1] not in ("y", "n"):
            continue
        got = reclass(cp, text[0], e[1])
        if got is None:
            continue
        e[1] = got[0]
        if got[1]:
            e[2] = got[1]
            e[3] = got[2]
        covered.add((e[1], cp))
    # 表情里属于天气/星座/星形/带圈文字的，复制一份进对应的新分类（原表情行保留）
    copies = []
    for e in entries:
        if e[1] != "e" or not e[0]:
            continue
        text = e[0]
        cp = ord(text[0])
        name = unicodedata.name(text[0], "")
        grp = e[2] or ""
        targets = []
        if grp == "旅行和地点 · 天空和天气":
            targets.append("w")
        elif grp == "符号 · 星座":
            targets.append("Z")
        elif grp == "符号 · 字母数字":
            targets.append("l")
        if name_has(name, STAR_WORDS) and not grp.startswith("笑脸和情感"):
            targets.append("A")
        for t in targets:
            if (t, cp) in covered:
                continue
            covered.add((t, cp))
            r = list(e)
            r[1] = t
            if t in CAT_GROUPS:
                r[2], r[3] = CAT_GROUPS[t]
            elif t == "l":
                r[2], r[3] = "带圈字母数字", "Enclosed Alphanumerics"
            copies.append(r)
    entries.extend(copies)


def block_of(cp):
    for a, b, zh, en in BLOCKS:
        if a <= cp <= b:
            return zh, en
    return "其他符号", "Symbols"


def valid(ch):
    cat = unicodedata.category(ch)
    if cat[0] in "CZ":
        return False
    if cat in ("Co", "Cs", "Cn"):
        return False
    if ch in ("\u00ad", "\u200b", "\u200c", "\u200d", "\u2060", "\ufeff"):
        return False
    return True


def extra_cat(cp):
    if 0x2070 <= cp <= 0x209F or 0x2150 <= cp <= 0x218F or 0x2460 <= cp <= 0x24FF or 0x1F100 <= cp <= 0x1F1FF:
        return "n"
    if unicodedata.category(chr(cp)) in ("No", "Nl") and not (0x3000 <= cp <= 0x303F):
        return "n"
    if cp in (0x00A1, 0x00BF, 0x00AB, 0x00BB, 0x00A7, 0x00B6):
        return "p"
    if 0x2000 <= cp <= 0x206F or 0x2E00 <= cp <= 0x2E7F or 0x3000 <= cp <= 0x303F:
        return "p"
    if 0xFE10 <= cp <= 0xFE6F or 0xFF00 <= cp <= 0xFFEF:
        return "p" if unicodedata.category(chr(cp)).startswith("P") else "y"
    return "p" if unicodedata.category(chr(cp)).startswith("P") else "y"


def derived_zh(cp, ch, en):
    if cp in OVERRIDE:
        return OVERRIDE[cp]
    if cp in ZH:
        return ZH[cp]
    if cp in UNIT_ZH:
        return UNIT_ZH[cp]
    # 全角/半角：拆出基本字符再套名字
    nfkc = unicodedata.normalize("NFKC", ch)
    if 0xFF00 <= cp <= 0xFFEF and len(nfkc) == 1 and nfkc != ch:
        base = ord(nfkc)
        if base in ZH:
            return "全角" + ZH[base]
    # 上标/下标
    base_names = {0x30 + i: str(i) for i in range(10)}
    base_names.update({0x2B: "加号", 0x2D: "减号", 0x3D: "等号", 0x28: "左括号", 0x29: "右括号"})
    dec = unicodedata.decomposition(ch)
    if dec.startswith("<super>"):
        base = int(dec.split()[1], 16)
        if base in base_names:
            return "上标" + base_names[base]
    if dec.startswith("<sub>"):
        base = int(dec.split()[1], 16)
        if base in base_names:
            return "下标" + base_names[base]
    # 带括号的谚文/假名
    if 0x3200 <= cp <= 0x32FF and nfkc.startswith("(") and nfkc.endswith(")"):
        return "带括号" + nfkc[1:-1]
    m = re.match(r"CIRCLED (KATAKANA|HANGUL) (.+)", en)
    if m:
        return "带圈" + ("片假名" if m.group(1) == "KATAKANA" else "谚文") + m.group(2).lower()
    m = re.match(r"CIRCLED IDEOGRAPH (.+)", en)
    if m:
        return "带圈汉字" + m.group(1)
    m = re.match(r"CIRCLED NUMBER (.+?) ON BLACK SQUARE", en)
    if m:
        return "黑底带圈数字" + m.group(1).lower()
    m = re.match(r"CIRCLED NUMBER (.+)", en)
    if m:
        return "带圈数字" + m.group(1).lower()
    # 1F100 带圈字母数字补充
    m = re.match(r"DIGIT (ZERO|ONE|TWO|THREE|FOUR|FIVE|SIX|SEVEN|EIGHT|NINE) (FULL STOP|COMMA)", en)
    if m:
        return "带%s数字%d" % ("句点" if m.group(2) == "FULL STOP" else "逗号", "ZERO ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE".split().index(m.group(1)))
    m = re.match(r"(PARENTHESIZED|SQUARED|NEGATIVE CIRCLED|NEGATIVE SQUARED|CIRCLED) LATIN CAPITAL LETTER ([A-Z])", en)
    if m:
        pre = {"PARENTHESIZED": "带括号", "SQUARED": "方框", "NEGATIVE CIRCLED": "黑底带圈",
               "NEGATIVE SQUARED": "黑底方框", "CIRCLED": "带圈"}[m.group(1)]
        return pre + m.group(2)
    # 1F200 带圈表意文字补充
    m = re.match(r"SQUARE (HIRAGANA|KATAKANA) (.+)", en)
    if m:
        return "方形" + ("平假名" if m.group(1) == "HIRAGANA" else "片假名") + m.group(2).lower()
    m = re.match(r"SQUARED CJK UNIFIED IDEOGRAPH-([0-9A-F]+)", en)
    if m:
        try:
            return "方形汉字" + chr(int(m.group(1), 16))
        except ValueError:
            pass
    return ""


def extra_zh(cp, ch, en):
    zh = derived_zh(cp, ch, en)
    return zh


def add(entries, seen, text, cat, zh, en, kw="", order=None):
    if not text or text in seen:
        return
    seen.add(text)
    if order is None:
        order = len(entries)
    gzh, gen = block_of(ord(text[0]))
    entries.append([text, cat, gzh, gen, zh or "", en or "", kw, order])


def add_lang(entries, seen, text, cat, gzh, gen, zh, en, kw, dup=False, img=None):
    if not text:
        return
    if text in seen and not dup:
        return
    if text not in seen:
        seen.add(text)
    e = [text, cat, gzh, gen, zh or "", en or "", kw, len(entries)]
    if img is not None:
        e.append(img)
    entries.append(e)


def addlang(entries, seen):
    # 拼音：带声调的元音、ü/ê、鼻音韵母和独立声调符号
    tones = [("\u0304", "阴平", "tone 1"), ("\u0301", "阳平", "tone 2"),
             ("\u030c", "上声", "tone 3"), ("\u0300", "去声", "tone 4")]
    for v, vzh, ven in (("a", "a", "a"), ("e", "e", "e"), ("i", "i", "i"),
                        ("o", "o", "o"), ("u", "u", "u"), ("ü", "ü", "u with diaeresis")):
        for mark, tzh, ten in tones:
            ch = unicodedata.normalize("NFC", v + mark)
            if len(ch) != 1 or ch.isascii():
                continue
            add_lang(entries, seen, ch, "a", "拼音", "Pinyin",
                     f"{ch} {tzh}", f"pinyin {ven} {ten}", "pinyin 拼音 声调 元音")
    for ch, zh, en in (
        ("ü", "ü 拼音 ü", "pinyin u with diaeresis"),
        ("ê", "ê 拼音 ê", "pinyin e with circumflex"),
        ("ń", "ń 拼音 n 阳平", "pinyin n tone 2"),
        ("ň", "ň 拼音 n 上声", "pinyin n tone 3"),
        ("ǹ", "ǹ 拼音 n 去声", "pinyin n tone 4"),
        ("ḿ", "ḿ 拼音 m 阳平", "pinyin m tone 2"),
    ):
        add_lang(entries, seen, ch, "a", "拼音", "Pinyin", zh, en, "pinyin 拼音 声调")
    for ch, zh, en in (
        ("ˉ", "声调 阴平", "pinyin tone mark 1"),
        ("ˊ", "声调 阳平", "pinyin tone mark 2"),
        ("ˇ", "声调 上声", "pinyin tone mark 3"),
        ("ˋ", "声调 去声", "pinyin tone mark 4"),
        ("·", "拼音隔音点", "pinyin middle dot"),
    ):
        add_lang(entries, seen, ch, "a", "拼音", "Pinyin", zh, en, "pinyin 拼音 声调 隔音")

    # 希腊字母：大写、小写与常见带重音/分音符变体
    greek = (
        "ΑΒΓΔΕΖΗΘΙΚΛΜΝΞΟΠΡΣΤΥΦΧΨΩ"
        "αβγδεζηθικλμνξοπρστυφχψω"
        "ςΆάΈέΉήΊίΌόΎύΏώΪΫϊϋΐΰ"
    )
    for ch in greek:
        add_lang(entries, seen, ch, "g", "希腊字母", "Greek",
                 f"希腊字母 {ch}", f"greek {unicodedata.name(ch, '').lower()}",
                 "greek greek alphabet 希腊 希腊字母 字母")

    # 越南语：拉丁字母加声调（不含 ASCII 本字）
    vn_vowels = ["a", "ă", "â", "e", "ê", "i", "o", "ô", "ơ", "u", "ư", "y"]
    vn_tones = [("", "平声", "level"), ("\u0300", "玄声", "grave"), ("\u0301", "锐声", "acute"),
                ("\u0309", "问声", "hook above"), ("\u0303", "跌声", "tilde"), ("\u0323", "重声", "dot below")]
    for v in vn_vowels:
        for mark, tzh, ten in vn_tones:
            ch = unicodedata.normalize("NFC", v + mark)
            if len(ch) != 1 or ch.isascii():
                continue
            for x in (ch, ch.upper()):
                if len(x) != 1:
                    continue
                add_lang(entries, seen, x, "v", "越南语", "Vietnamese",
                         f"越南语 {x}", f"vietnamese {unicodedata.name(x, '').lower()}",
                         "vietnamese vietnam 越南语 声调", dup=True)
    for ch, case in (("đ", "d with stroke"), ("Đ", "uppercase d with stroke")):
        add_lang(entries, seen, ch, "v", "越南语", "Vietnamese",
                 f"越南语 {ch}", f"vietnamese {case}", "vietnamese vietnam 越南语", dup=True)

    # 泰语：辅音、元音、声调符号、数字
    for cp in list(range(0x0E01, 0x0E3B)) + [0x0E3F] + list(range(0x0E40, 0x0E4F)) + list(range(0x0E50, 0x0E5A)):
        ch = chr(cp)
        if not valid(ch):
            continue
        add_lang(entries, seen, ch, "t", "泰语", "Thai",
                 f"泰语 {ch}", f"thai {unicodedata.name(ch, '').lower()}",
                 "thai thailand 泰语 字母")

    # 俄语：33 个字母的大写和小写
    for ch in "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ":
        for x in (ch, ch.lower()):
            add_lang(entries, seen, x, "r", "俄语", "Russian",
                     f"俄语字母 {x}", f"russian {unicodedata.name(x, '').lower()}",
                     "russian russia cyrillic 俄语 西里尔")

    # 日文假名：同类连续排（清音、小假名、浊音、半浊音），避免按码位把小假名/浊音插在清音中间
    kasmall = set("ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶ")
    kavoice = set("がぎぐげござじずぜぞだぢづでどばびぶべぼゔゞガギグゲゴザジズゼゾダヂヅデドバビブベボヴヷヸヹヺヾ")
    kasemi = set("ぱぴぷぺぽパピプペポ")
    kasym = set("・ーヽゝゟヿ")

    def kagrp(ch):
        if ch in kasemi:
            return 3
        if ch in kavoice:
            return 2
        if ch in kasmall or "SMALL" in unicodedata.name(ch, ""):
            return 1
        if ch in kasym:
            return 4
        return 0

    kacps = list(range(0x3041, 0x3097)) + [0x309D, 0x309E, 0x309F] + list(range(0x30A1, 0x3100))
    for ch in sorted((chr(cp) for cp in kacps), key=lambda c: (kagrp(c), ord(c))):
        if not valid(ch):
            continue
        add_lang(entries, seen, ch, "k", "日文假名", "Japanese Kana",
                 f"日文假名 {ch}", f"japanese {unicodedata.name(ch, '').lower()}",
                 "japanese kana hiragana katakana 日文 假名 平假名 片假名")

    # 注音符号（台湾）：声母、韵母、介音，以及注音扩展和声调符号
    for cp in list(range(0x3105, 0x3130)) + list(range(0x31A0, 0x31C0)):
        ch = chr(cp)
        if not valid(ch):
            continue
        add_lang(entries, seen, ch, "z", "注音符号", "Bopomofo",
                 f"注音符号 {ch}", f"bopomofo {unicodedata.name(ch, '').lower()}",
                 "bopomofo zhuyin 注音 注音符号 台湾")
    for ch, zh, en in (("ˉ", "注音 阴平", "bopomofo tone 1"),
                       ("ˊ", "注音 阳平", "bopomofo tone 2"),
                       ("ˇ", "注音 上声", "bopomofo tone 3"),
                       ("ˋ", "注音 去声", "bopomofo tone 4"),
                       ("˙", "注音 轻声", "bopomofo neutral tone")):
        add_lang(entries, seen, ch, "z", "注音符号", "Bopomofo", zh, en,
                 "bopomofo zhuyin 注音 声调", dup=True)



def main():
    entries = []
    seen = set()

    # 表情
    raw = open(EMOJI_JS, encoding="utf-8").read()
    m = re.search(r"SK\.emojidata\s*=\s*(\{.*\})\s*;", raw, re.S)
    data = json.loads(m.group(1))
    groups = data["g"]
    subs = data["s"]
    for row in data["r"]:
        text, en, zh, kwen, kwzh, gi, si = row
        gzh = groups[gi][1] + " · " + subs[si][1]
        gen = groups[gi][0] + " · " + subs[si][0]
        if text in seen:
            continue
        seen.add(text)
        entries.append([text, "e", gzh, gen, zh, en, kwen + " | " + kwzh, len(entries)])

    # 拼音、越南语、泰语、俄语（都不到 200 个），放在表情之后、通用符号之前
    addlang(entries, seen)

    # 已有符号数据
    raw = open(SYM_JS, encoding="utf-8").read()
    sym = json.loads(re.search(r"SK\.symname\s*=\s*(\{.*\})\s*;", raw, re.S).group(1))
    for cp, zh, en in sym["r"]:
        ch = chr(cp)
        if ch in seen or not valid(ch):
            continue
        seen.add(ch)
        gzh, gen = block_of(cp)
        entries.append([ch, extra_cat(cp), gzh, gen, OVERRIDE.get(cp, zh), en, "", len(entries)])

    # 补充块
    scopes = [
        (0x21, 0x7E), (0xA1, 0xBF), (0xD7, 0xD7), (0xF7, 0xF7),
        (0x2000, 0x206F), (0x2070, 0x209F), (0x2300, 0x245F),
        (0x2E00, 0x2E7F), (0x3000, 0x303F), (0x3200, 0x32FF),
        (0x3300, 0x33FF), (0xFE10, 0xFE1F), (0xFE30, 0xFE6F),
        (0xFF00, 0xFFEF), (0x1F100, 0x1F1FF), (0x1F200, 0x1F2FF),
        (0x1F800, 0x1F8FF), (0x1FB00, 0x1FBFF),
    ]
    for a, b in scopes:
        for cp in range(a, b + 1):
            ch = chr(cp)
            if ch in seen or not valid(ch):
                continue
            if 0x1F1E6 <= cp <= 0x1F1FF:
                continue
            cat = unicodedata.category(ch)
            if a == 0x21 or a == 0xA1 or a == 0xD7 or a == 0xF7:
                if cat[0] not in "PSN":
                    continue
            elif a == 0x2000:
                if cat[0] not in "PS":
                    continue
            elif a == 0x3000:
                if cat[0] not in "PSNLM":
                    continue
            elif a == 0xFF00:
                # 全角字母/数字不进；全角标点和符号进
                if cat[0] not in "PS":
                    continue
            elif a == 0x1F100:
                if cat[0] not in "NS":
                    continue
            else:
                if cat[0] not in "PSN":
                    continue
            en = unicodedata.name(ch, "")
            if not en:
                continue
            seen.add(ch)
            gzh, gen = block_of(cp)
            entries.append([ch, extra_cat(cp), gzh, gen, extra_zh(cp, ch, en), en, "", len(entries)])

    apply_reclass(entries)

    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        imgi = 0
        for e in entries:
            img = -1
            if len(e) > 8:
                img = e[8]
            elif e[1] == "e":
                img = imgi
                imgi += 1
            f.write("\t".join(x if isinstance(x, str) else str(x) for x in e) + "\t" + str(img) + "\n")

    print("entries", len(entries))
    counts = {}
    for e in entries:
        counts[e[1]] = counts.get(e[1], 0) + 1
    print("by cat", counts)
    print("with zh", sum(1 for e in entries if e[4]))
    print("without zh", sum(1 for e in entries if not e[4]))
    print("size", len(open(OUT, "rb").read()))


if __name__ == "__main__":
    main()
