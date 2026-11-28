using System;
using System.Collections.Generic;
using System.Text;

namespace ScreenKit;

/// <summary>labs() 的标签表。字段名和 u-jverb.js 的键一一对应，方便对照。</summary>
sealed class JpConjLabels {
	public string dict, masu, masen, mashita, masend;
	public string nai, nakatta, nakute, naide;
	public string te, ta, tara, ba;
	public string cmd, nasai, na, tamae, stop, vol, pot;
	public string pas, cau, cap, tai, takatta, takunai;
	public string c1, c2, c3s, c3k, c3z;
	public string iku;
	public string gson, gken, gtei;
	public string son, sonm, sonr, sonrm, kud;
	public string ken, kenm, itas, itasm;
	public string tei, teim;
	public string bad2, bad3, bad1;
	public string teiru;
	public string aux, auxte, auxpol;
	public string ngara, tsutsu, tsutsuaru;
	public string tagaru, tagaranai, yagaru;
	public string sugiru, suginai, yasui, nikui;
	public string souda, souni;
	public string kiru, kireru, au;
	public string kakeru, kakaru, sokonau;
	public string teoku, teshimau, temiru, tearu;
	public string tekuru, teiku, tekudasai;
	public string mashou, mashouka, masenka;
	public string teita, teinai, teimasu, teshimatta, tewa;
	public string nakereba, nakucha, noda, terasshai;
	public string rough, zo, ze, wa, sa, me, kke, mon, tekure, kusaru, koku;
	public string end, endyo, enddesuyo, endne, enddesune, endyone, enddesuyone, endwayo, endno, endkana, endkashira, endkoto;
	public string reg, jdegozaru, jdearimasu, jnya, jnanoda, jdesuwa, jnoja, jssu, jssho, jjan, jnari, jdesourou, jojaru;
	public string jane, njane, kayo, nokayo, jyan, jnet, nakune, dato;
	public string ai, an, nn, badai;
	public string pol, polneg, polpast, polpastneg, ugoza, ogoza;
	public string nainodesu;
	public string adv, naru, rentai, ume;
	public string emph, tteba, kune, kutte;
	public string garu, tamaranai, kucha;
	public string darou, karou, deshou, tarou, dearu;
	public string nda, nanda, tte;
	public string evid, tasouda, rashii, youda;
	public string mitaida, kamoshirenai, hazuda;
	public string kchigai, ktono, ktoka, kktite;
	public string kppoi, kge, kkehai;
	public string duty, wake, wakenai, beki;
	public string bekinai, monoda, kotoda, tsumori, yotei;
	public string degree, gachi, kimi, ippou, bakari;
	public string tokoro1, tokoro2, tokoro3;
	public string confirm, kana, kashira, deshoune, janai, nodeha;
	public string conc, kedo, kedomo, keredo, ndakedo, ga2, noni;
	public string reason, nodakara, monode, okage;
	public string naihasei, nasa, nasage, nasasugiru;
	public string cop, degozaru, degozaimasu;
	public string degozaimashita, degozaimashou;
	public string deirassharu, deirasshaimasu;
	public string dks, dky, dth, dhi, term;
	public bool zh;
}

/// <summary>evidrows()／patternrows() 用的接续形集合。属性名对应 JS 里 k 对象的字段。</summary>
sealed class JpConjForms {
	public string plain = "", pred = "", drop = "", attrib = "", attribn = "";
	public string ren = "", ta = "", teiru = "", stem = "", neg = "", negta = "";
}

/// <summary>一个词性的变形结果（对应 JS 里 build() 内部返回的对象）。</summary>
sealed class JpConjPacked {
	public bool ok = true;
	public string err = "";
	public string plain = "", masu = "", te = "", ta = "", nai = "", sub = "", vol = "";
	public List<ConjRow> rows = new();
	/// <summary>要拼在整张表最后的行（N5~N0 句型）。</summary>
	public List<ConjRow> tail;
}

/// <summary>敬语词条（lexOf）与生产型敬语（prodOf）用的小结构。</summary>
sealed class JpConjLex {
	public string son, ken, itas, tei, kud;
	public bool only, onlyson, onlyken;
}

/// <summary>猜出来的词性：kind 对应 1／2／3／ai／an／n。</summary>
sealed class JpConjKind {
	public string Kind = "";
	public string Flag = "";
	public string Sub = "";
}

/// <summary>日语词形变化。移植自 Web/tools/u-jverb.js 的 build() 全链路，纯函数、无共享可变状态。</summary>
static class JpConj {
	/// <summary>五段动词词尾的活用表：a,i,u,e,o,て,た。</summary>
	static readonly Dictionary<string, string[]> COL = new() {
		["う"] = new[] { "わ", "い", "う", "え", "お", "って", "った" },
		["く"] = new[] { "か", "き", "く", "け", "こ", "いて", "いた" },
		["ぐ"] = new[] { "が", "ぎ", "ぐ", "げ", "ご", "いで", "いだ" },
		["す"] = new[] { "さ", "し", "す", "せ", "そ", "して", "した" },
		["つ"] = new[] { "た", "ち", "つ", "て", "と", "って", "った" },
		["ぬ"] = new[] { "な", "に", "ぬ", "ね", "の", "んで", "んだ" },
		["ぶ"] = new[] { "ば", "び", "ぶ", "べ", "ぼ", "んで", "んだ" },
		["む"] = new[] { "ま", "み", "む", "め", "も", "んで", "んだ" },
		["る"] = new[] { "ら", "り", "る", "れ", "ろ", "って", "った" },
	};

	/// <summary>ウ音便用的ア段→オ段（か→こ、が→ご、ぱ→ぽ）。ワ行保留 w（こわ＋う＝こわう），只有 弱い 例外。</summary>
	static readonly Dictionary<string, string> A2O = new() {
		["あ"] = "お", ["か"] = "こ", ["さ"] = "そ", ["た"] = "と", ["な"] = "の",
		["は"] = "ほ", ["ま"] = "も", ["や"] = "よ", ["ら"] = "ろ",
		["が"] = "ご", ["ざ"] = "ぞ", ["だ"] = "ど", ["ば"] = "ぼ", ["ぱ"] = "ぽ",
	};

	/// <summary>语干末音的イ段：该假名保留，接 ゅう（し＋う＝しゅう）。「い」单独处理（い＋う＝ゆう）。</summary>
	const string IDAN = "きしちにひみりぎじぢびぴ";

	/// <summary>直接接 う 的末音：ウ段・オ段（く＋う＝くう、よ＋う＝よう）。</summary>
	const string UODAN = "うくすつぬふむゆるぐずづぶぷ" + "おこそとのほもよろどごぞぼぽ";

	/// <summary>能接「がる」的い形容词：感情・感觉・生理这一类（说别人的感觉）。客观属性（高い・広い・新しい）、
	/// 评价（いい・悪い）不接，所以用白名单，宁可少列也不出错。汉字、假名写法都列。</summary>
	static readonly HashSet<string> GARU = new() {
		"うれしい", "嬉しい", "かなしい", "悲しい", "さびしい", "寂しい", "さみしい",
		"こわい", "怖い", "恐い", "はずかしい", "恥ずかしい", "くやしい", "悔しい",
		"ねむい", "眠い", "いたい", "痛い", "かゆい", "痒い", "だるい",
		"さむい", "寒い", "あつい", "暑い", "うるさい", "喧しい", "やかましい",
		"たのしい", "楽しい", "おかしい", "おもしろい", "面白い", "なつかしい", "懐かしい",
		"つめたい", "冷たい", "うまい", "おいしい", "まずい",
		"いや", "嫌", "きもちわるい", "気持ち悪い", "うざい",
	};

	/// <summary>不接美化语「お」的い形容词：客观属性（大小・多少・広狭・遠近・長短・太細・重軽・厚薄・深浅・新旧）、
	/// かわいい 这类词，以及 いい・ありがたい・よろしい 这些已固化成寒暄的说法。汉字、假名写法都列。</summary>
	static readonly HashSet<string> NOO = new() {
		"大きい", "おおきい", "小さい", "ちいさい", "広い", "ひろい", "狭い", "せまい",
		"多い", "おおい", "少ない", "すくない", "遠い", "とおい", "近い", "ちかい",
		"長い", "ながい", "短い", "みじかい", "太い", "ふとい", "細い", "ほそい",
		"重い", "おもい", "軽い", "かるい", "厚い", "あつい", "薄い", "うすい",
		"深い", "ふかい", "浅い", "あさい", "新しい", "あたらしい", "古い", "ふるい",
		"かわいい", "可愛い", "よろしい", "ありがたい", "弱い", "よわい",
	};

	/// <summary>网页下拉里的常见词表：g,辞书形,读音,类,flag,sub,中文,English。</summary>
	static readonly string[][] PICKS = new[] {
		new[] { "sp", "する", "する", "3", "", "suru", "做", "do" },
		new[] { "sp", "来る", "くる", "3", "", "kuru", "来", "come" },
		new[] { "sp", "信ずる", "しんずる", "3", "", "zuru", "相信 · ずる型", "believe · -zuru type" },
		new[] { "sp", "行く", "いく", "1", "iku", "", "去 · て＝って", "go · te=tte" },
		new[] { "sp", "ある", "ある", "1", "arunai", "", "有 · 否定＝ない", "exist · nai=nai" },
		new[] { "sp", "くれる", "くれる", "2", "kure", "", "给 · 命令＝くれ", "give · cmd=kure" },
		new[] { "sp", "問う", "とう", "1", "ute", "", "问 · て＝うて", "ask · te=ute" },
		new[] { "sp", "請う", "こう", "1", "ute", "", "请求 · て＝うて", "request · te=ute" },
		new[] { "sp", "なさる", "なさる", "1", "aru", "", "做 · ます＝います", "do · masu=imasu" },
		new[] { "sp", "くださる", "くださる", "1", "aru", "", "给 · ます＝います", "give · masu=imasu" },
		new[] { "sp", "いらっしゃる", "いらっしゃる", "1", "aru", "", "在/来/去 · ます＝います", "be/come/go · masu=imasu" },
		new[] { "sp", "おっしゃる", "おっしゃる", "1", "aru", "", "说 · ます＝います", "say · masu=imasu" },
		new[] { "sp", "ござる", "ござる", "1", "aru", "", "有 · ます＝います", "exist · masu=imasu" },
		new[] { "cm", "いる", "いる", "2", "", "", "在", "be" },
		new[] { "cm", "要る", "いる", "1", "", "", "需要", "need" },
		new[] { "cm", "切る", "きる", "1", "", "", "切", "cut" },
		new[] { "cm", "着る", "きる", "2", "", "", "穿", "wear" },
		new[] { "cm", "帰る", "かえる", "1", "", "", "回", "return" },
		new[] { "cm", "変える", "かえる", "2", "", "", "改变", "change" },
		new[] { "cm", "入る", "はいる", "1", "", "", "进", "enter" },
		new[] { "cm", "出る", "でる", "2", "", "", "出", "exit" },
		new[] { "cm", "走る", "はしる", "1", "", "", "跑", "run" },
		new[] { "cm", "知る", "しる", "1", "", "", "知道", "know" },
		new[] { "cm", "作る", "つくる", "1", "", "", "做", "make" },
		new[] { "cm", "取る", "とる", "1", "", "", "取", "take" },
		new[] { "cm", "乗る", "のる", "1", "", "", "乘", "ride" },
		new[] { "cm", "座る", "すわる", "1", "", "", "坐", "sit" },
		new[] { "cm", "終わる", "おわる", "1", "", "", "结束", "end" },
		new[] { "cm", "始まる", "はじまる", "1", "", "", "开始", "begin" },
		new[] { "cm", "始める", "はじめる", "2", "", "", "开始", "begin" },
		new[] { "cm", "売る", "うる", "1", "", "", "卖", "sell" },
		new[] { "cm", "送る", "おくる", "1", "", "", "送", "send" },
		new[] { "cm", "分かる", "わかる", "1", "", "", "懂", "understand" },
		new[] { "cm", "入れる", "いれる", "2", "", "", "放入", "put in" },
		new[] { "cm", "食べる", "たべる", "2", "", "", "吃", "eat" },
		new[] { "cm", "飲む", "のむ", "1", "", "", "喝", "drink" },
		new[] { "cm", "見る", "みる", "2", "", "", "看", "see" },
		new[] { "cm", "聞く", "きく", "1", "", "", "听", "hear" },
		new[] { "cm", "読む", "よむ", "1", "", "", "读", "read" },
		new[] { "cm", "書く", "かく", "1", "", "", "写", "write" },
		new[] { "cm", "話す", "はなす", "1", "", "", "说", "speak" },
		new[] { "cm", "言う", "いう", "1", "", "", "说", "say" },
		new[] { "cm", "買う", "かう", "1", "", "", "买", "buy" },
		new[] { "cm", "待つ", "まつ", "1", "", "", "等", "wait" },
		new[] { "cm", "会う", "あう", "1", "", "", "见", "meet" },
		new[] { "cm", "思う", "おもう", "1", "", "", "想", "think" },
		new[] { "cm", "できる", "できる", "2", "", "", "能", "can" },
		new[] { "cm", "勉強する", "べんきょうする", "3", "", "suru", "学习", "study" },
		new[] { "cm", "起きる", "おきる", "2", "", "", "起床", "get up" },
		new[] { "cm", "寝る", "ねる", "2", "", "", "睡觉", "sleep" },
		new[] { "cm", "教える", "おしえる", "2", "", "", "教", "teach" },
		new[] { "cm", "習う", "ならう", "1", "", "", "学", "learn" },
		new[] { "cm", "立つ", "たつ", "1", "", "", "站", "stand" },
		new[] { "cm", "出す", "だす", "1", "", "", "拿出", "take out" },
		new[] { "cm", "死ぬ", "しぬ", "1", "", "", "死", "die" },
		new[] { "cm", "泳ぐ", "およぐ", "1", "", "", "游", "swim" },
		new[] { "cm", "遊ぶ", "あそぶ", "1", "", "", "玩", "play" },
		new[] { "cm", "急ぐ", "いそぐ", "1", "", "", "急", "hurry" },
		new[] { "cm", "貸す", "かす", "1", "", "", "借出", "lend" },
		new[] { "cm", "借りる", "かりる", "2", "", "", "借入", "borrow" },
		new[] { "cm", "開ける", "あける", "2", "", "", "打开", "open" },
		new[] { "cm", "閉める", "しめる", "2", "", "", "关上", "close" },
		new[] { "cm", "働く", "はたらく", "1", "", "", "工作", "work" },
		new[] { "cm", "休む", "やすむ", "1", "", "", "休息", "rest" },
		new[] { "cm", "住む", "すむ", "1", "", "", "住", "live" },
		new[] { "cm", "呼ぶ", "よぶ", "1", "", "", "叫", "call" },
		new[] { "cm", "使う", "つかう", "1", "", "", "用", "use" },
		new[] { "cm", "見せる", "みせる", "2", "", "", "给看", "show" },
		new[] { "ai", "高い", "たかい", "ai", "", "", "高", "high" },
		new[] { "ai", "安い", "やすい", "ai", "", "", "便宜", "cheap" },
		new[] { "ai", "いい", "いい", "ai", "", "", "好 · 否定＝よくない", "good · nai=yokunai" },
		new[] { "ai", "大きい", "おおきい", "ai", "", "", "大", "big" },
		new[] { "ai", "小さい", "ちいさい", "ai", "", "", "小", "small" },
		new[] { "ai", "新しい", "あたらしい", "ai", "", "", "新", "new" },
		new[] { "ai", "暑い", "あつい", "ai", "", "", "热", "hot" },
		new[] { "ai", "かわいい", "かわいい", "ai", "", "", "可爱 · 规则变化", "cute · regular" },
		new[] { "ai", "やばい", "やばい", "ai", "", "", "糟了 · 强调＝やっば", "awful · emphatic=yabba" },
		new[] { "ai", "すごい", "すごい", "ai", "", "", "厉害 · 强调＝すっご", "amazing · emphatic=suggo" },
		new[] { "an", "静か", "しずか", "an", "", "", "安静", "quiet" },
		new[] { "an", "便利", "べんり", "an", "", "", "方便", "convenient" },
		new[] { "an", "きれい", "きれい", "an", "", "", "漂亮 · 不是い形容词", "pretty · not i-adj" },
		new[] { "an", "元気", "げんき", "an", "", "", "精神", "healthy" },
		new[] { "an", "有名", "ゆうめい", "an", "", "", "有名", "famous" },
		new[] { "an", "好き", "すき", "an", "", "", "喜欢", "like" },
		new[] { "nn", "学生", "がくせい", "n", "", "", "学生", "student" },
		new[] { "nn", "先生", "せんせい", "n", "", "", "老师", "teacher" },
		new[] { "nn", "日本人", "にほんじん", "n", "", "", "日本人", "Japanese" },
		new[] { "nn", "本", "ほん", "n", "", "", "书", "book" },
	};

	/// <summary>敬语词条：只(only)、只缺尊敬(onlySon)、只缺谦让(onlyKen)。</summary>
	static readonly Dictionary<string, JpConjLex> KEIGO = new() {
		["する"] = new JpConjLex { son = "なさる", ken = "いたす", tei = "いたす", kud = "なさってください", only = true },
		["くる"] = new JpConjLex { son = "いらっしゃる、おいでになる", ken = "参る、伺う", tei = "参る", kud = "いらしてください、お越しください", only = true },
		["いく"] = new JpConjLex { son = "いらっしゃる、おいでになる", ken = "参る、伺う", tei = "参る", kud = "いらしてください", only = true },
		["いる"] = new JpConjLex { son = "いらっしゃる、おいでになる", ken = "おる", tei = "おる", kud = "いらしてください", only = true },
		["みる"] = new JpConjLex { son = "ご覧になる", ken = "拝見する", kud = "ご覧ください", only = true },
		["いう"] = new JpConjLex { son = "おっしゃる", ken = "申す、申し上げる", tei = "申す", kud = "おっしゃってください", only = true },
		["たべる"] = new JpConjLex { son = "召し上がる", ken = "いただく", tei = "いただく", kud = "召し上がってください", onlyken = true },
		["のむ"] = new JpConjLex { son = "召し上がる", ken = "いただく", tei = "いただく", kud = "召し上がってください", onlyken = true },
		["くれる"] = new JpConjLex { son = "くださる", kud = "ください", only = true },
		["あげる"] = new JpConjLex { ken = "差し上げる", onlyken = true },
		["もらう"] = new JpConjLex { ken = "いただく、頂戴する", tei = "いただく", onlyken = true },
		["しる"] = new JpConjLex { son = "ご存じです", ken = "存じる、存じ上げる", tei = "存じる", kud = "ご存じください" },
		["おもう"] = new JpConjLex { ken = "存じる", tei = "存じる", onlyken = true },
		["きく"] = new JpConjLex { ken = "伺う" },
		["あう"] = new JpConjLex { ken = "お目にかかる", onlyken = true },
		["kiru"] = new JpConjLex { son = "お召しになる", kud = "お召しください", onlyson = true },
		["ねる"] = new JpConjLex { son = "お休みになる", kud = "お休みください", onlyson = true },
		["かりる"] = new JpConjLex { ken = "拝借する", onlyken = true },
		["よむ"] = new JpConjLex { ken = "拝読する", onlyken = true },
		["ある"] = new JpConjLex { tei = "ござる", only = true },
		["みせる"] = new JpConjLex { ken = "お目にかける", onlyken = true },
		["できる"] = new JpConjLex { son = "おできになる", kud = "おできください", only = true },
		["しぬ"] = new JpConjLex { son = "お亡くなりになる", kud = "お亡くなりください", only = true },
	};

	/// <summary>汉字写法的别名，先于假名表查。</summary>
	static readonly Dictionary<string, string> KEYALIAS = new() {
		["為る"] = "する", ["来る"] = "くる", ["來る"] = "くる", ["行く"] = "いく",
		["逝く"] = "いく", ["往く"] = "いく", ["居る"] = "いる", ["見る"] = "みる",
		["観る"] = "みる", ["言う"] = "いう", ["云う"] = "いう", ["食べる"] = "たべる",
		["飲む"] = "のむ", ["呉れる"] = "くれる", ["貰う"] = "もらう", ["知る"] = "しる",
		["思う"] = "おもう", ["聞く"] = "きく", ["訊く"] = "きく", ["会う"] = "あう",
		["着る"] = "kiru", ["寝る"] = "ねる", ["借りる"] = "かりる", ["読む"] = "よむ",
		["有る"] = "ある", ["在る"] = "ある", ["見せる"] = "みせる", ["出来る"] = "できる",
		["死ぬ"] = "しぬ",
	};

	/// <summary>假名写法的词条键。</summary>
	static readonly Dictionary<string, string> KEYKANA = new() {
		["する"] = "する", ["くる"] = "くる", ["いく"] = "いく", ["いる"] = "いる",
		["みる"] = "みる", ["いう"] = "いう", ["たべる"] = "たべる", ["のむ"] = "のむ",
		["くれる"] = "くれる", ["あげる"] = "あげる", ["もらう"] = "もらう", ["しる"] = "しる",
		["おもう"] = "おもう", ["きく"] = "きく", ["あう"] = "あう", ["ねる"] = "ねる",
		["かりる"] = "かりる", ["よむ"] = "よむ", ["ある"] = "ある", ["みせる"] = "みせる",
		["できる"] = "できる", ["しぬ"] = "しぬ",
	};

	/// <summary>入口，对应 JS 的 build(word, kind, flag, sub, lang)。read 是词典给的假名读法，可空。</summary>
	public static ConjResult Build(string word, string kind, string flag, string sub, string uiLang, string read = null) {
		var ob = splitobj(word);
		word = norm(ob.core);
		kind = kind ?? "";
		flag = flag ?? "";
		sub = sub ?? "";
		var L = labs(uiLang);
		JpConjPacked pk;
		if (kind == "ai") pk = iadj(word, L, read);
		else if (kind == "an") pk = naadj(word, L);
		else if (kind == "n") pk = nounrows(word, L);
		else if (kind == "2") pk = iszuru(word) ? zuru(word, L) : ichidan(word, L);
		else if (kind == "3") pk = surukuru(word, sub, L);
		else if (kind == "1") pk = iszuru(word) ? zuru(word, L) : godan(word, flag, L);
		else return new ConjResult { Ok = false, Err = L.bad1 };
		if (!pk.ok) return new ConjResult { Ok = false, Err = pk.err };
		var name = pk.sub == "zuru" ? L.c3z : kind == "2" ? L.c2 : kind == "3" ? (pk.sub == "kuru" ? L.c3k : L.c3s)
			: kind == "1" ? L.c1 : kind == "ai" ? L.ai : kind == "an" ? L.an : L.nn;
		if (flag == "iku" || (isiku(word) && kind == "1")) name += " · " + L.iku;
		var rows = pk.rows;
		if (kind != "ai" && kind != "an" && kind != "n") rows.AddRange(dialectrows(word, kind, pk, L));
		if (pk.tail != null) rows.AddRange(pk.tail);
		// 方言统一排在整张表的最后：N5~N0 句型在前，方言在后。
		dialectlast(L, rows);
		// 「ご飯を食べる」这种带宾语的写法：整张表都补上宾语。
		if (ob.prefix.Length > 0) {
			foreach (var r in rows) r.V = withobj(ob.prefix, r.V);
		}
		return new ConjResult { Ok = true, Head = ob.prefix + word, Name = name, Rows = rows };
	}

	/// <summary>拆出「宾语＋を」。没有宾语时 prefix 为空、core 是原词。</summary>
	static (string prefix, string core) splitobj(string s) {
		var t = new StringBuilder();
		foreach (var c in s ?? "") if (!char.IsWhiteSpace(c)) t.Append(c);
		var all = t.ToString();
		var at = all.IndexOf('を');
		if (at <= 0 || at >= all.Length - 1) return ("", all);
		return (all.Substring(0, at + 1), all.Substring(at + 1));
	}

	// 一条可能并列多个说法（用「、」分隔），每个都补上宾语。
	static string withobj(string prefix, string value) {
		if (string.IsNullOrEmpty(value)) return value;
		var parts = value.Split('、');
		for (var i = 0; i < parts.Length; i++) {
			if (parts[i].Length == 0) continue;
			if (!parts[i].StartsWith(prefix, StringComparison.Ordinal)) parts[i] = prefix + parts[i];
		}
		return string.Join("、", parts);
	}

	static void dialectlast(JpConjLabels L, List<ConjRow> rows) {
		var dia = rows.FindAll(r => isdialectgroup(L, r.G));
		if (dia.Count == 0) return;
		rows.RemoveAll(r => isdialectgroup(L, r.G));
		rows.AddRange(dia);
	}

	static bool isdialectgroup(JpConjLabels L, string g) =>
		g == L.dks || g == L.dky || g == L.dth || g == L.dhi;

	/// <summary>按词尾猜词性，对应 JS 的 guess()；猜不出返回 null。</summary>
	public static JpConjKind Guess(string word) {
		word = norm(splitobj(word).core);
		if (word.Length == 0) return null;
		var pre = findpre(word);
		if (pre != null) return new JpConjKind { Kind = pre[3], Flag = pre[4], Sub = pre[5] };
		if (iskuru(word)) return new JpConjKind { Kind = "3", Sub = "kuru" };
		if (issuru(word)) return new JpConjKind { Kind = "3", Sub = "suru" };
		if (isaru(word)) return new JpConjKind { Kind = "1", Flag = "arunai" };
		if (issonkearu(word)) return new JpConjKind { Kind = "1", Flag = "aru" };
		if (iskureru(word)) return new JpConjKind { Kind = "2", Flag = "kure" };
		if (isute(word)) return new JpConjKind { Kind = "1", Flag = "ute" };
		if (iszuru(word)) return new JpConjKind { Kind = "3", Sub = "zuru" };
		var end = last(word);
		if (end == "る") return new JpConjKind { Kind = "2" };
		if (COL.ContainsKey(end)) return new JpConjKind { Kind = "1", Flag = isiku(word) ? "iku" : "" };
		if (end == "い") return new JpConjKind { Kind = "ai" };
		return new JpConjKind { Kind = "n" };
	}

	/// <summary>在示例词表里找词，返回 PICKS 的一行（[1]=辞书形 [2]=读音 [3]=类 [4]=flag [5]=sub）。</summary>
	public static string[] FindPre(string word) {
		word = norm(word);
		if (word.Length == 0) return null;
		var h = hira(word);
		string[] one = null;
		var n = 0;
		foreach (var p in PICKS) {
			if (p[1] == word) return p;
			if (p[2] == word || p[2] == h) { n++; one = p; }
		}
		return n == 1 ? one : null;
	}

	/// <summary>把词典的 pos 文本翻成 kind/flag/sub，对应 JS 的 poskind()。</summary>
	public static JpConjKind PosKind(string pos) {
		var s = (pos ?? "").ToLowerInvariant();
		if (s.Length == 0) return null;
		var flag = "";
		if (s.Contains("iku/yuku")) flag = "iku";
		else if (s.Contains("ending (special") && s.Contains("'u'")) flag = "ute";
		else if (s.Contains("-aru special")) flag = "aru";
		else if (s.Contains("irregular verb")) flag = "arunai";
		var kind = "";
		var sub = "";
		if (s.Contains("keiyodoshi")) kind = "an";
		else if (s.Contains("keiyoushi")) kind = "ai";
		// ずる动词的词典词性带 ichidan（「Ichidan verb - zuru verb …」），要先认 zuru。
		else if (s.Contains("zuru verb")) { kind = "3"; sub = "zuru"; }
		else if (s.Contains("ichidan")) kind = "2";
		else if (s.Contains("kuru verb")) { kind = "3"; sub = "kuru"; }
		else if (s.Contains("suru verb") && !s.Contains("takes the aux")) { kind = "3"; sub = "suru"; }
		else if (s.Contains("godan")) kind = "1";
		else if (s.Contains("noun")) kind = "n";
		if (kind.Length == 0) return null;
		return new JpConjKind { Kind = kind, Flag = flag, Sub = sub };
	}

	// ───────── 标签表 ─────────

	static JpConjLabels labs(string lang) {
		var L = new JpConjLabels();
		if (string.IsNullOrEmpty(lang)) lang = "zh";
		if (lang.StartsWith("zh", StringComparison.Ordinal)) {
			L.dict = "辞書形";
			L.masu = "ます形";
			L.masen = "ません";
			L.mashita = "ました";
			L.masend = "ませんでした";
			L.nai = "ない形";
			L.nakatta = "なかった";
			L.nakute = "なくて";
			L.naide = "ないで";
			L.te = "て形";
			L.ta = "た形";
			L.tara = "たら";
			L.ba = "ば形";
			L.cmd = "命令形";
			L.nasai = "なさい";
			L.na = "な";
			L.tamae = "給え";
			L.stop = "禁止形";
			L.vol = "意向形";
			L.pot = "可能形";
			L.pas = "受身形";
			L.cau = "使役形";
			L.cap = "使役受身";
			L.tai = "たい";
			L.takatta = "たかった";
			L.takunai = "たくない";
			L.c1 = "1类动词（五段）";
			L.c2 = "2类动词（一段）";
			L.c3s = "3类动词（する）";
			L.c3k = "3类动词（くる）";
			L.c3z = "3类动词（ずる）";
			L.iku = "いく";
			L.gson = "尊敬语";
			L.gken = "谦让语";
			L.gtei = "丁重语";
			L.son = "になる";
			L.sonm = "になります";
			L.sonr = "れる";
			L.sonrm = "れます";
			L.kud = "ください";
			L.ken = "する";
			L.kenm = "します";
			L.itas = "いたす";
			L.itasm = "いたします";
			L.tei = "辞書";
			L.teim = "ます";
			L.bad2 = "2类要以る结尾";
			L.bad3 = "3类是する、くる、ずる";
			L.bad1 = "1类词尾要是う段假名";
			L.teiru = "ている";
			L.aux = "补助动词";
			L.auxte = "て形＋";
			L.auxpol = "劝诱・邀请";
			L.ngara = "ながら";
			L.tsutsu = "つつ";
			L.tsutsuaru = "つつある";
			L.tagaru = "たがる";
			L.tagaranai = "たがらない";
			L.yagaru = "やがる";
			L.sugiru = "すぎる";
			L.suginai = "すぎない";
			L.yasui = "やすい";
			L.nikui = "にくい";
			L.souda = "そうだ";
			L.souni = "そうに・そうな";
			L.kiru = "きる";
			L.kireru = "きれる";
			L.au = "あう";
			L.kakeru = "かける";
			L.kakaru = "かかる";
			L.sokonau = "そこなう";
			L.teoku = "ておく";
			L.teshimau = "てしまう";
			L.temiru = "てみる";
			L.tearu = "てある";
			L.tekuru = "てくる";
			L.teiku = "ていく";
			L.tekudasai = "てください";
			L.mashou = "ましょう";
			L.mashouka = "ましょうか";
			L.masenka = "ませんか";
			L.teita = "ていた";
			L.teinai = "ていない";
			L.teimasu = "ています";
			L.teshimatta = "てしまった";
			L.tewa = "ては";
			L.nakereba = "なければ";
			L.nakucha = "なくては";
			L.noda = "のです";
			L.terasshai = "ていらっしゃい";
			L.end = "语气（终助词）";
			L.endyo = "よ";
			L.enddesuyo = "ですよ";
			L.endne = "ね";
			L.enddesune = "ですね";
			L.endyone = "よね";
			L.enddesuyone = "ですよね";
			L.endwayo = "わよ";
			L.endno = "の（疑问）";
			L.endkana = "かな";
			L.endkashira = "かしら";
			L.endkoto = "こと（女性命令）";
			L.rough = "粗俗・男性语";
			L.zo = "ぞ";
			L.ze = "ぜ";
			L.wa = "わ";
			L.sa = "さ";
			L.me = "め（蔑称）";
			L.kke = "っけ";
			L.mon = "もん（理由）";
			L.tekure = "てくれ";
			L.kusaru = "くさる（粗）";
			L.koku = "こく（粗）";
			L.reg = "角色语";
			L.jdegozaru = "でござる（武士）";
			L.jdearimasu = "であります（军队）";
			L.jnya = "にゃ（猫）";
			L.jnanoda = "なのだ（解说）";
			L.jdesuwa = "ですわ（大小姐）";
			L.jnoja = "のじゃ（老人）";
			L.jssu = "っす（体育会）";
			L.jssho = "っしょ（辣妹）";
			L.jjan = "じゃん（口语）";
			L.jane = "じゃね（＝じゃないか）";
			L.njane = "んじゃね／なんじゃね";
			L.kayo = "かよ（反语）";
			L.nokayo = "のかよ（詰问）";
			L.jyan = "やん（关西＝じゃん）";
			L.jnet = "网络（笑）";
			L.nakune = "なくね（＝ないよね）";
			L.dato = "だと（传闻・引用）";
			L.jnari = "なり（武士）";
			L.jdesourou = "でそうろう（文语）";
			L.jojaru = "でおじゃる（古风）";
			L.ai = "い形容词";
			L.an = "な形容词";
			L.nn = "名词";
			L.badai = "い形容词要以い结尾";
			L.pol = "丁宁形";
			L.polneg = "丁宁否定";
			L.nainodesu = "ないです（口语）";
			L.ugoza = "丁重（うございます）";
			L.ogoza = "美化语（お＋うございます）";
			L.ume = "め（程度）";
		L.emph = "强调（口语）";
		L.tteba = "ってば／ったら（主题强调）";
		L.kune = "くねえ（＝くない）";
		L.kutte = "くって（＝くて）";
		L.garu = "がる（别人的感觉）";
		L.tamaranai = "てたまらない（程度）";
		L.kucha = "くちゃ／くなきゃ（口语缩略）";
			L.polpast = "丁宁过去";
			L.polpastneg = "丁宁过去否定";
			L.adv = "副词形";
			L.naru = "なる";
			L.sa = "さ";
			L.rentai = "连体形";
			L.darou = "だろう";
			L.karou = "かろう";
			L.deshou = "でしょう";
			L.tarou = "たろう";
			L.dearu = "である";
			L.nda = "んだ";
			L.nanda = "なんだ";
			L.tte = "って";
			L.evid = "传闻・推量";
			L.tasouda = "たそうだ";
			L.rashii = "らしい";
			L.youda = "ようだ";
			L.mitaida = "みたいだ";
			L.kamoshirenai = "かもしれない";
			L.hazuda = "はずだ";
			L.kchigai = "に違いない";
			L.ktono = "とのことだ";
			L.ktoka = "とか";
			L.kktite = "って聞いた";
			L.kppoi = "っぽい";
			L.kge = "げ";
			L.kkehai = "気配だ";
			L.duty = "判断・义务";
			L.wake = "わけだ";
			L.wakenai = "わけがない";
			L.beki = "べきだ";
			L.bekinai = "べきではない";
			L.monoda = "ものだ";
			L.kotoda = "ことだ";
			L.tsumori = "つもりだ";
			L.yotei = "予定だ";
			L.degree = "程度・倾向";
			L.gachi = "がちだ";
			L.kimi = "気味だ";
			L.ippou = "一方だ";
			L.bakari = "ばかりだ";
			L.tokoro1 = "ところだ（即将）";
			L.tokoro2 = "ところだ（刚刚）";
			L.tokoro3 = "ところだ（正在）";
			L.confirm = "疑问・确认";
			L.kana = "かな";
			L.kashira = "かしら";
			L.deshoune = "でしょうね";
			L.janai = "んじゃないか";
			L.nodeha = "のでは（＝のではないか）";
			L.conc = "逆接（けれど・けど）";
			L.kedo = "けど";
			L.kedomo = "けども";
			L.keredo = "けれど／けれども";
			L.ndakedo = "んだけど";
			L.ga2 = "が（逆接）";
			L.noni = "のに";
			L.reason = "原因・理由";
			L.nodakara = "のだから";
			L.monode = "もので";
			L.okage = "おかげで";
			L.naihasei = "ない的派生";
			L.nasa = "なさ";
			L.nasage = "なさげ";
			L.nasasugiru = "なさすぎる";
			L.cop = "丁重・尊敬（だ・です）";
			L.degozaru = "でござる";
			L.degozaimasu = "でございます";
			L.degozaimashita = "でございました";
			L.degozaimashou = "でございましょう";
			L.deirassharu = "でいらっしゃる";
			L.deirasshaimasu = "でいらっしゃいます";
			L.dks = "方言・关西";
			L.dky = "方言・九州";
			L.dth = "方言・东北";
			L.dhi = "方言・广岛";
			L.term = "终止形";
			L.zh = true;
			return L;
		}
		L.dict = "dictionary";
		L.masu = "masu";
		L.masen = "masen";
		L.mashita = "mashita";
		L.masend = "masen deshita";
		L.nai = "nai";
		L.nakatta = "nakatta";
		L.nakute = "nakute";
		L.naide = "naide";
		L.te = "te";
		L.ta = "ta";
		L.tara = "tara";
		L.ba = "ba";
		L.cmd = "imperative";
		L.nasai = "nasai";
		L.na = "na";
		L.tamae = "tamae";
		L.stop = "prohibitive";
		L.vol = "volitional";
		L.pot = "potential";
		L.pas = "passive";
		L.cau = "causative";
		L.cap = "causative-passive";
		L.tai = "tai";
		L.takatta = "takatta";
		L.takunai = "takunai";
		L.c1 = "group 1 verbs (godan)";
		L.c2 = "group 2 verbs (ichidan)";
		L.c3s = "group 3 verbs (suru)";
		L.c3k = "group 3 verbs (kuru)";
		L.c3z = "group 3 verbs (zuru)";
		L.iku = "iku";
		L.gson = "Honorific";
		L.gken = "Humble";
		L.gtei = "Deferential";
		L.son = "ni naru";
		L.sonm = "masu";
		L.sonr = "reru";
		L.sonrm = "remasu";
		L.kud = "kudasai";
		L.ken = "suru";
		L.kenm = "shimasu";
		L.itas = "itasu";
		L.itasm = "itashimasu";
		L.tei = "plain";
		L.teim = "masu";
		L.bad2 = "Group 2 must end with る";
		L.bad3 = "Group 3 is する, くる or ずる";
		L.bad1 = "Group 1 must end with an u-row kana";
		L.teiru = "teiru";
		L.aux = "Auxiliaries";
		L.auxte = "te-form +";
		L.auxpol = "Suggestions";
		L.ngara = "nagara";
		L.tsutsu = "tsutsu";
		L.tsutsuaru = "tsutsu aru";
		L.tagaru = "tagaru";
		L.tagaranai = "tagaranai";
		L.yagaru = "yagaru";
		L.sugiru = "sugiru";
		L.suginai = "suginai";
		L.yasui = "yasui";
		L.nikui = "nikui";
		L.souda = "souda";
		L.souni = "sou ni / sou na";
		L.kiru = "kiru";
		L.kireru = "kireru";
		L.au = "au";
		L.kakeru = "kakeru";
		L.kakaru = "kakaru";
		L.sokonau = "sokonau";
		L.teoku = "teoku";
		L.teshimau = "teshimau";
		L.temiru = "temiru";
		L.tearu = "tearu";
		L.tekuru = "tekuru";
		L.teiku = "teiku";
		L.tekudasai = "tekudasai";
		L.mashou = "mashou";
		L.mashouka = "mashou ka";
		L.masenka = "masen ka";
			L.teita = "teita";
			L.teinai = "teinai";
			L.teimasu = "teimasu";
			L.teshimatta = "teshimatta";
			L.tewa = "tewa";
			L.nakereba = "nakereba";
			L.nakucha = "nakucha";
			L.noda = "noda";
			L.terasshai = "teirasshai";
		L.end = "Sentence endings";
		L.endyo = "yo";
		L.enddesuyo = "desu yo";
		L.endne = "ne";
		L.enddesune = "desu ne";
		L.endyone = "yo ne";
		L.enddesuyone = "desu yo ne";
		L.endwayo = "wa yo";
		L.endno = "no (question)";
		L.endkana = "kana";
		L.endkashira = "kashira";
		L.endkoto = "koto (feminine command)";
		L.rough = "Rough / masculine";
		L.zo = "zo";
		L.ze = "ze";
		L.wa = "wa";
		L.sa = "sa";
		L.me = "me (derogatory)";
		L.kke = "kke";
		L.mon = "mon (because)";
		L.tekure = "tekure";
		L.kusaru = "kusaru (rough)";
		L.koku = "koku (rough)";
		L.reg = "Character speech";
		L.jdegozaru = "degozaru (samurai)";
		L.jdearimasu = "de arimasu (military)";
		L.jnya = "nya (cat)";
		L.jnanoda = "na no da (narrator)";
		L.jdesuwa = "desu wa (ojou-sama)";
		L.jnoja = "no ja (elder)";
		L.jssu = "ssu (sports club)";
		L.jssho = "ssho (gal)";
		L.jjan = "jan (casual)";
		L.jane = "ja ne (= ja nai ka)";
		L.njane = "n ja ne / nan ja ne";
		L.kayo = "ka yo (backtalk)";
		L.nokayo = "no ka yo (demanding)";
		L.jyan = "yan (Kansai = jan)";
		L.jnet = "net slang (lol)";
		L.nakune = "naku ne (= nai yo ne)";
		L.dato = "da to (hearsay)";
		L.jnari = "nari (samurai)";
		L.jdesourou = "de sourou (classical)";
		L.jojaru = "de ojaru (archaic)";
		L.ai = "i-adjective";
		L.an = "na-adjective";
		L.nn = "noun";
		L.badai = "An i-adjective must end with い";
			L.pol = "polite";
			L.polneg = "polite negative";
		L.nainodesu = "nai desu (colloquial)";
			L.ugoza = "deferential (-u gozaimasu)";
			L.ogoza = "polite o- (-o ... -u gozaimasu)";
			L.ume = "-me (rather, on the ... side)";
		L.emph = "Emphatic (colloquial)";
		L.tteba = "tteba / ttara (topic, emphatic)";
		L.kune = "kunee (= kunai)";
		L.kutte = "kutte (= kute)";
		L.garu = "garu (someone else's feeling)";
		L.tamaranai = "te tamaranai (extreme degree)";
		L.kucha = "kucha / kunakya (colloquial contractions)";
		L.polpast = "polite past";
		L.polpastneg = "polite past negative";
		L.adv = "adverbial";
		L.naru = "naru";
		L.sa = "sa";
		L.rentai = "attributive";
		L.darou = "darou";
		L.karou = "karou";
		L.deshou = "deshou";
		L.tarou = "tarou";
		L.dearu = "dearu";
		L.nda = "nda";
		L.nanda = "nanda";
		L.tte = "tte";
		L.evid = "Hearsay / conjecture";
		L.tasouda = "ta + souda";
		L.rashii = "rashii";
		L.youda = "youda";
		L.mitaida = "mitaida";
		L.kamoshirenai = "kamoshirenai";
		L.hazuda = "hazuda";
		L.kchigai = "ni chigai nai";
		L.ktono = "to no koto da";
		L.ktoka = "toka";
		L.kktite = "tte kiita";
		L.kppoi = "ppoi";
		L.kge = "ge";
		L.kkehai = "kehai da";
		L.duty = "Judgement / duty";
		L.wake = "wake da";
		L.wakenai = "wake ga nai";
		L.beki = "beki da";
		L.bekinai = "beki dewa nai";
		L.monoda = "mono da";
		L.kotoda = "koto da";
		L.tsumori = "tsumori da";
		L.yotei = "yotei da";
		L.degree = "Degree / tendency";
		L.gachi = "gachi da";
		L.kimi = "gimi da";
		L.ippou = "ippou da";
		L.bakari = "bakari da";
		L.tokoro1 = "tokoro da (about to)";
		L.tokoro2 = "tokoro da (just did)";
		L.tokoro3 = "tokoro da (doing)";
		L.confirm = "Question / confirmation";
		L.kana = "kana";
		L.kashira = "kashira";
		L.deshoune = "deshou ne";
		L.janai = "n ja nai ka";
		L.nodeha = "no de wa (= no de wa nai ka)";
		L.conc = "Concessive (keredo / kedo)";
		L.kedo = "kedo";
		L.kedomo = "kedomo";
		L.keredo = "keredo / keredomo";
		L.ndakedo = "n da kedo";
		L.ga2 = "ga (but)";
		L.noni = "noni";
		L.reason = "Reason";
		L.nodakara = "no dakara";
		L.monode = "mono de";
		L.okage = "okage de";
		L.naihasei = "Derived from nai";
		L.nasa = "nasa";
		L.nasage = "nage";
		L.nasasugiru = "nasa sugiru";
		L.cop = "Deferential / honorific copula";
		L.degozaru = "de gozaru";
		L.degozaimasu = "de gozaimasu";
		L.degozaimashita = "de gozaimashita";
		L.degozaimashou = "de gozaimashou";
		L.deirassharu = "de irassharu";
		L.deirasshaimasu = "de irasshaimasu";
		L.dks = "Kansai dialect";
		L.dky = "Kyushu dialect";
		L.dth = "Tohoku dialect";
		L.dhi = "Hiroshima dialect";
		L.term = "terminal form";
		L.zh = false;
		return L;
	}

	// 语法句型用的接续形。文语的未然形 する→せ、来る→こ，其余同 ない 的词干。
	static JpPatForms jpforms(string plain, string masu, string nai, string te, string ta, string ba, string cau, string vol = null) {
		var p = plain ?? "";
		var naistem = cut(nai, 2);
		var bunzen = naistem;
		if (p == "為る") bunzen = "せ";
		else if (p.EndsWith("する", StringComparison.Ordinal)) bunzen = cut(p, 2) + "せ";
		return new JpPatForms {
			Plain = plain, Ren = cut(masu, 2), Nai = nai, Naistem = naistem,
			Bunzen = bunzen, Te = te, Ta = ta, Ba = ba, Cau = cau, Vol = vol ?? "",
		};
	}

	// ───────── 形容词、名词 ─────────

	// い形容词：高くない、高かった。いい（良い）和 かっこいい 的活用按「よ」走。
	static JpConjPacked iadj(string word, JpConjLabels L, string read = null) {
		if (word.Length < 2 || last(word) != "い") return fail(L.badai);
		var s = iadjstem(word);
		// 口语强调形：やばい→やっば／やべえ／やべー／やべぇ／やっべえ…
		// 汉字词干也按假名读法算，结果只写假名。紧接在美化语后面。
		var ems = emps(read, word);
		var rows = new List<ConjRow> {
			row(L.dict, word),
			row(L.pol, word + "です"),
			row(L.ugoza, ugov(word, s)),
			row(L.ogoza, ogov(word, s)),
		};
		// 紧接在美化语后面，归基础组，不单独起「粗俗・男性语」大分类。
		if (ems.Count > 0) rows.Add(new ConjRow(L.emph, string.Join("、", ems)));
		rows.AddRange(new List<ConjRow> {
			row(L.nai, s + "くない、" + s + "くねえ"),
			row(L.polneg, s + "くありません、" + s + "くないです"),
			row(L.ta, s + "かった"),
			row(L.polpast, s + "かったです"),
			row(L.nakatta, s + "くなかった"),
			row(L.polpastneg, s + "くありませんでした、" + s + "くなかったです"),
			row(L.te, s + "くて、" + s + "くなくて"),
			row(L.adv, s + "く"),
			row(L.ba, s + "ければ、" + s + "けりゃ"),
			row(L.nakereba, s + "くなければ、" + s + "くなきゃ"),
			row(L.tara, s + "かったら、" + s + "くなかったら"),
			row(L.naru, s + "くなる"),
			row(L.souda, (irri(word) ? s + "さそうだ" : s + "そうだ") + "、" + s + "くなさそうだ"),
			row(L.sugiru, s + "すぎる"),
			row(L.sa, s + "さ"),
			row(L.darou, word + "だろう、" + s + "くないだろう、" + s + "かっただろう、" + s + "くなかっただろう"),
			row(L.karou, s + "かろう、" + s + "くなかろう、" + s + "くはなかろう"),
			row(L.deshou, word + "でしょう、" + s + "くないでしょう、" + s + "かったでしょう、" + s + "くなかったでしょう"),
			row(L.tarou, s + "かったろう、" + s + "くなかったろう"),
			row(L.nda, word + "んだ、" + s + "くないんだ"),
			row(L.tte, word + "って、" + word + "んだって、" + s + "くないって、" + s + "くないんだって"),
		});
		var k = new JpConjForms {
			plain = word, pred = word, drop = word, attrib = word, attribn = word,
			ren = s + "く", ta = s + "かった", stem = s,
			neg = s + "くない", negta = s + "くなかった",
		};
		// 高い→高め（偏高）、少ない→少なめ，是 な形容词化的程度说法；いい 类没有这一形。
		if (!irri(word)) rows.Add(new ConjRow(L.ume, s + "め、" + s + "めだ、" + s + "めな"));
		// 口语的主题强调：高いったら／高いってば（「高いったら、もう！」），也接否定。
		rows.Add(new ConjRow(L.tteba, word + "ったら、" + word + "ってば、" + s + "くないったら、" + s + "くないってば"));
		// 回忆・确认的「〜かったっけ／〜いっけ」：高かったっけ、高いっけ。
		rows.Add(new ConjRow(L.kke, word + "っけ、" + s + "かったっけ、" + s + "くなかったっけ、" + s + "くないっけ"));
		// 感情、生理的形容词的「〜がる」：寒い→寒がる、嬉しい→嬉しがる（说别人的感觉）。
		// 高い・広い 这类客观属性不接（たかがる×），按白名单判断；いい 类固定接 よがる。
		if (irri(word) || GARU.Contains(word))
			rows.Add(new ConjRow(L.garu, s + "がる、" + s + "がっている、" + s + "がらない"));
		// 程度到了极点的口语说法：高くてたまらない／しょうがない／ならない／かなわない。
		rows.Add(new ConjRow(L.tamaranai, s + "くてたまらない、" + s + "くてしょうがない、" + s + "くてならない、" + s + "くてかなわない"));
		// 口语缩略：なくちゃ→なくちゃ（保留）／なきゃ、くては→くちゃ、くなければ→くなきゃ。
		// い形容词这边常见的是一组「〜くちゃ」「〜くなきゃ」「〜くなくちゃ」，和动词的 ちゃう 同层。
		rows.Add(new ConjRow(L.kucha, s + "くちゃ、" + s + "くちゃいけない、" + s + "くちゃだめ、" + s + "くなきゃ、" + s + "くなくちゃ"));
		rows.AddRange(evidrows(L, k));
		rows.AddRange(patternrows(L, k, "ai"));
		rows.AddRange(naihaseirows(L, s + "くない"));
		rows.AddRange(dialectiadj(L, word, s));
		rows.AddRange(endrows(L, word, "", "i", s + "くない", s + "くないです", s + "かった"));
			return new JpConjPacked { plain = word, rows = rows, tail = JpGrammar.PosRows(L.zh, "i", word) };
	}

	// い形容词的丁重形：高い→高うございます，おいしい→おいしゅうございます，大きい→大きゅうございます，
	// 寒い→寒うございます，弱い→よおうございます，かわいい→かわゆうございます，
	// いい・よい→ようございます（よろしゅう 是「よろしい」的形）。
	// 「高いでございます」不成立，でございます 只接名词和な形容词。
	static string ugov(string word, string s) {
		var u = utai(s);
		return u + "ございます、" + u + "ございました";
	}

	// 带美化语「お」的同一形：お高うございます、お寒うございます、お美しゅうございます、おはようございます。
	// 大小・多少・広狭・長短这类客观形容词不接「お」（お大きい×），いい类也不接（およう×），
	// 词干本来以 お 开头的（おいしい・おかしい）不加，免得变成 おお…。接不上时返回空串。
	static string ogov(string word, string s) {
		if (irri(word) || NOO.Contains(word)) return "";
		if (s.Length > 0 && s[0] == 'お') return "";
		var u = "お" + utai(s);
		return u + "ございます、" + u + "ございました";
	}

	// い形容词的ウ音便词干：结果由语干末音属哪一段决定。
	//   ア段 → 换成オ段再加 う：高い→高う，甘い→あもう，危ない→あぶのう
	//   イ段 → 保留假名加 ゅう：うれしい→うれしゅう，大きい→大きゅう，美しい→美しゅう
	//   ウ段・オ段 → 直接加 う：寒い→寒う，安い→安う，重い→おもう，強い→つよう
	//   ワ行 → 保留 わ：こわい→こわう（只有 弱い 念 よおう，单列）
	//   い 结尾 → い 换 ゆ 再加 う：かわいい→かわゆう
	// 可愛い 的 愛 要按假名走（かわゆう），不能写成 可愛う。
	static string utai(string s) {
		if (s == "可愛") return "かわゆう";
		if (s == "弱" || s == "よわ") return "よおう";
		var k = s.Length == 0 ? "" : last(s);
		if (k == "い") return cut(s, 1) + "ゆう";
		if (IDAN.IndexOf(k, StringComparison.Ordinal) >= 0) return s + "ゅう";
		if (UODAN.IndexOf(k, StringComparison.Ordinal) >= 0) return s + "う";
		if (A2O.TryGetValue(k, out var o)) return cut(s, 1) + o + "う";
		return s + "う";
	}

	/// <summary>促音后面接不了元音、ん、促音本身，也接不了 ゆ（ゆ 开头的第二拍极罕见，不做讨音）。</summary>
	const string NOQ = "あいうえおゆっんぁぃぅぇぉゅ";

	// い形容词的口语强调形（只写假名）。三种说法：
	//   促音形：第 1 拍后插促音，去掉句尾的「い」。やばい→やっば、すごい→すっご、はやい→はっや、
	//           つよい→つっよ。只有 2 假名＋い 这种 3 拍的词才出；うるさい、かわいい 这类长词不出。
	//   ええ形：词干末音是ア段・オ段时，ai・oi 融成ええ，词尾的「い」也并进去：
	//           やばい→やべえ、すごい→すげえ、あぶない→あぶねえ、たかい→たけえ、こわい→こええ。
	//           末音がイ段・ウ段（まずい、きつい）のは融和不成立，不出。
	//   促音＋ええ：3 拍的词再叠一层，すごい→すっげえ、やばい→やっべえ、あぶない は6拍なので出ない。
	// ええ 末尾的 [eː] 还有两种表记：长音符「ー」（やべー）和小写「ぇ」（やべぇ），读音一样，
	// 只是漫画、网络、SNS 的写法，两种都列。促音形后面也同样补。
	// 汉字词干看不出读音，用词条的假名读法算，结果也只写假名：甘い→あっま、あっめえ（不出 甘っま）。
	// 读法没给时，查日语词典取假名读法：高い -> 高価い, たかい 里的「たかい」。
	// 词典没装、查不到，再看整词是不是假名。这是强调，不是活用，只在随便的口语里说。
	static List<string> emps(string read, string word) {
		var outs = new List<string>();
		var r = hira((read ?? "").Trim());
		if (r.Length == 0) r = hira(dictread(word));
		if (r.Length == 0 && kanaonly(word)) r = hira(word);
		if (r.Length < 3 || last(r) != "い") return outs;
		foreach (var c in r)
			if (c < '\u3041' || c > '\u3096') return outs;
		var stem = cut(r, 1);
		if (stem.Length == 0) return outs;
		// 促音形：只有 3 拍，且第 2 拍能接促音（はっや 可，あっお・つっゆ 不可）。
		if (r.Length == 3 && qok(r[1]))
			outs.Add(stem.Substring(0, 1) + "っ" + stem.Substring(1));
		// ええ形：词干末音换成え段再加「え」。长音符和小写「ぇ」是同一长音的另两种写法。
		var k = last(stem);
		if (E2E.TryGetValue(k, out var e)) {
			var ee = cut(stem, 1) + e + "え";
			AddEe(outs, ee);
			// 促音＋ええ：3 拍，且融合后的第 2 拍有辅音。こわい→こええ 的第 2 拍是元音，
			// 促音接不上，所以不出 こっええ；すごい→すっげえ、いたい→いってえ 可以。
			if (r.Length == 3 && qok(ee[1]))
				AddEe(outs, ee.Substring(0, 1) + "っ" + ee.Substring(1));
		}
		return outs;
	}

	// ええ形连同表记变体：やべえ、やべー、やべぇ。
	static void AddEe(List<string> outs, string ee) {
		outs.Add(ee);
		outs.Add(cut(ee, 1) + "ー");
		outs.Add(cut(ee, 1) + "ぇ");
	}

	// 促音后面要接辅音：元音、ん、促音本身、ゆ 前面不能加（や・よ 可以：はっや、つっよ）。

	static bool qok(char c) => NOQ.IndexOf(c) < 0;

	// い形容词的「词干＋く」：从 nai 形（高くない／高くねえ）取「高く」，再接 くねえ／くって／くさ。
	// 传进来的 nai 都是「〜くない」，去掉末 3 字就是「〜く」。
	static string AiStem(string nai) => cut(nai, 3);

	/// <summary>ai・oi 融合成ええ：ア段・オ段（含浊音、半浊音）换成对应的エ段。
	/// ア段・オ段の母音そのもの（あ・お）は落とす。あおい→あええ のような形を作らないため。</summary>
	static readonly Dictionary<string, string> E2E = new() {
		["か"] = "け", ["さ"] = "せ", ["た"] = "て", ["な"] = "ね",
		["は"] = "へ", ["ま"] = "め", ["や"] = "え", ["ら"] = "れ", ["わ"] = "え",
		["が"] = "げ", ["ざ"] = "ぜ", ["だ"] = "で", ["ば"] = "べ", ["ぱ"] = "ぺ",
		["こ"] = "け", ["そ"] = "せ", ["と"] = "て", ["の"] = "ね",
		["ほ"] = "へ", ["も"] = "め", ["よ"] = "え", ["ろ"] = "れ",
		["ご"] = "げ", ["ぞ"] = "ぜ", ["ど"] = "で", ["ぼ"] = "べ", ["ぽ"] = "ぺ",
	};

	// 从一个词条里取假名读法。词条可能是「高い：高い, 高価い, たかい」，取里面全是假名、
	// 且和查询词形对得上的那一段；找不到就用 Reading / Pron。取不到返回空串。
	// 词典没装或查询出错都当空，不影响其它行。
	static string dictread(string word) {
		try {
			if (!DictDb.Ready) return "";
			var ids = DictDb.SearchIds(word, "ja");
			if (ids == null) return "";
			foreach (var id in ids) {
				var e = DictDb.Get(id);
				if (e == null) continue;
				var r = kanaform(e);
				if (r.Length > 0) return r;
			}
		}
		catch { }
		return "";
	}

	// 词条的假名读法：Kanji 段里纯假名的写法（高い → 高価い, たかい）优先，其次 Reading / Pron。
	static string kanaform(DictEntry e) {
		if (e == null) return "";
		foreach (var raw in (e.Kanji ?? "").Split(',', '，')) {
			var s = (raw ?? "").Trim();
			var at = s.IndexOf('\'');
			if (at >= 0) s = s.Substring(0, at).Trim();
			if (kanaonly(s)) return s;
		}
		if (kanaonly(e.Reading ?? "")) return e.Reading.Trim();
		if (kanaonly(e.Pron ?? "")) return e.Pron.Trim();
		return "";
	}

	static bool kanaonly(string s) {
		if (string.IsNullOrEmpty(s)) return false;
		foreach (var c in s)
			if (c < '\u3041' || c > '\u30F6') return false;
		return true;
	}

	static string iadjstem(string word) {
		if (irri(word))
			return word == "いい" || word == "良い" || word == "よい" || word == "好い" ? "よ" : cut(word, 2) + "よ";
		return cut(word, 1);
	}

	// いい・かっこいい 这类词干是「よ」，「そうだ」要变成「よさそうだ」。
	static bool irri(string word) {
		if (word == "いい" || word == "良い" || word == "よい" || word == "好い") return true;
		return ends(word, "いい") && word != "かわいい" && word != "可愛い";
	}

	// な形容词：静かだ、静かだった。
	static JpConjPacked naadj(string word, JpConjLabels L) {
		if (ends(word, "な") || ends(word, "だ")) word = cut(word, 1);
		if (word.Length == 0) return fail(L.bad3);
		var rows = new List<ConjRow> {
			row(L.dict, word + "だ"),
			row(L.pol, word + "です"),
			row(L.nai, word + "ではない、" + word + "じゃない、" + word + "じゃねえ"),
			row(L.polneg, word + "ではありません"),
			row(L.ta, word + "だった"),
			row(L.polpast, word + "でした"),
			row(L.nakatta, word + "ではなかった、" + word + "じゃなかった"),
			row(L.polpastneg, word + "ではありませんでした"),
			row(L.te, word + "で、" + word + "ではなくて"),
			row(L.rentai, word + "な、" + word + "でない"),
			row(L.adv, word + "に"),
			row(L.ba, word + "なら、" + word + "なりゃ"),
			row(L.nakereba, word + "でなければ、" + word + "じゃなきゃ"),
			row(L.tara, word + "だったら、" + word + "ではなかったら"),
			row(L.naru, word + "になる"),
			row(L.dearu, word + "である、" + word + "ではない"),
			row(L.souda, word + "そうだ、" + word + "じゃなさそうだ"),
			row(L.sugiru, word + "すぎる"),
			row(L.sa, word + "さ"),
			row(L.darou, word + "だろう、" + word + "ではないだろう、" + word + "だっただろう、" + word + "ではなかっただろう"),
			row(L.karou, word + "ではなかろう、" + word + "じゃなかろう"),
			row(L.deshou, word + "でしょう、" + word + "ではないでしょう、" + word + "だったでしょう、" + word + "ではなかったでしょう"),
			row(L.tarou, word + "だったろう、" + word + "ではなかったろう"),
			row(L.nanda, word + "なんだ、" + word + "ではないんだ"),
			row(L.tte, word + "だって、" + word + "なんだって、" + word + "ではないって"),
		};
		var k = new JpConjForms {
			plain = word, pred = word + "だ", drop = word, attrib = word + "な", attribn = word + "な",
			ren = word + "に", ta = word + "だった", stem = word,
			neg = word + "ではない", negta = word + "ではなかった",
		};
		rows.AddRange(evidrows(L, k));
		rows.AddRange(patternrows(L, k, "an"));
		rows.AddRange(naihaseirows(L, word + "じゃない"));
		rows.AddRange(copularows(L, word));
		rows.AddRange(endrows(L, word, "", "a", word + "じゃない", word + "じゃないです", word + "だった"));
		rows.AddRange(dialectnounrows(L, word, true));
			return new JpConjPacked { plain = word, rows = rows, tail = JpGrammar.PosRows(L.zh, "a", word) };
	}

	// 名词：学生だ、学生だった。和な形容词一样接だ・で・だった，连体形用の。
	static JpConjPacked nounrows(string word, JpConjLabels L) {
		if (ends(word, "だ")) word = cut(word, 1);
		if (word.Length == 0) return fail(L.bad3);
		var rows = new List<ConjRow> {
			row(L.dict, word + "だ"),
			row(L.pol, word + "です"),
			row(L.nai, word + "ではない、" + word + "じゃない、" + word + "じゃねえ"),
			row(L.polneg, word + "ではありません"),
			row(L.ta, word + "だった"),
			row(L.polpast, word + "でした"),
			row(L.nakatta, word + "ではなかった、" + word + "じゃなかった"),
			row(L.polpastneg, word + "ではありませんでした"),
			row(L.te, word + "で、" + word + "ではなくて"),
			row(L.rentai, word + "の、" + word + "でない"),
			row(L.ba, word + "なら、" + word + "なりゃ"),
			row(L.nakereba, word + "でなければ、" + word + "じゃなきゃ"),
			row(L.tara, word + "だったら、" + word + "ではなかったら"),
			row(L.dearu, word + "である、" + word + "ではない"),
			row(L.darou, word + "だろう、" + word + "ではないだろう、" + word + "だっただろう、" + word + "ではなかっただろう"),
			row(L.karou, word + "ではなかろう、" + word + "じゃなかろう"),
			row(L.deshou, word + "でしょう、" + word + "ではないでしょう、" + word + "だったでしょう、" + word + "ではなかったでしょう"),
			row(L.tarou, word + "だったろう、" + word + "ではなかったろう"),
			row(L.nanda, word + "なんだ、" + word + "ではないんだ"),
			row(L.tte, word + "だって、" + word + "なんだって、" + word + "ではないって"),
		};
		var k = new JpConjForms {
			plain = word, pred = word + "だ", drop = word, attrib = word + "な", attribn = word + "の",
			ren = word + "に", ta = word + "だった", stem = word,
			neg = word + "ではない", negta = word + "ではなかった",
		};
		rows.AddRange(evidrows(L, k));
		rows.AddRange(patternrows(L, k, "n"));
		rows.AddRange(naihaseirows(L, word + "じゃない"));
		rows.AddRange(copularows(L, word));
		rows.AddRange(endrows(L, word, "", "n", word + "じゃない", word + "じゃないです", word + "だった"));
		rows.AddRange(dialectnounrows(L, word, false));
			return new JpConjPacked { plain = word, rows = rows, tail = JpGrammar.PosRows(L.zh, "n", word) };
	}

	// ───────── 动词 ─────────

	static JpConjPacked pack(JpConjLabels L, string plain, string masu, string nai, string te, string ta, string ba,
		string cmd, string vol, string pot, string pas, string cau, string cap) {
		var tai = cut(masu, 2) + "たい";
		var rows = new List<ConjRow> {
			row(L.dict, plain),
			row(L.masu, masu),
			row(L.masen, cut(masu, 2) + "ません"),
			row(L.nainodesu, nai + "です"),
			row(L.mashita, cut(masu, 2) + "ました"),
			row(L.masend, cut(masu, 2) + "ませんでした"),
			row(L.nai, nai + "、" + cut(nai, 2) + "ねえ、" + cut(nai, 2) + "んない"),
			row(L.nakatta, cut(nai, 2) + "なかった"),
			row(L.nakute, cut(nai, 2) + "なくて"),
			row(L.naide, cut(nai, 2) + "ないで"),
			row(L.te, te),
			row(L.ta, ta),
			row(L.tara, ta + "ら、" + cut(nai, 2) + "なかったら"),
			row(L.ba, ba + "、" + ryaf(ba)),
			row(L.nakereba, cut(nai, 2) + "なければ、" + cut(nai, 2) + "なきゃ"),
			row(L.nakucha, cut(nai, 2) + "なくては、" + cut(nai, 2) + "なくちゃ"),
			row(L.cmd, cmd),
		};
		rows.AddRange(nasairows(L, plain, cut(masu, 2)));
		rows.Add(row(L.stop, plain + "な"));
		rows.Add(row(L.vol, vol));
		var potv = pot.Contains("られる") ? pot + "、" + pot.Replace("られる", "れる") : pot;
		rows.Add(row(L.pot, potv + "、" + naineg(potv)));
		rows.Add(row(L.pas, pas + "、" + naineg(pas)));
		rows.Add(row(L.cau, cau + "、" + naineg(cau)));
		rows.Add(row(L.cap, cap + "、" + naineg(cap)));
		rows.Add(row(L.tai + " / " + L.takatta + " / " + L.takunai, tai + "、" + cut(tai, 2) + "たかった、" + cut(tai, 2) + "たくない"));
		rows.Add(row(L.nda, plain + "んだ、" + nai + "んだ"));
		rows.Add(row(L.tte, plain + "って、" + plain + "んだって、" + nai + "って、" + nai + "んだって"));
		rows.Add(row(L.noda, plain + "のです、" + plain + "んです、" + nai + "のです、" + nai + "んです"));
		rows.Add(row(L.kke, ta + "っけ、" + plain + "っけ、" + cut(nai, 2) + "なかったっけ、" + nai + "っけ"));
		rows.Add(row(L.mon, plain + "もん、" + plain + "んだもん、" + nai + "もん、" + nai + "んだもん"));
		rows.AddRange(auxrows(L, plain, masu, te, nai));
		rows.AddRange(evidrows(L, verbforms(plain, masu, nai, te, ta)));
		rows.AddRange(patternrows(L, verbforms(plain, masu, nai, te, ta), "v"));
		rows.AddRange(naihaseirows(L, nai));
		rows.AddRange(keigo(plain, masu, pas, L, te));
		rows.AddRange(endrows(L, plain, masu, "v", nai, cut(masu, 2) + "ません", ta));
		// N5~N0 的句型放到整张表的最后，由 Build 在方言之后拼接。
		var tail = JpGrammar.Rows(L.zh, jpforms(plain, masu, nai, te, ta, ba, cau, vol));
		return new JpConjPacked { plain = plain, masu = masu, te = te, ta = ta, nai = nai, vol = vol, rows = rows, tail = tail };
	}

	// 语气句型用的接续形（动词）。
	static JpConjForms verbforms(string plain, string masu, string nai, string te, string ta) {
		return new JpConjForms {
			plain = plain, pred = plain, drop = plain, attrib = plain, attribn = plain,
			ren = cut(masu, 2), ta = ta, teiru = te + "いる", stem = cut(masu, 2),
			neg = nai, negta = cut(nai, 2) + "なかった",
		};
	}

	// 可能、受身、使役的否定：食べられる→食べられない，食べさせる→食べさせない。
	static string naineg(string forms) {
		var outs = new List<string>();
		foreach (var one in forms.Split('、')) {
			if (one.EndsWith("る", StringComparison.Ordinal)) outs.Add(cut(one, 1) + "ない");
			else if (one.Length > 0) outs.Add(one);
		}
		return string.Join("、", outs);
	}

	// ない 的派生：なさ（名词化）、なさげ、なさすぎる。都是 ない 去掉い再加。
	static List<ConjRow> naihaseirows(JpConjLabels L, string neg) {
		var s = cut(neg, 1);
		return new List<ConjRow> {
			new(L.nasa, s + "さ", L.naihasei),
			new(L.nasage, s + "さげ", L.naihasei),
			new(L.nasasugiru, s + "さすぎる", L.naihasei),
		};
	}

	// い形容词的方言：关西 高うない／高うて／高うなる／高かろ，九州（博多）高か／高うなか／高うて，
	// 东北 高くねぇ，广岛 高うて／高うなる／あかけりゃ／あかかろー。
	static List<ConjRow> dialectiadj(JpConjLabels L, string word, string s) {
		return new List<ConjRow> {
			new(L.nai, utai(s) + "ない", L.dks),
			new(L.te, utai(s) + "て", L.dks),
			new(L.naru, utai(s) + "なる", L.dks),
			new(L.pol, utai(s) + "おます", L.dks),
			new(L.darou, word + "やろ", L.dks),
			new(L.term, s + "か", L.dky),
			new(L.nai, utai(s) + "なか", L.dky),
			new(L.te, utai(s) + "て", L.dky),
			new(L.ta, s + "かかった", L.dky),
			new(L.tara, s + "かたら", L.dky),
			new(L.pol, s + "かです", L.dky),
			new(L.darou, s + "かろー", L.dky),
			new(L.nai, s + "くねぇ", L.dth),
			new(L.pol, word + "す", L.dth),
			new(L.darou, word + "べ", L.dth),
			new(L.nai, utai(s) + "ない", L.dhi),
			new(L.te, utai(s) + "て", L.dhi),
			new(L.naru, utai(s) + "なる", L.dhi),
			new(L.ba, s + "けりゃ", L.dhi),
			new(L.darou, s + "かろー", L.dhi),
		};
	}

	// な形容词、名词的方言：关西 や／やない／ちゃう／やった／だす／やろ，九州 や／ばい／やろー，
	// 东北 だ／だっちゃ／だべ／だら，广岛 じゃ／じゃない／じゃった／じゃろー。
	// na 为真时再补广岛的连体 な 和假定 なけりゃ（静かな／静かなけりゃ）。
	static List<ConjRow> dialectnounrows(JpConjLabels L, string word, bool na) {
		var rows = new List<ConjRow> {
			new(L.dict, word + "や", L.dks),
			new(L.pol, word + "だす、" + word + "でおます", L.dks),
			new(L.nai, word + "やない、" + word + "ちゃう", L.dks),
			new(L.polneg, word + "やないです、" + word + "ちゃいます", L.dks),
			new(L.ta, word + "やった", L.dks),
			new(L.darou, word + "やろ", L.dks),
			new(L.tara, word + "やったら", L.dks),
			new(L.dict, word + "や、" + word + "ばい", L.dky),
			new(L.nai, word + "やない", L.dky),
			new(L.polneg, word + "やないです", L.dky),
			new(L.ta, word + "やった", L.dky),
			new(L.darou, word + "やろー", L.dky),
			new(L.tara, word + "やったら、" + word + "なら", L.dky),
			new(L.dict, word + "だ、" + word + "だっちゃ", L.dth),
			new(L.nai, word + "でねぇ", L.dth),
			new(L.polneg, word + "でねぇす", L.dth),
			new(L.ta, word + "だった", L.dth),
			new(L.darou, word + "だべ", L.dth),
			new(L.tara, word + "だら", L.dth),
			new(L.dict, word + "じゃ", L.dhi),
			new(L.nai, word + "じゃない", L.dhi),
			new(L.polneg, word + "じゃないです", L.dhi),
			new(L.ta, word + "じゃった", L.dhi),
			new(L.darou, word + "じゃろー", L.dhi),
			new(L.tara, word + "じゃったら", L.dhi),
		};
		if (na) {
			rows.Add(new ConjRow(L.term, word + "な", L.dhi));
			rows.Add(new ConjRow(L.ba, word + "なけりゃ", L.dhi));
		}
		return rows;
	}

	// 一条语气句型：肯定和否定并列放在同一格里，各带一个发音按钮。
	static List<ConjRow> pair(string label, string pos, string neg, string group) {
		var v = string.IsNullOrEmpty(neg) ? pos : pos + "、" + neg;
		return new List<ConjRow> { new(label, v, group) };
	}

	// 传闻・推量：pred 是普通形现在的说法（な形容词、名词带だ），plain 去掉だ的形，
	// ta 是普通形过去，attrib 是接ようだ・はずだ时的形（な形容词な，名词の），neg／negta 是它们的否定。
	static List<ConjRow> evidrows(JpConjLabels L, JpConjForms k) {
		var rows = new List<ConjRow>();
		rows.AddRange(pair(L.souda, k.pred + "そうだ", k.neg + "そうだ", L.evid));
		rows.AddRange(pair(L.tasouda, k.ta + "そうだ", k.negta + "そうだ", L.evid));
		rows.AddRange(pair(L.rashii, k.plain + "らしい", k.neg + "らしい", L.evid));
		rows.AddRange(pair(L.youda, k.attribn + "ようだ", k.neg + "ようだ", L.evid));
		rows.AddRange(pair(L.mitaida, k.plain + "みたいだ", k.neg + "みたいだ", L.evid));
		rows.AddRange(pair(L.kamoshirenai, k.plain + "かもしれない", k.neg + "かもしれない", L.evid));
		rows.AddRange(pair(L.hazuda, k.attribn + "はずだ", k.neg + "はずだ", L.evid));
		return rows;
	}

	// 判断・义务、程度・倾向、疑问・确认、原因・理由这些句型。
	// k 是这个词性对应的接续形：
	//   plain 普通形、pred 带だ的普通形、drop 去掉だ、attrib 接わけだ等的连体形（な形容词な、名词な）、
	//   attribN 接ようだ等的连体形（名词の）、ren 连用形、ta 过去、stem 词干。
	// 只有动词能接的（べきだ、がちだ 等）和只有形容词能接的（げ）在这里按词性取舍。
	static List<ConjRow> patternrows(JpConjLabels L, JpConjForms k, string cat) {
		var verb = cat == "v";
		var adj = cat == "ai" || cat == "an";
		var noun = cat == "n";
		var rows = new List<ConjRow>();
		rows.AddRange(pair(L.kchigai, k.drop + "に違いない", k.neg + "に違いない", L.evid));
		rows.AddRange(pair(L.ktono, k.pred + "とのことだ", k.neg + "とのことだ", L.evid));
		rows.AddRange(pair(L.ktoka, k.pred + "とか", k.neg + "とか", L.evid));
		rows.AddRange(pair(L.kktite, k.pred + "って聞いた", k.neg + "って聞いた", L.evid));
		rows.AddRange(pair(L.kppoi, k.stem + "っぽい", "", L.evid));
		if (adj) rows.AddRange(pair(L.kge, k.stem + "げ", "", L.evid));
		if (verb) rows.AddRange(pair(L.kkehai, k.plain + "気配だ", k.neg + "気配だ", L.evid));
		rows.AddRange(pair(L.wake, k.attrib + "わけだ", k.neg + "わけだ", L.duty));
		rows.AddRange(pair(L.wakenai, k.attrib + "わけがない", k.neg + "わけがない", L.duty));
		if (verb) {
			rows.AddRange(pair(L.beki, k.plain + "べきだ", "", L.duty));
			rows.AddRange(pair(L.bekinai, k.plain + "べきではない", "", L.duty));
		}
		if (!noun) rows.AddRange(pair(L.monoda, k.attrib + "ものだ", k.neg + "ものだ", L.duty));
		if (verb) {
			rows.AddRange(pair(L.kotoda, k.plain + "ことだ", k.neg + "ことだ", L.duty));
			rows.AddRange(pair(L.tsumori, k.plain + "つもりだ", k.neg + "つもりだ", L.duty));
			rows.AddRange(pair(L.yotei, k.plain + "予定だ", k.neg + "予定だ", L.duty));
			rows.AddRange(pair(L.gachi, k.ren + "がちだ", "", L.degree));
			rows.AddRange(pair(L.kimi, k.ren + "気味だ", "", L.degree));
			rows.AddRange(pair(L.ippou, k.plain + "一方だ", "", L.degree));
			rows.AddRange(pair(L.bakari, k.plain + "ばかりだ", "", L.degree));
			// ところだ 有三种：辞書形＝即将，た形＝刚刚，ている＝正在。
			rows.AddRange(pair(L.tokoro1, k.plain + "ところだ", "", L.degree));
			rows.AddRange(pair(L.tokoro2, k.ta + "ところだ", "", L.degree));
			rows.AddRange(pair(L.tokoro3, k.teiru + "ところだ", "", L.degree));
		}
		rows.AddRange(pair(L.kana, k.drop + "かな", k.neg + "かな", L.confirm));
		rows.AddRange(pair(L.kashira, k.drop + "かしら", k.neg + "かしら", L.confirm));
		rows.AddRange(pair(L.deshoune, k.drop + "でしょうね", k.neg + "でしょうね", L.confirm));
		rows.AddRange(pair(L.janai, k.attrib + "んじゃないか", k.neg + "んじゃないか", L.confirm));
		// 婉曲的推测：行くのでは（ないか）、学生なのでは（ないか）。比 んじゃないか 更书面、更委婉。
		rows.AddRange(pair(L.nodeha, k.attrib + "のでは、" + k.attrib + "のではないか", k.neg + "のでは", L.confirm));
		rows.AddRange(pair(L.nodakara, k.attrib + "のだから", k.neg + "のだから", L.reason));
		rows.AddRange(pair(L.monode, k.attrib + "もので", k.neg + "もので", L.reason));
		if (verb) rows.AddRange(pair(L.okage, k.ta + "おかげで", "", L.reason));
		if (noun) rows.AddRange(pair(L.okage, k.attribn + "おかげで", "", L.reason));
		// 逆接：动词和い形容词直接接，な形容词和名词先接 だ（静かだけど、学生だけど）。
		// んだけど、のに 用连体形（静かなんだけど、学生なのに）。
		// 口语的 けど・んだけど・のに 否定用 じゃない（学生じゃないけど）；けれど、が 保留 ではない。
		var negk = verb ? k.neg : k.neg.Replace("ではない", "じゃない");
		rows.AddRange(pair(L.kedo, k.pred + "けど", negk + "けど", L.conc));
		rows.AddRange(pair(L.kedomo, k.pred + "けども", negk + "けども", L.conc));
		rows.AddRange(pair(L.keredo, k.pred + "けれど、" + k.pred + "けれども", k.neg + "けれど、" + k.neg + "けれども", L.conc));
		rows.AddRange(pair(L.ndakedo, k.attrib + "んだけど、" + k.attrib + "んだけども", negk + "んだけど", L.conc));
		rows.AddRange(pair(L.ga2, k.pred + "が", k.neg + "が", L.conc));
		rows.AddRange(pair(L.noni, k.attrib + "のに", negk + "のに", L.conc));
		return rows;
	}

	// 断定旧说法（でござる・でそうろう・でおじゃる・であります）的接续。
	// 和 だ 一样：动词、い形容词先接「の」（行くのでござる、高いのでござる），な形容词、名词直接接。
	static string Cops(string cop, string kind, string plain, string nai) {
		var no = kind == "v" || kind == "i" ? "の" : "";
		return plain + no + cop + "、" + nai + no + cop;
	}

	// 句尾的语气助词：中性（よ・ね・よね）、女性（わよ・の・こと）、男性（ぞ・ぜ・さ・わ）、
	// 武士・古风（のじゃ・でござる・でそうろう・なり・でおじゃる）、角色语（にゃ・っす・っしょ）合成一组，
	// 都带肯定和否定两式。最后是口语和网络上的说法（じゃん・じゃね・んじゃね・かよ・ｗ）。
	static List<ConjRow> endrows(JpConjLabels L, string plain, string masu, string kind, string nai, string polneg, string ta = "") {
		var dan = kind == "v" || kind == "i" ? "" : "だ";
		var na = kind == "a" || kind == "n" ? "な" : "";
		var pol = kind == "v" ? masu : plain + "です";
		// なかった：nai 都以「ない」结尾，把末尾的「ない」整个换成「なかった」。
		// 不能用 cut(nai, 2) + かった：那样 たかくない→たかくかった、食べない→食べかった 会拼错。
		var negta = nai.EndsWith("ない", StringComparison.Ordinal) ? cut(nai, 2) + "なかった" : nai;
		if (ta.Length == 0) ta = negta.Length > 2 ? negta : plain;
		// だとの接续：动词和い形容词接 んだと，な形容词和名词接 だと。
		var dato = kind == "v" || kind == "i" ? plain + "んだと" : plain + "だと";
		var rows = new List<ConjRow> {
			new(L.endyo, plain + dan + "よ、" + nai + "よ", L.end),
			new(L.enddesuyo, pol + "よ、" + polneg + "よ", L.end),
			new(L.endne, plain + dan + "ね、" + nai + "ね", L.end),
			new(L.enddesune, pol + "ね、" + polneg + "ね", L.end),
			new(L.endyone, plain + dan + "よね、" + nai + "よね", L.end),
			new(L.enddesuyone, pol + "よね、" + polneg + "よね", L.end),
			new(L.endwayo, plain + dan + "わよ、" + nai + "わよ", L.end),
			new(L.endno, plain + na + "の、" + nai + "の", L.end),
			new(L.endkana, plain + dan + "かな、" + nai + "かな", L.end),
			new(L.endkashira, plain + dan + "かしら、" + nai + "かしら", L.end),
			new(L.zo, plain + dan + "ぞ、" + nai + "ぞ", L.end),
			new(L.ze, plain + dan + "ぜ、" + nai + "ぜ", L.end),
			new(L.sa, plain + dan + "さ、" + nai + "さ", L.end),
			new(L.wa, plain + dan + "わ、" + nai + "わ", L.end),
			new(L.jnoja, plain + na + "のじゃ、" + nai + "のじゃ", L.end),
			// 断定（だ・です）的旧说法：でござる・でそうろう・でおじゃる・であります。
			// 接续和 だ 一样，动词和い形容词要先加「の」（行くのでござる、高いのでござる），
			// な形容词和名词直接接（静かでござる、学生でござる）。否定也走这一套。
			new(L.jdegozaru, Cops("でござる", kind, plain, nai), L.end),
			new(L.jdesourou, Cops("でそうろう", kind, plain, nai), L.end),
			new(L.jojaru, Cops("でおじゃる", kind, plain, nai), L.end),
			// 角色语：军队、猫语、解说、大小姐、体育会、辣妹。
			new(L.jdearimasu, Cops("であります", kind, plain, nai), L.end),
			new(L.jnya, plain + "にゃ、" + nai + "にゃ", L.end),
			new(L.jnanoda, plain + na + "のだ、" + nai + "のだ", L.end),
			// ですわ 只接名词和形容词；动词要先变ます（食べますわ），不能接辞书形。
			new(L.jdesuwa, kind == "v" ? masu + "わ、" + cut(masu, 2) + "ませんわ" : plain + "ですわ、" + nai + "ですわ", L.end),
			new(L.jssu, plain + "っす、" + ta + "っす、" + nai + "っす、" + negta + "っす", L.end),
			new(L.jssho, plain + "っしょ、" + ta + "っしょ、" + nai + "っしょ、" + negta + "っしょ", L.end),
			// 口语的断定・反问：じゃん（＝じゃないか）、じゃね、んじゃね（な形容词和名词是 なんじゃね）。
			// 否定接在 ない 后面：行かないじゃん、行かないんじゃね？、学生じゃなくね？
			new(L.jjan, plain + "じゃん、" + plain + "じゃんね、" + plain + "じゃんか、" + nai + "じゃん", L.end),
			new(L.jane, kind == "a" || kind == "n"
				? plain + "じゃね？、" + plain + "じゃねえか"
				: plain + "じゃないか、" + plain + "じゃねえか", L.end),
			new(L.njane, plain + na + "んじゃね？、" + plain + na + "んじゃねえか、" + nai + "んじゃね？、" + nai + "んじゃねえか", L.end),
			// 「〜なくね？」＝「〜ないよね？」：高くなくね、行かなくね、学生じゃなくね。
			new(L.nakune, cut(nai, 1) + "くね？、" + cut(nai, 1) + "くねえか", L.end),
			// い形容词的「〜くねえ」句尾（＝高くない）：高くねえ、すごくねえ、うるさくねえ。
			// 表记也同ええ形：ー／ぇ。只有い形容词能这样直接收句。
			new(L.kune, kind == "i" ? AiStem(nai) + "くねえ、" + AiStem(nai) + "くねー、" + AiStem(nai) + "くねぇ" : "", L.end),
			// 口语的「〜くって」（＝高くて），句尾也能收：高くって、うるさくって。
			new(L.kutte, kind == "i" ? AiStem(nai) + "くって" : "", L.end),
			// 网络上的玩笑说法：句尾加笑（ｗ／草），否定同样接。
			new(L.jnet, plain + "ｗ、" + plain + "草、" + nai + "ｗ、" + nai + "草", L.end),
			// 传闻・引用：行くんだと、学生だと（「〜だと思う／〜だと言う」的省略）。否定接 ない：
			// 行かないんだと、行かないだと（反问）。
			new(L.dato, dato + "、" + dato + "さ、" + nai + "んだと、" + nai + "だと", L.end),
		};
		// 「〜かよ」是反语、吐槽，接动词、い形容词、名词；な形容词要说 静かなのかよ，不列。
		// 它本身不接否定，「行かないかよ」不自然，否定用下面的 のかよ。
		if (kind != "a") rows.Add(new ConjRow(L.kayo, plain + "かよ", L.end));
		// 詰問的「〜のかよ」：行くのかよ、行かないのかよ；な形容词、名词中间加 な。
		rows.Add(new ConjRow(L.nokayo, plain + na + "のかよ、" + nai + "のかよ", L.end));
		if (kind == "v") {
			rows.Add(new ConjRow(L.endkoto, plain + "こと、" + nai + "こと", L.end));
			// 动词的推量：行くだろ／行くだろう、行かないだろ／行かないだろう（形容词、名词在各自的表里已有）。
			rows.Add(new ConjRow(L.darou, plain + "だろ、" + plain + "だろう、" + nai + "だろ、" + nai + "だろう", L.end));
		}
		if (kind == "a" || kind == "n") rows.Add(new ConjRow(L.jnari, plain + "なり、" + nai + "なり", L.end));
		if (kind == "n") rows.Add(new ConjRow(L.me, plain + "め", L.end));
		return rows;
	}
	// だ・です的敬语说法：丁重的 でございます、尊敬的 でいらっしゃる。な形容词和名词都能接。
	// でござる 本体在 endrows 里（那里知道词性，动词和い形容词要接「の」），不在这里重复列。
	static List<ConjRow> copularows(JpConjLabels L, string word) {
		return new List<ConjRow> {
			new(L.degozaimasu, word + "でございます、" + word + "ではございません", L.cop),
			new(L.degozaimashita, word + "でございました、" + word + "ではございませんでした", L.cop),
			new(L.degozaimashou, word + "でございましょう", L.cop),
			new(L.deirassharu, word + "でいらっしゃる", L.cop),
			new(L.deirasshaimasu, word + "でいらっしゃいます", L.cop),
		};
	}

	// 连用形、て形后面常接的补助动词，和敬体的劝诱・疑问，各成一组。
	// ある・いる 是状态动词，なさる・くださる 本身是敬语，都不接这些。
	static List<ConjRow> auxrows(JpConjLabels L, string plain, string masu, string te, string nai) {
		if (isaru(plain) || isstateiru(plain) || issonkearu(plain)) return new List<ConjRow>();
		var ren = cut(masu, 2);
		var rows = new List<ConjRow> {
			row(L.ngara, ren + "ながら"),
			row(L.tsutsu, ren + "つつ"),
			row(L.tsutsuaru, ren + "つつある"),
			row(L.tagaru + " / " + L.tagaranai, ren + "たがる、" + ren + "たがらない"),
			row(L.yagaru, ren + "やがる"),
			row(L.sugiru, ren + "すぎる"),
			row(L.suginai, ren + "すぎない"),
			row(L.yasui, ren + "やすい"),
			row(L.nikui, ren + "にくい"),
			row(L.souda, ren + "そうだ、" + cut(nai, 1) + "さそうだ"),
			row(L.souni, ren + "そうに、" + ren + "そうな"),
			row(L.kiru, ren + "きる"),
			row(L.kireru, ren + "きれる"),
			row(L.au, ren + "あう"),
			row(L.kakeru, ren + "かける"),
			row(L.kakaru, ren + "かかる"),
			row(L.sokonau, ren + "そこなう"),
		};
		// 每个形都把原形和口语缩略排在一起，中间用顿号分开。
		var stem = cut(te, 1);
		var cha = te.EndsWith("で") ? "じゃ" : "ちゃ";
		var toku = stem + (te.EndsWith("で") ? "どく" : "とく");
		var teerows = new List<ConjRow> {
			row(L.teiru, te + "いる、" + te + "る"),
			row(L.teita, te + "いた、" + te + "た"),
			row(L.teinai, te + "いない、" + te + "ない"),
			row(L.teimasu, te + "います、" + te + "ます"),
			row(L.teoku, te + "おく、" + toku),
			row(L.teshimau, te + "しまう、" + stem + cha + "う、" + stem + (te.EndsWith("で") ? "じまう" : "ちまう")),
			row(L.teshimatta, te + "しまった、" + stem + cha + "った、" + stem + (te.EndsWith("で") ? "じまった" : "ちまった")),
			row(L.tewa, te + "は、" + stem + cha),
			row(L.temiru, te + "みる"),
			row(L.tearu, te + "ある"),
			row(L.tekuru, te + "くる、" + te + "く、" + te + "来い"),
			row(L.teiku, te + "いく、" + te + "く"),
			row(L.tekure, te + "くれ、" + te + "くれないか"),
			row(L.tekudasai, te + "ください、" + te + "くださいませ"),
		};
		var polrows = new List<ConjRow> {
			row(L.mashou, ren + "ましょう"),
			row(L.mashouka, ren + "ましょうか"),
			row(L.masenka, ren + "ませんか"),
		};
		var outs = setgroup(rows, L.aux);
		outs.AddRange(setgroup(teerows, L.auxte));
		outs.AddRange(setgroup(polrows, L.auxpol));
		return outs;
	}

	// ば形 → 口语缩略：行けば→行きゃ、食べれば→食べりゃ、すれば→すりゃ。
	static string ryaf(string ba) {
		if (string.IsNullOrEmpty(ba) || !ba.EndsWith("ば")) return ba;
		var s = ba.Substring(0, ba.Length - 1);
		const string e = "けれせてねめげべでへえ";
		const string i = "きりしちにみぎびぢひい";
		var last = s[s.Length - 1];
		var n = e.IndexOf(last);
		if (n < 0) return s + "ゃ";
		return s.Substring(0, s.Length - 1) + i[n] + "ゃ";
	}

	static List<ConjRow> setgroup(List<ConjRow> rows, string g) {
		foreach (var one in rows) one.G = g;
		return rows;
	}

	static bool isstateiru(string word) {
		word = norm(word);
		return word == "居る" || hira(word) == "いる";
	}

	// なさい・給え接连用形（行き＋なさい／行きたまえ）；な是なさい的省略，同样接连用形（行きな），
	// 和禁止形的「辞书形＋な」（行くな）不是一回事。なさる、くださる这类尊敬动词本身已是敬语，不加。
	static List<ConjRow> nasairows(JpConjLabels L, string plain, string ren) {
		if (issonkearu(plain)) return new List<ConjRow>();
		return new List<ConjRow> {
			row(L.nasai + " / " + L.na, ren + "なさい、" + ren + "な"),
			row(L.tamae, ren + "たまえ"),
		};
	}

	// 方言只列和标准语不同的形，按使用人口和知名度的顺序：关西、九州、东北、广岛。
	// 同一方言内部的细节各地不同，这里取最常见的说法。
	// 除 ない 系外，还列て／た的ウ音便、丁宁体、意向、可能、使役、命令、ている、ておく、てしまう、
	// ば、なければ、たい、ください。ずる动词另走 dialectzuru。
	static List<ConjRow> dialectrows(string word, string kind, JpConjPacked std, JpConjLabels L) {
		if (issonkearu(word)) return new List<ConjRow>();
		if (iszuru(word)) return dialectzuru(std, L);
		var rows = new List<ConjRow>();
		rows.AddRange(dialectkansai(word, kind, std, L));
		rows.AddRange(dialectkyushu(word, kind, std, L));
		rows.AddRange(dialecttohoku(word, kind, std, L));
		rows.AddRange(dialecthiroshima(word, kind, std, L));
		return rows;
	}

	// 关西（大阪）：丁宁 まっ／まへん、ない へん、意向 行こ、可能 行かれへん、使役 行かす、
	// 命令 なはれ、敬语 はる、ている てる、ておく とく、てしまう もた、たい てぇ。
	static List<ConjRow> dialectkansai(string word, string kind, JpConjPacked std, JpConjLabels L) {
		var ren = cut(std.masu, 2);
		var mz = mizen(word, kind, ren);
		var suru = kind == "3" && !iskuru(word);
		var kuru = kind == "3" && iskuru(word);
		var pre = suru ? cut(ren, 1) : "";
		var nai = suru ? pre + "せえへん" : kuru ? "けえへん" : kansainai(mz, kind);
		var rows = new List<ConjRow> {
			new(L.masu, ren + "まっか、" + ren + "まっせ、" + ren + "まんねん", L.dks),
			new(L.masen, ren + "まへん", L.dks),
			new(L.nai, nai, L.dks),
		};
		if (!isaru(word)) rows.Add(new ConjRow(L.naide, (suru ? pre + "せ" : kuru ? "こ" : mz) + "んといて", L.dks));
		rows.Add(new ConjRow(L.nakute, nai + "くて", L.dks));
		rows.Add(new ConjRow(L.nakatta, nai + "かった", L.dks));
		rows.Add(new ConjRow(L.tara, nai + "かったら", L.dks));
		rows.Add(new ConjRow(L.nakereba, nai + "とあかん", L.dks));
		rows.Add(new ConjRow(L.ba, bareba(word, kind, ren, false), L.dks));
		rows.Add(new ConjRow(L.vol, cut(std.vol, 1), L.dks));
		var u = uonte(word, kind);
		if (u.Length > 0) {
			rows.Add(new ConjRow(L.te, u, L.dks));
			rows.Add(new ConjRow(L.ta, uonta(word, kind), L.dks));
		}
		rows.Add(new ConjRow(L.teiru, std.te + "る", L.dks));
		rows.Add(new ConjRow(L.tai, ren + "てぇ", L.dks));
		rows.Add(new ConjRow(L.tekudasai, std.te + "ぇな", L.dks));
		rows.Add(new ConjRow(L.teoku, cut(std.te, 1) + "とく", L.dks));
		rows.Add(new ConjRow(L.teshimau, std.te + "もた、" + std.te + "まう", L.dks));
		if (isaru(word)) return rows;
		if (kind == "2") {
			var s = cut(word, 1);
			rows.Add(new ConjRow(L.pot, s + "られへん", L.dks));
			rows.Add(new ConjRow(L.cau, s + "さす", L.dks));
		} else if (kind == "1") {
			rows.Add(new ConjRow(L.pot, mz + "れへん", L.dks));
			rows.Add(new ConjRow(L.cau, mz + "す", L.dks));
		} else if (suru) {
			rows.Add(new ConjRow(L.pot, "できへん", L.dks));
		} else if (kuru) {
			rows.Add(new ConjRow(L.pot, "こられへん", L.dks));
		}
		if (!isaru(word)) {
			rows.Add(new ConjRow(L.gson, ren + "はる", L.dks));
			rows.Add(new ConjRow(L.jyan, std.plain + "やん、" + nai + "やん", L.dks));
			if (!iskureru(word)) rows.Add(new ConjRow(L.cmd, ren + "なはれ", L.dks));
		}
		return rows;
	}

	// 九州（博多）：ない ん、ている とー／よー、意向 食べろう（一段未然の五段化）、
	// 受身・可能 らるう／れん、命令 れ・んしゃい、ておく とく、てしまう しもうた。
	static List<ConjRow> dialectkyushu(string word, string kind, JpConjPacked std, JpConjLabels L) {
		var ren = cut(std.masu, 2);
		var mz = mizen(word, kind, ren);
		var suru = kind == "3" && !iskuru(word);
		var kuru = kind == "3" && iskuru(word);
		var pre = suru ? cut(ren, 1) : "";
		var n = suru ? pre + "せん" : kuru ? "こん" : mz + "ん";
		var rows = new List<ConjRow> { new(L.nai, n, L.dky) };
		if (!isaru(word)) rows.Add(new ConjRow(L.naide, n + "で", L.dky));
		rows.Add(new ConjRow(L.nakute, n + "くて", L.dky));
		rows.Add(new ConjRow(L.nakatta, n + "かった", L.dky));
		rows.Add(new ConjRow(L.tara, n + "かったら", L.dky));
		rows.Add(new ConjRow(L.nakereba, n + "ば（いかん）", L.dky));
		rows.Add(new ConjRow(L.ba, bareba(word, kind, ren, false), L.dky));
		var u = uonte(word, kind);
		if (u.Length > 0) {
			rows.Add(new ConjRow(L.te, u, L.dky));
			rows.Add(new ConjRow(L.ta, uonta(word, kind), L.dky));
		}
		rows.Add(new ConjRow(L.teiru, cut(std.te, 1) + "とー、" + ren + "よー", L.dky));
		rows.Add(new ConjRow(L.tai, ren + "たか", L.dky));
		rows.Add(new ConjRow(L.tekudasai, ren + "んしゃい", L.dky));
		rows.Add(new ConjRow(L.teoku, cut(std.te, 1) + "とく", L.dky));
		rows.Add(new ConjRow(L.teshimau, std.te + "しもうた", L.dky));
		if (isaru(word)) return rows;
		if (kind == "2") {
			var s = cut(word, 1);
			rows.Add(new ConjRow(L.vol, s + "ろう", L.dky));
			rows.Add(new ConjRow(L.pot, s + "らるう、" + s + "きらん", L.dky));
			rows.Add(new ConjRow(L.cau, s + "さす", L.dky));
			if (!iskureru(word)) rows.Add(new ConjRow(L.cmd, mz + "れ、" + ren + "んしゃい", L.dky));
		} else if (kind == "1") {
			rows.Add(new ConjRow(L.pot, mz + "れん", L.dky));
			rows.Add(new ConjRow(L.cau, mz + "す", L.dky));
			rows.Add(new ConjRow(L.cmd, ren + "んしゃい", L.dky));
		} else if (suru) {
			rows.Add(new ConjRow(L.cmd, pre + "せれ、" + ren + "んしゃい", L.dky));
		} else {
			rows.Add(new ConjRow(L.cmd, "こい、" + ren + "んしゃい", L.dky));
		}
		return rows;
	}

	// 东北（仙台）：ない ね、过去 たった、意向 べ／っぺ、命令 い・さい、なければ ねげね、
	// 丁宁 す、たい てぇ、ください けろ。
	static List<ConjRow> dialecttohoku(string word, string kind, JpConjPacked std, JpConjLabels L) {
		var ren = cut(std.masu, 2);
		var mz = mizen(word, kind, ren);
		var nai = mz + "ね";
		var rows = new List<ConjRow>();
		if (isaru(word)) return rows;
		rows.Add(new ConjRow(L.nai, nai, L.dth));
		rows.Add(new ConjRow(L.naide, nai + "で", L.dth));
		rows.Add(new ConjRow(L.nakute, nai + "くて", L.dth));
		rows.Add(new ConjRow(L.nakatta, nai + "かった", L.dth));
		rows.Add(new ConjRow(L.tara, nai + "かったら", L.dth));
		rows.Add(new ConjRow(L.nakereba, mz + "ねげね", L.dth));
		rows.Add(new ConjRow(L.masu, std.plain + "す", L.dth));
		rows.Add(new ConjRow(L.ta, std.ta + "った", L.dth));
		rows.Add(new ConjRow(L.vol, kind == "2" ? cut(std.plain, 1) + "っぺ" : std.plain + "べ", L.dth));
		rows.Add(new ConjRow(L.tai, ren + "てぇ", L.dth));
		rows.Add(new ConjRow(L.tekudasai, std.te + "けろ、" + ren + "さい", L.dth));
		if (!iskureru(word) && kind == "2") rows.Add(new ConjRow(L.cmd, cut(word, 1) + "らい、" + ren + "さい", L.dth));
		else if (!iskureru(word) && kind == "1") rows.Add(new ConjRow(L.cmd, mz + "い、" + ren + "さい", L.dth));
		return rows;
	}

	// 广岛：ない ん、ている とる／ちょる／よる、意向 こー・みゅー、可能 かれん、使役 かす、
	// 命令 んちゃい、ておく とく／ちょく、てしまう しもーた、なければ にゃあ、丁宁 まへん。
	static List<ConjRow> dialecthiroshima(string word, string kind, JpConjPacked std, JpConjLabels L) {
		var ren = cut(std.masu, 2);
		var mz = mizen(word, kind, ren);
		var suru = kind == "3" && !iskuru(word);
		var kuru = kind == "3" && iskuru(word);
		var pre = suru ? cut(ren, 1) : "";
		var n = suru ? pre + "せん" : kuru ? "こん" : mz + "ん";
		var rows = new List<ConjRow> {
			new(L.masen, ren + "まへん", L.dhi),
			new(L.nai, n, L.dhi),
		};
		if (!isaru(word)) rows.Add(new ConjRow(L.naide, n + "で", L.dhi));
		rows.Add(new ConjRow(L.nakute, n + "くて", L.dhi));
		rows.Add(new ConjRow(L.nakatta, n + "かった", L.dhi));
		rows.Add(new ConjRow(L.tara, n + "かったら", L.dhi));
		rows.Add(new ConjRow(L.nakereba, mz + "にゃあ", L.dhi));
		rows.Add(new ConjRow(L.ba, bareba(word, kind, ren, true), L.dhi));
		var u = uonte(word, kind);
		if (u.Length > 0) {
			rows.Add(new ConjRow(L.te, u, L.dhi));
			rows.Add(new ConjRow(L.ta, uonta(word, kind), L.dhi));
		}
		rows.Add(new ConjRow(L.vol, kind == "1" ? cut(std.vol, 1) + "ー"
			: kind == "2" ? cut(word, 1) + "ゅー"
			: suru ? pre + "しょー" : "こー", L.dhi));
		rows.Add(new ConjRow(L.teiru, cut(std.te, 1) + "とる、" + cut(std.te, 1) + "ちょる、" + ren + "よる", L.dhi));
		rows.Add(new ConjRow(L.tai, ren + "とう", L.dhi));
		rows.Add(new ConjRow(L.tekudasai, ren + "んちゃい", L.dhi));
		rows.Add(new ConjRow(L.teoku, cut(std.te, 1) + "とく、" + cut(std.te, 1) + "ちょく", L.dhi));
		rows.Add(new ConjRow(L.teshimau, std.te + "しもーた", L.dhi));
		if (isaru(word)) return rows;
		if (kind == "1") {
			rows.Add(new ConjRow(L.pot, mz + "れん", L.dhi));
			rows.Add(new ConjRow(L.cau, mz + "す", L.dhi));
		} else if (kind == "2") {
			var s = cut(word, 1);
			rows.Add(new ConjRow(L.pot, s + "られん", L.dhi));
			rows.Add(new ConjRow(L.cau, s + "さす", L.dhi));
		} else if (suru) {
			rows.Add(new ConjRow(L.pot, pre + "できん", L.dhi));
		} else {
			rows.Add(new ConjRow(L.pot, "こられん", L.dhi));
		}
		if (!isaru(word) && !iskureru(word)) rows.Add(new ConjRow(L.gson, ren + "んさる", L.dhi));
		return rows;
	}

	// ワ行五段（買う・言う・笑う）的て／た是ウ音便：かな書きなら こうて／わろうて，汉字词干照写 買うて。
	// 其他动词没有这一形，返回空串。
	static string uonte(string word, string kind) {
		if (kind != "1" || !ends(word, "う") || isute(word)) return "";
		var stem = cut(word, 1);
		if (stem.Length == 0) return "";
		return A2O.TryGetValue(last(stem), out var o) ? cut(stem, 1) + o + "うて" : word + "て";
	}

	static string uonta(string word, string kind) {
		var t = uonte(word, kind);
		return t.Length == 0 ? "" : cut(t, 1) + "た";
	}

	// ば形的方言：五段 行きゃ／買いゃ，一段 食べりゃ，する すりゃ，くる くりゃ；广岛在后面加 あ。
	static string bareba(string word, string kind, string ren, bool longv) {
		var s = kind == "2" ? cut(word, 1) + "りゃ"
			: kind == "3" ? (iskuru(word) ? "くりゃ" : "すりゃ")
			: ren + "ゃ";
		return longv ? s + "あ" : s;
	}

	// ずる动词的方言按连用形 じ 走（信じへん、信じん、信じとる），和一段一样；只有东北的意向接辞书形。
	static List<ConjRow> dialectzuru(JpConjPacked std, JpConjLabels L) {
		var ji = cut(std.masu, 2);
		var te = std.te;
		return new List<ConjRow> {
			// 关西
			new(L.masu, ji + "まっか、" + ji + "まんねん", L.dks),
			new(L.nai, ji + "へん", L.dks),
			new(L.naide, ji + "んといて", L.dks),
			new(L.nakute, ji + "へんくて", L.dks),
			new(L.nakatta, ji + "へんかった", L.dks),
			new(L.tara, ji + "へんかったら", L.dks),
			new(L.nakereba, ji + "へんとあかん", L.dks),
			new(L.ba, ji + "ゃ", L.dks),
			new(L.vol, ji + "よ", L.dks),
			new(L.pot, ji + "られへん", L.dks),
			new(L.cau, ji + "さす", L.dks),
			new(L.tai, ji + "てぇ", L.dks),
			new(L.teoku, cut(te, 1) + "とく", L.dks),
			new(L.teshimau, te + "もた", L.dks),
			new(L.tekudasai, te + "ぇな", L.dks),
			new(L.gson, ji + "はる", L.dks),
			new(L.jyan, std.plain + "やん、" + ji + "へんやん", L.dks),
			new(L.cmd, ji + "なはれ", L.dks),
			// 九州
			new(L.nai, ji + "ん", L.dky),
			new(L.naide, ji + "んで", L.dky),
			new(L.nakute, ji + "んくて", L.dky),
			new(L.nakatta, ji + "んかった", L.dky),
			new(L.tara, ji + "んかったら", L.dky),
			new(L.nakereba, ji + "んば（いかん）", L.dky),
			new(L.ba, ji + "ゃ", L.dky),
			new(L.vol, ji + "ろう", L.dky),
			new(L.pot, ji + "らるう、" + ji + "きらん", L.dky),
			new(L.cau, ji + "さす", L.dky),
			new(L.tai, ji + "たか", L.dky),
			new(L.teoku, cut(te, 1) + "とく", L.dky),
			new(L.teshimau, te + "しもうた", L.dky),
			new(L.tekudasai, ji + "んしゃい", L.dky),
			new(L.cmd, ji + "れ、" + ji + "んしゃい", L.dky),
			// 东北
			new(L.nai, ji + "ね", L.dth),
			new(L.naide, ji + "ねで", L.dth),
			new(L.nakute, ji + "ねくて", L.dth),
			new(L.nakatta, ji + "ねかった", L.dth),
			new(L.tara, ji + "ねかったら", L.dth),
			new(L.nakereba, ji + "ねげね", L.dth),
			new(L.ta, std.ta + "った", L.dth),
			new(L.vol, std.plain + "べ", L.dth),
			new(L.tai, ji + "てぇ", L.dth),
			new(L.tekudasai, te + "けろ、" + ji + "さい", L.dth),
			new(L.cmd, ji + "らい、" + ji + "さい", L.dth),
			// 广岛
			new(L.masen, ji + "まへん", L.dhi),
			new(L.nai, ji + "ん", L.dhi),
			new(L.naide, ji + "んで", L.dhi),
			new(L.nakute, ji + "んくて", L.dhi),
			new(L.nakatta, ji + "んかった", L.dhi),
			new(L.tara, ji + "んかったら", L.dhi),
			new(L.nakereba, ji + "にゃあ", L.dhi),
			new(L.ba, ji + "ゃあ", L.dhi),
			new(L.vol, ji + "ょー", L.dhi),
			new(L.pot, ji + "られん", L.dhi),
			new(L.cau, ji + "さす", L.dhi),
			new(L.tai, ji + "とう", L.dhi),
			new(L.teoku, cut(te, 1) + "とく、" + cut(te, 1) + "ちょく", L.dhi),
			new(L.teshimau, te + "しもーた", L.dhi),
			new(L.tekudasai, ji + "んちゃい", L.dhi),
			new(L.teiru, cut(te, 1) + "とる、" + cut(te, 1) + "ちょる、" + ji + "よる", L.dhi),
			new(L.gson, ji + "んさる", L.dhi),
		};
	}

	// 方言用的未然形：五段是a段（行か），一段是词干（食べ），する是连用形（勉強し），くる是こ。
	static string mizen(string word, string kind, string ren) {
		if (kind == "3") return iskuru(word) ? "こ" : ren;
		if (kind == "2") return cut(word, 1);
		var col = COL.TryGetValue(last(word), out var found) ? found : null;
		return col != null ? cut(word, 1) + col[0] : "";
	}

	// 关西的「ない」。一段で词干只有一拍时（見・寝・出）用「やへん」：見やへん、寝やへん。
	static string kansainai(string mz, string kind) {
		if (kind == "2" && mz.Length == 1) return mz + "やへん";
		return mz + "へん";
	}

	static JpConjPacked godan(string word, string flag, JpConjLabels L) {
		var end = last(word);
		var col = COL.TryGetValue(end, out var found) ? found : null;
		if (col == null) return fail(L.bad1);
		var stem = cut(word, 1);
		var a = stem + col[0];
		var i = stem + col[1];
		var e = stem + col[3];
		var o = stem + col[4];
		var te = stem + col[5];
		var ta = stem + col[6];
		var cmd = e;
		if (flag == "iku" || isiku(word)) { te = stem + "って"; ta = stem + "った"; }
		if (flag == "ute" || isute(word)) { te = stem + "うて"; ta = stem + "うた"; }
		if (flag == "aru" || issonkearu(word)) { i = stem + "い"; cmd = stem + "い"; }
		var nai = isaru(word) ? arunai(word) : a + "ない";
		return pack(L, word, i + "ます", nai, te, ta, e + "ば", cmd, o + "う", e + "る",
			a + "れる", a + "せる", a + "せられる");
	}

	static JpConjPacked ichidan(string word, JpConjLabels L) {
		if (last(word) != "る") return fail(L.bad2);
		var stem = cut(word, 1);
		var cmd = iskureru(word) ? stem : stem + "ろ、" + stem + "よ";
		return pack(L, word, stem + "ます", stem + "ない", stem + "て", stem + "た", stem + "れば",
			cmd, stem + "よう", stem + "られる", stem + "られる", stem + "させる", stem + "させられる");
	}

	static JpConjPacked surukuru(string word, string sub, JpConjLabels L) {
		if (sub == "kuru" || iskuru(word)) return kuru(word, L);
		if (sub == "zuru" || iszuru(word)) return zuru(word, L);
		if (!issuru(word)) return fail(L.bad3);
		var stem = word == "為る" || hira(word) == "する" ? "" : cut(word, 2);
		var plain = stem + "する";
		var got = pack(L, plain, stem + "します", stem + "しない", stem + "して", stem + "した", stem + "すれば",
			stem + "しろ、" + stem + "せよ", stem + "しよう", stem + "できる", stem + "される",
			stem + "させる", stem + "させられる");
		got.sub = "suru";
		return got;
	}

	static JpConjPacked kuru(string word, JpConjLabels L) {
		var k = word == "来る" || word == "來る";
		var nai = k ? "来ない" : "こない";
		var masu = k ? "来ます" : "きます";
		var te = k ? "来て" : "きて";
		var ta = k ? "来た" : "きた";
		var plain = k ? "来る" : "くる";
		var got = pack(L, plain, masu, nai, te, ta, k ? "来れば" : "くれば",
			k ? "来い" : "こい", k ? "来よう" : "こよう", k ? "来られる" : "こられる",
			k ? "来られる" : "こられる", k ? "来させる" : "こさせる", k ? "来させられる" : "こさせられる");
		got.sub = "kuru";
		return got;
	}

	// ずる动词（サ変）：信ずる・命ずる・重んずる。する と じる が混ざった活用をする。
	// 未然 ぜ／じ（信ぜない・信じない）、連用 じ（信じます・信じて）、終止・連体 ずる、
	// 仮定 ずれ（信ずれば）、命令 じろ／ぜよ。受身・使役は ぜ と じ の両形を並べる。
	static JpConjPacked zuru(string word, JpConjLabels L) {
		if (!ends(word, "ずる") || word.Length < 3) return fail(L.bad3);
		var stem = cut(word, 2);
		var ji = stem + "じ";
		var ze = stem + "ぜ";
		var got = pack(L, word, ji + "ます", ji + "ない", ji + "て", ji + "た", stem + "ずれば",
			ji + "ろ、" + ze + "よ", ji + "よう", ji + "られる",
			ze + "られる、" + ji + "られる", ze + "させる、" + ji + "させる", ji + "させられる");
		got.sub = "zuru";
		return got;
	}

	static string arunai(string word) {
		if (word == "有る" || word == "在る") return "ない";
		return cut(word, 2) + "ない";
	}

	// ───────── 判断 ─────────

	static string[] findpre(string word) {
		word = norm(word);
		if (word.Length == 0) return null;
		var h = hira(word);
		string[] one = null;
		var n = 0;
		foreach (var p in PICKS) {
			if (p[1] == word) return p;
			if (p[2] == word || p[2] == h) { n++; one = p; }
		}
		return n == 1 ? one : null;
	}

	static bool iskuru(string word) {
		word = norm(word);
		return hira(word) == "くる" || word == "来る" || word == "來る";
	}

	static bool issuru(string word) {
		word = norm(word);
		return hira(word) == "する" || word == "為る" || ends(hira(word), "する");
	}

	// ずる动词：信ずる、命ずる、重んずる 这类，辞书形以 ずる 结尾（重んずる 的词干带ん）。
	static bool iszuru(string word) {
		var h = hira(norm(word));
		return h.Length >= 3 && ends(h, "ずる");
	}

	static bool isiku(string word) {
		word = norm(word);
		if (ends(hira(word), "いく")) return true;
		return ends(word, "行く") || ends(word, "逝く") || ends(word, "往く");
	}

	static bool isaru(string word) {
		word = norm(word);
		return word == "有る" || word == "在る" || ends(hira(word), "ある");
	}

	static bool iskureru(string word) {
		word = norm(word);
		return word == "くれる" || word == "呉れる" || hira(word) == "くれる";
	}

	static bool isute(string word) {
		word = norm(word);
		var h = hira(word);
		if (word == "問う" || word == "請う" || word == "乞う" || word == "恋う" || word == "厭う" || word == "訪う")
			return true;
		return h == "とう" || h == "こう";
	}

	static bool issonkearu(string word) {
		word = norm(word);
		var h = hira(word);
		if (h == "なさる" || h == "くださる" || h == "いらっしゃる" || h == "おっしゃる" || h == "ござる")
			return true;
		return word == "為さる" || word == "下さる";
	}

	static string norm(string s) {
		var sb = new StringBuilder();
		foreach (var c in s ?? "")
			if (!char.IsWhiteSpace(c)) sb.Append(c);
		return hira(sb.ToString());
	}

	static string hira(string s) {
		var sb = new StringBuilder(s.Length);
		foreach (var c in s) {
			var code = (int)c;
			sb.Append(code >= 0x30A1 && code <= 0x30F6 ? (char)(code - 0x60) : c);
		}
		return sb.ToString();
	}

	static string last(string s) => string.IsNullOrEmpty(s) ? "" : s.Substring(s.Length - 1);

	// JS 的 slice(0, -n)：不足 n 个字符时得空串，不能像 C# 那样抛异常。
	static string cut(string s, int n) {
		var k = s.Length - n;
		return k > 0 ? s.Substring(0, k) : "";
	}

	static bool ends(string s, string suf) =>
		s.Length >= suf.Length && s.EndsWith(suf, StringComparison.Ordinal);

	static ConjRow row(string lab, string val) => new ConjRow(lab, val);

	static JpConjPacked fail(string err) => new JpConjPacked { ok = false, err = err };

	// ───────── 敬语 ─────────

	static List<ConjRow> keigo(string word, string masu, string pas, JpConjLabels L, string te) {
		if (issonkearu(word)) return new List<ConjRow>();
		var ren = cut(masu, 2);
		var spec = lexof(word);
		var prod = prodof(word, ren);
		var blockS = spec != null && (spec.only || spec.onlyson);
		var blockK = spec != null && (spec.only || spec.onlyken);
		var son = string.IsNullOrEmpty(spec?.son) ? "" : spec.son;
		var ken = string.IsNullOrEmpty(spec?.ken) ? "" : spec.ken;
		if (!blockS) son = joinuniq(son, prod.son);
		if (!blockK) ken = joinuniq(ken, prod.ken);
		var itas = blockK ? "" : (prod.itas ?? "");
		if (itas.Length > 0 && ken.IndexOf(itas, StringComparison.Ordinal) >= 0) itas = "";
		var tei = string.IsNullOrEmpty(spec?.tei) ? "" : spec.tei;
		if (tei.Length > 0 && tei == ken) tei = "";
		var kud = string.IsNullOrEmpty(spec?.kud) ? (blockS ? "" : (prod.kud ?? "")) : spec.kud;
		var rows = new List<ConjRow>();
		pushk(rows, L.son, son, L.gson);
		pushm(rows, L.sonm, son, L.gson);
		if (!string.IsNullOrEmpty(pas)) {
			pushk(rows, L.sonr, pas, L.gson);
			pushm(rows, L.sonrm, pas, L.gson);
		}
		pushk(rows, L.kud, kud, L.gson);
		// 尊敬语命令：～ていらっしゃい／～てらっしゃい（行ってらっしゃい），跟在 ください 后面。
		if (!isaru(word)) rows.Add(new ConjRow(L.terasshai, te + "いらっしゃい、" + te + "らっしゃい", L.gson));
		pushk(rows, L.ken, ken, L.gken);
		pushm(rows, L.kenm, ken, L.gken);
		pushk(rows, L.itas, itas, L.gken);
		pushm(rows, L.itasm, itas, L.gken);
		pushk(rows, L.tei, tei, L.gtei);
		pushm(rows, L.teim, tei, L.gtei);
		return rows;
	}

	static void pushk(List<ConjRow> rows, string lab, string val, string g) {
		if (string.IsNullOrEmpty(val)) return;
		rows.Add(new ConjRow(lab, val, g));
	}

	static void pushm(List<ConjRow> rows, string lab, string val, string g) {
		var m = mapmasu(val);
		if (string.IsNullOrEmpty(m) || m == val) return;
		rows.Add(new ConjRow(lab, m, g));
	}

	static JpConjLex prodof(string word, string ren) {
		var empty = new JpConjLex();
		var h = hira(word);
		if (issonkearu(word) || iskureru(word)) return empty;
		if (h == "する" || word == "為る" || iskuru(word)) return empty;
		if (h == "いく" || word == "行く" || word == "逝く" || word == "往く") return empty;
		if (h == "いう" || word == "言う" || word == "云う") return empty;
		if (h == "いる" || word == "居る") return empty;
		if (h == "みる" || word == "見る" || word == "観る") return empty;
		if (iszuru(word)) return empty;
		if (isiku(word)) return empty;
		if (issuru(word)) {
			var pre = cut(word, 2);
			if (pre.Length == 0) return empty;
			if (kanjionly(pre)) {
				return new JpConjLex {
					son = "ご" + pre + "になる",
					ken = "ご" + pre + "する",
					itas = pre + "いたす",
					kud = pre + "なさってください",
				};
			}
			return new JpConjLex {
				son = "お" + pre + "になる",
				ken = "お" + pre + "する",
				itas = pre + "いたす",
				kud = "お" + pre + "ください",
			};
		}
		if (string.IsNullOrEmpty(ren) || ren.Length < 2) return empty;
		return new JpConjLex {
			son = "お" + ren + "になる",
			ken = "お" + ren + "する",
			itas = "お" + ren + "いたす",
			kud = "お" + ren + "ください",
		};
	}

	static JpConjLex lexof(string word) {
		var k = keyof(word);
		if (k.Length == 0) return null;
		return KEIGO.TryGetValue(k, out var found) ? found : null;
	}

	static string keyof(string word) {
		word = norm(word);
		var h = hira(word);
		if (KEYALIAS.TryGetValue(word, out var alias)) return alias;
		return KEYKANA.TryGetValue(h, out var kana) ? kana : "";
	}

	static string joinuniq(string a, string b) {
		var parts = new List<string>();
		add(a);
		add(b);
		return string.Join("、", parts);

		void add(string s) {
			if (string.IsNullOrEmpty(s)) return;
			foreach (var p in s.Split('、'))
				if (p.Length > 0 && !parts.Contains(p)) parts.Add(p);
		}
	}

	static string mapmasu(string s) {
		if (string.IsNullOrEmpty(s)) return "";
		var outs = new List<string>();
		foreach (var one in s.Split('、')) {
			var m = masuone(one);
			if (m.Length > 0 && !outs.Contains(m)) outs.Add(m);
		}
		return string.Join("、", outs);
	}

	static string masuone(string s) {
		var h = hira(s);
		if (ends(s, "です") || ends(h, "です")) return s;
		if (ends(h, "いらっしゃる") || ends(s, "いらっしゃる")) return cut(s, 1) + "います";
		if (ends(h, "おっしゃる") || ends(s, "おっしゃる")) return cut(s, 1) + "います";
		if (ends(h, "くださる") || ends(s, "くださる") || ends(s, "下さる")) return cut(s, 1) + "います";
		if (ends(h, "ござる") || ends(s, "ござる")) return cut(s, 1) + "います";
		if (ends(h, "なさる") || ends(s, "なさる") || ends(s, "為さる")) return cut(s, 1) + "います";
		if (ends(s, "になる") || ends(h, "になる")) return cut(s, 3) + "になります";
		if (ends(s, "する") || ends(h, "する")) return cut(s, 2) + "します";
		if (ends(s, "いたす") || ends(h, "いたす")) return cut(s, 3) + "いたします";
		if (ends(s, "られる") || ends(s, "れる") || ends(h, "られる") || ends(h, "れる")) return cut(s, 1) + "ます";
		if (ends(s, "上げる") || ends(s, "存じる") || ends(s, "かける")) return cut(s, 1) + "ます";
		if (ends(h, "あげる") || ends(h, "ぞんじる") || ends(h, "かける")) return cut(s, 1) + "ます";
		return godanmasu(s);
	}

	static string godanmasu(string s) {
		var m = new Dictionary<string, string> {
			["う"] = "い", ["く"] = "き", ["ぐ"] = "ぎ", ["す"] = "し", ["つ"] = "ち",
			["ぬ"] = "に", ["ぶ"] = "び", ["む"] = "み", ["る"] = "り",
		};
		var end = last(s);
		return m.TryGetValue(end, out var one) ? cut(s, 1) + one + "ます" : "";
	}

	static bool kanjionly(string s) {
		if (s.Length == 0) return false;
		foreach (var c in s) {
			var code = (int)c;
			if (code < 0x4E00 || code > 0x9FFF) return false;
		}
		return true;
	}
}
