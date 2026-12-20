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
for i in range(10):
    OVERRIDE[0x2776 + i] = "黑底带圈数字%d" % (i + 1)
    OVERRIDE[0x2780 + i] = "带圈无衬线数字%d" % (i + 1)
    OVERRIDE[0x278A + i] = "黑底带圈无衬线数字%d" % (i + 1)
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
        if 0x2776 <= cp <= 0x2793:
            return "o", None, None
        if 0x2460 <= cp <= 0x24FF or 0x1F100 <= cp <= 0x1F1E5:
            if unicodedata.category(ch) == "No":
                return "o", None, None
            return "l", None, None
        if (0x3220 <= cp <= 0x3229 or 0x3248 <= cp <= 0x324F
                or 0x3251 <= cp <= 0x325F or 0x3280 <= cp <= 0x3289
                or 0x32B1 <= cp <= 0x32BF):
            return "o", None, None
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


TELEGRAPH_NUMS = {w: i for i, w in enumerate(
    "ZERO ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE TEN ELEVEN TWELVE THIRTEEN "
    "FOURTEEN FIFTEEN SIXTEEN SEVENTEEN EIGHTEEN NINETEEN".split())}
for _tens, _base in (("TWENTY", 20), ("THIRTY", 30), ("FORTY", 40), ("FIFTY", 50),
                     ("SIXTY", 60), ("SEVENTY", 70), ("EIGHTY", 80), ("NINETY", 90)):
    TELEGRAPH_NUMS[_tens] = _base
    for _i, _w in enumerate("ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE".split(), 1):
        TELEGRAPH_NUMS[_tens + "-" + _w] = _base + _i
CN_NUMS = dict(zip("ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE TEN".split(), "一二三四五六七八九十"))


def wordnum(s):
    return TELEGRAPH_NUMS.get(s.replace(" ", "-"))


def derived_zh(cp, ch, en):
    if cp in OVERRIDE:
        return OVERRIDE[cp]
    if cp in ZH:
        return ZH[cp]
    if cp in UNIT_ZH:
        return UNIT_ZH[cp]
    m = re.match(r"IDEOGRAPHIC TELEGRAPH SYMBOL FOR (HOUR|DAY) (.+)$", en)
    if m:
        num = wordnum(m.group(2))
        if num is not None:
            return str(num) + ("点" if m.group(1) == "HOUR" else "号")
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
        return "带圈汉字" + CN_NUMS.get(m.group(1), m.group(1))
    m = re.match(r"CIRCLED NUMBER (.+?) ON BLACK SQUARE", en)
    if m:
        num = wordnum(m.group(1))
        return "黑底带圈数字" + (str(num) if num is not None else m.group(1).lower())
    m = re.match(r"CIRCLED NUMBER (.+)", en)
    if m:
        num = wordnum(m.group(1))
        return "带圈数字" + (str(num) if num is not None else m.group(1).lower())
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



IPA_ZH = {
    0x0250: "次开央元音 ɐ", 0x0251: "开后不圆唇元音 ɑ", 0x0252: "开后圆唇元音 ɒ",
    0x0253: "浊双唇内爆音 ɓ", 0x0254: "半开后圆唇元音 ɔ", 0x0255: "清龈腭擦音 ɕ",
    0x0256: "浊卷舌塞音 ɖ", 0x0257: "浊齿龈内爆音 ɗ", 0x0258: "半闭央不圆唇元音 ɘ",
    0x0259: "中央元音（schwa） ə", 0x025A: "卷舌中央元音 ɚ", 0x025B: "半开前不圆唇元音 ɛ",
    0x025C: "半开央不圆唇元音 ɜ", 0x025D: "卷舌半开央元音 ɝ", 0x025E: "半开央圆唇元音 ɞ",
    0x025F: "浊硬腭塞音 ɟ", 0x0260: "浊软腭内爆音 ɠ", 0x0261: "浊软腭塞音 ɡ",
    0x0262: "浊小舌塞音 ɢ", 0x0263: "浊软腭擦音 ɣ", 0x0264: "半闭后不圆唇元音 ɤ",
    0x0265: "浊硬腭近音（半元音） ɥ", 0x0266: "浊声门擦音 ɦ", 0x0267: "清硬腭-软腭擦音 ɧ",
    0x0268: "闭央不圆唇元音 ɨ", 0x0269: "次闭前不圆唇元音 ɩ", 0x026A: "次闭次前不圆唇元音 ɪ",
    0x026B: "软腭化齿龈边音 ɫ", 0x026C: "清齿龈边擦音 ɬ", 0x026D: "卷舌边近音 ɭ",
    0x026E: "浊齿龈边擦音 ɮ", 0x026F: "闭后不圆唇元音 ɯ", 0x0270: "浊软腭近音 ɰ",
    0x0271: "唇齿鼻音 ɱ", 0x0272: "硬腭鼻音 ɲ", 0x0273: "卷舌鼻音 ɳ",
    0x0274: "小舌鼻音 ɴ", 0x0275: "半闭央圆唇元音 ɵ", 0x0276: "开前圆唇元音 ɶ",
    0x0277: "闭后圆唇元音（旧） ɷ", 0x0278: "清双唇擦音 ɸ", 0x0279: "齿龈近音 ɹ",
    0x027A: "齿龈边闪音 ɺ", 0x027B: "卷舌近音 ɻ", 0x027C: "长齿龈闪音（旧） ɼ",
    0x027D: "卷舌闪音 ɽ", 0x027E: "齿龈闪音 ɾ", 0x027F: "音节化浊齿龈擦音（旧） ɿ",
    0x0280: "浊小舌颤音 ʀ", 0x0281: "浊小舌擦音 ʁ", 0x0282: "清卷舌擦音 ʂ",
    0x0283: "清龈后擦音 ʃ", 0x0284: "浊硬腭内爆音 ʄ", 0x0285: "音节化卷舌元音（旧） ʅ",
    0x0286: "浊龈腭颤音（旧） ʆ", 0x0287: "清齿内爆音（旧） ʇ", 0x0288: "清卷舌塞音 ʈ",
    0x0289: "闭央圆唇元音 ʉ", 0x028A: "次闭次后圆唇元音 ʊ", 0x028B: "唇齿近音 ʋ",
    0x028C: "半开后不圆唇元音 ʌ", 0x028D: "清双唇软腭擦音 ʍ", 0x028E: "硬腭边近音 ʎ",
    0x028F: "次闭前圆唇元音 ʏ", 0x0290: "浊卷舌擦音 ʐ", 0x0291: "浊龈腭擦音 ʑ",
    0x0292: "浊龈后擦音 ʒ", 0x0293: "浊龈腭擦音（旧） ʓ", 0x0294: "声门塞音 ʔ",
    0x0295: "浊咽擦音 ʕ", 0x0296: "会厌塞音 ʖ", 0x0297: "齿龈搭嘴音 ʗ",
    0x0298: "双唇搭嘴音 ʘ", 0x0299: "双唇颤音 ʙ", 0x029A: "闭开前圆唇元音（旧） ʚ",
    0x029B: "浊小舌内爆音 ʛ", 0x029C: "清会厌擦音 ʜ", 0x029D: "浊硬腭擦音 ʝ",
    0x029E: "软腭搭嘴音（旧） ʞ", 0x029F: "软腭边近音 ʟ", 0x02A0: "清会厌内爆音（旧） ʠ",
    0x02A1: "会厌塞音 ʡ", 0x02A2: "浊会厌擦音 ʢ", 0x02A3: "浊齿龈塞擦音 ʣ",
    0x02A4: "浊龈后塞擦音 ʤ", 0x02A5: "浊龈腭塞擦音 ʥ", 0x02A6: "清齿龈塞擦音 ʦ",
    0x02A7: "清龈后塞擦音 ʧ", 0x02A8: "清龈腭塞擦音 ʨ", 0x02A9: "唇齿-软腭擦音 ʩ",
    0x02AA: "清齿龈边擦音 ʪ", 0x02AB: "浊齿龈边擦音 ʫ", 0x02AC: "双唇拍击音 ʬ",
    0x02AD: "齿叩音 ʭ", 0x02AE: "圆唇硬腭化齿龈闪音 ʮ", 0x02AF: "圆唇硬腭化齿龈边闪音 ʯ",
}
IPA_VOWELS = {
    0x0250, 0x0251, 0x0252, 0x0254, 0x0258, 0x0259, 0x025A, 0x025B, 0x025C, 0x025D,
    0x025E, 0x0264, 0x0268, 0x0269, 0x026A, 0x026F, 0x0275, 0x0276, 0x0277, 0x0289,
    0x028A, 0x028C, 0x028F, 0x029A,
}
MOD_ZH = {
    0x02B0: "送气符号 ʰ", 0x02B1: "浊送气符号 ʱ", 0x02B2: "硬腭化 ʲ",
    0x02B3: "卷舌化 ʳ", 0x02B4: "卷舌近音修饰 ʴ", 0x02B5: "卷舌浊擦音修饰 ʵ",
    0x02B6: "小舌化 ʶ", 0x02B7: "圆唇化 ʷ", 0x02B8: "硬腭化 ʸ",
    0x02B9: "第一角分符号 ʹ", 0x02BA: "第二角分符号 ʺ", 0x02BB: "反转撇号 ʻ",
    0x02BC: "撇号（声门化） ʼ", 0x02BD: "反向撇号 ʽ", 0x02BE: "右半环 ʾ",
    0x02BF: "左半环 ʿ", 0x02C0: "声门塞音修饰 ˀ", 0x02C1: "反向声门塞音修饰 ˁ",
    0x02C2: "左箭头修饰 ˂", 0x02C3: "右箭头修饰 ˃", 0x02C4: "上箭头修饰 ˄",
    0x02C5: "下箭头修饰 ˅", 0x02C6: "抑扬符 ˆ", 0x02C7: "倒折号 ˇ",
    0x02C8: "主重音符号 ˈ", 0x02C9: "长音符 ˉ", 0x02CA: "锐音符（阳平） ˊ",
    0x02CB: "重音符（去声） ˋ", 0x02CC: "次重音符号 ˌ", 0x02CD: "下长音符 ˍ",
    0x02CE: "下重音符 ˎ", 0x02CF: "下锐音符 ˏ", 0x02D0: "长音符 ː",
    0x02D1: "半长音符 ˑ", 0x02D2: "中右半环 ˒", 0x02D3: "中左半环 ˓",
    0x02D4: "上钉形符号 ˔", 0x02D5: "下钉形符号 ˕", 0x02D6: "加号修饰 ˖",
    0x02D7: "减号修饰 ˗", 0x02D8: "短音符 ˘", 0x02D9: "上点 ˙",
    0x02DA: "上圆环 ˚", 0x02DB: "反尾形符 ˛", 0x02DC: "小波浪号 ˜",
    0x02DD: "双锐音符 ˝", 0x02DE: "卷舌钩 ˞", 0x02DF: "交叉重音 ˟",
    0x02E0: "软腭化 ˠ", 0x02E1: "边音化 ˡ", 0x02E2: "s 修饰 ˢ",
    0x02E3: "清化 ˣ", 0x02E4: "咽化 ˤ", 0x02E5: "超高平调 ˥",
    0x02E6: "高平调 ˦", 0x02E7: "中平调 ˧", 0x02E8: "低平调 ˨",
    0x02E9: "超低平调 ˩", 0x02EA: "阴去调 ˪", 0x02EB: "阳去调 ˫",
    0x02EC: "浊化标记 ˬ", 0x02ED: "不送气标记 ˭", 0x02EE: "双撇号 ˮ",
    0x02EF: "下箭头修饰 ˯", 0x02F0: "上箭头修饰 ˰", 0x02F1: "左下箭头修饰 ˱",
    0x02F2: "右下箭头修饰 ˲", 0x02F3: "低圆环 ˳", 0x02F4: "中重音符 ˴",
    0x02F5: "中双重音符 ˵", 0x02F6: "中双锐音符 ˶", 0x02F7: "低波浪号 ˷",
    0x02F8: "升高冒号 ˸", 0x02F9: "高调开始 ˹", 0x02FA: "高调结束 ˺",
    0x02FB: "低调开始 ˻", 0x02FC: "低调结束 ˼", 0x02FD: "搁板符号 ˽",
    0x02FE: "开搁板符号 ˾", 0x02FF: "左下箭头 ˿",
}
MOD_KW = {
    0x02B0: "送气", 0x02B2: "硬腭化", 0x02B3: "卷舌", 0x02B7: "圆唇化",
    0x02C8: "重音 主重音", 0x02CC: "重音 次重音", 0x02D0: "长音 长元音",
    0x02D1: "半长音", 0x02DE: "卷舌化", 0x02E0: "软腭化", 0x02E3: "清化",
    0x02E4: "咽化", 0x02E5: "声调 调值 五度标记法", 0x02E6: "声调 调值 五度标记法",
    0x02E7: "声调 调值 五度标记法", 0x02E8: "声调 调值 五度标记法",
    0x02E9: "声调 调值 五度标记法", 0x02EC: "浊化", 0x02ED: "不送气",
}

# 英语音标：英式 DJ 48 个（20 元音 + 28 辅音）、美式 KK 41 个（17 元音 + 24 辅音）
DJ_VOWELS = [
    ("iː", "长元音 iː（see）", "DJ long vowel iː (see)", "长元音 单元音 元音"),
    ("ɪ", "短元音 ɪ（sit）", "DJ short vowel ɪ (sit)", "短元音 单元音 元音"),
    ("e", "短元音 e（bed）", "DJ short vowel e (bed)", "短元音 单元音 元音"),
    ("æ", "短元音 æ（cat）", "DJ short vowel æ (cat)", "短元音 单元音 元音"),
    ("ɑː", "长元音 ɑː（car）", "DJ long vowel ɑː (car)", "长元音 单元音 元音"),
    ("ɒ", "短元音 ɒ（hot）", "DJ short vowel ɒ (hot)", "短元音 单元音 元音"),
    ("ɔː", "长元音 ɔː（saw）", "DJ long vowel ɔː (saw)", "长元音 单元音 元音"),
    ("ʊ", "短元音 ʊ（book）", "DJ short vowel ʊ (book)", "短元音 单元音 元音"),
    ("uː", "长元音 uː（too）", "DJ long vowel uː (too)", "长元音 单元音 元音"),
    ("ʌ", "短元音 ʌ（cup）", "DJ short vowel ʌ (cup)", "短元音 单元音 元音"),
    ("ɜː", "长元音 ɜː（bird）", "DJ long vowel ɜː (bird)", "长元音 单元音 元音"),
    ("ə", "中央元音 ə（about）", "DJ schwa ə (about)", "短元音 弱读 单元音 元音"),
    ("eɪ", "双元音 eɪ（day）", "DJ diphthong eɪ (day)", "双元音 元音"),
    ("aɪ", "双元音 aɪ（my）", "DJ diphthong aɪ (my)", "双元音 元音"),
    ("ɔɪ", "双元音 ɔɪ（boy）", "DJ diphthong ɔɪ (boy)", "双元音 元音"),
    ("əʊ", "双元音 əʊ（go）", "DJ diphthong əʊ (go)", "双元音 元音"),
    ("aʊ", "双元音 aʊ（now）", "DJ diphthong aʊ (now)", "双元音 元音"),
    ("ɪə", "双元音 ɪə（ear）", "DJ diphthong ɪə (ear)", "双元音 元音"),
    ("eə", "双元音 eə（air）", "DJ diphthong eə (air)", "双元音 元音"),
    ("ʊə", "双元音 ʊə（pure）", "DJ diphthong ʊə (pure)", "双元音 元音"),
]
DJ_CONSONANTS = [
    ("p", "清爆破音 p（pen）", "DJ voiceless plosive p (pen)", "清辅音 爆破音 辅音"),
    ("b", "浊爆破音 b（bed）", "DJ voiced plosive b (bed)", "浊辅音 爆破音 辅音"),
    ("t", "清爆破音 t（ten）", "DJ voiceless plosive t (ten)", "清辅音 爆破音 辅音"),
    ("d", "浊爆破音 d（dog）", "DJ voiced plosive d (dog)", "浊辅音 爆破音 辅音"),
    ("k", "清爆破音 k（cat）", "DJ voiceless plosive k (cat)", "清辅音 爆破音 辅音"),
    ("ɡ", "浊爆破音 ɡ（go）", "DJ voiced plosive ɡ (go)", "浊辅音 爆破音 辅音"),
    ("f", "清摩擦音 f（fan）", "DJ voiceless fricative f (fan)", "清辅音 摩擦音 辅音"),
    ("v", "浊摩擦音 v（van）", "DJ voiced fricative v (van)", "浊辅音 摩擦音 辅音"),
    ("θ", "清摩擦音 θ（think）", "DJ voiceless fricative θ (think)", "清辅音 摩擦音 辅音"),
    ("ð", "浊摩擦音 ð（this）", "DJ voiced fricative ð (this)", "浊辅音 摩擦音 辅音"),
    ("s", "清摩擦音 s（sun）", "DJ voiceless fricative s (sun)", "清辅音 摩擦音 辅音"),
    ("z", "浊摩擦音 z（zoo）", "DJ voiced fricative z (zoo)", "浊辅音 摩擦音 辅音"),
    ("ʃ", "清摩擦音 ʃ（she）", "DJ voiceless fricative ʃ (she)", "清辅音 摩擦音 辅音"),
    ("ʒ", "浊摩擦音 ʒ（vision）", "DJ voiced fricative ʒ (vision)", "浊辅音 摩擦音 辅音"),
    ("h", "清摩擦音 h（hot）", "DJ voiceless fricative h (hot)", "清辅音 摩擦音 辅音"),
    ("tʃ", "清塞擦音 tʃ（chair）", "DJ voiceless affricate tʃ (chair)", "清辅音 破擦音 辅音"),
    ("dʒ", "浊塞擦音 dʒ（join）", "DJ voiced affricate dʒ (join)", "浊辅音 破擦音 辅音"),
    ("tr", "清辅音连缀 tr（tree）", "DJ consonant cluster tr (tree)", "清辅音 破擦音 辅音"),
    ("dr", "浊辅音连缀 dr（dry）", "DJ consonant cluster dr (dry)", "浊辅音 破擦音 辅音"),
    ("ts", "清辅音连缀 ts（cats）", "DJ consonant cluster ts (cats)", "清辅音 破擦音 辅音"),
    ("dz", "浊辅音连缀 dz（beds）", "DJ consonant cluster dz (beds)", "浊辅音 破擦音 辅音"),
    ("m", "鼻音 m（man）", "DJ nasal m (man)", "浊辅音 鼻音 辅音"),
    ("n", "鼻音 n（no）", "DJ nasal n (no)", "浊辅音 鼻音 辅音"),
    ("ŋ", "鼻音 ŋ（sing）", "DJ nasal ŋ (sing)", "浊辅音 鼻音 辅音"),
    ("l", "边音 l（light）", "DJ lateral l (light)", "浊辅音 流音 边音 辅音"),
    ("r", "近音 r（red）", "DJ approximant r (red)", "浊辅音 流音 辅音"),
    ("j", "半元音 j（yes）", "DJ semivowel j (yes)", "浊辅音 半元音 辅音"),
    ("w", "半元音 w（we）", "DJ semivowel w (we)", "浊辅音 半元音 辅音"),
]
KK_VOWELS = [
    ("i", "前元音 i（seat）", "KK high front vowel i (seat)", "单元音 元音"),
    ("ɪ", "前元音 ɪ（sit）", "KK near-high front vowel ɪ (sit)", "单元音 元音"),
    ("e", "前元音 e（late）", "KK mid front vowel e (late)", "单元音 元音"),
    ("ɛ", "前元音 ɛ（bed）", "KK open-mid front vowel ɛ (bed)", "单元音 元音"),
    ("æ", "前元音 æ（cat）", "KK near-open front vowel æ (cat)", "单元音 元音"),
    ("ə", "中央元音 ə（about）", "KK schwa ə (about)", "短元音 弱读 单元音 元音"),
    ("ʌ", "中元音 ʌ（cut）", "KK open-mid central vowel ʌ (cut)", "单元音 元音"),
    ("ɝ", "卷舌元音 ɝ（bird）", "KK stressed rhotic vowel ɝ (bird)", "卷舌 单元音 元音"),
    ("ɚ", "卷舌元音 ɚ（teacher）", "KK unstressed rhotic vowel ɚ (teacher)", "卷舌 单元音 元音"),
    ("u", "后元音 u（food）", "KK high back vowel u (food)", "单元音 元音"),
    ("ʊ", "后元音 ʊ（good）", "KK near-high back vowel ʊ (good)", "单元音 元音"),
    ("o", "后元音 o（go）", "KK mid back vowel o (go)", "单元音 元音"),
    ("ɔ", "后元音 ɔ（law）", "KK open-mid back vowel ɔ (law)", "单元音 元音"),
    ("ɑ", "后元音 ɑ（hot）", "KK low back vowel ɑ (hot)", "单元音 元音"),
    ("aɪ", "双元音 aɪ（bike）", "KK diphthong aɪ (bike)", "双元音 元音"),
    ("aʊ", "双元音 aʊ（house）", "KK diphthong aʊ (house)", "双元音 元音"),
    ("ɔɪ", "双元音 ɔɪ（boy）", "KK diphthong ɔɪ (boy)", "双元音 元音"),
]
KK_CONSONANTS = [
    ("p", "清爆破音 p（pen）", "KK voiceless plosive p (pen)", "清辅音 爆破音 辅音"),
    ("b", "浊爆破音 b（bed）", "KK voiced plosive b (bed)", "浊辅音 爆破音 辅音"),
    ("t", "清爆破音 t（ten）", "KK voiceless plosive t (ten)", "清辅音 爆破音 辅音"),
    ("d", "浊爆破音 d（day）", "KK voiced plosive d (day)", "浊辅音 爆破音 辅音"),
    ("k", "清爆破音 k（cap）", "KK voiceless plosive k (cap)", "清辅音 爆破音 辅音"),
    ("ɡ", "浊爆破音 ɡ（go）", "KK voiced plosive ɡ (go)", "浊辅音 爆破音 辅音"),
    ("f", "清摩擦音 f（fan）", "KK voiceless fricative f (fan)", "清辅音 摩擦音 辅音"),
    ("v", "浊摩擦音 v（van）", "KK voiced fricative v (van)", "浊辅音 摩擦音 辅音"),
    ("θ", "清摩擦音 θ（think）", "KK voiceless fricative θ (think)", "清辅音 摩擦音 辅音"),
    ("ð", "浊摩擦音 ð（this）", "KK voiced fricative ð (this)", "浊辅音 摩擦音 辅音"),
    ("s", "清摩擦音 s（say）", "KK voiceless fricative s (say)", "清辅音 摩擦音 辅音"),
    ("z", "浊摩擦音 z（zone）", "KK voiced fricative z (zone)", "浊辅音 摩擦音 辅音"),
    ("ʃ", "清摩擦音 ʃ（she）", "KK voiceless fricative ʃ (she)", "清辅音 摩擦音 辅音"),
    ("ʒ", "浊摩擦音 ʒ（vision）", "KK voiced fricative ʒ (vision)", "浊辅音 摩擦音 辅音"),
    ("h", "清摩擦音 h（hot）", "KK voiceless fricative h (hot)", "清辅音 摩擦音 辅音"),
    ("tʃ", "清塞擦音 tʃ（chair）", "KK voiceless affricate tʃ (chair)", "清辅音 破擦音 辅音"),
    ("dʒ", "浊塞擦音 dʒ（joy）", "KK voiced affricate dʒ (joy)", "浊辅音 破擦音 辅音"),
    ("m", "鼻音 m（man）", "KK nasal m (man)", "浊辅音 鼻音 辅音"),
    ("n", "鼻音 n（night）", "KK nasal n (night)", "浊辅音 鼻音 辅音"),
    ("ŋ", "鼻音 ŋ（sing）", "KK nasal ŋ (sing)", "浊辅音 鼻音 辅音"),
    ("l", "流音 l（light）", "KK liquid l (light)", "浊辅音 流音 辅音"),
    ("r", "流音 r（red）", "KK liquid r (red)", "浊辅音 流音 辅音"),
    ("j", "半元音 j（yes）", "KK semivowel j (yes)", "浊辅音 半元音 辅音"),
    ("w", "半元音 w（we）", "KK semivowel w (we)", "浊辅音 半元音 辅音"),
]


def addphonetic(entries, seen):
    # IPA 扩展区：元音、辅音和变音符号
    for cp in range(0x0250, 0x02B0):
        ch = chr(cp)
        if unicodedata.category(ch)[0] in "CZ":
            continue
        en = unicodedata.name(ch, "").lower()
        zh = IPA_ZH.get(cp, "IPA 音标 " + ch)
        kw = "ipa 国际音标 音标 " + ("元音" if cp in IPA_VOWELS else "辅音")
        add_lang(entries, seen, ch, "I", "IPA 音标", "IPA Symbols", zh, en, kw, dup=True)

    # 修饰字母：送气、重音、长音、声调等
    for cp in range(0x02B0, 0x0300):
        ch = chr(cp)
        if unicodedata.category(ch)[0] in "CZ":
            continue
        en = unicodedata.name(ch, "").lower()
        zh = MOD_ZH.get(cp, "IPA 修饰字母 " + ch)
        kw = ("ipa 国际音标 音标 修饰字母 " + MOD_KW.get(cp, "")).strip()
        add_lang(entries, seen, ch, "I", "IPA 修饰字母", "IPA Modifier Letters", zh, en, kw, dup=True)

    # 英语音标：英式 DJ 与美式 KK 两个体系，每项直接插入完整音标
    def addset(items, gzh, gen, tag):
        for text, zh, en, kw in items:
            add_lang(entries, seen, text, "I", gzh, gen, zh, en,
                     kw + " " + tag + " " + text, dup=True)

    addset(DJ_VOWELS, "英式音标 DJ 元音", "British DJ Vowels", "dj 英式音标 英语音标")
    addset(DJ_CONSONANTS, "英式音标 DJ 辅音", "British DJ Consonants", "dj 英式音标 英语音标")
    addset(KK_VOWELS, "美式音标 KK 元音", "American KK Vowels", "kk 美式音标 英语音标")
    addset(KK_CONSONANTS, "美式音标 KK 辅音", "American KK Consonants", "kk 美式音标 英语音标")


# 英文字母：全角英文字母、字母上下标、区域指示符（不含基本 a-z、A-Z）；另补音标补充、全角数字、半角假名
def addlatin(entries, seen):
    def add(ch, cat, gzh, gen, zh, en, kw):
        add_lang(entries, seen, ch, cat, gzh, gen, zh, en, kw, dup=True)

    # 全角英文字母：大写 A-Z、小写 a-z
    for cp in range(0xFF21, 0xFF3B):
        ch = chr(cp)
        add(ch, "F", "全角ASCII", "Fullwidth ASCII",
            "全角大写 " + ch, unicodedata.name(ch, "").lower(), "全角 ascii 英文 字母 大写 fullwidth letter")
    for cp in range(0xFF41, 0xFF5B):
        ch = chr(cp)
        add(ch, "F", "全角ASCII", "Fullwidth ASCII",
            "全角小写 " + ch, unicodedata.name(ch, "").lower(), "全角 ascii 英文 字母 小写 fullwidth letter")

    # 字母上下标（U+2070 块补齐的字母形式）
    for cp in (0x2071, 0x207F):
        ch = chr(cp)
        add(ch, "E", "字母上下标", "Letter Super/Subscripts",
            "上标字母 " + ch, unicodedata.name(ch, "").lower(), "上标 下标 字母 superscript latin letter")
    for cp in range(0x2090, 0x209D):
        ch = chr(cp)
        zh = "下标字母 " + ch + ("（schwa）" if cp == 0x2094 else "")
        add(ch, "E", "字母上下标", "Letter Super/Subscripts",
            zh, unicodedata.name(ch, "").lower(), "上标 下标 字母 subscript latin letter")

    # 区域指示符（国旗字母组件）A-Z
    for cp in range(0x1F1E6, 0x1F200):
        ch = chr(cp)
        add(ch, "E", "区域指示符", "Regional Indicators",
            "区域指示符 " + ch, unicodedata.name(ch, "").lower(), "区域指示符 国旗 字母 regional indicator flag")

    # 音标符号补充：Phonetic Extensions + Phonetic Extensions Supplement
    for a, b in ((0x1D00, 0x1D80), (0x1D80, 0x1DC0)):
        for cp in range(a, b):
            ch = chr(cp)
            if unicodedata.category(ch)[0] not in "LNPS":
                continue
            add(ch, "I", "音标符号补充", "Phonetic Extensions",
                "音标补充 " + ch, unicodedata.name(ch, "").lower(),
                "ipa 国际音标 音标 补充 音标符号补充 phonetic extension")

    # 全角ASCII 里的全角数字 ０-９
    for cp in range(0xFF10, 0xFF1A):
        ch = chr(cp)
        add(ch, "F", "全角ASCII", "Fullwidth ASCII",
            "全角数字" + str(cp - 0xFF10), unicodedata.name(ch, "").lower(), "全角 ascii 全角数字 数字 fullwidth digit")

    # 日文假名：半角片假名（含长音符、浊音、半浊音符）
    for cp in range(0xFF66, 0xFFA0):
        ch = chr(cp)
        if unicodedata.category(ch) in ("Cn", "Co", "Cs"):
            continue
        add(ch, "k", "半角假名", "Halfwidth Kana",
            "半角假名 " + ch, unicodedata.name(ch, "").lower(),
            "japanese kana katakana halfwidth 半角 假名 片假名")


# 新增分类：数学字母数字、盲文、多米诺牌、埃及圣书体
MATH_STYLES = (
    ("SANS-SERIF BOLD ITALIC", "无衬线粗斜体"),
    ("SANS-SERIF BOLD", "无衬线粗体"),
    ("SANS-SERIF ITALIC", "无衬线斜体"),
    ("BOLD ITALIC", "粗斜体"), ("BOLD SCRIPT", "粗手写体"), ("BOLD FRAKTUR", "粗哥特体"),
    ("SANS-SERIF", "无衬线体"), ("DOUBLE-STRUCK", "双线体"), ("MONOSPACE", "等宽体"),
    ("ITALIC", "斜体"), ("SCRIPT", "手写体"), ("FRAKTUR", "哥特体"), ("BOLD", "粗体"),
)


def addnewcats(entries, seen):
    # 数学字母数字：粗体、斜体、手写体、哥特体、双线体、无衬线体、等宽体等
    for cp in range(0x1D400, 0x1D800):
        ch = chr(cp)
        if unicodedata.category(ch)[0] not in "LNS":
            continue
        nm = unicodedata.name(ch, "")
        if not nm:
            continue
        rest = nm[len("MATHEMATICAL "):] if nm.startswith("MATHEMATICAL ") else nm
        style_zh = ""
        for key, zhv in MATH_STYLES:
            if rest.startswith(key + " "):
                style_zh = zhv
                break
        zh = ("数学" + style_zh + " ") + ch if style_zh else ("数学字母 " + ch)
        kw = ("数学字母 数学字母数字 字母数字 " + style_zh + " mathematical alphanumeric letter digit").strip()
        add_lang(entries, seen, ch, "M", "数学字母数字", "Mathematical Alphanumeric Symbols",
                 zh, nm.lower(), kw, dup=True)

    # 盲文：U+2800-U+28FF
    for cp in range(0x2800, 0x2900):
        ch = chr(cp)
        if unicodedata.category(ch)[0] not in "LNPS":
            continue
        nm = unicodedata.name(ch, "")
        if not nm:
            continue
        tail = nm.replace("BRAILLE PATTERN ", "")
        if tail == "BLANK":
            zh = "盲文 空白"
        elif tail.startswith("DOTS-"):
            zh = "盲文 点 " + tail[5:]
        else:
            zh = "盲文 " + ch
        add_lang(entries, seen, ch, "B", "盲文", "Braille Patterns",
                 zh, nm.lower(), "盲文 点字 凸点 braille pattern dots", dup=True)

    # 多米诺牌：U+1F030-U+1F09F
    for cp in range(0x1F030, 0x1F0A0):
        ch = chr(cp)
        if unicodedata.category(ch)[0] not in "LNS":
            continue
        nm = unicodedata.name(ch, "")
        if not nm:
            continue
        zh = "多米诺牌 " + ch
        m = __import__("re").match(r"DOMINO TILE (HORIZONTAL|VERTICAL)-(\d\d)-(\d\d)", nm)
        if m:
            zh = "多米诺牌 " + ("横" if m.group(1) == "HORIZONTAL" else "竖") + " " + m.group(2) + "-" + m.group(3)
        elif nm.endswith("BACK"):
            zh = "多米诺牌 " + ("横" if "HORIZONTAL" in nm else "竖") + " 背面"
        add_lang(entries, seen, ch, "D", "多米诺牌", "Domino Tiles",
                 zh, nm.lower(), "多米诺 骨牌 牌 domino tile", dup=True)

    # 埃及圣书体：U+13000-U+1345F
    for cp in range(0x13000, 0x13460):
        ch = chr(cp)
        if unicodedata.category(ch)[0] not in "LNP":
            continue
        nm = unicodedata.name(ch, "")
        if not nm:
            continue
        suffix = nm.split("EGYPTIAN HIEROGLYPH ", 1)[-1] if "EGYPTIAN HIEROGLYPH " in nm else nm
        add_lang(entries, seen, ch, "H", "埃及圣书体", "Egyptian Hieroglyphs",
                 "埃及圣书体 " + suffix, nm.lower(), "埃及 圣书体 象形文字 egyptian hieroglyph", dup=True)


EN_PUNCT = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~"
ZH_PUNCT = "，。、；：？！“”‘’（）【】《》〈〉〔〕…—·～「」『』"
JP_PUNCT = "、。・「」『』（）［］｛｝【】〈〉《》〜～…‥—―！？：；，．／＼｜｡｢｣､･"
PUNCT_ZH = {
    0x00B7: "间隔号", 0x30FB: "中点（间隔号）", 0xFF61: "半角句号",
    0xFF62: "半角左角括号", 0xFF63: "半角右角括号", 0xFF64: "半角顿号", 0xFF65: "半角中点",
}
PUNCT_EN = {
    0x00B7: "MIDDLE DOT", 0x30FB: "KATAKANA MIDDLE DOT",
    0xFF61: "HALFWIDTH IDEOGRAPHIC FULL STOP", 0xFF62: "HALFWIDTH LEFT CORNER BRACKET",
    0xFF63: "HALFWIDTH RIGHT CORNER BRACKET", 0xFF64: "HALFWIDTH IDEOGRAPHIC COMMA",
    0xFF65: "HALFWIDTH KATAKANA MIDDLE DOT",
}


def addpuncts(entries, seen):
    src = {}
    for e in entries:
        if len(e[0]) == 1:
            src.setdefault(e[0], e)

    def addset(chars, cat, gzh, gen, kw):
        for ch in chars:
            cp = ord(ch)
            base = src.get(ch)
            zh = PUNCT_ZH.get(cp) or (base[4] if base else extra_zh(cp, ch, unicodedata.name(ch, "")))
            en = PUNCT_EN.get(cp) or (base[5] if base else unicodedata.name(ch, ""))
            oldkw = base[6] if base else ""
            add_lang(entries, seen, ch, cat, gzh, gen, zh, en, (oldkw + " " + kw).strip(), dup=True)

    addset(EN_PUNCT, "P", "英文标点", "English Punctuation", "English punctuation 英文标点 英文 标点")
    addset(ZH_PUNCT, "C", "中文常用标点", "Common Chinese Punctuation", "Chinese punctuation 中文常用标点 中文 标点")
    addset(JP_PUNCT, "J", "日文常用标点", "Common Japanese Punctuation", "Japanese punctuation 日文常用标点 日文 标点")


def addextras(entries, seen):
    for a, b in ((0x1F300, 0x1F5FF), (0x1F680, 0x1F6FF), (0x1F900, 0x1F9FF)):
        for cp in range(a, b + 1):
            ch = chr(cp)
            if unicodedata.category(ch) == "Cn" or not unicodedata.name(ch, ""):
                continue
            if ch in seen or ch + "\ufe0f" in seen or ch + "\ufe0e" in seen:
                continue
            nm = unicodedata.name(ch, "")
            if "EMOJI MODIFIER" in nm or "EMOJI COMPONENT" in nm:
                gzh, gen = "人物和身体", "People & Body"
            else:
                gzh, gen = "符号", "Symbols"
            add_lang(entries, seen, ch, "e", gzh, gen, "", nm.lower(),
                     "emoji 表情 象形 补充 pictograph symbol", dup=True)

    for cp in range(0x1D300, 0x1D360):
        ch = chr(cp)
        nm = unicodedata.name(ch, "")
        if not nm:
            continue
        add_lang(entries, seen, ch, "b", "卦象", "Hexagrams", "", nm.lower(),
                 "太玄经 太玄 卦象 符号 tai xuan jing monogram digram trigram tetragram", dup=True)

    for cp in list(range(0x16A0, 0x16EB)) + list(range(0x16F1, 0x16F9)):
        ch = chr(cp)
        nm = unicodedata.name(ch, "")
        if not nm:
            continue
        zh = "卢恩文 " + nm.replace("RUNIC LETTER ", "").lower()
        add_lang(entries, seen, ch, "R", "卢恩文", "Runic", zh, nm.lower(),
                 "runic rune 卢恩 卢恩文 卢恩字母", dup=True)


# 音标符号（IPA 国际音标 + 英语音标 DJ/KK）：在补充块之后追加，不影响通用符号原有的归属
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

    addphonetic(entries, seen)
    addlatin(entries, seen)
    addnewcats(entries, seen)
    apply_reclass(entries)

    # 带圈数字：补充区、装饰符号区的带圈数字并进主块同一组
    for e in entries:
        if e[1] == "o":
            e[2] = "带圈字母数字"
            e[3] = "Enclosed Alphanumerics"

    # 全角ASCII：把全角英文字母、数字、符号统一归到 F 类
    for e in entries:
        if len(e[0]) == 1 and 0xFF01 <= ord(e[0]) <= 0xFF5E:
            e[1] = "F"
            e[2] = "全角ASCII"
            e[3] = "Fullwidth ASCII"

    addpuncts(entries, seen)
    addextras(entries, seen)

    # 中日韩兼容字符：从符号移到文字下的 K 类
    for e in entries:
        if e[1] == "y" and e[2] == "中日韩兼容字符":
            e[1] = "K"

    # 序号：电报时间点 1-24 点、日期 1-31 号单列
    for e in entries:
        if len(e[0]) == 1 and e[1] == "K":
            cp = ord(e[0])
            if 0x3359 <= cp <= 0x3370:
                e[1], e[2], e[3] = "S", "序号", "Serial Numbers"
                e[6] = "序号 时间 点 电报"
            elif 0x33E0 <= cp <= 0x33FE:
                e[1], e[2], e[3] = "S", "序号", "Serial Numbers"
                e[6] = "序号 日期 号 电报"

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
