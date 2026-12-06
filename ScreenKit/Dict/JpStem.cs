using System;
using System.Collections.Generic;
using System.Linq;

namespace ScreenKit;

// ==================== 日语活用形还原 ====================
// 索引里是词头（食べる、高い），活用形（食べました、高かった）往往没有键。
// 按常见语尾剥回可能的原形，再交给词典核实；剥错的候选查不到就丢掉。
// 一段动词剥完补 る，五段动词把末假名还原到う段；促音・拨音・イ音便另列候选。
#region
static class JpStem {
	const int MAXCAND = 24;
	const int MAXDEPTH = 3;

	static readonly string[] SUFFIXES = {
		"ではありませんでした", "くありませんでした", "ありませんでした",
		"なければなりません", "なくてはなりません", "ではありません", "じゃありません",
		"くなかったです", "なかったです", "てしまいました", "ていらっしゃい",
		"かもしれない", "みたいだ", "てください", "くないです", "ないです",
		"ではなかった", "じゃなかった", "くなかった", "なかった", "なきゃ", "くなくて",
		"ないで", "なくて", "なければ", "ければ", "たかった", "たくない", "かった", "くない", "くて",
		"てしまう", "てしまった", "ている", "ていた", "てない", "てます",
		"ておく", "てみる", "てある", "てくる", "ていく", "ながら", "つつ",
		"させられ", "せられ", "そうだ", "らしい", "ようだ", "はずだ", "だろう", "でしょう",
		"なさい", "たまえ", "られる", "させる", "せる", "れる", "たい",
		"ませんでした", "ました", "ません", "だった", "ではない", "じゃない",
		"ます", "たら", "れば", "よう", "ろう", "だろ", "ば", "た", "て", "だ",
		"の", "に", "で", "は", "が", "を", "も", "や", "と", "へ", "か", "ね", "よ", "さ", "ぞ", "ぜ", "わ",
	};

	static readonly string[] SORTED = SUFFIXES.OrderByDescending(s => s.Length).ThenBy(s => s, StringComparer.Ordinal).ToArray();

	static readonly Dictionary<char, char> UEND = new() {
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
		['だ'] = 'づ', ['ぢ'] = 'づ', ['で'] = 'づ', ['ど'] = 'づ',
		['ば'] = 'ぶ', ['び'] = 'ぶ', ['べ'] = 'ぶ', ['ぼ'] = 'ぶ',
		['ぱ'] = 'ぷ', ['ぴ'] = 'ぷ', ['ぺ'] = 'ぷ', ['ぽ'] = 'ぷ',
	};

	/// <summary>候选原形。第一项是原词。去重且保持顺序，越靠前越接近原形。</summary>
	public static List<string> Candidates(string word) {
		var outlist = new List<string>();
		if (string.IsNullOrWhiteSpace(word)) return outlist;
		var w = word.Trim();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		add(outlist, seen, w);
		expand(w, outlist, seen, 0);
		return outlist;
	}

	static void expand(string w, List<string> outlist, HashSet<string> seen, int depth) {
		if (depth >= MAXDEPTH || w.Length < 2 || outlist.Count >= MAXCAND) return;
		foreach (var suf in SORTED) {
			if (w.Length <= suf.Length || !w.EndsWith(suf, StringComparison.Ordinal)) continue;
			var stem = w[..^suf.Length];
			if (stem.Length == 0) continue;
			rebuild(stem, outlist, seen);
			expand(stem, outlist, seen, depth + 1);
			if (outlist.Count >= MAXCAND) return;
		}
	}

	static void rebuild(string stem, List<string> outlist, HashSet<string> seen) {
		add(outlist, seen, stem);
		add(outlist, seen, stem + "い");
		add(outlist, seen, stem + "る");
		add(outlist, seen, stem + "だ");
		var bare = uend(stem);
		if (bare != stem) add(outlist, seen, bare);
		if (stem.Length == 0) return;
		var front = stem[..^1];
		var last = stem[^1];
		// 音便形：買って／待って／取って、読んで、書いて、言いました
		if (last == 'っ') {
			add(outlist, seen, front + "つ");
			add(outlist, seen, front + "る");
			add(outlist, seen, front + "う");
			add(outlist, seen, front + "く");
		} else if (last == 'ん') {
			add(outlist, seen, front + "む");
			add(outlist, seen, front + "ぶ");
			add(outlist, seen, front + "ぬ");
		} else if (last == 'い') {
			add(outlist, seen, front + "く");
			add(outlist, seen, front + "ぐ");
			add(outlist, seen, front + "う");
		} else if (last == 'く') add(outlist, seen, front + "い");
		// する／来る 系：します／しません／こよう／来ます
		if (last == 'し' || last == 'せ') add(outlist, seen, front + "する");
		else if (last == 'こ') { add(outlist, seen, front + "くる"); add(outlist, seen, front + "来る"); }
	}

	static void add(List<string> outlist, HashSet<string> seen, string s) {
		if (string.IsNullOrEmpty(s) || outlist.Count >= MAXCAND) return;
		if (seen.Add(s)) outlist.Add(s);
	}

	static string uend(string s) {
		if (string.IsNullOrEmpty(s)) return s;
		var c = s[^1];
		if (!UEND.TryGetValue(c, out var u) || u == c) return s;
		return s[..^1] + u;
	}

	public static bool HasJapanese(string s) {
		if (string.IsNullOrEmpty(s)) return false;
		foreach (var c in s) {
			if (c >= '\u3041' && c <= '\u309F') return true;
			if (c >= '\u30A1' && c <= '\u30FF') return true;
			if (c >= '\uFF66' && c <= '\uFF9D') return true;
		}
		return false;
	}

	/// <summary>词尾是已知活用语尾时，即使前缀已经命中多条也要继续剥回原形。</summary>
	public static bool LooksInflected(string s) {
		if (string.IsNullOrEmpty(s)) return false;
		foreach (var suf in SORTED) {
			if (s.Length > suf.Length && s.EndsWith(suf, StringComparison.Ordinal)) return true;
		}
		return false;
	}
}
#endregion
