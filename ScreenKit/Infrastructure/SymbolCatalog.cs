using System.ComponentModel;
using System.Reflection;
using System.Text;

namespace ScreenKit;

/// <summary>符号输入面板的一项。Text 可能是一个 emoji 组合（多个码位）。</summary>
sealed class SymEntry : INotifyPropertyChanged {
	public string Text { get; private set; }
	public string Zh { get; private set; }
	public string En { get; private set; }
	public string Kw { get; private set; }
	public string GroupZh { get; private set; }
	public string GroupEn { get; private set; }
	public char Cat { get; private set; }
	public int Ord { get; private set; }
	public int Img { get; private set; } = -1;
	public string Tip { get; private set; }
	public string Group => Loc.IsZh ? GroupZh : GroupEn;
	public bool IsFav => SymbolCatalog.IsFav(Text);
	internal string Lzh;
	internal string Len;
	internal string Lkw;
	internal string Lcp;

	bool sel;
	public bool Sel {
		get => sel;
		set {
			if (sel == value) return;
			sel = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Sel)));
		}
	}

	ImageSource pic;
	bool pictried;
	public ImageSource Pic {
		get {
			if (!pictried) {
				pictried = true;
				pic = EmojiFont.Get(Text, 18);
			}
			return pic;
		}
	}
	public bool HasPic => Pic != null;

	public event PropertyChangedEventHandler PropertyChanged;

	internal static SymEntry parse(string[] f, int ord) {
		var zh = f[4] ?? "";
		var en = f[5] ?? "";
		var kw = f[6] ?? "";
		var text = f[0];
		var sb = new StringBuilder(24);
		for (var i = 0; i < text.Length; i++) {
			var cp = (int)text[i];
			if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) {
				cp = char.ConvertToUtf32(text[i], text[++i]);
			}
			var hex = cp.ToString("X");
			if (sb.Length > 0) sb.Append(' ');
			sb.Append("U+").Append(hex).Append(' ').Append(hex);
		}
		var cpText = sb.ToString().ToLowerInvariant();
		var tip = zh.Length == 0 ? en : en.Length == 0 ? zh : zh + " / " + en;
		return new SymEntry {
			Text = text,
			Zh = zh,
			En = en,
			Kw = kw,
			Cat = (f[1] ?? "y")[0],
			Ord = ord,
			Img = f.Length > 8 && int.TryParse(f[8], out var im) ? im : -1,
			Tip = tip,
			GroupZh = coarse(f[2] ?? ""),
			GroupEn = coarse(f[3] ?? ""),
			Lzh = zh.ToLowerInvariant(),
			Len = en.ToLowerInvariant(),
			Lkw = kw.ToLowerInvariant(),
			Lcp = cpText,
		};
	}

	static string coarse(string s) {
		if (string.IsNullOrEmpty(s)) return "";
		var i = s.IndexOf(" · ", StringComparison.Ordinal);
		return i > 0 ? s.Substring(0, i) : s;
	}
}

/// <summary>面板里的一行：分类标题，或最多 cols 个符号格。</summary>
sealed class SymRow {
	public string Header { get; set; }
	public List<SymEntry> Cells { get; set; }
	public int Cols { get; set; }
	public bool IsHeader => Header != null;
}

sealed class SymSel {
	public char Cat { get; private set; }
	public char[] Cats { get; private set; }
	public string SubZh { get; private set; }
	public string SubEn { get; private set; }
	public bool HasSub => SubZh != null;
	public bool FavOnly => Cat == SymbolCatalog.Fav;
	public bool Dedup => Cat == SymbolCatalog.All || Cat == SymbolCatalog.Fav || Cats != null;

	public static SymSel Of(char c) => new() { Cat = c };
	public static SymSel OfGroupAll(char[] cats) => new() { Cat = SymbolCatalog.All, Cats = cats };
	public static SymSel OfSub(char c, string zh, string en) => new() { Cat = c, SubZh = zh, SubEn = en };

	public bool Match(SymEntry it) {
		if (Cats != null) return Array.IndexOf(Cats, it.Cat) >= 0;
		if (Cat == SymbolCatalog.Fav) return SymbolCatalog.IsFav(it.Text);
		if (Cat == SymbolCatalog.All) return true;
		if (it.Cat != Cat) return false;
		if (SubZh == null) return true;
		return it.GroupZh == SubZh || it.GroupEn == SubEn;
	}
}

sealed class SymChild {
	public string Id { get; internal set; }
	public string TitleKey { get; internal set; }
	public string LabelZh { get; internal set; }
	public string LabelEn { get; internal set; }
	public SymSel Sel { get; internal set; }
	public string Label => LabelZh != null ? (Loc.IsZh ? LabelZh : LabelEn) : Loc.T(TitleKey);
}

sealed class SymGroup {
	public string Id { get; internal set; }
	public string LabelKey { get; internal set; }
	public SymChild[] Children { get; internal set; }
	public string Label => Loc.T(LabelKey);
}

/// <summary>符号输入面板的全部数据。嵌入资源 symbol-data.tsv，首次用到时读入。</summary>
static class SymbolCatalog {
	public const char All = ' ';
	public const char Fav = 'f';
	public const char Emoji = 'e';
	public const char Symbol = 'y';
	public const char Number = 'n';
	public const char Punct = 'p';
	public const char Pinyin = 'a';
	public const char Greek = 'g';
	public const char Viet = 'v';
	public const char Thai = 't';
	public const char Rus = 'r';
	public const char Kana = 'k';
	public const char Zhuyin = 'z';
	public const char Phonetic = 'I';
	public const char Unit = 'u';
	public const char Currency = 'c';
	public const char Fraction = 'q';
	public const char Circled = 'o';
	public const char Seq = 'S';
	public const char SupSub = 'i';
	public const char Enclosed = 'l';
	public const char Math = 'm';
	public const char Arrow = 'h';
	public const char Shape = 's';
	public const char Star = 'A';
	public const char Weather = 'w';
	public const char Zodiac = 'Z';
	public const char Bagua = 'b';
	public const char Box = 'd';
	public const char Tech = 'x';
	public const char Play = 'j';
	public const char English = 'E';
	public const char FullAscii = 'F';
	public const char MathAlnum = 'M';
	public const char Braille = 'B';
	public const char Domino = 'D';
	public const char Egypt = 'H';
	public const char EnglishPunct = 'P';
	public const char ChinesePunct = 'C';
	public const char JapanesePunct = 'J';
	public const char CjkCompat = 'K';
	public const char Runic = 'R';

	public static readonly IReadOnlyList<SymGroup> Groups = buildgroups();

	static readonly object gate = new();
	static List<SymEntry> all;
	static int hidden;
	static readonly object favgate = new();
	static HashSet<string> favs;
	static string FavPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "symbol-fav.txt");

	static HashSet<string> loadfavs() {
		if (favs != null) return favs;
		lock (favgate) {
			if (favs != null) return favs;
			var set = new HashSet<string>(StringComparer.Ordinal);
			try {
				if (File.Exists(FavPath)) {
					foreach (var line in File.ReadAllLines(FavPath, Encoding.UTF8)) {
						var s = line.Trim();
						if (s.Length == 0) continue;
						try { set.Add(Uri.UnescapeDataString(s)); } catch { }
					}
				}
			}
			catch (Exception ex) {
				try { CaptureLog.Info("SymbolCatalog favorites load: " + ex.Message); } catch { }
			}
			favs = set;
			return favs;
		}
	}

	public static bool IsFav(string text) => !string.IsNullOrEmpty(text) && loadfavs().Contains(text);

	public static bool ToggleFav(string text) {
		if (string.IsNullOrEmpty(text)) return false;
		var set = loadfavs();
		bool now;
		lock (favgate) {
			now = !set.Remove(text);
			if (now) set.Add(text);
			var sb = new StringBuilder();
			foreach (var s in set.OrderBy(x => x, StringComparer.Ordinal))
				sb.AppendLine(Uri.EscapeDataString(s));
			try { File.WriteAllText(FavPath, sb.ToString(), new UTF8Encoding(false)); }
			catch (Exception ex) { try { CaptureLog.Info("SymbolCatalog favorites save: " + ex.Message); } catch { } }
		}
		return now;
	}

	public static IReadOnlyList<SymEntry> Items {
		get {
			ensure();
			return all;
		}
	}

	/// <summary>本机画不出来、已被面板略过的条数。</summary>
	public static int HiddenCount {
		get {
			ensure();
			return hidden;
		}
	}

	/// <summary>换了 emoji 字体之后重新载入，下次取列表时再筛一遍。</summary>
	public static void Invalidate() {
		lock (gate) {
			all = null;
			hidden = 0;
		}
	}

	public static string CatName(char c) => c switch {
		Fav => Loc.T("sym.fav"),
		Emoji => Loc.T("sym.emoji"),
		Symbol => Loc.T("sym.symbol"),
		Number => Loc.T("sym.number"),
		Punct => Loc.T("sym.punct"),
		Pinyin => Loc.T("sym.pinyin"),
		Greek => Loc.T("sym.greek"),
		Viet => Loc.T("sym.viet"),
		Thai => Loc.T("sym.thai"),
		Rus => Loc.T("sym.rus"),
		Kana => Loc.T("sym.kana"),
		Zhuyin => Loc.T("sym.zhuyin"),
		Phonetic => Loc.T("sym.phonetic"),
		Unit => Loc.T("sym.unit"),
		Currency => Loc.T("sym.currency"),
		Fraction => Loc.T("sym.fraction"),
		Circled => Loc.T("sym.circled"),
		Seq => Loc.T("sym.seq"),
		SupSub => Loc.T("sym.supsub"),
		Enclosed => Loc.T("sym.enclosed"),
		Math => Loc.T("sym.math"),
		Arrow => Loc.T("sym.arrow"),
		Shape => Loc.T("sym.shape"),
		Star => Loc.T("sym.star"),
		Weather => Loc.T("sym.weather"),
		Zodiac => Loc.T("sym.zodiac"),
		Bagua => Loc.T("sym.bagua"),
		Box => Loc.T("sym.box"),
		Tech => Loc.T("sym.tech"),
		Play => Loc.T("sym.play"),
		English => Loc.T("sym.english"),
		FullAscii => Loc.T("sym.fullascii"),
		MathAlnum => Loc.T("sym.mathalnum"),
		Braille => Loc.T("sym.braille"),
		Domino => Loc.T("sym.domino"),
		Egypt => Loc.T("sym.egypt"),
		EnglishPunct => Loc.T("sym.enpunct"),
		ChinesePunct => Loc.T("sym.zhpunct"),
		JapanesePunct => Loc.T("sym.jppunct"),
		CjkCompat => Loc.T("sym.cjkcompat"),
		Runic => Loc.T("sym.runic"),
		_ => Loc.T("sym.all"),
	};

	static SymGroup[] buildgroups() {
		var emoji = new[] {
			groupall("all", Emoji, Weather, Zodiac, Play, Domino),
			sub("smile", Emoji, "笑脸和情感", "Smileys & Emotion", "笑脸和情感", "Smileys & Emotion"),
			sub("people", Emoji, "人物和身体", "People & Body", "人物和身体", "People & Body"),
			sub("nature", Emoji, "动物和自然", "Animals & Nature", "动物和自然", "Animals & Nature"),
			sub("food", Emoji, "食物和饮料", "Food & Drink", "食物和饮料", "Food & Drink"),
			sub("activity", Emoji, "活动", "Activities", "活动", "Activities"),
			sub("travel", Emoji, "旅行和地点", "Travel & Places", "旅行和地点", "Travel & Places"),
			sub("objects", Emoji, "物品", "Objects", "物品", "Objects"),
			sub("symbols", Emoji, "符号", "Symbols", "符号标记", "Symbols"),
			sub("flags", Emoji, "旗帜", "Flags", "旗帜", "Flags"),
			child("weather", Weather, "sym.weather"),
			child("zodiac", Zodiac, "sym.zodiac"),
			child("play", Play, "sym.play"),
			child("domino", Domino, "sym.domino"),
		};
		var text = new[] {
			groupall("all", English, FullAscii, Pinyin, Zhuyin, Kana, CjkCompat, Greek, Phonetic, Rus, Viet, Thai, Egypt, Runic),
			child("english", English, "sym.english"),
			child("fullascii", FullAscii, "sym.fullascii"),
			child("pinyin", Pinyin, "sym.pinyin"),
			child("zhuyin", Zhuyin, "sym.zhuyin"),
			child("kana", Kana, "sym.kana"),
			child("cjkcompat", CjkCompat, "sym.cjkcompat"),
			child("greek", Greek, "sym.greek"),
			child("phonetic", Phonetic, "sym.phonetic"),
			child("rus", Rus, "sym.rus"),
			child("viet", Viet, "sym.viet"),
			child("thai", Thai, "sym.thai"),
			child("egypt", Egypt, "sym.egypt"),
			child("runic", Runic, "sym.runic"),
		};
		var num = new[] {
			groupall("all", Number, Fraction, Circled, Enclosed, Seq, SupSub, Unit, Currency),
			child("number", Number, "sym.number"),
			child("fraction", Fraction, "sym.fraction"),
			child("circled", Circled, "sym.circled"),
			child("enclosed", Enclosed, "sym.enclosed"),
			child("seq", Seq, "sym.seq"),
			child("supsub", SupSub, "sym.supsub"),
			child("unit", Unit, "sym.unit"),
			child("currency", Currency, "sym.currency"),
		};
		var sym = new[] {
			groupall("all", Punct, EnglishPunct, ChinesePunct, JapanesePunct, Symbol, Tech, Bagua, Braille),
			child("punct", Punct, "sym.punct"),
			child("enpunct", EnglishPunct, "sym.enpunct"),
			child("zhpunct", ChinesePunct, "sym.zhpunct"),
			child("jppunct", JapanesePunct, "sym.jppunct"),
			child("symbol", Symbol, "sym.symbol"),
			child("tech", Tech, "sym.tech"),
			child("bagua", Bagua, "sym.bagua"),
			child("braille", Braille, "sym.braille"),
		};
		var shape = new[] {
			groupall("all", MathAlnum, Math, Arrow, Shape, Box, Star),
			child("mathalnum", MathAlnum, "sym.mathalnum"),
			child("math", Math, "sym.math"),
			child("arrow", Arrow, "sym.arrow"),
			child("shape", Shape, "sym.shape"),
			child("box", Box, "sym.box"),
			child("star", Star, "sym.star"),
		};
		return new[] {
			new SymGroup { Id = "emoji", LabelKey = "sym.grp.emoji", Children = emoji },
			new SymGroup { Id = "text", LabelKey = "sym.grp.text", Children = text },
			new SymGroup { Id = "num", LabelKey = "sym.grp.num", Children = num },
			new SymGroup { Id = "sym", LabelKey = "sym.grp.sym", Children = sym },
			new SymGroup { Id = "shape", LabelKey = "sym.grp.shape", Children = shape },
		};
	}

	static SymChild child(string id, char cat, string titleKey) =>
		new() { Id = id, TitleKey = titleKey, Sel = SymSel.Of(cat) };

	static SymChild groupall(string id, params char[] cats) =>
		new() { Id = id, TitleKey = "sym.all", Sel = SymSel.OfGroupAll(cats) };

	static SymChild sub(string id, char cat, string zh, string en, string labelZh, string labelEn) =>
		new() { Id = id, LabelZh = labelZh, LabelEn = labelEn, Sel = SymSel.OfSub(cat, zh, en) };

	static void ensure() {
		if (all != null) return;
		lock (gate) {
			if (all != null) return;
			var list = new List<SymEntry>(6500);
			var skip = 0;
			try {
				var asm = Assembly.GetExecutingAssembly();
				using var st = asm.GetManifestResourceStream("ScreenKit.Resources.symbol-data.tsv");
				if (st != null) {
					using var rd = new StreamReader(st, new UTF8Encoding(false));
					string line;
					while ((line = rd.ReadLine()) != null) {
						if (line.Length == 0) continue;
						var f = line.Split('\t');
						if (f.Length < 7 || f[0].Length == 0) continue;
						if (!canshow(f[0])) {
							skip++;
							continue;
						}
						list.Add(SymEntry.parse(f, list.Count));
					}
				}
			}
			catch (Exception ex) {
				try { CaptureLog.Info("SymbolCatalog load: " + ex.Message); } catch { }
			}
			all = list;
			hidden = skip;
			if (skip > 0)
				try { CaptureLog.Info($"SymbolCatalog: 略过 {skip} 个本机没有字形的符号"); } catch { }
		}
	}

	static bool canshow(string text) => EmojiFont.CanDraw(text) || GlyphCoverage.Covers(text);

	public static List<SymEntry> Filter(string query, char cat) => Filter(query, SymSel.Of(cat));

	public static List<SymEntry> Filter(string query, SymSel sel) => Filter(query, sel, null);

	public static List<SymEntry> Filter(string query, SymSel sel, HashSet<int> fontcps) {
		ensure();
		var q = (query ?? "").Trim();
		var items = new List<SymEntry>();
		var dedup = sel.Dedup;
		if (q.Length == 0) {
			var seenText = new HashSet<string>(StringComparer.Ordinal);
			foreach (var it in all) {
				if (!sel.Match(it)) continue;
				if (!fontcovers(it, fontcps)) continue;
				if (dedup && !seenText.Add(it.Text)) continue;
				items.Add(it);
			}
			return items;
		}
		var terms = q.ToLowerInvariant().Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		if (terms.Length == 0) return Filter("", sel, fontcps);
		var hits = new List<(SymEntry it, int score)>();
		var hitText = new HashSet<string>(StringComparer.Ordinal);
		foreach (var it in all) {
			if (!sel.Match(it)) continue;
			if (!fontcovers(it, fontcps)) continue;
			var worst = 9;
			foreach (var t in terms) {
				var sc = score(it, t);
				if (sc == 0) {
					worst = 0;
					break;
				}
				if (sc < worst) worst = sc;
			}
			if (worst > 0) {
				if (dedup && !hitText.Add(it.Text)) continue;
				hits.Add((it, worst));
			}
		}
		hits.Sort((a, b) => {
			var d = b.score - a.score;
			if (d != 0) return d;
			d = a.it.Zh.Length - b.it.Zh.Length;
			if (d != 0) return d;
			return a.it.Ord - b.it.Ord;
		});
		items = new List<SymEntry>(hits.Count);
		foreach (var h in hits) items.Add(h.it);
		return items;
	}

	public static int Count(SymSel sel) => Count(sel, null);

	public static int Count(SymSel sel, HashSet<int> fontcps) {
		ensure();
		var seen = sel.Dedup ? new HashSet<string>(StringComparer.Ordinal) : null;
		var n = 0;
		foreach (var it in all) {
			if (!sel.Match(it)) continue;
			if (!fontcovers(it, fontcps)) continue;
			if (seen != null && !seen.Add(it.Text)) continue;
			n++;
		}
		return n;
	}

	static bool fontcovers(SymEntry it, HashSet<int> cps) {
		if (cps == null) return true;
		var text = it.Text;
		for (var i = 0; i < text.Length; i++) {
			var cp = (int)text[i];
			if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				cp = char.ConvertToUtf32(text[i], text[++i]);
			if (cp is 0x200D or 0xFE0E or 0xFE0F) continue;
			if (!cps.Contains(cp)) return false;
		}
		return true;
	}

	static int score(SymEntry it, string t) {
		if (it.Lzh == t || it.Len == t) return 5;
		if (it.Lzh.StartsWith(t, StringComparison.Ordinal) || it.Len.StartsWith(t, StringComparison.Ordinal)) return 4;
		if (it.Lkw.Length > 0 && it.Lkw.IndexOf(t, StringComparison.Ordinal) >= 0) return 3;
		if (it.Lcp.IndexOf(t, StringComparison.Ordinal) >= 0) return 2;
		if (it.Lzh.IndexOf(t, StringComparison.Ordinal) >= 0 || it.Len.IndexOf(t, StringComparison.Ordinal) >= 0) return 1;
		return 0;
	}

	public static List<SymRow> Rows(IReadOnlyList<SymEntry> items, int cols, bool group) {
		var rows = new List<SymRow>();
		if (cols < 1) cols = 1;
		string last = null;
		SymRow cur = null;
		var n = 0;
		foreach (var it in items) {
			if (group && it.Group != last) {
				rows.Add(new SymRow { Header = it.Group });
				last = it.Group;
				cur = null;
				n = 0;
			}
			if (cur == null || n >= cols) {
				cur = new SymRow { Cells = new List<SymEntry>(cols), Cols = cols };
				rows.Add(cur);
				n = 0;
			}
			cur.Cells.Add(it);
			n++;
		}
		return rows;
	}

	public static string CountText(int n, bool searching) =>
		Loc.T(searching ? "sym.hit" : "sym.count", n);
}
