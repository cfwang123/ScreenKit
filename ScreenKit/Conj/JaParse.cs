using System;
using System.Collections.Generic;
using System.Linq;

namespace ScreenKit;

sealed class JaGram {
	public string Id = "";
	public string Gram = "";
	public string Mean = "";
	public string Cat = "";
	public string Rule = "";
	public int Req;          // 0 未然 1 連用 2 て形 3 辞書 4 仮定 5 意志 6 命令
	public string Dict = "";
	public string Voiced = "";
	public string Mizen = "";
	public string Renyo = "";
	public string Te = "";
	public string Ta = "";
	public string Katei = "";
	public bool Terminal;
	public int Freq = 5;
	public string Tag = "";
}

sealed class JaPeel {
	public string Surf = "";
	public string[] Ids = Array.Empty<string>();
}

static partial class JpConj {
	static readonly JaGram[] JAG = {
		new() { Id = "masu", Gram = "-ます", Mean = "丁宁", Cat = "助动词", Rule = "接连用形", Req = 1, Dict = "ます", Mizen = "ませ", Renyo = "まし", Te = "まし", Ta = "まし", Freq = 9 },
		new() { Id = "past", Gram = "-た", Mean = "过去", Cat = "助动词", Rule = "接连用形；五段按音便", Req = 2, Dict = "た", Voiced = "だ", Freq = 9 },
		new() { Id = "te", Gram = "-て", Mean = "连接", Cat = "助动词", Rule = "接连用形；五段按音便", Req = 2, Dict = "て", Voiced = "で", Freq = 8 },
		new() { Id = "nai", Gram = "-ない", Mean = "否定", Cat = "助动词", Rule = "接未然形", Req = 0, Dict = "ない", Mizen = "なかろ", Renyo = "なく", Te = "なく", Ta = "なかっ", Katei = "なけれ", Freq = 9 },
		new() { Id = "tai", Gram = "-たい", Mean = "想做", Cat = "助动词", Rule = "接连用形", Req = 1, Dict = "たい", Renyo = "たく", Te = "たく", Ta = "たかっ", Freq = 7 },
		new() { Id = "caus", Gram = "-させる", Mean = "使役", Cat = "助动词", Rule = "接未然形", Req = 0, Dict = "させる", Mizen = "させ", Renyo = "させ", Te = "させ", Ta = "させ", Katei = "させれ", Freq = 7 },
		new() { Id = "pass", Gram = "-られる", Mean = "受身·可能", Cat = "助动词", Rule = "接未然形", Req = 0, Dict = "られる", Mizen = "られ", Renyo = "られ", Te = "られ", Ta = "られ", Katei = "られれ", Freq = 7 },
		new() { Id = "caus5", Gram = "-せる", Mean = "使役（五段）", Cat = "助动词", Rule = "接未然形", Req = 0, Dict = "せる", Mizen = "せ", Renyo = "せ", Te = "せ", Ta = "せ", Katei = "せれ", Freq = 6 },
		new() { Id = "nasai", Gram = "-なさい", Mean = "请（命令）", Cat = "补助动词", Rule = "接连用形", Req = 1, Dict = "なさい", Freq = 5 },
		new() { Id = "pass5", Gram = "-れる", Mean = "受身·可能（五段）", Cat = "助动词", Rule = "接未然形", Req = 0, Dict = "れる", Mizen = "れ", Renyo = "れ", Te = "れ", Ta = "れ", Katei = "れれ", Freq = 4 },
		new() { Id = "teiru", Gram = "-ている", Mean = "正在", Cat = "补助动词", Rule = "接て形 + いる，作一层", Req = 2, Dict = "ている", Voiced = "でいる", Mizen = "てい", Renyo = "てい", Te = "てい", Ta = "てい", Katei = "ていれ", Freq = 9 },
		new() { Id = "teoku", Gram = "-ておく", Mean = "预先做好", Cat = "补助动词", Rule = "接て形 + おく，作一层", Req = 2, Dict = "ておく", Voiced = "でおく", Mizen = "ておか", Renyo = "ておき", Te = "ておい", Ta = "ておい", Freq = 6 },
		new() { Id = "temiru", Gram = "-てみる", Mean = "尝试", Cat = "补助动词", Rule = "接て形 + みる，作一层", Req = 2, Dict = "てみる", Voiced = "でみる", Mizen = "てみ", Renyo = "てみ", Te = "てみ", Ta = "てみ", Freq = 6 },
		new() { Id = "teshimau", Gram = "-てしまう", Mean = "做完·遗憾", Cat = "补助动词", Rule = "接て形 + しまう，作一层", Req = 2, Dict = "てしまう", Voiced = "でしまう", Mizen = "てしまわ", Renyo = "てしまい", Te = "てしまっ", Ta = "てしまっ", Freq = 5 },
		new() { Id = "tekudasai", Gram = "-てください", Mean = "请", Cat = "补助动词", Rule = "接て形", Req = 2, Dict = "てください", Voiced = "でください", Terminal = true, Freq = 7 },
		new() { Id = "masen", Gram = "-ません", Mean = "否定（丁宁）", Cat = "助动词", Rule = "接连用形；ません = ませ + ん", Req = 1, Dict = "ません", Mizen = "ませ", Renyo = "ません", Te = "ません", Ta = "ません", Freq = 7 },
		new() { Id = "deshita", Gram = "-でした", Mean = "过去（丁宁）", Cat = "助动词", Rule = "接ません；标准语 ませんでした", Req = 3, Dict = "でした", Freq = 6 },
		new() { Id = "takunai", Gram = "-たくない", Mean = "不想", Cat = "助动词", Rule = "接たい的连用形，作一层", Req = 1, Dict = "たくない", Renyo = "たくなく", Te = "たくなく", Ta = "たくなかっ", Freq = 6 },
		new() { Id = "ba", Gram = "-ば", Mean = "条件", Cat = "助动词", Rule = "接假定形", Req = 4, Dict = "ば", Freq = 7 },
		new() { Id = "tara", Gram = "-たら", Mean = "条件（…的话）", Cat = "助动词", Rule = "接连用形 + たら", Req = 2, Dict = "たら", Voiced = "だら", Freq = 7 },
		new() { Id = "nara", Gram = "-なら", Mean = "条件（既然）", Cat = "助动词", Rule = "接辞书形", Req = 3, Dict = "なら", Freq = 5 },
		new() { Id = "vol", Gram = "-よう/-う", Mean = "意志·劝诱", Cat = "助动词", Rule = "一段接词干 + よう，五段接未然形 + う", Req = 5, Freq = 6 },
		new() { Id = "mei", Gram = "命令形", Mean = "命令", Cat = "活用形", Rule = "五段接命令形，一段接词干 + ろ", Req = 6, Freq = 4 },
		new() { Id = "kansaihen", Gram = "-へん", Mean = "关西 否定", Cat = "方言·助动词", Rule = "关西，接未然形；标准语 -ない", Req = 0, Dict = "へん", Freq = 3, Tag = "dks" },
		new() { Id = "kansaimahen", Gram = "-まへん", Mean = "关西 否定（丁宁）", Cat = "方言·助动词", Rule = "关西，接连用形；标准语 -ません", Req = 1, Dict = "まへん", Freq = 2, Tag = "dks" },
		new() { Id = "kyushun", Gram = "-ん", Mean = "九州 否定", Cat = "方言·助动词", Rule = "九州，接未然形；标准语 -ない", Req = 0, Dict = "ん", Freq = 3, Tag = "dky" },
		new() { Id = "hiroshimatoru", Gram = "-とる", Mean = "广岛 正在", Cat = "方言·补助", Rule = "广岛，接连用形；标准语 -ている", Req = 1, Dict = "とる", Renyo = "とり", Te = "とっ", Ta = "とっ", Freq = 2, Tag = "dhi" },
		new() { Id = "bunpozu", Gram = "-ず", Mean = "文言 否定", Cat = "古语·助动词", Rule = "文语，接未然形；标准语 -ない", Req = 0, Dict = "ず", Freq = 2, Tag = "arch" },
		new() { Id = "bunpoki", Gram = "-き", Mean = "文言 过去", Cat = "古语·助动词", Rule = "文语，接连用形；标准语 -た", Req = 1, Dict = "き", Freq = 2, Tag = "arch" },
	};

	static readonly Dictionary<string, JaGram> JAGM = buildjagm();

	static Dictionary<string, JaGram> buildjagm() {
		var map = new Dictionary<string, JaGram>(StringComparer.Ordinal);
		foreach (var g in JAG) map[g.Id] = g;
		return map;
	}

	/// <summary>JAG 的英文栏，按 Id 对应。界面语言是 en（以及 zh 以外）时取这里的释义、分类和规则，中文表不动。</summary>
	static readonly Dictionary<string, (string Mean, string Cat, string Rule)> JAGEN = new(StringComparer.Ordinal) {
		["masu"] = ("polite", "auxiliary", "Attach to the stem (ren'yōkei)"),
		["past"] = ("past", "auxiliary", "Attach to the stem; godan verbs take the onbin"),
		["te"] = ("connective", "auxiliary", "Attach to the stem; godan verbs take the onbin"),
		["nai"] = ("negative", "auxiliary", "Attach to the irrealis (mizenkei)"),
		["tai"] = ("want to", "auxiliary", "Attach to the stem (ren'yōkei)"),
		["caus"] = ("causative", "auxiliary", "Attach to the irrealis (mizenkei)"),
		["pass"] = ("passive · potential", "auxiliary", "Attach to the irrealis (mizenkei)"),
		["caus5"] = ("causative (godan)", "auxiliary", "Attach to the irrealis (mizenkei)"),
		["nasai"] = ("polite imperative", "auxiliary verb", "Attach to the stem (ren'yōkei)"),
		["pass5"] = ("passive · potential (godan)", "auxiliary", "Attach to the irrealis (mizenkei)"),
		["teiru"] = ("progressive", "auxiliary verb", "te-form + いる, one layer"),
		["teoku"] = ("do in advance", "auxiliary verb", "te-form + おく, one layer"),
		["temiru"] = ("try doing", "auxiliary verb", "te-form + みる, one layer"),
		["teshimau"] = ("do completely · regret", "auxiliary verb", "te-form + しまう, one layer"),
		["tekudasai"] = ("please do", "auxiliary verb", "Attach to the te-form"),
		["masen"] = ("negative (polite)", "auxiliary", "Attach to the stem; ません = ませ + ん"),
		["deshita"] = ("past (polite)", "auxiliary", "Attach to ません; standard ませんでした"),
		["takunai"] = ("don't want to", "auxiliary", "Attach to the stem of たい, one layer"),
		["ba"] = ("conditional", "auxiliary", "Attach to the hypothetical (kateikei)"),
		["tara"] = ("conditional (if / when)", "auxiliary", "te-form + たら"),
		["nara"] = ("conditional (if it is)", "auxiliary", "Attach to the dictionary form"),
		["vol"] = ("volition · invitation", "auxiliary", "Ichidan: stem + よう; godan: mizenkei + う"),
		["mei"] = ("imperative", "conjugated form", "Godan: imperative form; ichidan: stem + ろ"),
		["kansaihen"] = ("Kansai negative", "dialect · auxiliary", "Kansai; attach to the mizenkei; standard -ない"),
		["kansaimahen"] = ("Kansai negative (polite)", "dialect · auxiliary", "Kansai; attach to the stem; standard -ません"),
		["kyushun"] = ("Kyushu negative", "dialect · auxiliary", "Kyushu; attach to the mizenkei; standard -ない"),
		["hiroshimatoru"] = ("Hiroshima progressive", "dialect · auxiliary", "Hiroshima; attach to the stem; standard -ている"),
		["bunpozu"] = ("classical negative", "classical · auxiliary", "Literary; attach to the mizenkei; standard -ない"),
		["bunpoki"] = ("classical past", "classical · auxiliary", "Literary; attach to the stem; standard -た"),
	};

	static string gmean(JaGram g, bool en) =>
		!en ? g.Mean : (JAGEN.TryGetValue(g.Id, out var e) ? e.Mean : g.Mean);

	static string grule(JaGram g, bool en) =>
		!en ? g.Cat + "。" + g.Rule
		: (JAGEN.TryGetValue(g.Id, out var e) ? e.Cat + ". " + e.Rule : g.Cat + "。" + g.Rule);

	static readonly Dictionary<char, string[]> JCOL = new() {
		['う'] = new[] { "わ", "い", "う", "え", "お", "って", "った" },
		['く'] = new[] { "か", "き", "く", "け", "こ", "いて", "いた" },
		['ぐ'] = new[] { "が", "ぎ", "ぐ", "げ", "ご", "いで", "いだ" },
		['す'] = new[] { "さ", "し", "す", "せ", "そ", "して", "した" },
		['つ'] = new[] { "た", "ち", "つ", "て", "と", "って", "った" },
		['ぬ'] = new[] { "な", "に", "ぬ", "ね", "の", "んで", "んだ" },
		['ぶ'] = new[] { "ば", "び", "ぶ", "べ", "ぼ", "んで", "んだ" },
		['む'] = new[] { "ま", "み", "む", "め", "も", "んで", "んだ" },
		['る'] = new[] { "ら", "り", "る", "れ", "ろ", "って", "った" },
	};

	static readonly JaPeel[] JAP = buildjap();

	static JaPeel[] buildjap() {
		var list = new List<JaPeel>();
		void add(string surf, string ids) {
			list.Add(new JaPeel { Surf = surf, Ids = ids.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries) });
		}

		add("させてください", "caus,tekudasai");
		add("せてください", "caus5,tekudasai");
		add("させています", "caus,teiru,masu");
		add("させていた", "caus,teiru,past");
		add("させられました", "caus,pass,masu,past");
		add("させられた", "caus,pass,past");
		add("させられて", "caus,pass,te");
		add("させられる", "caus,pass");
		add("させません", "caus,masu,nai");
		add("させました", "caus,masu,past");
		add("させます", "caus,masu");
		add("させた", "caus,past");
		add("させて", "caus,te");
		add("させる", "caus");
		add("られません", "pass,masu,nai");
		add("られました", "pass,masu,past");
		add("られます", "pass,masu");
		add("られた", "pass,past");
		add("られて", "pass,te");
		add("られる", "pass");
		add("れません", "pass5,masu,nai");
		add("れました", "pass5,masu,past");
		add("れます", "pass5,masu");
		add("れた", "pass5,past");
		add("れて", "pass5,te");
		add("れる", "pass5");
		add("ませんでした", "masen,deshita");
		add("せられません", "caus5,pass,masen");
		add("せられます", "caus5,pass,masu");
		add("せられた", "caus5,pass,past");
		add("せられて", "caus5,pass,te");
		add("せられる", "caus5,pass");
		add("せません", "caus5,masen");
		add("せました", "caus5,masu,past");
		add("せます", "caus5,masu");
		add("せた", "caus5,past");
		add("せて", "caus5,te");
		add("せる", "caus5");
		add("なさい", "nasai");
		add("でいます", "teiru,masu");
		add("でいた", "teiru,past");
		add("でいて", "teiru,te");
		add("でいる", "teiru");
		add("でおいた", "teoku,past");
		add("でおいて", "teoku,te");
		add("でおく", "teoku");
		add("でみた", "temiru,past");
		add("でみて", "temiru,te");
		add("でみる", "temiru");
		add("でしまった", "teshimau,past");
		add("でしまう", "teshimau");
		add("でください", "tekudasai");
		add("う", "vol");
		add("ん", "kyushun");
		foreach (var c in "えけげせぜてでねへべぺめれ") add(c.ToString(), "mei");
		add("たくなくて", "takunai,te");
		add("たくなかった", "takunai,past");
		add("たくない", "takunai");
		add("ません", "masen");
		add("ました", "masu,past");
		add("まして", "masu,te");
		add("ます", "masu");
		add("なかった", "nai,past");
		add("なくて", "nai,te");
		add("ない", "nai");
		add("たかった", "tai,past");

		add("たくて", "tai,te");
		add("たい", "tai");
		add("ています", "teiru,masu");
		add("ていました", "teiru,masu,past");
		add("ていた", "teiru,past");
		add("ていて", "teiru,te");
		add("ている", "teiru");
		add("ておきます", "teoku,masu");
		add("ておいた", "teoku,past");
		add("ておいて", "teoku,te");
		add("ておく", "teoku");
		add("てみました", "temiru,masu,past");
		add("てみた", "temiru,past");
		add("てみて", "temiru,te");
		add("てみる", "temiru");
		add("てしまいました", "teshimau,masu,past");
		add("てしまった", "teshimau,past");
		add("てしまう", "teshimau");
		add("てください", "tekudasai");
		add("なかった", "nai,past");
		add("たら", "tara");
		add("だら", "tara");
		add("なら", "nara");
		add("ば", "ba");
		add("よう", "vol");
		add("へん", "kansaihen");
		add("まへん", "kansaimahen");
		add("とる", "hiroshimatoru");
		add("ず", "bunpozu");
		add("き", "bunpoki");
		add("た", "past");
		add("だ", "past");
		add("て", "te");
		add("で", "te");
		return list.OrderByDescending(x => x.Surf.Length).ThenBy(x => x.Surf, StringComparer.Ordinal).ToArray();
	}

	internal static List<ParseAlt> ParseJa(string q) => ParseJa(q, null, false);

	internal static List<ParseAlt> ParseJa(string q, Func<string, bool> known) => ParseJa(q, known, false);

	/// <summary>en 为真时语法注释取 JAGEN 的英文栏，中文栏保持原样。</summary>
	internal static List<ParseAlt> ParseJa(string q, Func<string, bool> known, bool en) {
		var alts = new List<ParseAlt>();
		var input = normja(q);
		if (input.Length == 0) return alts;
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var paths = new List<(string rest, string[] ids)>();
		peelja(input, new List<string>(), paths, 0, seen);
		foreach (var (rest, ids) in paths) {
			if (rest.Length == 0) continue;
			var hit = 0;
			foreach (var lemma in restoreja(rest)) {
				if (hit >= 2) break;
				foreach (var cls in jaclasses(lemma)) {
					var text = composeja(lemma, cls, ids, null);
					if (text == null || text != input) continue;
					var alt = buildaltja(lemma, cls, ids, en);
					if (alt == null) continue;
					var key = alt.Lemma + "\u0001" + string.Join(",", ids);
					if (!seen.Add(key)) continue;
					if (known != null && known(lemma)) {
						alt.Verified = true;
						alt.Score += 100;
					}
					else alt.Verified = known == null;
					alts.Add(alt);
					if (alt.Verified) hit++;
					break;
				}
			}
		}
		foreach (var lemma in restoreja(input)) {
			foreach (var cls in jaclasses(lemma)) {
				if (composeja(lemma, cls, Array.Empty<string>(), null) != input) continue;
				var alt = new ParseAlt {
					Lemma = lemma, Kind = jacls_kind(cls), Verified = known != null && known(lemma),
					Score = known != null && known(lemma) ? 100 : 0,
					Layers = { new ParseLayer { Gram = lemma, Mean = "", Cum = lemma, Rule = baseruleja(cls, en), Con = "" } },
				};
				alts.Add(alt);
				break;
			}
		}
		var cop = copulaja(input, known, en);
		if (cop != null && !alts.Exists(x => x.Lemma == cop.Lemma)) alts.Add(cop);
		var best = new List<ParseAlt>();
		foreach (var a in alts.OrderByDescending(x => x.Verified).ThenByDescending(x => x.Score).ThenBy(x => x.Layers.Count)) {
			if (best.Exists(x => x.Lemma == a.Lemma)) continue;
			best.Add(a);
			if (best.Count >= 3) break;
		}
		if (known != null && best.Exists(x => x.Verified)) best.RemoveAll(x => !x.Verified);
		return best;
	}

	static void peelja(string rest, List<string> ids, List<(string, string[])> outl, int depth, HashSet<string> seen) {
		if (depth > 0) {
			var key = rest + "\u0001" + string.Join(",", ids);
			if (seen.Add(key)) outl.Add((rest, ids.ToArray()));
		}
		if (depth >= 4 || rest.Length <= 1) return;
		foreach (var p in JAP) {
			if (rest.Length <= p.Surf.Length || !rest.EndsWith(p.Surf, StringComparison.Ordinal)) continue;
			var next = rest[..^p.Surf.Length];
			if (next.Length == 0) continue;
			ids.InsertRange(0, p.Ids);
			peelja(next, ids, outl, depth + 1, seen);
			ids.RemoveRange(0, p.Ids.Length);
		}
	}

	static List<string> restoreja(string r) {
		var outl = new List<string>();
		void add(string s) {
			if (string.IsNullOrEmpty(s) || s.Length < 1) return;
			if (!outl.Contains(s)) outl.Add(s);
		}
		add(r);
		add(r + "る");
		add(r + "い");
		if (r.Length >= 1) {
			var u = uend(r);
			if (u != r) add(u);
		}
		if (r.Length >= 1) {
			var lastc = r[^1];
			var frontc = r[..^1];
			if (lastc == 'し') { add(frontc + "す"); add(frontc + "する"); }
			if (lastc == 'さ' || lastc == 'せ') add(frontc + "する");
			if (lastc == 'こ' || lastc == 'き') { add(frontc + "くる"); add(frontc + "来る"); }
			if (lastc == 'れ') add(frontc + "る");
			if (lastc == 'ろ') add(frontc + "る");
		}
		if (r.Length >= 2) {
			var last = r[^1];
			var front = r[..^1];
			if (last == 'っ') { add(front + "う"); add(front + "つ"); add(front + "る"); add(front + "く"); }
			if (last == 'ん') { add(front + "ぬ"); add(front + "ぶ"); add(front + "む"); }
			if (last == 'い') { add(front + "く"); add(front + "ぐ"); }
			if (r.EndsWith("かっ", StringComparison.Ordinal)) add(front[..^1] + "い");
			if (r.EndsWith("かろ", StringComparison.Ordinal)) add(front[..^1] + "い");
			if (r.EndsWith("く", StringComparison.Ordinal)) add(front + "い");
			if (r.EndsWith("けれ", StringComparison.Ordinal)) add(front[..^1] + "い");
			if (r.EndsWith("だっ", StringComparison.Ordinal)) add(front[..^1]);
			if (r.EndsWith("だろ", StringComparison.Ordinal)) add(front[..^1]);
			if (r.EndsWith("で", StringComparison.Ordinal)) add(front);
		}
		if (r.EndsWith("来", StringComparison.Ordinal)) add(r + "る");
		var lastch = r[^1];
		if (lastch >= '\u4E00' && lastch <= '\u9FFF') {
			foreach (var c in "うくぐすつぬぶむる") add(r + c);
		}
		return outl;
	}

	static string uend(string s) {
		var map = new Dictionary<char, char> {
			['あ'] = 'う', ['い'] = 'う', ['え'] = 'う', ['お'] = 'う',
			['か'] = 'く', ['き'] = 'く', ['け'] = 'く', ['こ'] = 'く',
			['さ'] = 'す', ['し'] = 'す', ['せ'] = 'す', ['そ'] = 'す',
			['た'] = 'つ', ['ち'] = 'つ', ['て'] = 'つ', ['と'] = 'つ',
			['な'] = 'ぬ', ['に'] = 'ぬ', ['ね'] = 'ぬ', ['の'] = 'ぬ',
			['は'] = 'ふ', ['ひ'] = 'ふ', ['へ'] = 'ふ', ['ほ'] = 'ふ',
			['ま'] = 'む', ['み'] = 'む', ['め'] = 'む', ['も'] = 'む',
			['や'] = 'ゆ', ['ゆ'] = 'ゆ', ['よ'] = 'ゆ',
			['ら'] = 'る', ['り'] = 'る', ['れ'] = 'る', ['ろ'] = 'る',
			['わ'] = 'う', ['を'] = 'う',
			['が'] = 'ぐ', ['ぎ'] = 'ぐ', ['げ'] = 'ぐ', ['ご'] = 'ぐ',
			['ざ'] = 'ず', ['じ'] = 'ず', ['ぜ'] = 'ず', ['ぞ'] = 'ず',
			['ば'] = 'ぶ', ['び'] = 'ぶ', ['べ'] = 'ぶ', ['ぼ'] = 'ぶ',
			['ぱ'] = 'ぷ', ['ぴ'] = 'ぷ', ['ぺ'] = 'ぷ', ['ぽ'] = 'ぷ',
		};
		var c = s[^1];
		if (!map.TryGetValue(c, out var u)) return s;
		return s[..^1] + u;
	}

	static List<string> jaclasses(string lemma) {
		var list = new List<string>();
		if (lemma.EndsWith("する", StringComparison.Ordinal)) { list.Add("3s"); return list; }
		if (lemma.EndsWith("くる", StringComparison.Ordinal) || lemma.EndsWith("来る", StringComparison.Ordinal)) { list.Add("3k"); return list; }
		if (lemma.EndsWith("ずる", StringComparison.Ordinal)) { list.Add("3z"); return list; }
		if (lemma.EndsWith("る", StringComparison.Ordinal)) {
			list.Add("2");
			list.Add("1");
			return list;
		}
		if (lemma.EndsWith("い", StringComparison.Ordinal)) { list.Add("ai"); return list; }
		list.Add("1");
		return list;
	}

	static string jacls_kind(string cls) => cls == "ai" ? "a" : "v";

	static string baseruleja(string cls, bool en) => en ? cls switch {
		"1" => "godan verb",
		"2" => "ichidan verb",
		"3s" => "suru verb (する)",
		"3k" => "kuru verb (来る)",
		"3z" => "zuru verb (ずる)",
		"ai" => "i-adjective",
		_ => "verb",
	} : cls switch {
		"1" => "五段动词",
		"2" => "一段动词",
		"3s" => "サ变动词（する）",
		"3k" => "カ变动词（来る）",
		"3z" => "ザ变动词（ずる）",
		"ai" => "い形容词",
		_ => "动词",
	};

	static string baseform(string lemma, string cls, int req, bool past = false) {
		if (cls == "2") {
			var stem = lemma[..^1];
			return req switch { 0 => stem, 1 => stem, 2 => stem, 3 => lemma, 4 => stem + "れ", 5 => stem + "よう", 6 => stem + "ろ", _ => stem };
		}
		if (cls == "3s") {
			var stem = lemma[..^2];
			return req switch { 0 => stem + "し", 1 => stem + "し", 2 => stem + "し", 3 => lemma, 4 => stem + "すれ", 5 => stem + "しよ", 6 => stem + "しろ", _ => stem + "し" };
		}
		if (cls == "3k") {
			var kanji = lemma.EndsWith("来る", StringComparison.Ordinal);
			return req switch {
				0 => kanji ? "来" : "こ",
				1 => kanji ? "来" : "き",
				2 => kanji ? "来" : "き",
				3 => lemma,
				4 => kanji ? "来れ" : "くれ",
				5 => kanji ? "来よ" : "こよ",
				6 => kanji ? "来い" : "こい",
				_ => kanji ? "来" : "き",
			};
		}
		if (cls == "3z") {
			var stem = lemma[..^2];
			return req switch { 0 => stem + "じ", 1 => stem + "じ", 2 => stem + "じ", 3 => lemma, 4 => stem + "ずれ", 5 => stem + "じよ", 6 => stem + "じろ", _ => stem + "じ" };
		}
		if (cls == "ai") {
			var stem = lemma[..^1];
			if (req == 2) return past ? stem + "かっ" : stem + "く";
			return req switch { 0 => stem + "かろ", 1 => stem + "く", 3 => lemma, 4 => stem + "けれ", _ => stem + "く" };
		}
		if (cls == "na" || cls == "n") return lemma;
		var last = lemma[^1];
		if (!JCOL.TryGetValue(last, out var col)) return lemma;
		var pre = lemma[..^1];
		if (req == 2 && lemma.EndsWith("行く", StringComparison.Ordinal)) return pre + "っ";
		return req switch {
			0 => pre + col[0],
			1 => pre + col[1],
			2 => pre + col[5][..^1],
			3 => lemma,
			4 => pre + col[3],
			5 => pre + col[4] + "う",
			6 => pre + col[3],
			_ => pre + col[1],
		};
	}

	static bool voicedlemma(string lemma, string cls) {
		if (cls != "1" || lemma.Length == 0) return false;
		var c = lemma[^1];
		return c == 'ぐ' || c == 'ぬ' || c == 'ぶ' || c == 'む';
	}

	static string composeja(string lemma, string cls, string[] ids, string close) {
		var st = new JState { Lemma = lemma, Cls = cls, Text = lemma };
		foreach (var id in ids) {
			if (!JAGM.TryGetValue(id, out var g)) return null;
			if (!jaapply(st, g)) return null;
		}
		if (!string.IsNullOrEmpty(close)) {
			if (!JAGM.TryGetValue(close, out var g2) || !jaapply(st, g2)) return null;
		}
		return st.Text;
	}

	sealed class JState {
		public string Lemma = "";
		public string Cls = "";
		public string Text = "";
		public string Head = "";
		public JaGram Last;
	}

	static bool jaapply(JState st, JaGram g) {
		if (st.Last != null && st.Last.Terminal) return false;
		if (g.Req == 5 || g.Req == 6) {
			st.Text = baseformja(st, g.Req);
			st.Head = "";
			st.Last = g;
			return true;
		}
		if (g.Req == 2) {
			var past = g.Id == "past";
			var pre = baseformja(st, 2, past);
			var voiced = st.Last == null ? voicedlemma(st.Lemma, st.Cls) : false;
			st.Text = pre + (voiced ? g.Voiced : g.Dict);
			st.Head = pre;
			st.Last = g;
			return true;
		}
		var req = g.Req;
		if (st.Last == null && st.Cls == "ai" && g.Id == "nai") req = 1;
		var head = baseformja(st, req, false);
		st.Text = head + g.Dict;
		st.Head = head;
		st.Last = g;
		return true;
	}

	static string baseformja(JState st, int req, bool past = false) {
		if (st.Last == null) return baseform(st.Lemma, st.Cls, req, past);
		var g = st.Last;
		var tail = req switch {
			0 => g.Mizen,
			1 => g.Renyo,
			2 => past ? g.Ta : g.Te,
			3 => g.Dict,
			4 => g.Katei,
			5 => g.Renyo,
			6 => g.Renyo,
			_ => g.Renyo,
		};
		return st.Head + tail;
	}
	static ParseAlt buildaltja(string lemma, string cls, string[] ids, bool en) {
		var alt = new ParseAlt { Lemma = lemma, Kind = jacls_kind(cls), Verified = true };
		alt.Layers.Add(new ParseLayer { Gram = lemma, Mean = "", Cum = lemma, Rule = baseruleja(cls, en), Con = "" });
		var prefix = new List<string>();
		foreach (var id in ids) {
			if (!JAGM.TryGetValue(id, out var g)) return null;
			prefix.Add(id);
			var cum = composeja(lemma, cls, prefix.ToArray(), null);
			alt.Layers.Add(new ParseLayer {
				Gram = g.Gram, Mean = gmean(g, en), Cum = cum ?? "", Rule = grule(g, en), Con = "",
			});
			alt.Score += g.Freq;
		}
		var tags = new List<string>();
		if (ids.Contains("teiru") || ids.Contains("hiroshimatoru")) tags.Add(en ? "progressive" : "进行");
		tags.Add(ids.Contains("past") || ids.Contains("deshita") ? (en ? "past" : "过去") : (en ? "present" : "现在"));
		if (ids.Length > 0) {
			var lm = gmean(JAGM[ids[^1]], en);
			if (!tags.Contains(lm)) tags.Add(lm);
		}
		alt.Tags = tags;
		return alt;
	}

	static readonly (string Suf, string Gram, string Mean, string En, bool Past)[] JACOP = {
		("じゃありませんでした", "-じゃありませんでした", "否定过去（丁宁）", "negative past (polite)", true),
		("ではありませんでした", "-ではありませんでした", "否定过去（丁宁）", "negative past (polite)", true),
		("じゃなかった", "-じゃなかった", "否定过去", "negative past", true),
		("ではなかった", "-ではなかった", "否定过去", "negative past", true),
		("でした", "-でした", "过去（丁宁）", "past (polite)", true),
		("だった", "-だった", "过去", "past", true),
		("じゃない", "-じゃない", "否定", "negative", false),
		("ではない", "-ではない", "否定", "negative", false),
		("です", "-です", "丁宁判断", "polite copula", false),
		("だ", "-だ", "判断", "copula", false),
		("なら", "-なら", "条件", "conditional", false),
		("な", "-な", "连体", "attributive", false),
	};

	static ParseAlt copulaja(string input, Func<string, bool> known, bool en) {
		foreach (var c in JACOP) {
			if (!input.EndsWith(c.Suf, StringComparison.Ordinal)) continue;
			var lemma = input[..^c.Suf.Length];
			if (lemma.Length == 0) continue;
			var alt = new ParseAlt {
				Lemma = lemma, Kind = "n",
				Verified = known != null && known(lemma),
				Score = known != null && known(lemma) ? 100 : 0,
			};
			alt.Layers.Add(new ParseLayer { Gram = lemma, Mean = "", Cum = lemma, Rule = en ? "noun / na-adjective" : "名词 / な形容词", Con = "" });
			alt.Layers.Add(new ParseLayer {
				Gram = c.Gram, Mean = en ? c.En : c.Mean, Cum = input,
				Rule = en ? "Copula attached to a noun or na-adjective" : "判断助动词，接名词或な形容词", Con = "",
			});
			alt.Tags = new List<string> { c.Past ? (en ? "past" : "过去") : (en ? "present" : "现在"), en ? c.En : c.Mean };
			return alt;
		}
		return null;
	}

	static string normja(string s) {
		s = (s ?? "").Trim().TrimEnd('.', '?', '。', '．', '!', '！', ',', '，', '~', '…', '？', '！');
		return s;
	}
}










