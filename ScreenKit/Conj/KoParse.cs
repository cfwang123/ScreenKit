using System;
using System.Collections.Generic;
using System.Linq;

namespace ScreenKit;

sealed class KoGram {
	public string Id = "";
	public string Gram = "";
	public string Mean = "";
	public string Cat = "";
	public string Rule = "";
	public string Con = "";
	public string Close = "";
	public bool Terminal;
	public int Freq = 5;
	public string Tag = "";
}

sealed class KoPeel {
	public string Surf = "";
	public string[] Ids = Array.Empty<string>();
}

static partial class KoConj {
	const int JG_D = 7, JG_S = 19;

	sealed class KoState {
		public string Pre = "";
		public List<KoSyl> S = new();
		public string Irr = "";
		public string Kind = "v";
		public bool Hon, Past, Done;
		public string Fixed = "";
		public string Word = "";
		public string Con = "";
	}

	static readonly KoGram[] KOG = {
		new() { Id = "si", Gram = "-(으)시-", Mean = "主体敬语，插在词干和词尾之间", Cat = "先语末语尾", Rule = "接词干；带收音 → 으시", Close = "close", Freq = 8 },
		new() { Id = "past", Gram = "-았/었-", Mean = "过去", Cat = "先语末语尾", Rule = "接词干；末元音 아/오 → 았，其余 → 었", Close = "close", Freq = 9 },
		new() { Id = "get", Gram = "-겠-", Mean = "推测·意志", Cat = "先语末语尾", Rule = "接词干或先语末", Close = "close", Freq = 6 },
		new() { Id = "hey", Gram = "-아/어요", Mean = "해요体·准敬阶", Cat = "语末语尾", Rule = "接词干或先语末", Terminal = true, Freq = 10 },
		new() { Id = "hap", Gram = "-(스)ㅂ니다", Mean = "尊敬阶", Cat = "语末语尾", Rule = "带收音 → 습니다，开音节 → ㅂ니다", Terminal = true, Freq = 8 },
		new() { Id = "haq", Gram = "-(스)ㅂ니까", Mean = "尊敬阶疑问", Cat = "语末语尾", Rule = "带收音 → 습니까，开音节 → ㅂ니까", Terminal = true, Freq = 6 },
		new() { Id = "da", Gram = "-다/는다", Mean = "卑阶", Cat = "语末语尾", Rule = "动词 → 는다，形容词 → 다", Terminal = true, Freq = 7 },
		new() { Id = "eo", Gram = "-아/어", Mean = "平语", Cat = "语末语尾", Rule = "接词干；末元音与 아/어 缩合", Terminal = true, Freq = 9 },
		new() { Id = "go", Gram = "-고", Mean = "并列", Cat = "连接语尾", Rule = "接词干", Terminal = true, Freq = 10 },
		new() { Id = "ji", Gram = "-지", Mean = "断定", Cat = "连接语尾", Rule = "接词干", Terminal = true, Freq = 9 },
		new() { Id = "seo", Gram = "-아/어서", Mean = "然后·原因", Cat = "连接语尾", Rule = "接词干；末元音与 아/어 缩合", Terminal = true, Freq = 9 },
		new() { Id = "myeon", Gram = "-(으)면", Mean = "条件", Cat = "连接语尾", Rule = "带收音 → 으면", Terminal = true, Freq = 9 },
		new() { Id = "nikka", Gram = "-(으)니까", Mean = "原因", Cat = "连接语尾", Rule = "带收音 → 으니까", Terminal = true, Freq = 9 },
		new() { Id = "jiman", Gram = "-지만", Mean = "转折", Cat = "连接语尾", Rule = "接词干", Terminal = true, Freq = 8 },
		new() { Id = "neunde", Gram = "-(으)ㄴ데", Mean = "背景", Cat = "连接语尾", Rule = "动词 → 는데，形容词 → 은데", Terminal = true, Freq = 8 },
		new() { Id = "reo", Gram = "-(으)러", Mean = "目的", Cat = "连接语尾", Rule = "带收音 → 으러", Terminal = true, Freq = 7 },
		new() { Id = "ryeogo", Gram = "-(으)려고", Mean = "打算", Cat = "连接语尾", Rule = "带收音 → 으려고", Terminal = true, Freq = 7 },
		new() { Id = "ge", Gram = "-게", Mean = "方式", Cat = "连接语尾", Rule = "接词干", Terminal = true, Freq = 8 },
		new() { Id = "dorok", Gram = "-도록", Mean = "使·直到", Cat = "连接语尾", Rule = "接词干", Terminal = true, Freq = 6 },
		new() { Id = "goitda", Gram = "-고 있다", Mean = "正在做", Cat = "补助动词构成", Rule = "动词词干 + 고 + 있다，作一层", Close = "close", Freq = 9 },
		new() { Id = "jianh", Gram = "-지 않다", Mean = "否定", Cat = "补助动词构成", Rule = "词干 + 지 + 않다，作一层", Close = "close", Freq = 8 },
		new() { Id = "sipio", Gram = "-(으)십시오", Mean = "尊敬阶命令", Cat = "语末语尾", Rule = "带收音 → 으십시오", Terminal = true, Freq = 6 },
		new() { Id = "bsida", Gram = "-(으)ㅂ시다", Mean = "尊敬阶劝诱", Cat = "语末语尾", Rule = "带收音 → 읍시다", Terminal = true, Freq = 6 },
		new() { Id = "ja", Gram = "-자", Mean = "劝诱", Cat = "语末语尾", Rule = "接词干", Terminal = true, Freq = 6 },
		new() { Id = "hao", Gram = "-오/-소", Mean = "하오体", Cat = "语末语尾", Rule = "开音节 → 오，闭音节 → 소", Terminal = true, Freq = 3 },
		new() { Id = "gsna", Gram = "-나", Mean = "경상 疑问", Cat = "方言·语末语尾", Rule = "庆尚道，接词干；标准语 -느냐", Terminal = true, Freq = 3, Tag = "gs" },
		new() { Id = "gsno", Gram = "-노", Mean = "경상 感叹", Cat = "方言·语末语尾", Rule = "庆尚道，接词干；标准语 -네", Terminal = true, Freq = 2, Tag = "gs" },
		new() { Id = "jejusuda", Gram = "-수다", Mean = "济州 陈述", Cat = "方言·语末语尾", Rule = "济州，动词接 해体形；形容词接词干", Terminal = true, Freq = 2, Tag = "jj" },
		new() { Id = "hamseum", Gram = "-슴다", Mean = "咸镜 陈述", Cat = "方言·语末语尾", Rule = "咸镜道，标准语 니다", Terminal = true, Freq = 2, Tag = "hg" },
		new() { Id = "munhwabne", Gram = "-ㅂ네다", Mean = "文化语 陈述", Cat = "方言·语末语尾", Rule = "朝鲜文化语，标准语 니다", Terminal = true, Freq = 2, Tag = "kp" },
		new() { Id = "archeura", Gram = "-으라", Mean = "古代 命令", Cat = "古语·语末语尾", Rule = "接词干，带收音 → 으라", Terminal = true, Freq = 2, Tag = "arch" },
		new() { Id = "archnoni", Gram = "-노니", Mean = "古代 陈述", Cat = "古语·连接语尾", Rule = "接词干", Terminal = true, Freq = 2, Tag = "arch" },
		new() { Id = "archgeon", Gram = "-건마는", Mean = "古代 转折", Cat = "古语·连接语尾", Rule = "接词干", Terminal = true, Freq = 2, Tag = "arch" },
		new() { Id = "goSip", Gram = "-고 싶다", Mean = "想做", Cat = "补助动词构成", Rule = "词干 + 고 + 싶다，作一层", Close = "close", Freq = 9 },
		new() { Id = "suit", Gram = "-(으)ㄹ 수 있다", Mean = "能", Cat = "补助动词构成", Rule = "ㄹ 形 + 수 + 있다，作一层", Close = "close", Freq = 8 },
		new() { Id = "suitN", Gram = "-(으)ㄹ 수 없다", Mean = "不能", Cat = "补助动词构成", Rule = "ㄹ 形 + 수 + 없다，作一层", Close = "close", Freq = 7 },
		new() { Id = "yaHada", Gram = "-아/어야 하다", Mean = "必须", Cat = "补助动词构成", Rule = "아/어 形 + 야 + 하다，作一层", Close = "close", Freq = 8 },
		new() { Id = "jiMal", Gram = "-지 말다", Mean = "禁止", Cat = "补助动词构成", Rule = "词干 + 지 + 말다，作一层", Close = "close", Freq = 7 },
		new() { Id = "jiMaseyo", Gram = "-지 마세요", Mean = "请不要", Cat = "语末语尾", Rule = "词干 + 지 마세요", Terminal = true, Freq = 8 },
		new() { Id = "lGeo", Gram = "-(으)ㄹ 거예요", Mean = "将来·打算", Cat = "语末语尾", Rule = "ㄹ 形 + 거예요", Terminal = true, Freq = 8 },
		new() { Id = "lGeoPast", Gram = "-(으)ㄹ 거였어요", Mean = "过去将来", Cat = "语末语尾", Rule = "ㄹ 形 + 거였어요", Terminal = true, Freq = 4 },
		new() { Id = "lKka", Gram = "-(으)ㄹ까요", Mean = "要不要", Cat = "语末语尾", Rule = "ㄹ 形 + 까요", Terminal = true, Freq = 6 },
		new() { Id = "lGe", Gram = "-(으)ㄹ게요", Mean = "我来做（承诺）", Cat = "语末语尾", Rule = "ㄹ 形 + 게요", Terminal = true, Freq = 6 },
		new() { Id = "neyo", Gram = "-네요", Mean = "感叹", Cat = "语末语尾", Rule = "接词干或先语末", Terminal = true, Freq = 6 },
		new() { Id = "gunyo", Gram = "-군요", Mean = "原来如此", Cat = "语末语尾", Rule = "动词 → 는군요，形容词 → 군요", Terminal = true, Freq = 5 },
		new() { Id = "deora", Gram = "-더라고요", Mean = "回想·转述", Cat = "语末语尾", Rule = "接词干或先语末", Terminal = true, Freq = 5 },
		new() { Id = "jiyo", Gram = "-지요", Mean = "确认", Cat = "语末语尾", Rule = "接词干", Terminal = true, Freq = 6 },
		new() { Id = "janha", Gram = "-잖아요", Mean = "不是…吗", Cat = "语末语尾", Rule = "接词干", Terminal = true, Freq = 5 },
		new() { Id = "geodeun", Gram = "-거든요", Mean = "因为（提示）", Cat = "语末语尾", Rule = "接词干", Terminal = true, Freq = 5 },
		new() { Id = "neundeyo", Gram = "-는데요", Mean = "背景·委婉", Cat = "语末语尾", Rule = "动词 → 는데요，形容词 → 은데요", Terminal = true, Freq = 6 },
	};

	static readonly Dictionary<string, KoGram> KOGM = buildgm();

	static Dictionary<string, KoGram> buildgm() {
		var map = new Dictionary<string, KoGram>(StringComparer.Ordinal);
		foreach (var g in KOG) map[g.Id] = g;
		return map;
	}

	/// <summary>KOG 的英文栏，按 Id 对应。界面语言是 en（以及 zh 以外）时取这里的释义、分类和规则，中文表不动。</summary>
	static readonly Dictionary<string, (string Mean, string Cat, string Rule)> KOGEN = new(StringComparer.Ordinal) {
		["si"] = ("subject honorific", "pre-final ending", "Attach to the stem; after a consonant → 으시"),
		["past"] = ("past", "pre-final ending", "Attach to the stem; stem-final 아/오 → 았, otherwise → 었"),
		["get"] = ("conjecture · volition", "pre-final ending", "Attach to the stem or after a pre-final ending"),
		["hey"] = ("polite speech (해요 style)", "final ending", "Attach to the stem or after a pre-final ending"),
		["hap"] = ("formal polite (합니다 style)", "final ending", "After a consonant → 습니다; open syllable → ㅂ니다"),
		["haq"] = ("formal polite question", "final ending", "After a consonant → 습니까; open syllable → ㅂ니까"),
		["da"] = ("plain style (한다 style)", "final ending", "Verbs → 는다; adjectives → 다"),
		["eo"] = ("casual speech (반말)", "final ending", "Attach to the stem; the final vowel contracts with 아/어"),
		["go"] = ("and · sequential", "connective ending", "Attach to the stem"),
		["ji"] = ("assertion", "connective ending", "Attach to the stem"),
		["seo"] = ("so · because", "connective ending", "Attach to the stem; the final vowel contracts with 아/어"),
		["myeon"] = ("if · when", "connective ending", "After a consonant → 으면"),
		["nikka"] = ("because (can precede a command)", "connective ending", "After a consonant → 으니까"),
		["jiman"] = ("but", "connective ending", "Attach to the stem"),
		["neunde"] = ("background, setting the scene", "connective ending", "Verbs → 는데; adjectives → 은데"),
		["reo"] = ("in order to (go / come)", "connective ending", "After a consonant → 으러"),
		["ryeogo"] = ("intend to", "connective ending", "After a consonant → 으려고"),
		["ge"] = ("manner · adverbial", "connective ending", "Attach to the stem"),
		["dorok"] = ("so that · until", "connective ending", "Attach to the stem"),
		["goitda"] = ("be doing (progressive)", "auxiliary construction", "Verb stem + 고 + 있다, one layer"),
		["jianh"] = ("negation (long form)", "auxiliary construction", "Stem + 지 + 않다, one layer"),
		["sipio"] = ("honorific imperative", "final ending", "After a consonant → 으십시오"),
		["bsida"] = ("formal polite proposal (let's)", "final ending", "After a consonant → 읍시다"),
		["ja"] = ("let's (plain)", "final ending", "Attach to the stem"),
		["hao"] = ("하오 style (older formal)", "final ending", "Open syllable → 오; closed syllable → 소"),
		["gsna"] = ("Gyeongsang question", "dialect · final ending", "Gyeongsang; attach to the stem; standard -느냐"),
		["gsno"] = ("Gyeongsang exclamation", "dialect · final ending", "Gyeongsang; attach to the stem; standard -네"),
		["jejusuda"] = ("Jeju declarative", "dialect · final ending", "Jeju; verbs take the 해 form, adjectives the stem"),
		["hamseum"] = ("Hamgyong declarative", "dialect · final ending", "Hamgyong; standard 니다"),
		["munhwabne"] = ("Munhwaŏ (North Korea) declarative", "dialect · final ending", "North Korean standard; standard 니다"),
		["archeura"] = ("archaic imperative", "classical · final ending", "Attach to the stem; after a consonant → 으라"),
		["archnoni"] = ("archaic declarative", "classical · connective ending", "Attach to the stem"),
		["archgeon"] = ("archaic contrast", "classical · connective ending", "Attach to the stem"),
		["goSip"] = ("want to", "auxiliary construction", "Stem + 고 + 싶다, one layer"),
		["suit"] = ("can · ability", "auxiliary construction", "ㄹ form + 수 + 있다, one layer"),
		["suitN"] = ("cannot", "auxiliary construction", "ㄹ form + 수 + 없다, one layer"),
		["yaHada"] = ("must · have to", "auxiliary construction", "아/어 form + 야 + 하다, one layer"),
		["jiMal"] = ("prohibition (don't)", "auxiliary construction", "Stem + 지 + 말다, one layer"),
		["jiMaseyo"] = ("please don't", "final ending", "Stem + 지 마세요"),
		["lGeo"] = ("future · intention", "final ending", "ㄹ form + 거예요"),
		["lGeoPast"] = ("past future (was going to)", "final ending", "ㄹ form + 거였어요"),
		["lKka"] = ("shall I / we …? (suggestion)", "final ending", "ㄹ form + 까요"),
		["lGe"] = ("I'll (promise)", "final ending", "ㄹ form + 게요"),
		["neyo"] = ("mild exclamation", "final ending", "Attach to the stem or after a pre-final ending"),
		["gunyo"] = ("realization (I see)", "final ending", "Verbs → 는군요; adjectives → 군요"),
		["deora"] = ("recollection · hearsay", "final ending", "Attach to the stem or after a pre-final ending"),
		["jiyo"] = ("confirmation (right?)", "final ending", "Attach to the stem"),
		["janha"] = ("you know · as you know", "final ending", "Attach to the stem"),
		["geodeun"] = ("because (giving the reason)", "final ending", "Attach to the stem"),
		["neundeyo"] = ("background · softening", "final ending", "Verbs → 는데요; adjectives → 은데요"),
	};

	static string gmean(KoGram g, bool en) =>
		!en ? g.Mean : (KOGEN.TryGetValue(g.Id, out var e) ? e.Mean : g.Mean);

	static string grule(KoGram g, bool en) =>
		!en ? g.Cat + "。" + g.Rule
		: (KOGEN.TryGetValue(g.Id, out var e) ? e.Cat + ". " + e.Rule : g.Cat + "。" + g.Rule);

	/// <summary>缩略过程栏里的固定说法，英文界面换英文。</summary>
	static string conen(string s) => s switch {
		"시 + 었 → 셨（缩略）" => "시 + 었 → 셨 (contracted)",
		"词干末元音与 았/었 缩合" => "stem-final vowel contracts with 았/었",
		"시 + 어 → 세（缩略），요 保留" => "시 + 어 → 세 (contracted), 요 kept",
		"词干末元音与 아/어 缩合" => "stem-final vowel contracts with 아/어",
		"ㅂ 并入前一音节" => "ㅂ merges into the previous syllable",
		"带收音 → 습니다" => "after a consonant → 습니다",
		_ => s,
	};

	/// <summary>方言标签原来是代码，英文界面给个看得懂的名字。</summary>
	static string tagkoen(string tag) => tag switch {
		"gs" => "Gyeongsang",
		"jj" => "Jeju",
		"hg" => "Hamgyong",
		"kp" => "Munhwaŏ",
		"arch" => "archaic",
		_ => tag,
	};

	static readonly KoPeel[] KOP = buildpeel();

	static KoPeel[] buildpeel() {
		var list = new List<KoPeel>();
		void add(string surf, string ids) {
			var arr = ids.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			list.Add(new KoPeel { Surf = surf, Ids = arr });
		}
		add("으셨어요", "si,past,hey");
		add("셨어요", "si,past,hey");
		add("으셨습니다", "si,past,hap");
		add("셨습니다", "si,past,hap");
		add("으셨다", "si,past,da");
		add("셨다", "si,past,da");
		add("으세요", "si,hey");
		add("세요", "si,hey");
		add("으시", "si");
		add("시", "si");
		add("으십시오", "sipio");
		add("십시오", "sipio");
		add("었습니다", "past,hap");
		add("았습니다", "past,hap");
		add("였습니다", "past,hap");
		add("었어요", "past,hey");
		add("았어요", "past,hey");
		add("였어요", "past,hey");
		add("었다", "past,da");
		add("았다", "past,da");
		add("였다", "past,da");
		add("었는데", "past,neunde");
		add("았는데", "past,neunde");
		add("었지만", "past,jiman");
		add("았지만", "past,jiman");
		add("었고", "past,go");
		add("았고", "past,go");
		add("겠습니다", "get,hap");
		add("겠어요", "get,hey");
		add("겠다", "get,da");
		add("었", "past");
		add("았", "past");
		add("였", "past");
		add("겠", "get");
		add("습니다", "hap");
		add("습니까", "haq");
		add("니다", "hap");
		add("니까", "haq");
		add("니까", "nikka");
		add("으니까", "nikka");
		add("는다", "da");
		add("다", "da");
		add("어요", "hey");
		add("아요", "hey");
		add("여요", "hey");
		add("요", "hey");
		add("어서", "seo");
		add("아서", "seo");
		add("여서", "seo");
		add("해서", "seo");
		add("와서", "seo");
		add("워서", "seo");
		add("봐서", "seo");
		add("줘서", "seo");
		add("써서", "seo");
		add("서", "seo");
		add("으면", "myeon");
		add("면", "myeon");
		add("지만", "jiman");
		add("은데", "neunde");
		add("는데", "neunde");
		add("으러", "reo");
		add("러", "reo");
		add("으려고", "ryeogo");
		add("려고", "ryeogo");
		add("도록", "dorok");
		add("고 있습니다", "goitda,hap");
		add("고 있었습니다", "goitda,past,hap");
		add("고 있어요", "goitda,hey");
		add("고 있었어요", "goitda,past,hey");
		add("고 있다", "goitda,da");
		add("고 있었다", "goitda,past,da");
		add("고 있어", "goitda,eo");
		add("고 있", "goitda");
		add("지 않습니다", "jianh,hap");
		add("지 않아요", "jianh,hey");
		add("지 않다", "jianh,da");
		add("지 않", "jianh");
		add("읍시다", "bsida");
		add("시다", "bsida");
		add("자", "ja");
		add("고", "go");
		add("지", "ji");
		add("게", "ge");
		add("오", "hao");
		add("소", "hao");
		add("나", "gsna");
		add("노", "gsno");
		add("수다", "jejusuda");
		add("슴다", "hamseum");
		add("습네다", "munhwabne");
		add("네다", "munhwabne");
		add("으라", "archeura");
		add("라", "archeura");
		add("노니", "archnoni");
		add("건마는", "archgeon");
		add("어", "eo");
		add("아", "eo");
		add("여", "eo");
		add("와", "eo");
		add("워", "eo");
		add("봐", "eo");
		add("줘", "eo");
		add("해", "eo");
		add("써", "eo");
		add("고 싶지 않았어요", "goSip,jianh,past,hey");
		add("고 싶지 않았습니다", "goSip,jianh,past,hap");
		add("고 싶지 않아요", "goSip,jianh,hey");
		add("고 싶지 않다", "goSip,jianh,da");
		add("고 싶었어요", "goSip,past,hey");
		add("고 싶었습니다", "goSip,past,hap");
		add("고 싶었어", "goSip,past,eo");
		add("고 싶어요", "goSip,hey");
		add("고 싶습니다", "goSip,hap");
		add("고 싶어", "goSip,eo");
		add("고 싶다", "goSip,da");
		add("수 없었어요", "suitN,past,hey");
		add("수 없었습니다", "suitN,past,hap");
		add("수 없어요", "suitN,hey");
		add("수 없습니다", "suitN,hap");
		add("수 없었다", "suitN,past,da");
		add("수 없다", "suitN,da");
		add("수 있었어요", "suit,past,hey");
		add("수 있었습니다", "suit,past,hap");
		add("수 있어요", "suit,hey");
		add("수 있습니다", "suit,hap");
		add("수 있었다", "suit,past,da");
		add("수 있다", "suit,da");
		add("야 했어요", "yaHada,past,hey");
		add("야 했습니다", "yaHada,past,hap");
		add("야 해요", "yaHada,hey");
		add("야 합니다", "yaHada,hap");
		add("야 했다", "yaHada,past,da");
		add("야 한다", "yaHada,da");
		add("지 말았어요", "jiMal,past,hey");
		add("지 말아요", "jiMal,hey");
		add("지 마세요", "jiMaseyo");
		add("거였어요", "lGeoPast");
		add("거예요", "lGeo");
		add("까요", "lKka");
		add("게요", "lGe");
		add("는데요", "neundeyo");
		add("은데요", "neundeyo");
		add("는군요", "gunyo");
		add("군요", "gunyo");
		add("더라고요", "deora");
		add("잖아요", "janha");
		add("거든요", "geodeun");
		add("지요", "jiyo");
		add("네요", "neyo");
		return list.OrderByDescending(x => x.Surf.Length).ThenBy(x => x.Surf, StringComparer.Ordinal).ToArray();
	}


	internal static List<ParseAlt> ParseKo(string q) => ParseKo(q, null, false);

	internal static List<ParseAlt> ParseKo(string q, Func<string, bool> known) => ParseKo(q, known, false);

	/// <summary>en 为真时语法注释取 KOGEN 的英文栏，中文栏保持原样。</summary>
	internal static List<ParseAlt> ParseKo(string q, Func<string, bool> known, bool en) {
		var alts = new List<ParseAlt>();
		var input = normko(q);
		if (input.Length == 0) return alts;
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var paths = new List<(string rest, string[] ids)>();
		peelko(input, input, new List<string>(), paths, 0, seen);
		foreach (var (rest, ids) in paths) {
			var stemSurf = rest.TrimEnd();
			if (stemSurf.Length == 0) continue;
			var hit = 0;
			foreach (var (stem, extra) in restoreko(stemSurf)) {
				if (stem.Length == 0) continue;
				var lemma = stem + "다";
				if (!HasHangul(lemma)) continue;
				var full = extra.Concat(ids).ToArray();
				var text = composeko(lemma, full, null);
				if (text == null || squashtext(text) != squashtext(input)) continue;
				var alt = buildaltko(lemma, full, en);
				if (alt == null) continue;
				var key = alt.Lemma + "\u0001" + string.Join(",", full);
				if (!seen.Add(key)) continue;
				if (known != null && known(lemma)) {
					alt.Verified = true;
					alt.Score += 100;
				}
				else alt.Verified = known == null;
				alts.Add(alt);
				if (alt.Verified && ++hit >= 2) break;
			}
		}
		if (input.Length > 1 && input[^1] == '다') {
			var bare = input[..^1];
			var syls = decall(bare);
			if (syls != null) {
				var irr = classify(bare, syls);
				var kind = decidekind(input, bare, syls, irr, "");
				var alt = new ParseAlt {
					Lemma = input, Kind = kind, Irr = irr == "reg" ? "" : irr,
					Verified = known != null && known(input),
					Score = known != null && known(input) ? 100 : 0,
					Layers = { new ParseLayer { Gram = input, Mean = "", Cum = input, Rule = baseruleko(kind, irr, bare, en), Con = "" } },
				};
				alts.Add(alt);
			}
		}
		if (input.IndexOf(' ') > 0) {
			var ph = phraseko(input, known, en);
			if (ph != null) alts.Add(ph);
		}
		foreach (var neg in new[] { "안 ", "못 " }) {
			if (!input.StartsWith(neg, StringComparison.Ordinal)) continue;
			var sub = ParseKo(input[neg.Length..], known, en);
			if (sub.Count == 0) continue;
			var one = sub[0];
			var pre = new ParseAlt {
				Lemma = one.Lemma, Kind = one.Kind, Irr = one.Irr, Mean = one.Mean,
				Verified = one.Verified, Score = one.Score + 3,
			};
			pre.Layers.Add(new ParseLayer {
				Gram = neg.Trim(),
				Mean = neg == "안 " ? (en ? "short negation" : "短否定") : (en ? "cannot (short negation)" : "不能（短否定）"),
				Cum = neg + one.Layers[0].Cum,
				Rule = en ? "Adverb before the predicate, written separately" : "副词，放在谓词前，与后面分写",
				Con = "",
			});
			for (var k = 1; k < one.Layers.Count; k++) {
				var l = one.Layers[k];
				pre.Layers.Add(new ParseLayer { Gram = l.Gram, Mean = l.Mean, Cum = neg + l.Cum, Rule = l.Rule, Con = l.Con });
			}
			var tg = new List<string>(one.Tags);
			tg.Insert(0, neg.Trim());
			pre.Tags = tg;
			alts.Add(pre);
			break;
		}
		var best = new List<ParseAlt>();
		foreach (var a in alts.OrderByDescending(x => x.Verified).ThenByDescending(x => x.Score).ThenByDescending(x => x.Layers.Count)) {
			if (best.Exists(x => x.Lemma == a.Lemma)) continue;
			best.Add(a);
			if (best.Count >= 3) break;
		}
		if (known != null && best.Exists(x => x.Verified)) best.RemoveAll(x => !x.Verified);
		return best;
	}

	static readonly HashSet<string> AUXKO = new(StringComparer.Ordinal) {
		"주다", "드리다", "있다", "계시다", "보다", "버리다", "놓다", "두다", "가다", "오다", "싶다", "말다", "않다", "대다", "주무시다",
	};

	static readonly HashSet<string> CONNKO = new(StringComparer.Ordinal) {
		"-아/어", "-고", "-지", "-아/어서", "-게", "-도록",
	};

	static string auxmean(string lemma, bool en) => en ? auxmeanen(lemma) : lemma switch {
		"주다" => "补助（为别人做）",
		"드리다" => "补助（谦让，为别人做）",
		"있다" => "补助（正在/状态）",
		"계시다" => "补助（正在/状态，敬语）",
		"보다" => "补助（尝试）",
		"버리다" => "补助（做完、遗憾）",
		"놓다" => "补助（预先做好）",
		"두다" => "补助（做好放着）",
		"가다" => "补助（持续下去）",
		"오다" => "补助（一直至今）",
		"싶다" => "补助（想做）",
		"말다" => "补助（禁止）",
		"않다" => "补助（否定）",
		"대다" => "补助（一个劲儿）",
		_ => "补助动词",
	};

	static string auxmeanen(string lemma) => lemma switch {
		"주다" => "auxiliary (do for someone)",
		"드리다" => "auxiliary (humbly do for someone)",
		"있다" => "auxiliary (progress / state)",
		"계시다" => "auxiliary (progress / state, honorific)",
		"보다" => "auxiliary (try)",
		"버리다" => "auxiliary (do completely, regret)",
		"놓다" => "auxiliary (do in advance)",
		"두다" => "auxiliary (leave done)",
		"가다" => "auxiliary (keep on)",
		"오다" => "auxiliary (has been …ing)",
		"싶다" => "auxiliary (want to)",
		"말다" => "auxiliary (prohibition)",
		"않다" => "auxiliary (negation)",
		"대다" => "auxiliary (do over and over)",
		_ => "auxiliary verb",
	};

	static readonly string[] TAGKO = { "honorific", "past", "present" };

	static ParseAlt phraseko(string input, Func<string, bool> known, bool en) {
		var at = input.LastIndexOf(' ');
		if (at <= 0 || at >= input.Length - 1) return null;
		var head = input[..at];
		var tail = input[(at + 1)..];
		var ha = ParseKo(head, known, en);
		var ta = ParseKo(tail, known, en);
		var h = ha.FirstOrDefault(x => x.Verified) ?? ha.FirstOrDefault();
		if (h == null || h.Layers.Count < 2) return null;
		if (!CONNKO.Contains(h.Layers[^1].Gram)) return null;
		var t = ta.FirstOrDefault(x => x.Verified && AUXKO.Contains(x.Lemma))
			?? ta.FirstOrDefault(x => AUXKO.Contains(x.Lemma));
		if (t == null) return null;
		var hcum = h.Layers[^1].Cum;
		var alt = new ParseAlt {
			Lemma = h.Lemma, Kind = h.Kind, Irr = h.Irr,
			Verified = h.Verified && t.Verified, Score = h.Score + t.Score - 180,
		};
		foreach (var l in h.Layers) alt.Layers.Add(new ParseLayer { Gram = l.Gram, Mean = l.Mean, Cum = l.Cum, Rule = l.Rule, Con = l.Con });
		alt.Layers.Add(new ParseLayer {
			Gram = t.Lemma, Mean = auxmean(t.Lemma, en), Cum = hcum + " " + t.Lemma,
			Rule = en ? "Auxiliary verb after a connective form, written separately" : "补助动词，接连接形，与前面分写", Con = "",
		});
		foreach (var l in t.Layers.Skip(1)) {
			alt.Layers.Add(new ParseLayer { Gram = l.Gram, Mean = l.Mean, Cum = hcum + " " + l.Cum, Rule = l.Rule, Con = l.Con });
		}
		var tags = new List<string>();
		if (t.Layers.Exists(l => l.Gram == "-(으)시-")) tags.Add(en ? TAGKO[0] : "敬语");
		tags.Add(t.Layers.Exists(l => l.Gram == "-았/었-") ? (en ? TAGKO[1] : "过去") : (en ? TAGKO[2] : "现在"));
		if (t.Layers.Count > 1) tags.Add(t.Layers[^1].Mean);
		alt.Tags = tags;
		return alt;
	}

	static void peelko(string orig, string rest, List<string> ids, List<(string, string[])> outl, int depth, HashSet<string> seen) {
		if (depth > 0) {
			var key = rest + "\u0001" + string.Join(",", ids);
			if (seen.Add(key)) outl.Add((rest, ids.ToArray()));
		}
		if (depth >= 4 || rest.Length <= 1) return;
		foreach (var p in KOP) {
			if (rest.Length <= p.Surf.Length || !rest.EndsWith(p.Surf, StringComparison.Ordinal)) continue;
			var next = rest[..^p.Surf.Length];
			if (next.Length == 0) continue;
			ids.InsertRange(0, p.Ids);
			peelko(orig, next, ids, outl, depth + 1, seen);
			ids.RemoveRange(0, p.Ids.Length);
		}
	}

	static List<(string stem, string[] extra)> restoreko(string r) {
		var outl = new List<(string, string[])>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		void add(string s, string[] ex) {
			if (string.IsNullOrEmpty(s) || !HasHangul(s)) return;
			var key = s + "\u0001" + string.Join(",", ex);
			if (seen.Add(key)) outl.Add((s, ex));
		}
		var none = Array.Empty<string>();
		add(r, none);
		if (!r.EndsWith("시", StringComparison.Ordinal)) add(r + "시", none);
		if (r.EndsWith("을", StringComparison.Ordinal) && r.Length > 1) add(r[..^1], none);
		if (r.EndsWith("으", StringComparison.Ordinal)) add(r[..^1], none);
		var syls = decall(r);
		if (syls == null || syls.Count == 0) return outl;
		var last = syls[^1];
		if (syls.Count > 1 && last.Cho == CH_NG && last.Jong == 0 && (last.Jung == A || last.Jung == EO || last.Jung == YEO || last.Jung == EU)) {
			add(jn(cp(syls).GetRange(0, syls.Count - 1)), none);
		}
		if (last.Jong == JG_SS) {
			var b = cp(syls);
			b[^1].Jong = 0;
			var strip = new List<string> { jn(b) };
			strip.AddRange(vowelinv(b));
			strip.AddRange(codayinv(r, b));
			foreach (var s in strip) {
				add(s, new[] { "past" });
				// 셨 = 시 + 었：把敬语 시 也算回语尾。
				if (s.Length > 2 && s.EndsWith("으시", StringComparison.Ordinal)) add(s[..^2], new[] { "si", "past" });
				else if (s.Length > 1 && s.EndsWith("시", StringComparison.Ordinal)) add(s[..^1], new[] { "si", "past" });
			}
		}
		if (last.Jong != 0) {
			var b = cp(syls);
			b[^1].Jong = 0;
			add(jn(b), none);
		}
		else {
			foreach (var c in new[] { JG_D, JG_B, JG_S, JG_N, JG_H }) {
				var b = cp(syls);
				b[^1].Jong = c;
				add(jn(b), none);
			}
		}
		foreach (var v in vowelinv(syls)) add(v, none);
		foreach (var v in codayinv(r, syls)) add(v, none);
		var prev = syls.Count >= 2 ? syls[^2] : null;
		var pre = jn(cp(syls).GetRange(0, syls.Count - 1));
		if (last.Cho == CH_NG && (last.Jung == WA || last.Jung == WEO || last.Jung == U) && syls.Count >= 2) {
			var b = cp(syls);
			b.RemoveAt(b.Count - 1);
			b[^1].Jong = JG_B;
			add(jn(b), none);
			add(jn(b), new[] { "past" });
		}
		if (last.Cho == CH_NG && last.Jong == 0 && syls.Count >= 2) {
			if (prev != null && prev.Jong == JG_R) {
				var b = cp(syls);
				b.RemoveAt(b.Count - 1);
				b[^1].Jong = JG_D;
				add(jn(b), none);
			}
			var b2 = cp(syls);
			b2.RemoveAt(b2.Count - 1);
			b2[^1].Jong = JG_S;
			add(jn(b2), none);
		}
		if (prev != null && prev.Jong == JG_R && last.Cho == CH_R) {
			var b = cp(syls);
			b.RemoveAt(b.Count - 1);
			b[^1].Jong = 0;
			add(jn(b) + "르", none);
			add(jn(b) + "르", new[] { "past" });
		}
		if ((last.Jung == AE || last.Jung == EO) && last.Jong == 0) {
			foreach (var v in new[] { A, EO }) {
				var b = cp(syls);
				b[^1].Jung = v;
				b[^1].Jong = JG_H;
				add(jn(b), none);
			}
		}
		return outl;
	}

	static IEnumerable<string> vowelinv(List<KoSyl> syls) {
		var s = cp(syls);
		var a = s[^1];
		if (a.Jong != 0) yield break;
		int[] vs = { A, EO, O, U, EU, I, AE, E, YEO, YA, WA, WEO };
		foreach (var v in vs) {
			if (v == a.Jung) continue;
			var b = cp(s);
			b[^1].Jung = v;
			yield return jn(b);
		}
	}

	static IEnumerable<string> codayinv(string r, List<KoSyl> syls) {
		var s = cp(syls);
		var last = s[^1];
		if (last.Jong != 0) yield break;
		if (s.Count < 2) yield break;
		int[] vs = { A, EO, AE };
		int[] cs = { JG_D, JG_S };
		foreach (var v in vs) {
			foreach (var c in cs) {
				var b = cp(s);
				b[^1].Jung = v;
				b[^1].Jong = c;
				yield return jn(b);
			}
		}
	}

	static string composeko(string lemma, string[] ids, string close) {
		if (lemma.Length < 2 || lemma[^1] != '다') return null;
		var stem = lemma[..^1];
		var syls = decall(stem);
		if (syls == null) return null;
		var st = new KoState { Word = lemma, S = syls };
		st.Irr = classify(stem, syls);
		st.Kind = decidekind(lemma, stem, syls, st.Irr, "");
		foreach (var id in ids) {
			st.Con = "";
			if (!applyko(st, id)) return null;
		}
		if (!string.IsNullOrEmpty(close)) {
			st.Con = "";
			if (!applyko(st, close)) return null;
		}
		return st.Fixed.Length > 0 ? st.Fixed : st.Pre + jn(st.S);
	}

	static bool applyko(KoState st, string id) {
		if (st.Done) return false;
		var res = applyko2(st, id);
		if (res && KOGM.TryGetValue(id, out var g) && g.Terminal) st.Done = true;
		return res;
	}

	static bool applyko2(KoState st, string id) {
		switch (id) {
			case "close":
				st.S = decall(jn(st.S) + "다");
				return true;
			case "si":
				if (st.Hon) return false;
				st.S = hon(st.S, st.Irr);
				st.Irr = "";
				st.Hon = true;
				return true;
			case "past":
				if (st.Past) return false;
				if (st.Hon) {
					st.S = decall(honat(st.S));
					st.Con = "시 + 었 → 셨（缩略）";
					// 셨 已经把敬语缩进来了，后面的 -아/어요 直接接在 셨 上，不再走 시+어 缩略。
					st.Hon = false;
				}
				else {
					var before = jn(st.S);
					var ba = spokenae(st.S, st.Irr, false);
					st.S = decall(paststem(st.S, st.Irr, ba));
					var after = jn(st.S);
					st.Con = after.Length <= before.Length ? "词干末元音与 았/었 缩合" : "";
				}
				st.Irr = "";
				st.Past = true;
				return true;
			case "get":
				var g = cp(st.S);
				g.Add(sy('겠'));
				st.S = g;
				st.Irr = "";
				st.Hon = false;
				return true;
			case "hey":
				if (st.Hon) {
					st.S = decall(honhey(st.S));
					st.Con = "시 + 어 → 세（缩略），요 保留";
				}
				else if (st.Past) {
					st.S = decall(jn(st.S) + "어요");
					st.Con = "";
				}
				else {
					var before = jn(st.S);
					var t = spokenae(st.S, st.Irr, true) + "요";
					st.S = decall(t);
					st.Con = t.Length <= before.Length + 1 ? "词干末元音与 아/어 缩合" : "";
				}
				st.Irr = "";
				return true;
			case "hap": {
					var before = jn(st.S);
					st.S = decall(st.Hon ? honhap(st.S) : hapsho(st.S));
					st.Con = st.Hon || before.Length == 0 ? "" : (jn(st.S).Length - before.Length < 3 ? "ㅂ 并入前一音节" : "带收音 → 습니다");
					st.Irr = "";
					return true;
				}
			case "haq": {
					var t = st.Hon ? honhap(st.S) : hapsho(st.S);
					st.S = decall(repend(t, "니다", "니까"));
					st.Irr = "";
					return true;
				}
			case "da": {
					string t;
					if (st.Hon) t = honplain(st.S);
					else if (!st.Past && st.Kind == "v") t = neunda(st.S, false, st.Word);
					else t = jn(st.S) + "다";
					st.S = decall(t);
					st.Irr = "";
					return true;
				}
			case "eo": {
					var before = jn(st.S);
					var t = st.Past ? jn(st.S) + "어" : spokenae(st.S, st.Irr, false);
					st.S = decall(t);
					st.Con = !st.Past && t.Length <= before.Length ? "词干末元音与 아/어 缩合" : "";
					st.Irr = "";
					return true;
				}
			case "go":
				st.S.Add(sy('고'));
				st.Irr = "";
				return true;
			case "ji":
				st.S.Add(sy('지'));
				st.Irr = "";
				return true;
			case "seo": {
					var before = jn(st.S);
					var t = st.Past ? jn(st.S) + "어서" : spokenae(st.S, st.Irr, false) + "서";
					st.S = decall(t);
					st.Con = t.Length <= before.Length + 1 ? "词干末元音与 아/어 缩合" : "";
					st.Irr = "";
					return true;
				}
			case "myeon": {
					var stm = eustem(st.S, st.Irr);
					st.S = decall(pluseu(stm, "면", false));
					st.Con = stm.Eu ? "带收音 → 으면" : "";
					st.Irr = "";
					return true;
				}
			case "nikka":
				st.S = decall(pluseu(eustem(st.S, st.Irr), "니까", true));
				st.Irr = "";
				return true;
			case "jiman":
				st.S = decall(jn(st.S) + "지만");
				st.Irr = "";
				return true;
			case "neunde":
				st.S = decall(neundeform(st.S, st.Irr, st.Kind, ""));
				st.Irr = "";
				return true;
			case "reo":
				st.S = decall(pluseu(eustem(st.S, st.Irr), "러", true));
				st.Irr = "";
				return true;
			case "ryeogo":
				st.S = decall(pluseu(eustem(st.S, st.Irr), "려고", true));
				st.Irr = "";
				return true;
			case "ge":
				st.S.Add(sy('게'));
				st.Irr = "";
				return true;
			case "dorok":
				st.S = decall(jn(st.S) + "도록");
				st.Irr = "";
				return true;
			case "goitda":
				st.Pre += jn(st.S) + "고 ";
				st.S = decall("있");
				st.Irr = "";
				st.Kind = "itda";
				st.Word = "있다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "jianh":
				st.Pre += jn(st.S) + "지 ";
				st.S = decall("않");
				st.Irr = "";
				st.Kind = "v";
				st.Word = "않다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "sipio":
				st.S = decall(st.Hon ? jn(st.S) + "십시오" : sipnio(st.S, st.Irr));
				st.Irr = "";
				return true;
			case "bsida":
				st.S = decall(bsida(st.S, st.Irr));
				st.Irr = "";
				return true;
			case "ja":
				st.S.Add(sy('자'));
				st.Irr = "";
				return true;
			case "hao":
				st.S = decall(haoform(st.S));
				st.Irr = "";
				return true;
			case "gsna":
				st.S = decall(jn(st.S) + "나");
				st.Irr = "";
				return true;
			case "gsno":
				st.S = decall(jn(st.S) + "노");
				st.Irr = "";
				return true;
			case "jejusuda":
				st.S = decall(jejubase(st.S, st.Kind, st.Irr, ae(st.S, st.Irr)) + "수다");
				st.Irr = "";
				return true;
			case "hamseum":
				st.S = decall(ybend(st.S, "다"));
				st.Irr = "";
				return true;
			case "munhwabne":
				st.S = decall(kpend(st.S, "네다"));
				st.Irr = "";
				return true;
			case "archeura":
				st.S = decall(pluseu(eustem(st.S, st.Irr), "라", true));
				st.Irr = "";
				return true;
			case "archnoni":
				st.S = decall(jn(st.S) + "노니");
				st.Irr = "";
				return true;
			case "archgeon":
				st.S = decall(jn(st.S) + "건마는");
				st.Irr = "";
				return true;
			case "goSip":
				st.Pre += jn(st.S) + "고 ";
				st.S = decall("싶");
				st.Irr = "";
				st.Kind = "a";
				st.Word = "싶다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "suit":
				st.Pre += rlform(st.S) + " 수 ";
				st.S = decall("있");
				st.Irr = "";
				st.Kind = "itda";
				st.Word = "있다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "suitN":
				st.Pre += rlform(st.S) + " 수 ";
				st.S = decall("없");
				st.Irr = "";
				st.Kind = "a";
				st.Word = "없다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "yaHada":
				st.Pre += spokenae(st.S, st.Irr, false) + "야 ";
				st.S = decall("하");
				st.Irr = classify("하", decall("하"));
				st.Kind = "v";
				st.Word = "하다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "jiMal":
				st.Pre += jn(st.S) + "지 ";
				st.S = decall("말");
				st.Irr = "";
				st.Kind = "v";
				st.Word = "말다";
				st.Hon = false;
				st.Past = false;
				return true;
			case "jiMaseyo":
				st.Fixed = st.Pre + jn(st.S) + "지 마세요";
				st.Done = true;
				return true;
			case "lGeo":
				st.Fixed = st.Pre + rlform(st.S) + " 거예요";
				st.Done = true;
				return true;
			case "lGeoPast":
				st.Fixed = st.Pre + rlform(st.S) + " 거였어요";
				st.Done = true;
				return true;
			case "lKka":
				st.Fixed = st.Pre + rlform(st.S) + "까요";
				st.Done = true;
				return true;
			case "lGe":
				st.Fixed = st.Pre + rlform(st.S) + "게요";
				st.Done = true;
				return true;
			case "neyo":
				st.Fixed = st.Pre + jn(st.S) + "네요";
				st.Done = true;
				return true;
			case "gunyo":
				st.Fixed = st.Pre + (st.Kind == "v" && !st.Past ? neun(st.S) : jn(st.S)) + "군요";
				st.Done = true;
				return true;
			case "deora":
				st.Fixed = st.Pre + jn(st.S) + "더라고요";
				st.Done = true;
				return true;
			case "jiyo":
				st.Fixed = st.Pre + jn(st.S) + "지요";
				st.Done = true;
				return true;
			case "janha":
				st.Fixed = st.Pre + jn(st.S) + "잖아요";
				st.Done = true;
				return true;
			case "geodeun":
				st.Fixed = st.Pre + jn(st.S) + "거든요";
				st.Done = true;
				return true;
			case "neundeyo":
				st.Fixed = st.Pre + neundeform(st.S, st.Irr, st.Kind, "요");
				st.Done = true;
				return true;
		}
		return false;
	}

	static string rlform(List<KoSyl> syls) {
		if (syls == null || syls.Count == 0) return "";
		var s = cp(syls);
		if (s[^1].Jong == JG_R) return jn(s);
		if (s[^1].Jong == 0) {
			s[^1].Jong = JG_R;
			return jn(s);
		}
		return jn(s) + "을";
	}

	static ParseAlt buildaltko(string lemma, string[] ids, bool en) {
		var stem = lemma[..^1];
		var syls = decall(stem);
		if (syls == null) return null;
		var irr = classify(stem, syls);
		var kind = decidekind(lemma, stem, syls, irr, "");
		var alt = new ParseAlt { Lemma = lemma, Kind = kind, Irr = irr == "reg" ? "" : irr, Verified = true };
		var baseRule = baseruleko(kind, irr, stem, en);
		alt.Layers.Add(new ParseLayer { Gram = lemma, Mean = "", Cum = lemma, Rule = baseRule, Con = "" });
		var st = new KoState { Word = lemma, S = decall(stem) };
		st.Irr = irr;
		st.Kind = kind;
		var prefix = new List<string>();
		foreach (var id in ids) {
			st.Con = "";
			if (!applyko(st, id)) return null;
			prefix.Add(id);
			if (!KOGM.TryGetValue(id, out var g)) return null;
			var mean = id == "eo" && prefix.Count < ids.Length ? (en ? "connective" : "连接") : gmean(g, en);
			var cum = composeko(lemma, prefix.ToArray(), g.Close);
			alt.Layers.Add(new ParseLayer {
				Gram = g.Gram, Mean = mean, Cum = cum ?? "", Rule = grule(g, en),
				Con = en ? conen(st.Con) : st.Con, Surf = "",
			});
			alt.Score += g.Freq;
			if (!string.IsNullOrEmpty(g.Tag) && alt.Tags.IndexOf(g.Tag) < 0) alt.Tags.Add(en ? tagkoen(g.Tag) : g.Tag);
		}
		var hasHon = ids.Contains("si");
		var past = ids.Contains("past");
		var tags = new List<string>();
		if (hasHon) tags.Add(en ? TAGKO[0] : "敬语");
		tags.Add(past ? (en ? TAGKO[1] : "过去") : (en ? TAGKO[2] : "现在"));
		if (ids.Length > 0) {
			var lastg = KOGM[ids[^1]];
			if (lastg.Terminal) {
				var lm = gmean(lastg, en);
				if (!tags.Contains(lm)) tags.Add(lm);
			}
		}
		alt.Tags = tags;
		return alt;
	}
	static string baseruleko(string kind, string irr, string stem, bool en) {
		if (en) {
			switch (irr) {
				case "b": return "ㅂ irregular";
				case "d": return "ㄷ irregular";
				case "s": return "ㅅ irregular";
				case "reu": return "르 irregular";
				case "h": return "ㅎ irregular";
				case "eu": return "ㅡ irregular";
				case "reo": return "러 irregular";
				case "hada": return "하다 verb";
				case "noa": return "놓 special conjugation";
				case "si": return "ㅅ irregular (시)";
			}
			var ke = kind == "a" ? "adjective" : kind == "itda" ? "있다" : "verb";
			return $"{ke} stem {stem} + dictionary ending -다";
		}
		switch (irr) {
			case "b": return "ㅂ 不规则";
			case "d": return "ㄷ 不规则";
			case "s": return "ㅅ 不规则";
			case "reu": return "르 不规则";
			case "h": return "ㅎ 不规则";
			case "eu": return "ㅡ 不规则";
			case "reo": return "러 不规则";
			case "hada": return "하다 动词";
			case "noa": return "놓 特殊活用";
			case "si": return "ㅅ 不规则（시）";
		}
		var k = kind == "a" ? "形容词" : kind == "itda" ? "있다" : "动词";
		return $"{k}词干 {stem} + 词典形语尾 -다";
	}

	static bool HasHangul(string s) {
		if (string.IsNullOrEmpty(s)) return false;
		foreach (var c in s) if (c < '\uAC00' || c > '\uD7A3') return false;
		return true;
	}

	static string normko(string s) {
		s = (s ?? "").Trim().TrimEnd('.', '?', '。', '．', '!', '！', ',', '，', '~', '…');
		var sb = new System.Text.StringBuilder();
		var space = false;
		foreach (var c in s) {
			if (char.IsWhiteSpace(c)) { space = true; continue; }
			if (space && sb.Length > 0) sb.Append(' ');
			space = false;
			sb.Append(c);
		}
		return sb.ToString();
	}

	static string squashtext(string s) {
		var sb = new System.Text.StringBuilder();
		foreach (var c in s) if (!char.IsWhiteSpace(c)) sb.Append(c);
		return sb.ToString();
	}
}








