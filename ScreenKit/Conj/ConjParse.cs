using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace ScreenKit;

/// <summary>词形反向分析：输入变形后的日/韩语词，拆成原形 + 逐层语尾。数据层在 KoParse.cs / JaParse.cs。</summary>
static class ConjParse {
	// 词头是否在词典里，跨请求复用。词典装好后同一进程里结果不变。
	static readonly ConcurrentDictionary<string, bool> _known = new();
	/// <summary>lang 可给 ko / ja，也给 auto 按文字猜。ui 决定释义语言。
	/// 界面语言只有 zh 用中文栏；其它语言一律走英文栏（解析注释和词典释义都是），不再另做翻译。</summary>
	public static ParseResult Parse(string lang, string q, string ui) {
		var r = new ParseResult { Q = (q ?? "").Trim() };
		if (r.Q.Length == 0) { r.Err = "empty"; return r; }
		if (r.Q.Length > 60) { r.Err = "toolong"; return r; }
		var gui = iszh(ui) ? "zh" : "en";
		var en = gui == "en";
		var l = picklang(lang, r.Q);
		r.Lang = l;
		var cache = new Dictionary<string, bool>(StringComparer.Ordinal);
		var swdict = new System.Diagnostics.Stopwatch();
		var swall = System.Diagnostics.Stopwatch.StartNew();
		try {
			if (!DictDb.Ready) {
				swdict.Start();
				DictDb.Init(DictWeb.DbPath);
				swdict.Stop();
			}
		}
		catch { }
		bool known(string w) {
			if (cache.TryGetValue(w, out var hit)) return hit;
			var ck = l + "\u0001" + w;
			if (_known.TryGetValue(ck, out hit)) {
				cache[w] = hit;
				return hit;
			}
			var ok = false;
			swdict.Start();
			try {
				if (DictDb.Ready) ok = DictDb.HasExact(w, l);
			}
			catch { }
			swdict.Stop();
			if (_known.Count > 20000) _known.Clear();
			_known[ck] = ok;
			cache[w] = ok;
			return ok;
		}
		List<ParseAlt> alts;
		try {
			alts = l == "ko" ? KoConj.ParseKo(r.Q, known, en) : JpConj.ParseJa(r.Q, known, en);
		}
		catch (Exception ex) {
			r.Err = "fail: " + ex.Message;
			return r;
		}
		if (alts == null || alts.Count == 0) { r.Err = "none"; return r; }
		foreach (var a in alts) {
			swdict.Start();
			try { a.Mean = meaning(a.Lemma, l, gui); }
			catch { }
			swdict.Stop();
			if (a.Layers.Count > 0) a.Layers[0].Mean = a.Mean;
		}
		swall.Stop();
		r.MsDict = Math.Round(swdict.Elapsed.TotalMilliseconds, 1);
		r.MsCalc = Math.Max(0, Math.Round(swall.Elapsed.TotalMilliseconds - swdict.Elapsed.TotalMilliseconds, 1));
		r.Ok = true;
		r.Alts = alts;
		return r;
	}

	static bool iszh(string ui) =>
		(ui ?? "").Trim().ToLowerInvariant().StartsWith("zh", StringComparison.Ordinal);

	static string picklang(string lang, string text) {
		var l = (lang ?? "auto").Trim().ToLowerInvariant();
		if (l.StartsWith("ko", StringComparison.Ordinal)) return "ko";
		if (l.StartsWith("ja", StringComparison.Ordinal)) return "ja";
		foreach (var c in text) {
			if (c >= '\uAC00' && c <= '\uD7A3') return "ko";
			if (c >= '\u3040' && c <= '\u30FF') return "ja";
		}
		return "ja";
	}

	static string meaning(string lemma, string lang, string ui) {
		try {
			if (!DictDb.Ready || string.IsNullOrEmpty(lemma)) return "";
			// 只按词头本身取词条，不做词干/中缀展开，省掉全表扫描。
			var ids = DictDb.ExactIds(lemma, lang);
			if (ids.Count == 0) return "";
			DictEntry best = null;
			var bestScore = int.MinValue;
			var got = 0;
			foreach (var id in ids) {
				if (got >= 3) break;
				var e = DictDb.Get(id);
				if (e == null) continue;
				got++;
				var score = (e.Senses?.Count ?? 0) * 5;
				if (samehead(e.Word, lemma)) score += 50;
				if (samehead(e.Kanji, lemma)) score += 20;
				if (score > bestScore) {
					bestScore = score;
					best = e;
				}
			}
			if (best == null) return "";
			if (best.Senses == null) return "";
			foreach (var s in best.Senses) {
				var t = gloss(s, ui);
				if (!string.IsNullOrEmpty(t)) return t;
			}
		}
		catch { }
		return "";
	}

	// 词头带同形词编号（먹다¹）和空格的写法，比较前统一去掉非文字尾。
	static bool samehead(string head, string word) {
		if (string.IsNullOrEmpty(head) || string.IsNullOrEmpty(word)) return false;
		foreach (var one in head.Split(',', '，')) {
			if (trimhead(one) == trimhead(word)) return true;
		}
		return false;
	}

	static string trimhead(string s) {
		if (string.IsNullOrEmpty(s)) return "";
		var t = s.Trim();
		var i = t.Length;
		while (i > 0 && !iswordchar(t[i - 1])) i--;
		return t[..i];
	}

	static bool iswordchar(char c) =>
		char.IsLetter(c) || (c >= '\uAC00' && c <= '\uD7A3') || (c >= '\u3040' && c <= '\u30FF');

	static string gloss(DictSense s, string ui) {
		var u = (ui ?? "zh").Trim().ToLowerInvariant();
		string first(string v) {
			if (string.IsNullOrEmpty(v)) return "";
			var p = v.Split('\n', '；', ';');
			foreach (var one in p) {
				var t = one.Trim().TrimEnd('。', '.', '、', ',');
				if (t.Length > 0) return t;
			}
			return "";
		}
		if (u.StartsWith("ja", StringComparison.Ordinal)) return first(s.Ja);
		if (u.StartsWith("ko", StringComparison.Ordinal)) return first(s.Ko);
		if (u.StartsWith("en", StringComparison.Ordinal)) return first(s.En);
		return first(s.Zh);
	}
}
