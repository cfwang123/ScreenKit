using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using ScreenKit.Json;

namespace ScreenKit;

// ==================== 词典数据 ====================
#region
sealed class DictHit {
	public long Id;
	public string Dict = "";
	public string Headword = "";
	public string Kanji = "";
	public string Reading = "";
	public string Pos = "";
	public string Preview = "";
	public string Matched = "";
	public string Via = "";
	/// <summary>日语词条通常只写假名（uk），列表标题假名在前。</summary>
	public bool Uk;
	public int Rank;
	public int ViaRank = -1;
	public bool IsHead;
}

sealed class DictText {
	public string Text = "";
	public string Zh = "";
}

sealed class DictSense {
	public string Pos = "";
	public string Ko = "";
	public string Zh = "";
	public string ZhDef = "";
	public string En = "";
	public string EnDef = "";
	public string Ja = "";
	public string JaDef = "";
	public List<DictText> Phrases = new();
	public List<DictText> Sentences = new();
	/// <summary>从属义项，详情里不单独编号。</summary>
	public bool Sub;
	/// <summary>惯用语词头。非空时详情在本义项前另起一行「词组」。</summary>
	public string Idiom = "";
}

sealed class DictEntry {
	public long Id;
	public string Dict = "";
	public string Headword = "";
	public string Word = "";
	public string Kanji = "";
	public string Reading = "";
	public string Pron = "";
	public string Pos = "";
	public string Extra = "";
	/// <summary>通常只写假名（JMdict 的 uk）：表记把假名排在汉字前面。</summary>
	public bool Uk;
	public string Etymology = "";
	public List<string> Usage = new();
	public List<string> See = new();
	public List<string> Conjugations = new();
	public List<DictSense> Senses = new();

	public string ZhSpeak() {
		var sb = new StringBuilder();
		foreach (var s in Senses) {
			var t = join2(s.Zh, s.ZhDef);
			if (t.Length == 0) continue;
			if (sb.Length > 0) sb.Append('。');
			sb.Append(t);
			if (sb.Length >= 180) break;
		}
		return sb.ToString();
	}

	static string join2(string a, string b) {
		if (string.IsNullOrEmpty(a)) return b ?? "";
		if (string.IsNullOrEmpty(b)) return a;
		return a + "  " + b;
	}
}
#endregion

// ==================== 词典库（只读二进制） ====================
// dict3.bin 是 RDS1 专用格式，只读，文件固定不动，不写回任何翻译结果。
// 查词时打开文件，内存里只留三级目录的第一级和词条块偏移；闲置关闭后这些也一起释放。
// 检索词块、倒排、gram、词条都按块读盘。
// 前缀段按词序；后缀段按字符反转后的 UTF-8 序；三字以上的中缀走双字 gram 倒排。
// meta 低 2 位是词典号（0 英 / 1 日 / 2 韩 / 3 汉），bit2 是词头。
// rank：0 全等 / 1 前缀 / 2 后缀 / 3 中缀。韩语活用形命中很少时再按语尾剥一层。
// 带问号的查询走通配：rank 0 每个问号正好一字，1 为问号吃多字。
#region
static class DictDb {
	const int FETCHCAP = 4000;
	/// <summary>界面一次最多列出的条数。</summary>
	public const int SEARCH_MAX = 4000;

	const int HEADER_SIZE = 256;
	const int CODEC_ZLIB = 1;
	const int DIRCACHE = 32;
	const int KEYCACHE = 64;
	const int ENTRYCACHE = 8;
	const int GRAMCACHE = 2 * 1024 * 1024;
	const int PREVIEW_CAP = 120;

	static readonly string[] DICTNAME = { "en", "ja", "ko", "zh" };

	/// <summary>空闲分钟数。未设置时用 1。0 表示不关闭。</summary>
	public static Func<int> HoldMinutes;

	/// <summary>L1 目录项：首键、块偏移、块长。gram 段另有四个字段。</summary>
	sealed class Sec {
		public byte[] Key;
		public long Off;
		public int Len;
		public long IdOff;
		public int IdLen;
		public long RecOff;
		public int RecLen;
		public int Inner;
		public int BodyLen;
	}

	sealed class KeyBlock {
		public byte[] Raw;
		public int[] KeyAt;
		public int[] KeyLen;
		public int[] Lex;
		public int[] PostAt;
		public int[] NPost;
		public int Count;
		/// <summary>块内所有键拼在一起，KeyAt 是各自起点。</summary>
		public List<byte> keystore;
	}

	/// <summary>通配模式：按码位切成字面段和通配段，字面段按 UTF-8 字节比对。</summary>
	sealed class WildPat {
		/// <summary>字面段的 UTF-8 字节；null 表示问号通配。</summary>
		public byte[][] Tok;
		/// <summary>模式的码位数，一个问号记一个字。</summary>
		public int Chars;
		/// <summary>最长的字面段：扫键时先按它过一遍，比整条模式逐字对快。</summary>
		public byte[] Must;

		/// <summary>整条模式对一个键：问号吃一字或多字，其余段按字节对。键是有效 UTF-8。</summary>
		public bool Match(byte[] s, int n) {
			var pi = 0;
			var si = 0;
			var star = -1;
			var mark = 0;
			while (true) {
				if (pi < Tok.Length) {
					var lit = Tok[pi];
					if (lit == null) {
						if (si < n) {
							star = pi;
							si += cpstep(s, si);
							mark = si;
							pi++;
							continue;
						}
					}
					else if (si + lit.Length <= n && samelit(s, si, lit)) {
						si += lit.Length;
						pi++;
						continue;
					}
				}
				else if (si >= n) return true;
				// 走不通就把最近一个问号再吐一个字；mark 是它当前吃到的位置。
				if (star < 0 || mark >= n) return false;
				mark += cpstep(s, mark);
				si = mark;
				pi = star + 1;
			}
		}

		/// <summary>每个问号正好吃一个字的结果排前面。</summary>
		public int Rank(int keychars) => keychars == Chars ? 0 : 1;

		static bool samelit(byte[] s, int at, byte[] lit) {
			for (var i = 0; i < lit.Length; i++)
				if (s[at + i] != lit[i]) return false;
			return true;
		}

		/// <summary>UTF-8 里一个字（码位）占几个字节。</summary>
		static int cpstep(byte[] s, int i) {
			var c = s[i];
			if (c < 0x80) return 1;
			if (c < 0xE0) return 2;
			if (c < 0xF0) return 3;
			return 4;
		}
	}

	static FileStream fs;
	static readonly object dblock = new();
	static Timer idletimer;
	static string dberr = "";
	static string dbpath = "";
	static int lastuse;
	static long flen;

	static int nentries;
	static int nkeys;
	static int entriesperblock;
	static int gramchars;
	static Sec[] prel1;
	static Sec[] sufl1;
	static Sec[] graml1;
	static long[] entoff;
	static int[] entlen;

	static readonly Dictionary<long, KeyBlock> keycache = new();
	static readonly List<long> keyorder = new();
	static readonly Dictionary<long, Sec[]> dircache = new();
	static readonly List<long> dirorder = new();
	static readonly Dictionary<int, byte[]> entcache = new();
	static readonly List<int> entorder = new();
	static readonly Dictionary<long, byte[]> gramcache = new();
	static readonly List<long> gramorder = new();
	static long grambytes;

	public static bool Ready => fs != null;
	/// <summary>missing：库文件不在；其它为打开失败说明。</summary>
	public static string Error => dberr;

	public static bool Init(string path) {
		lock (dblock) return openunlocked(path);
	}

	public static void Close() {
		lock (dblock) closeunlocked();
	}

	/// <summary>关掉文件和内存里的目录。下次查询再打开。</summary>
	public static void Release() {
		lock (dblock) closeunlocked();
	}

	/// <summary>文件还开着，或目录还在内存里。大小是库文件。</summary>
	public static bool TryMem(out string name, out long bytes) {
		lock (dblock) {
			name = string.IsNullOrEmpty(dbpath) ? "dict3.bin" : Path.GetFileName(dbpath);
			bytes = flen;
			return fs != null || prel1 != null;
		}
	}

	public static int MemSelfTest() {
		Release();
		if (TryMem(out _, out _)) return 1;
		return 0;
	}

	/// <summary>已打开则记下使用时间。空闲关掉之后按上次路径再打开。</summary>
	static bool readyunlocked() {
		if (fs != null) {
			lastuse = Environment.TickCount;
			return true;
		}
		if (string.IsNullOrEmpty(dbpath)) return false;
		return openunlocked(dbpath);
	}

	static bool openunlocked(string path) {
		closeunlocked();
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) {
			dberr = "missing";
			return false;
		}
		try {
			var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			if (!loadheader(f)) {
				f.Dispose();
				clearindex();
				dberr = "dict3.bin format";
				return false;
			}
			fs = f;
			dbpath = path;
			dberr = "";
			lastuse = Environment.TickCount;
			if (idletimer == null)
				idletimer = new Timer(onidle, null, OnnxIdle.TickMs, OnnxIdle.TickMs);
			return true;
		}
		catch (Exception ex) {
			fs = null;
			clearindex();
			dberr = ex.Message;
			return false;
		}
	}

	static bool loadheader(FileStream f) {
		var h = readraw(f, 0, HEADER_SIZE);
		if (h == null) return false;
		if (h[0] != (byte)'R' || h[1] != (byte)'D' || h[2] != (byte)'S' || h[3] != (byte)'1') return false;
		if (u16(h, 4) != 1 || u16(h, 56) != CODEC_ZLIB) return false;
		nentries = (int)u32(h, 8);
		nkeys = (int)u32(h, 12);
		entriesperblock = u16(h, 24);
		gramchars = u16(h, 26);
		if (nentries < 1 || nkeys < 1 || entriesperblock < 1 || gramchars < 1) return false;
		prel1 = readl1(f, u64(h, 68), (int)u32(h, 44));
		sufl1 = readl1(f, u64(h, 76), (int)u32(h, 48));
		graml1 = readl1(f, u64(h, 84), (int)u32(h, 52));
		if (prel1 == null || sufl1 == null || graml1 == null) return false;
		if (!readentryindex(f, u64(h, 92))) return false;
		flen = f.Length;
		return true;
	}

	static bool readentryindex(FileStream f, long off) {
		var head = readraw(f, off, 4);
		if (head == null) return false;
		var n = (int)u32(head, 0);
		var cnt = nentries / entriesperblock + (nentries % entriesperblock == 0 ? 0 : 1);
		if (n < 1 || n != cnt) return false;
		var all = readraw(f, off + 4, cnt * 12);
		if (all == null) return false;
		entoff = new long[cnt];
		entlen = new int[cnt];
		for (var i = 0; i < cnt; i++) {
			entoff[i] = u64(all, i * 12);
			entlen[i] = (int)u32(all, i * 12 + 8);
		}
		return true;
	}

	/// <summary>目录整块读进内存再解析：每级只有几百到几千条，读一次就够。</summary>
	static Sec[] readl1(FileStream f, long off, int n) {
		if (n < 0 || n > 8_000_000) return null;
		var head = readraw(f, off, 4);
		if (head == null || (int)u32(head, 0) != n) return null;
		var buf = readraw(f, off + 4, l1size(f, off + 4, n, 12));
		if (buf == null) return null;
		var list = new Sec[n];
		var p = 0;
		for (var i = 0; i < n; i++) {
			if (p + 2 > buf.Length) return null;
			var klen = u16(buf, p);
			p += 2;
			if (p + klen + 12 > buf.Length) return null;
			var key = new byte[klen];
			Buffer.BlockCopy(buf, p, key, 0, klen);
			p += klen;
			list[i] = new Sec {
				Key = key,
				Off = u64(buf, p),
				Len = (int)u32(buf, p + 8),
			};
			p += 12;
		}
		return list;
	}

	/// <summary>先按上限估一个长度整块读，键本身最长不超过 64KB。</summary>
	static int l1size(FileStream f, long off, int n, int extra) {
		var avail = f.Length - off;
		if (avail < 0) avail = 0;
		var guess = (long)n * (2 + 64 + extra) + 64;
		return (int)Math.Min(Math.Min(guess, avail), 64L * 1024 * 1024);
	}

	static void clearindex() {
		prel1 = null;
		sufl1 = null;
		graml1 = null;
		entoff = null;
		entlen = null;
		keycache.Clear();
		keyorder.Clear();
		dircache.Clear();
		dirorder.Clear();
		entcache.Clear();
		entorder.Clear();
		gramcache.Clear();
		gramorder.Clear();
		grambytes = 0;
	}

	static void onidle(object _) {
		var closed = false;
		try {
			lock (dblock) {
				if (fs == null || !OnnxIdle.Due(lastuse, holdms())) return;
				closeunlocked();
				closed = true;
			}
		}
		catch { return; }
		if (!closed) return;
		try { CaptureLog.Info("dict bin idle release"); } catch { }
	}

	static int holdms() {
		var min = 1;
		try {
			if (HoldMinutes != null) min = HoldMinutes();
		}
		catch { min = 1; }
		return OnnxIdle.LimitMs(min);
	}

	/// <summary>关文件和分块目录，下次查询再按上次路径打开。</summary>
	static void closeunlocked() {
		try { fs?.Dispose(); } catch { }
		fs = null;
		lastuse = 0;
		clearindex();
	}

	/// <summary>dict 为空查全部，否则 zh / en / ja / ko。limit 为界面条数上限。</summary>
	public static List<DictHit> Search(string rawq, string dict, int limit) => search(rawq, dict, limit, true);

	/// <summary>只要命中，不读词条正文。列表先列出来，标题和预览再按行取。</summary>
	public static List<DictHit> SearchBrief(string rawq, string dict, int limit) => search(rawq, dict, limit, false);

	/// <summary>只判有没有这个词条本身：前缀段里比对，不做中缀、词干和罗马字展开。词形分析要探几十个候选词，走完整检索太慢。</summary>
	public static bool HasExact(string rawq, string dict) {
		if (string.IsNullOrWhiteSpace(rawq)) return false;
		var q = normalize(rawq);
		if (q.Length == 0) return false;
		var d = normdict(dict);
		lock (dblock) {
			if (!readyunlocked()) return false;
			return exacthits(q, d).Count > 0;
		}
	}

	/// <summary>同 <see cref="HasExact"/>，返回命中词条的 id，按词典顺序。</summary>
	public static List<long> ExactIds(string rawq, string dict) {
		var ids = new List<long>();
		if (string.IsNullOrWhiteSpace(rawq)) return ids;
		var q = normalize(rawq);
		if (q.Length == 0) return ids;
		var d = normdict(dict);
		lock (dblock) {
			if (!readyunlocked()) return ids;
			foreach (var h in exacthits(q, d)) {
				if (h.Id != 0 && !ids.Contains(h.Id)) ids.Add(h.Id);
			}
		}
		return ids;
	}

	static List<DictHit> exacthits(string q, string d) {
		var keep = new List<DictHit>();
		var hits = new List<DictHit>();
		prefixkeys(q, d, hits, 24);
		foreach (var h in hits) {
			var m = h.Matched ?? "";
			if (m == q) keep.Add(h);
			else if (m.Length > q.Length && m.StartsWith(q, StringComparison.Ordinal) && m[q.Length] >= '0' && m[q.Length] <= '9') keep.Add(h);
		}
		return keep;
	}

	static List<DictHit> search(string rawq, string dict, int limit, bool meta) {
		if (limit < 1) limit = 1;
		if (limit > SEARCH_MAX) limit = SEARCH_MAX;
		var hits = match(rawq, dict, limit, FETCHCAP);
		var outlist = new List<DictHit>();
		var seen = new HashSet<long>();
		foreach (var h in hits) {
			if (!seen.Add(h.Id)) continue;
			outlist.Add(h);
			if (outlist.Count >= limit) break;
		}
		if (!meta) return outlist;
		lock (dblock) {
			if (readyunlocked()) fillmeta(outlist);
		}
		return outlist;
	}

	/// <summary>同一条查询的全部词条 id，不受界面条数和内部 4000 条上限约束。顺序与 Search 相同。</summary>
	public static List<long> SearchIds(string rawq, string dict) {
		var hits = match(rawq, dict, int.MaxValue, int.MaxValue);
		var ids = new List<long>();
		var seen = new HashSet<long>();
		foreach (var h in hits) {
			if (h.Id == 0 || !seen.Add(h.Id)) continue;
			ids.Add(h.Id);
		}
		return ids;
	}

	static List<DictHit> match(string rawq, string dict, int limit, int cap) {
		var hits = new List<DictHit>();
		if (string.IsNullOrWhiteSpace(rawq)) return hits;
		var q = normalize(rawq);
		if (q.Length == 0) return hits;
		var d = normdict(dict);
		lock (dblock) {
			if (!readyunlocked()) return hits;
			// 问号是通配符，模式查询不展开罗马字变体。
			if (q.IndexOf('?') >= 0) wildkeys(q, d, hits, cap);
			else {
				affixkeys(q, d, hits, cap, limit);
				var jaon = d.Length == 0 || d == "ja";
				var moon = d.Length == 0 || d == "ko";
				if (jaon) {
					foreach (var hira in DictRomanize.RomajiToHiraganaVariants(q)) {
						if (hira == q) continue;
						affixkeys(hira, "ja", hits, cap, limit);
					}
				}
				if (moon) {
					foreach (var hangul in DictRomanize.RomanToHangulVariants(q)) {
						if (hangul == q) continue;
						affixkeysroman(hangul, "ko", hits, cap, limit);
					}
				}
			}
		}
		sort(hits);
		return hits;
	}

	static void affixkeys(string q, string dict, List<DictHit> hits, int cap, int limit) {
		prefixkeys(q, dict, hits, cap);
		var prefixN = uniquecount(hits);
		var wantContains = shouldruncontains(prefixN, limit);
		var deferContains = wantContains && KoStem.HasHangul(q) && prefixN < 4;
		if (wantContains && !deferContains) containskeys(q, dict, hits, cap);
		if (wantstem(q, dict, uniquecount(hits))) stemkeys(q, dict, hits);
		if (deferContains && uniquecount(hits) < 4) containskeys(q, dict, hits, cap);
	}

	/// <summary>韩语罗马字转谚文后的补充检索：先查前缀，再还原活用形（gapnida → 갑니다 → 가다）。两字谚文走中缀要全表扫，这里不查中缀，以免整词查询多花几百毫秒。</summary>
	static void affixkeysroman(string q, string dict, List<DictHit> hits, int cap, int limit) {
		prefixkeys(q, dict, hits, cap);
		if (wantstem(q, dict, uniquecount(hits))) stemkeys(q, dict, hits);
	}

	// ==================== 通配符检索 ====================
	// 问号至少一个字（与 rustdict 一致）。有字面前缀或后缀时走前缀段、后缀段，谁长用谁；
	// 否则取最长的中缀字面段走 gram 倒排；都没有才全表并行扫键段。三条路最后都用整条模式核对。
	static void wildkeys(string q, string dict, List<DictHit> hits, int cap) {
		var pat = parsewild(q);
		if (pat == null || pat.Tok.Length == 0) return;
		pat.Must = wildmust(pat);
		// 模式查询封顶 4000 条：单个问号能匹配整个词表，导出时也不该把它全拉出来。
		if (cap > FETCHCAP) cap = FETCHCAP;
		var code = dictcode(dict);
		var pre = pat.Tok[0];
		var suf = pat.Tok[pat.Tok.Length - 1];
		var pren = pre == null ? 0 : nchars_of(pre);
		var sufn = suf == null ? 0 : nchars_of(suf);
		if (pren >= 2 || sufn >= 2) {
			if (pren >= sufn) wildrange(prel1, pre, false, pat, code, hits, cap);
			else wildrange(sufl1, suf, true, pat, code, hits, cap);
			return;
		}
		var mid = graml1 == null ? null : wildmid(pat);
		if (mid != null) wildgram(mid, pat, code, hits, cap);
		else if (pren == 1) wildrange(prel1, pre, false, pat, code, hits, cap);
		else if (sufn == 1) wildrange(sufl1, suf, true, pat, code, hits, cap);
		else scanwild(pat, code, hits, cap);
	}

	/// <summary>切成字面段和通配；相邻的问号合成一个。</summary>
	static WildPat parsewild(string q) {
		var cps = codepoints(q);
		if (cps.Count == 0) return null;
		var toks = new List<byte[]>();
		var run = new List<int>();
		foreach (var cp in cps) {
			if (cp != '?') { run.Add(cp); continue; }
			if (run.Count > 0) { toks.Add(encodepoints(run, 0, run.Count)); run.Clear(); }
			if (toks.Count == 0 || toks[toks.Count - 1] != null) toks.Add(null);
		}
		if (run.Count > 0) toks.Add(encodepoints(run, 0, run.Count));
		return new WildPat { Tok = toks.ToArray(), Chars = cps.Count };
	}

	/// <summary>整条模式里最长的字面段。</summary>
	static byte[] wildmust(WildPat pat) {
		byte[] best = null;
		foreach (var lit in pat.Tok) {
			if (lit == null) continue;
			if (best != null && lit.Length <= best.Length) continue;
			best = lit;
		}
		return best;
	}

	/// <summary>中间最长的字面段；够 gramchars 才值得走倒排。</summary>
	static byte[] wildmid(WildPat pat) {
		byte[] best = null;
		var bestn = 0;
		for (var i = 1; i < pat.Tok.Length - 1; i++) {
			var lit = pat.Tok[i];
			if (lit == null) continue;
			var n = nchars_of(lit);
			if (n <= bestn) continue;
			best = lit;
			bestn = n;
		}
		return bestn >= gramchars ? best : null;
	}

	/// <summary>以字面前缀或后缀为锚走一段键，再用整条模式核对。suffix 为真时键段按反转序存。</summary>
	static void wildrange(Sec[] l1, byte[] lit, bool suffix, WildPat pat, int code, List<DictHit> hits, int cap) {
		if (l1 == null || lit == null || lit.Length == 0) return;
		byte[] lo, hi;
		if (suffix) {
			var rq = revcodepoints(Encoding.UTF8.GetString(lit));
			lo = encodepoints(rq, 0, -1);
			hi = prefixhi(rq);
		}
		else {
			lo = lit;
			hi = prefixhi(Encoding.UTF8.GetString(lit));
		}
		walk(l1, lo, hi, (key, blk, j) => {
			var orig = suffix ? revbytes(key) : key;
			if (!pat.Match(orig, orig.Length)) return true;
			push(blk, j, orig, pat.Rank(nchars_of(orig)), code, hits, cap, false);
			return hits.Count < cap;
		}, cap);
	}

	/// <summary>中缀段走 gram 倒排：段内各 gram 取交集，再按整条模式核对。</summary>
	static void wildgram(byte[] lit, WildPat pat, int code, List<DictHit> hits, int cap) {
		if (graml1 == null || gramchars < 1 || lit == null) return;
		var cps = codepoints(Encoding.UTF8.GetString(lit));
		if (cps.Count < gramchars) return;
		var grams = new List<byte[]>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		for (var s = 0; s + gramchars <= cps.Count; s++) {
			var g = encodepoints(cps, s, gramchars);
			if (!seen.Add(Convert.ToBase64String(g))) continue;
			grams.Add(g);
		}
		var loaded = new List<Sec>();
		var ids = new List<int[]>();
		foreach (var g in grams) {
			var rec = findgram(g);
			if (rec == null) return;
			var list = readids(rec);
			if (list.Length == 0) return;
			loaded.Add(rec);
			ids.Add(list);
		}
		var order = new int[loaded.Count];
		for (var i = 0; i < order.Length; i++) order[i] = i;
		Array.Sort(order, (a, b) => ids[a].Length.CompareTo(ids[b].Length));
		HashSet<int> other = null;
		for (var k = 1; k < order.Length; k++) {
			var cur = new HashSet<int>(ids[order[k]]);
			if (other == null) other = cur;
			else other.IntersectWith(cur);
			if (other.Count == 0) return;
		}
		var best = order[0];
		var offs = readrecs(loaded[best], out var recb);
		if (offs == null) return;
		var bestids = ids[best];
		for (var i = 0; i < bestids.Length; i++) {
			if (hits.Count >= cap) break;
			if (other != null && !other.Contains(bestids[i])) continue;
			if (!recat(offs, recb, i, out var key, out var postAt, out var np)) continue;
			if (!pat.Match(key, key.Length)) continue;
			pushraw(recb, postAt, np, key, pat.Rank(nchars_of(key)), code, hits, cap, false);
		}
	}

	/// <summary>没有可用锚点的通配查询：全表并行扫键段，按整条模式核对。</summary>
	static void scanwild(WildPat pat, int code, List<DictHit> hits, int cap) {
		var l1 = prel1;
		if (l1 == null || l1.Length == 0) return;
		var recs = new List<Sec>();
		for (var g = 0; g < l1.Length; g++) {
			var part = group(l1, g);
			if (part != null && part.Length > 0) recs.AddRange(part);
		}
		if (recs.Count == 0) return;
		var n = Environment.ProcessorCount;
		if (n > 16) n = 16;
		if (n > recs.Count) n = recs.Count;
		if (n < 2) {
			scanrange(recs, 0, recs.Count, null, pat, code, hits, cap);
			return;
		}
		var bags = new List<DictHit>[n];
		// 每个线程只分 1/n 的条数：全表扫的命中远多于界面要的条数，少建几万个命中对象。
		var per = cap / n + 1;
		try {
			Parallel.For(0, n, t => {
				var mine = new List<DictHit>();
				scanrange(recs, recs.Count * t / n, recs.Count * (t + 1) / n, null, pat, code, mine, per);
				bags[t] = mine;
			});
		}
		catch { }
		for (var t = 0; t < n; t++) {
			var mine = bags[t];
			if (mine != null && mine.Count > 0) hits.AddRange(mine);
		}
	}

	public static DictEntry Get(long id) {
		DictEntry e;
		string jsontext;
		lock (dblock) {
			if (!readyunlocked()) return null;
			if (!readentry(id, out var head, out jsontext, out var code)) return null;
			e = new DictEntry {
				Id = id,
				Dict = code >= 0 && code < DICTNAME.Length ? DICTNAME[code] : "",
				Headword = head,
			};
		}
		parsejson(e, jsontext);
		if (e.Word.Length == 0) e.Word = e.Headword;
		if (e.Pron.Length == 0) e.Pron = e.Reading;
		if (e.Reading.Length == 0) e.Reading = e.Pron;
		return e;
	}

	/// <summary>列表按行取标题和预览。只读一条，和完整词条分开。</summary>
	public static bool HitMeta(long id, out string word, out string kanji, out string pron, out string preview, out bool uk) {
		word = "";
		kanji = "";
		pron = "";
		preview = "";
		uk = false;
		lock (dblock) {
			if (!readyunlocked()) return false;
			if (!readentry(id, out var head, out var jsontext, out _)) return false;
			var row = new DictEntry { Id = id, Headword = head };
			preview = previewmeta(row, jsontext);
			word = row.Word.Length > 0 ? row.Word : head;
			kanji = row.Kanji;
			pron = row.Pron;
			uk = row.Uk;
		}
		return true;
	}

	/// <summary>读一条词条：词典号、词头、正文 json。调用方已持锁。</summary>
	static bool readentry(long id, out string head, out string json, out int code) {
		head = "";
		json = "";
		code = 0;
		if (id < 1 || id > nentries) return false;
		var per = entriesperblock;
		var bi = (int)((id - 1) / per);
		var inner = (int)((id - 1) % per);
		var blob = entryblock(bi);
		if (blob == null) return false;
		return parseentryat(blob, inner, out code, out head, out json);
	}

	/// <summary>按 ids 原顺序批量读词典号、词头和正文。按块排序后读，同一块只解压一次。</summary>
	static void readbulk(long[] ids, out int[] codes, out string[] heads, out string[] jsons) {
		var n = ids.Length;
		codes = new int[n];
		heads = new string[n];
		jsons = new string[n];
		var order = new int[n];
		var keys = new long[n];
		var cnt = 0;
		for (var i = 0; i < n; i++) {
			codes[i] = -1;
			heads[i] = "";
			jsons[i] = "";
			var id = ids[i];
			if (id < 1 || id > nentries) continue;
			var bi = (id - 1) / entriesperblock;
			var inner = (id - 1) % entriesperblock;
			order[cnt] = i;
			keys[cnt] = (bi << 16) | inner;
			cnt++;
		}
		Array.Sort(keys, order, 0, cnt);
		var last = -1;
		byte[] blob = null;
		for (var k = 0; k < cnt; k++) {
			var i = order[k];
			var id = ids[i];
			var bi = (int)((id - 1) / entriesperblock);
			var inner = (int)((id - 1) % entriesperblock);
			if (bi != last) {
				blob = entryblock(bi);
				last = bi;
			}
			if (blob == null) continue;
			if (!parseentryat(blob, inner, out var code, out var head, out var json)) continue;
			codes[i] = code;
			heads[i] = head;
			jsons[i] = json;
		}
	}

	static byte[] entryblock(int bi) {
		if (entoff == null || bi < 0 || bi >= entoff.Length) return null;
		if (entcache.TryGetValue(bi, out var hit)) {
			entorder.Remove(bi);
			entorder.Add(bi);
			return hit;
		}
		var raw = readraw(fs, entoff[bi], entlen[bi]);
		if (raw == null) return null;
		var blob = inflate(raw);
		if (blob == null) return null;
		entcache[bi] = blob;
		entorder.Add(bi);
		while (entorder.Count > ENTRYCACHE) {
			var old = entorder[0];
			entorder.RemoveAt(0);
			entcache.Remove(old);
		}
		return blob;
	}

	/// <summary>块内数到第 inner 条。每条是词典号、校对标记、源 id 和四段字符串。</summary>
	static bool parseentryat(byte[] blob, int inner, out int code, out string head, out string json) {
		code = 0;
		head = "";
		json = "";
		var p = 0;
		var n = blob.Length;
		for (var i = 0; i <= inner; i++) {
			if (p + 10 > n) return false;
			var c = blob[p];
			p += 10;
			string h = null, j = null;
			for (var k = 0; k < 4; k++) {
				if (p + 4 > n) return false;
				var len = (int)u32(blob, p);
				p += 4;
				if (len < 0 || p + len > n) return false;
				if (i == inner && k < 2) {
					var s = Encoding.UTF8.GetString(blob, p, len);
					if (k == 0) h = s;
					else j = s;
				}
				p += len;
			}
			if (i != inner) continue;
			code = c;
			head = h ?? "";
			json = j ?? "";
			return true;
		}
		return false;
	}

	/// <summary>词头、别表记和词性。词典 JSON 的键可能不带引号，用 JSONF 宽松解析。</summary>
	internal static void HeadFields(string head, string json, out string word, out string kanji, out string pos) {
		word = head ?? "";
		kanji = "";
		pos = "";
		if (string.IsNullOrWhiteSpace(json)) return;
		JSONF n;
		try { n = JSONF.Parse(json); }
		catch { return; }
		if (n.Type == JSONF.NodeType.NotExist) return;
		if (iscompact(n)) {
			var w = str(n.get("w"));
			if (w.Length > 0) word = w;
			kanji = str(n.get("k"));
			pos = str(n.get("p"));
			var gs = n.get("g");
			if (gs.IsArray) {
				var sb = new StringBuilder();
				if (pos.Length > 0) sb.Append(pos);
				foreach (var g in gs) {
					if (!g.IsArray || g.Count == 0) continue;
					var p = str(g.get(0));
					if (p.Length == 0) continue;
					if (sb.Length > 0) sb.Append(' ');
					sb.Append(p);
				}
				if (sb.Length > 0) pos = sb.ToString();
			}
			return;
		}
		var lw = str(n.get("word"));
		if (lw.Length > 0) word = lw;
		kanji = str(n.get("kanji"));
		pos = str(n.get("pos"));
	}

	/// <summary>按词条顺序扫某一种词典。code：0 英 / 1 日 / 2 韩 / 3 汉。每块回调一次，不一直占着锁。</summary>
	internal static bool Scan(int code, Action<string, string> take, Action<int, int> progress) {
		if (take == null) return false;
		int blocks;
		lock (dblock) {
			if (!readyunlocked()) return false;
			blocks = entoff == null ? 0 : entoff.Length;
		}
		var batch = new List<(string head, string json)>(64);
		for (var bi = 0; bi < blocks; bi++) {
			batch.Clear();
			lock (dblock) {
				if (!readyunlocked()) return false;
				var blob = entryblock(bi);
				if (blob == null) continue;
				var lim = entriesperblock;
				var last = nentries - bi * entriesperblock;
				if (last < lim) lim = last;
				if (lim < 1) break;
				collect(blob, code, lim, batch);
			}
			foreach (var it in batch) take(it.head, it.json);
			if (progress != null && (bi % 400) == 0) progress(bi, blocks);
		}
		if (progress != null) progress(blocks, blocks);
		return true;
	}

	static void collect(byte[] blob, int want, int limit, List<(string head, string json)> into) {
		var p = 0;
		var n = blob.Length;
		var got = 0;
		while (got < limit && p + 10 <= n) {
			var c = blob[p];
			p += 10;
			string head = null, json = null;
			for (var k = 0; k < 4; k++) {
				if (p + 4 > n) return;
				var len = (int)u32(blob, p);
				p += 4;
				if (len < 0 || p + len > n) return;
				if (c == want && k == 0) head = Encoding.UTF8.GetString(blob, p, len);
				else if (c == want && k == 1) json = Encoding.UTF8.GetString(blob, p, len);
				p += len;
			}
			got++;
			if (c == want && head != null && json != null) into.Add((head, json));
		}
	}

	// ==================== 检索 ====================

	static void prefixkeys(string q, string dict, List<DictHit> hits, int cap) {
		if (prel1 == null || q.Length == 0) return;
		var lo = encodepoints(q, 0, -1);
		var hi = prefixhi(q);
		var code = dictcode(dict);
		walk(prefixl1(), lo, hi, (key, blk, j) => {
			var rank = samebytes(key, lo) ? 0 : 1;
			push(blk, j, key, rank, code, hits, cap, false);
			return hits.Count < cap;
		}, cap);
	}

	static void exactkeys(string q, string dict, List<DictHit> hits, string via, int viarank) {
		if (prel1 == null || q.Length == 0) return;
		var qb = encodepoints(q, 0, -1);
		var tmp = new List<DictHit>();
		var code = dictcode(dict);
		walk(prefixl1(), qb, null, (key, blk, j) => {
			if (!samebytes(key, qb)) return true;
			push(blk, j, key, 0, code, tmp, int.MaxValue, false);
			return true;
		}, int.MaxValue, exactonly: qb);
		tmp.Sort((a, b) => {
			var c = b.IsHead.CompareTo(a.IsHead);
			if (c != 0) return c;
			return a.Id.CompareTo(b.Id);
		});
		var n = tmp.Count < 40 ? tmp.Count : 40;
		for (var k = 0; k < n; k++) {
			var h = tmp[k];
			h.Via = via ?? "";
			h.ViaRank = viarank;
			hits.Add(h);
		}
	}

	static void containskeys(string q, string dict, List<DictHit> hits, int cap) {
		if (prel1 == null || q.Length == 0) return;
		var code = dictcode(dict);
		var nchars = codepoints(q).Count;
		// 三字以上走 gram 倒排；一字、两字按块并行扫键段，结果和原来的顺序扫一致。
		if (nchars >= 3 && nchars >= gramchars) {
			suffixkeys(q, code, hits, cap);
			infixkeys(q, code, hits, cap);
			return;
		}
		scancontains(q, code, hits, cap);
	}

	/// <summary>
	/// 单字、两字查询的包含检索：按块并行解压键段，逐键在缓冲里找子串，不逐条建 KeyBlock、不分配键数组。
	/// 顺序走一遍约半秒，分给几个线程后冷缓存也能压到 100 毫秒上下。
	/// </summary>
	static void scancontains(string q, int code, List<DictHit> hits, int cap) {
		var l1 = prel1;
		if (l1 == null || l1.Length == 0) return;
		var qb = encodepoints(q, 0, -1);
		var recs = new List<Sec>();
		for (var g = 0; g < l1.Length; g++) {
			var part = group(l1, g);
			if (part != null && part.Length > 0) recs.AddRange(part);
		}
		if (recs.Count == 0) return;
		var n = Environment.ProcessorCount;
		if (n > 16) n = 16;
		if (n > recs.Count) n = recs.Count;
		if (n < 2) {
			scanrange(recs, 0, recs.Count, qb, null, code, hits, cap);
			return;
		}
		var bags = new List<DictHit>[n];
		try {
			Parallel.For(0, n, t => {
				var mine = new List<DictHit>();
				var from = recs.Count * t / n;
				var to = recs.Count * (t + 1) / n;
				scanrange(recs, from, to, qb, null, code, mine, cap);
				bags[t] = mine;
			});
		}
		catch { }
		for (var t = 0; t < n; t++) {
			var mine = bags[t];
			if (mine != null && mine.Count > 0) hits.AddRange(mine);
		}
	}

	static void scanrange(List<Sec> recs, int from, int to, byte[] qb, WildPat pat, int code, List<DictHit> hits, int cap) {
		FileStream f = null;
		try {
			f = new FileStream(dbpath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			for (var i = from; i < to; i++) {
				if (hits.Count >= cap) return;
				var raw = readraw(f, recs[i].Off, recs[i].Len);
				if (raw == null) continue;
				scanblock(raw, qb, pat, code, hits, cap);
			}
		}
		catch { }
		finally {
			if (f != null) f.Dispose();
		}
	}

	/// <summary>扫一个键块：键是前缀压缩的，直接在重建缓冲里找，命中才复制键、取倒排。</summary>
	static void scanblock(byte[] raw, byte[] qb, WildPat pat, int code, List<DictHit> hits, int cap) {
		if (raw == null || raw.Length < 2) return;
		var n = u16(raw, 0);
		var p = 2;
		var kbuf = new byte[128];
		var klen = 0;
		for (var i = 0; i < n; i++) {
			if (p + 4 > raw.Length) return;
			var shared = u16(raw, p);
			var nrest = u16(raw, p + 2);
			p += 4;
			if (p + nrest + 6 > raw.Length) return;
			klen = shared;
			if (klen + nrest > kbuf.Length)
				Array.Resize(ref kbuf, Math.Max(kbuf.Length * 2, klen + nrest));
			Buffer.BlockCopy(raw, p, kbuf, klen, nrest);
			klen += nrest;
			p += nrest;
			var np = u16(raw, p + 4);
			var postAt = p + 6;
			p += 6;
			if (p + np * 5 > raw.Length) return;
			p += np * 5;
			if (hits.Count >= cap) return;
			if (pat != null) {
				if (pat.Must != null && indexof(kbuf, 0, klen, pat.Must) < 0) continue;
				if (!pat.Match(kbuf, klen)) continue;
			}
			else {
				if (klen < qb.Length) continue;
				if (startswith(kbuf, klen, qb)) continue;
				if (indexof(kbuf, 0, klen, qb) < 0) continue;
			}
			var key = new byte[klen];
			Buffer.BlockCopy(kbuf, 0, key, 0, klen);
			var rank = pat != null ? pat.Rank(nchars_of(key)) : (endswith(kbuf, klen, qb) ? 2 : 3);
			pushraw(raw, postAt, np, key, rank, code, hits, cap, false);
		}
	}

	static void stemkeys(string q, string dict, List<DictHit> hits) {
		var d = normdict(dict);
		if (d.Length == 0) d = JpStem.HasJapanese(q) && !KoStem.HasHangul(q) ? "ja" : "ko";
		var cands = d == "ja" ? JpStem.Candidates(q) : KoStem.Candidates(q);
		var vmax = d == "ja" ? 6 : 8;
		var byId = new Dictionary<long, DictHit>();
		foreach (var h in hits) byId[h.Id] = h;
		var vi = 0;
		foreach (var cand in cands) {
			if (cand == q) continue;
			var extra = new List<DictHit>();
			exactkeys(cand, d, extra, q, vi);
			if (extra.Count == 0 && codepoints(cand).Count >= 2)
				prefixkeys(cand, d, extra, FETCHCAP);
			var vrank = d == "ja" ? -vi : vi;
			foreach (var h in extra) {
				if (byId.TryGetValue(h.Id, out var old)) {
					if (h.Rank < old.Rank) { old.Rank = h.Rank; old.Via = q; old.ViaRank = vrank; }
					continue;
				}
				byId[h.Id] = h;
				if (h.Via.Length == 0) h.Via = q;
				if (h.ViaRank < 0) h.ViaRank = vrank;
				hits.Add(h);
			}
			vi++;
			if (vi >= vmax) break;
		}
	}

	static void suffixkeys(string q, int code, List<DictHit> hits, int cap) {
		if (sufl1 == null) return;
		var rq = revcodepoints(q);
		var qb = encodepoints(q, 0, -1);
		var lo = encodepoints(rq, 0, -1);
		var hi = prefixhi(rq);
		walk(sufl1, lo, hi, (key, blk, j) => {
			var orig = revbytes(key);
			if (startswith(orig, qb)) return true;
			push(blk, j, orig, 2, code, hits, cap, false);
			return hits.Count < cap;
		}, cap);
	}

	static void infixkeys(string q, int code, List<DictHit> hits, int cap) {
		if (graml1 == null || gramchars < 1) return;
		var cps = codepoints(q);
		if (cps.Count < 3 || cps.Count < gramchars) return;
		var grams = new List<byte[]>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		for (var s = 0; s + gramchars <= cps.Count; s++) {
			var g = encodepoints(cps, s, gramchars);
			if (!seen.Add(Convert.ToBase64String(g))) continue;
			grams.Add(g);
		}
		if (grams.Count == 0) return;
		var loaded = new List<Sec>();
		var ids = new List<int[]>();
		foreach (var g in grams) {
			var rec = findgram(g);
			if (rec == null) return;
			var idlist = readids(rec);
			if (idlist.Length == 0) return;
			loaded.Add(rec);
			ids.Add(idlist);
		}
		var order = new int[loaded.Count];
		for (var i = 0; i < order.Length; i++) order[i] = i;
		Array.Sort(order, (a, b) => ids[a].Length.CompareTo(ids[b].Length));
		HashSet<int> other = null;
		for (var k = 1; k < order.Length; k++) {
			var cur = new HashSet<int>(ids[order[k]]);
			if (other == null) other = cur;
			else other.IntersectWith(cur);
			if (other.Count == 0) return;
		}
		var best = order[0];
		var offs = readrecs(loaded[best], out var recb);
		if (offs == null) return;
		var qb = encodepoints(q, 0, -1);
		var bestids = ids[best];
		for (var i = 0; i < bestids.Length; i++) {
			if (hits.Count >= cap) break;
			var lex = bestids[i];
			if (other != null && !other.Contains(lex)) continue;
			if (!recat(offs, recb, i, out var key, out var postAt, out var np)) continue;
			if (indexof(key, qb) < 0) continue;
			if (startswith(key, qb) || endswith(key, qb)) continue;
			pushraw(recb, postAt, np, key, 3, code, hits, cap, true);
		}
	}

	static Sec findgram(byte[] g) {
		return findexact(graml1, g);
	}

	static Sec findexact(Sec[] l1, byte[] key) {
		var g = lowerrec(l1, key);
		if (g < 0) return null;
		var recs = group(l1, g);
		var lo = 0;
		var hi = recs.Length;
		while (lo < hi) {
			var mid = lo + ((hi - lo) >> 1);
			if (cmpbytes(recs[mid].Key, key) < 0) lo = mid + 1;
			else hi = mid;
		}
		if (lo >= recs.Length || !samebytes(recs[lo].Key, key)) return null;
		return recs[lo];
	}

	static int[] readids(Sec rec) {
		if (rec.IdLen < 4) return Array.Empty<int>();
		var raw = readraw(fs, rec.IdOff, rec.IdLen);
		if (raw == null) return Array.Empty<int>();
		var n = rec.IdLen >> 2;
		var ids = new int[n];
		for (var i = 0; i < n; i++) ids[i] = (int)u32(raw, i * 4);
		return ids;
	}

	/// <summary>取 gram 记录块：按块 zlib 解压后裁出本体，再返回偏移表。</summary>
	static int[] readrecs(Sec rec, out byte[] body) {
		body = null;
		if (rec.RecLen <= 0) return null;
		if (!gramcache.TryGetValue(rec.RecOff, out var raw)) {
			var comp = readraw(fs, rec.RecOff, rec.RecLen);
			if (comp == null) return null;
			raw = inflate(comp);
			if (raw == null) return null;
			gramcache[rec.RecOff] = raw;
			gramorder.Add(rec.RecOff);
			grambytes += raw.Length;
			while (grambytes > GRAMCACHE * 2 && gramorder.Count > 1) {
				var old = gramorder[0];
				gramorder.RemoveAt(0);
				if (gramcache.TryGetValue(old, out var gone)) grambytes -= gone.Length;
				gramcache.Remove(old);
			}
		}
		else {
			gramorder.Remove(rec.RecOff);
			gramorder.Add(rec.RecOff);
		}
		if (rec.Inner < 0 || rec.Inner + rec.BodyLen > raw.Length) return null;
		body = raw;
		var n = (int)u32(raw, rec.Inner);
		if (n < 1 || rec.Inner + 4 + n * 4 > raw.Length) return null;
		var baseoff = rec.Inner + 4 + n * 4;
		var offs = new int[n];
		for (var i = 0; i < n; i++) offs[i] = baseoff + (int)u32(raw, rec.Inner + 4 + i * 4);
		return offs;
	}

	/// <summary>按倒排次序取第 lex 条记录：键长、键、倒排条数。</summary>
	static bool recat(int[] offs, byte[] body, int lex, out byte[] key, out int postAt, out int np) {
		key = null;
		postAt = 0;
		np = 0;
		if (lex < 0 || lex >= offs.Length) return false;
		var p = offs[lex];
		if (p + 2 > body.Length) return false;
		var klen = u16(body, p);
		p += 2;
		if (p + klen + 2 > body.Length) return false;
		key = new byte[klen];
		Buffer.BlockCopy(body, p, key, 0, klen);
		p += klen;
		np = u16(body, p);
		postAt = p + 2;
		if (postAt + np * 5 > body.Length) return false;
		return true;
	}

	// ==================== 目录与键块 ====================

	static Sec[] prefixl1() => prel1;

	static Sec[] group(Sec[] l1, int gi) {
		if (l1 == null || gi < 0 || gi >= l1.Length) return Array.Empty<Sec>();
		var key = l1[gi].Off;
		if (dircache.TryGetValue(key, out var hit)) {
			dirorder.Remove(key);
			dirorder.Add(key);
			return hit;
		}
		var raw = readraw(fs, l1[gi].Off, l1[gi].Len);
		if (raw == null) return Array.Empty<Sec>();
		var p = 0;
		if (raw.Length < 2) return Array.Empty<Sec>();
		var n = u16(raw, p);
		p += 2;
		var list = new Sec[n];
		for (var i = 0; i < n; i++) {
			if (p + 2 > raw.Length) return Array.Empty<Sec>();
			var klen = u16(raw, p);
			p += 2;
			if (p + klen + 24 > raw.Length) return Array.Empty<Sec>();
			var k = new byte[klen];
			Buffer.BlockCopy(raw, p, k, 0, klen);
			p += klen;
			// 六个 u32：键段是 块偏移 / 块长 / lex / 0 / 0 / 0，gram 段是 倒排区 / 记录块 / 块内偏移。
			var f0 = u32(raw, p);
			var f1 = u32(raw, p + 4);
			var f2 = u32(raw, p + 8);
			var f3 = u32(raw, p + 12);
			var f4 = u32(raw, p + 16);
			var f5 = u32(raw, p + 20);
			list[i] = new Sec {
				Key = k,
				Off = f0,
				Len = (int)f1,
				IdOff = f0,
				IdLen = (int)f1,
				RecOff = f2,
				RecLen = (int)f3,
				Inner = (int)f4,
				BodyLen = (int)f5,
			};
			p += 24;
		}
		dircache[key] = list;
		dirorder.Add(key);
		while (dirorder.Count > DIRCACHE) {
			var old = dirorder[0];
			dirorder.RemoveAt(0);
			dircache.Remove(old);
		}
		return list;
	}

	/// <summary>组内第一个首键不大于 key 的组；没有则 -1。</summary>
	static int lowerrec(Sec[] l1, byte[] key) {
		if (l1 == null || l1.Length == 0) return -1;
		var lo = 0;
		var hi = l1.Length;
		while (lo < hi) {
			var mid = lo + ((hi - lo) >> 1);
			if (cmpbytes(l1[mid].Key, key) <= 0) lo = mid + 1;
			else hi = mid;
		}
		return lo == 0 ? -1 : lo - 1;
	}

	static KeyBlock keyblock(Sec rec) {
		if (keycache.TryGetValue(rec.Off, out var hit)) {
			keyorder.Remove(rec.Off);
			keyorder.Add(rec.Off);
			return hit;
		}
		var raw = readraw(fs, rec.Off, rec.Len);
		if (raw == null) return null;
		if (raw.Length < 2) return null;
		var n = u16(raw, 0);
		var blk = new KeyBlock {
			Raw = raw,
			Count = n,
			KeyAt = new int[n],
			KeyLen = new int[n],
			Lex = new int[n],
			PostAt = new int[n],
			NPost = new int[n],
		};
		var p = 2;
		var keybuf = new List<byte>(256);
		for (var i = 0; i < n; i++) {
			if (p + 4 > raw.Length) return null;
			var shared = u16(raw, p);
			var nrest = u16(raw, p + 2);
			p += 4;
			if (p + nrest + 6 > raw.Length) return null;
			keybuf.RemoveRange(shared, keybuf.Count - shared);
			for (var k = 0; k < nrest; k++) keybuf.Add(raw[p + k]);
			p += nrest;
			blk.Lex[i] = (int)u32(raw, p);
			var np = u16(raw, p + 4);
			p += 6;
			blk.KeyAt[i] = -1;
			blk.KeyLen[i] = keybuf.Count;
			blk.PostAt[i] = p;
			blk.NPost[i] = np;
			// 键按需从块里重建，这里先存位置：整块键保存在 raw 之外，逐条存一份太占内存
			blk.KeyAt[i] = storekey(blk, i, keybuf);
			if (p + np * 5 > raw.Length) return null;
			p += np * 5;
		}
		keycache[rec.Off] = blk;
		keyorder.Add(rec.Off);
		while (keyorder.Count > KEYCACHE) {
			var old = keyorder[0];
			keyorder.RemoveAt(0);
			keycache.Remove(old);
		}
		return blk;
	}

	/// <summary>键放在块外的键表里，检索时直接按索引取。</summary>
	static int storekey(KeyBlock blk, int i, List<byte> keybuf) {
		var all = blk.keystore ?? (blk.keystore = new List<byte>(4096));
		var at = all.Count;
		all.AddRange(keybuf);
		return at;
	}

	static byte[] keyof(KeyBlock blk, int i) {
		var at = blk.KeyAt[i];
		var len = blk.KeyLen[i];
		var key = new byte[len];
		if (blk.keystore == null || at < 0) return key;
		blk.keystore.CopyTo(at, key, 0, len);
		return key;
	}

	/// <summary>
	/// 按字节序走一段检索词：lo 为空表示从头；hi 为空表示走到末尾。
	/// callback 返回 false 时停止。exactonly 非空时只走到这个键为止。
	/// </summary>
	static void walk(Sec[] l1, byte[] lo, byte[] hi, Func<byte[], KeyBlock, int, bool> fn, int cap,
		byte[] exactonly = null) {
		if (l1 == null || l1.Length == 0 || fs == null) return;
		var start = lo == null ? 0 : Math.Max(0, lowerrec(l1, lo));
		for (var g = start; g < l1.Length; g++) {
			var recs = group(l1, g);
			for (var r = 0; r < recs.Length; r++) {
				var rec = recs[r];
				if (hi != null && cmpbytes(rec.Key, hi) >= 0) return;
				var blk = keyblock(rec);
				if (blk == null) return;
				for (var i = 0; i < blk.Count; i++) {
					var key = keyof(blk, i);
					if (lo != null && cmpbytes(key, lo) < 0) continue;
					if (hi != null && cmpbytes(key, hi) >= 0) return;
					if (exactonly != null && cmpbytes(key, exactonly) > 0) return;
					if (!fn(key, blk, i)) return;
				}
			}
		}
	}

	static void push(KeyBlock blk, int i, byte[] key, int rank, int code, List<DictHit> hits, int cap, bool qualify) {
		pushraw(blk.Raw, blk.PostAt[i], blk.NPost[i], key, rank, code, hits, cap, qualify);
	}

	static void pushraw(byte[] raw, int postAt, int np, byte[] key, int rank, int code,
		List<DictHit> hits, int cap, bool qualify) {
		var han = -1;
		var p = postAt;
		for (var j = 0; j < np; j++) {
			if (hits.Count >= cap) return;
			var e = (int)u32(raw, p);
			var m = raw[p + 4];
			p += 5;
			var d = m & 3;
			if (code >= 0 && d != code) continue;
			if (qualify) {
				var head = (m & 4) != 0;
				if (!head) {
					if (d != 1) continue;
					if (han < 0) han = hanonly(key) ? 1 : 0;
					if (han == 0) continue;
				}
			}
			if (d >= DICTNAME.Length) continue;
			hits.Add(new DictHit {
				Id = (uint)e,
				Dict = DICTNAME[d],
				Matched = Encoding.UTF8.GetString(key),
				Rank = rank,
				IsHead = (m & 4) != 0,
			});
		}
	}

	// ==================== 字节工具 ====================

	static byte[] readraw(FileStream f, long off, int len) {
		if (f == null || off < 0 || len < 0) return null;
		if (off + len > f.Length) return null;
		var buf = new byte[len];
		f.Seek(off, SeekOrigin.Begin);
		var got = 0;
		while (got < len) {
			var n = f.Read(buf, got, len - got);
			if (n <= 0) return null;
			got += n;
		}
		return buf;
	}

	/// <summary>zlib 流：跳过两字节头，正文交给 deflate 解压。</summary>
	static byte[] inflate(byte[] raw) {
		if (raw == null || raw.Length < 3) return null;
		try {
			using var inp = new MemoryStream(raw, 2, raw.Length - 2, false);
			using var def = new DeflateStream(inp, CompressionMode.Decompress);
			using var outm = new MemoryStream();
			def.CopyTo(outm);
			return outm.ToArray();
		}
		catch { return null; }
	}

	static int u16(byte[] b, int i) => b[i] | (b[i + 1] << 8);

	static long u32(byte[] b, int i) => (uint)(b[i] | (b[i + 1] << 8) | (b[i + 2] << 16) | (b[i + 3] << 24));

	static long u64(byte[] b, int i) => u32(b, i) | (u32(b, i + 4) << 32);

	static int cmpbytes(byte[] a, byte[] b) {
		var n = Math.Min(a.Length, b.Length);
		for (var i = 0; i < n; i++) {
			if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
		}
		return a.Length.CompareTo(b.Length);
	}

	static bool samebytes(byte[] a, byte[] b) => a != null && b != null && a.Length == b.Length && cmpbytes(a, b) == 0;

	static bool startswith(byte[] s, byte[] pre) {
		if (pre.Length == 0) return true;
		if (s.Length < pre.Length) return false;
		for (var i = 0; i < pre.Length; i++)
			if (s[i] != pre[i]) return false;
		return true;
	}

	static bool startswith(byte[] s, int len, byte[] pre) {
		if (pre.Length == 0) return true;
		if (len < pre.Length) return false;
		for (var i = 0; i < pre.Length; i++)
			if (s[i] != pre[i]) return false;
		return true;
	}

	static bool endswith(byte[] s, int len, byte[] suf) {
		if (suf.Length == 0) return true;
		if (len < suf.Length) return false;
		var off = len - suf.Length;
		for (var i = 0; i < suf.Length; i++)
			if (s[off + i] != suf[i]) return false;
		return true;
	}

	static bool endswith(byte[] s, byte[] suf) {
		if (suf.Length == 0) return true;
		if (s.Length < suf.Length) return false;
		var off = s.Length - suf.Length;
		for (var i = 0; i < suf.Length; i++)
			if (s[off + i] != suf[i]) return false;
		return true;
	}

	static int indexof(byte[] s, byte[] q) => indexof(s, 0, s.Length, q);

	static int indexof(byte[] s, int start, int end, byte[] q) {
		if (q.Length == 0) return start;
		var last = end - q.Length;
		for (var i = start; i <= last; i++) {
			if (s[i] != q[0]) continue;
			var ok = true;
			for (var j = 1; j < q.Length; j++) {
				if (s[i + j] == q[j]) continue;
				ok = false;
				break;
			}
			if (ok) return i;
		}
		return -1;
	}

	static int nchars_of(byte[] b) {
		var n = 0;
		foreach (var x in b)
			if ((x & 0xC0) != 0x80) n++;
		return n;
	}

	static List<int> codepoints(string s) {
		var list = new List<int>(s.Length);
		var i = 0;
		while (i < s.Length) {
			var c = s[i++];
			if (c >= '\uD800' && c <= '\uDBFF' && i < s.Length) {
				var d = s[i];
				if (d >= '\uDC00' && d <= '\uDFFF') {
					i++;
					list.Add(0x10000 + ((c - 0xD800) << 10) + (d - 0xDC00));
					continue;
				}
			}
			list.Add(c);
		}
		return list;
	}

	/// <summary>取码位并编码成 UTF-8；n 小于 0 表示到末尾。</summary>
	static byte[] encodepoints(string s, int start, int n) => encodepoints(codepoints(s), start, n < 0 ? int.MaxValue : n);

	static byte[] encodepoints(List<int> cps, int start, int n) {
		var sb = new StringBuilder(cps.Count);
		var end = Math.Min(cps.Count, start + n);
		for (var i = start; i < end; i++) sb.Append(char.ConvertFromUtf32(cps[i]));
		return Encoding.UTF8.GetBytes(sb.ToString());
	}

	static string revcodepoints(string s) {
		var cps = codepoints(s);
		cps.Reverse();
		var sb = new StringBuilder(cps.Count);
		foreach (var cp in cps) sb.Append(char.ConvertFromUtf32(cp));
		return sb.ToString();
	}

	/// <summary>反转后的 UTF-8 键还原成原词。</summary>
	static byte[] revbytes(byte[] rev) {
		var cps = new List<int>();
		var i = 0;
		while (i < rev.Length) {
			var c = rev[i];
			int len;
			if (c < 0x80) len = 1;
			else if (c < 0xE0) len = 2;
			else if (c < 0xF0) len = 3;
			else len = 4;
			if (i + len > rev.Length) break;
			var cp = 0;
			if (len == 1) cp = c;
			else if (len == 2) cp = ((c & 0x1F) << 6) | (rev[i + 1] & 0x3F);
			else if (len == 3) cp = ((c & 0x0F) << 12) | ((rev[i + 1] & 0x3F) << 6) | (rev[i + 2] & 0x3F);
			else cp = ((c & 0x07) << 18) | ((rev[i + 1] & 0x3F) << 12) | ((rev[i + 2] & 0x3F) << 6) | (rev[i + 3] & 0x3F);
			cps.Add(cp);
			i += len;
		}
		cps.Reverse();
		var sb = new StringBuilder(cps.Count);
		foreach (var cp in cps) {
			if (cp < 0 || cp > 0x10FFFF) continue;
			sb.Append(char.ConvertFromUtf32(cp));
		}
		return Encoding.UTF8.GetBytes(sb.ToString());
	}

	/// <summary>前缀段的上界：末位码位加一，跳过代理区。</summary>
	static byte[] prefixhi(string q) {
		var cps = codepoints(q);
		while (cps.Count > 0 && cps[cps.Count - 1] == 0x10FFFF) cps.RemoveAt(cps.Count - 1);
		if (cps.Count == 0) return null;
		var n = cps[cps.Count - 1] + 1;
		cps.RemoveAt(cps.Count - 1);
		if (n > 0x10FFFF) return null;
		if (n >= 0xD800 && n < 0xE000) n = 0xE000;
		cps.Add(n);
		return encodepoints(cps, 0, cps.Count);
	}

	static bool hanonly(byte[] key) {
		var i = 0;
		while (i < key.Length) {
			var c = key[i];
			int cp, len;
			if (c < 0x80) { cp = c; len = 1; }
			else if (c < 0xE0 && i + 1 < key.Length) { cp = ((c & 0x1F) << 6) | (key[i + 1] & 0x3F); len = 2; }
			else if (c < 0xF0 && i + 2 < key.Length) {
				cp = ((c & 0x0F) << 12) | ((key[i + 1] & 0x3F) << 6) | (key[i + 2] & 0x3F);
				len = 3;
			}
			else if (i + 3 < key.Length) {
				cp = ((c & 0x07) << 18) | ((key[i + 1] & 0x3F) << 12)
					| ((key[i + 2] & 0x3F) << 6) | (key[i + 3] & 0x3F);
				len = 4;
			}
			else return false;
			i += len;
			if (cp == 0x3007) continue;
			if (cp >= 0x3400 && cp <= 0x4DBF) continue;
			if (cp >= 0x4E00 && cp <= 0x9FFF) continue;
			if (cp >= 0xF900 && cp <= 0xFAFF) continue;
			return false;
		}
		return true;
	}

	// ==================== 结果整理 ====================

	static void fillmeta(List<DictHit> hits) {
		if (hits.Count == 0 || fs == null) return;
		var ids = new long[hits.Count];
		for (var i = 0; i < hits.Count; i++) ids[i] = hits[i].Id;
		readbulk(ids, out var codes, out var heads, out var jsons);
		for (var i = 0; i < hits.Count; i++) {
			if (codes[i] < 0) continue;
			var h = hits[i];
			var row = new DictEntry { Id = h.Id, Headword = heads[i] };
			var preview = previewmeta(row, jsons[i]);
			h.Headword = row.Word.Length > 0 ? row.Word : row.Headword;
			h.Kanji = h.Dict == "ja" ? row.Kanji : "";
			h.Reading = row.Pron;
			h.Pos = row.Pos;
			h.Preview = preview;
			h.Uk = row.Uk;
		}
	}

	/// <summary>日语词头发音。主表记已是假名就读主表记，否则读第一条没有汉字的平假名或片假名。</summary>
	internal static string JaSpeak(string word, string forms, string pron) {
		var w = (word ?? "").Trim();
		if (kanaonly(w)) return w;
		var kana = firstkana(pron);
		if (kana.Length == 0) kana = firstkana(forms);
		if (kana.Length > 0) return kana;
		return w;
	}

	static string firstkana(string forms) {
		if (string.IsNullOrEmpty(forms)) return "";
		foreach (var raw in forms.Split(',', '，')) {
			var s = cleanform(raw);
			if (!kanaonly(s)) continue;
			return s;
		}
		return "";
	}

	static string cleanform(string raw) {
		var s = (raw ?? "").Trim();
		if (s.Length == 0 || obsoleteform(s)) return "";
		var i = s.IndexOf('\'');
		if (i >= 0) s = s.Substring(0, i).Trim();
		return s;
	}

	static bool kanaonly(string s) {
		if (string.IsNullOrEmpty(s) || haskanji(s)) return false;
		return haskana(s);
	}

	static bool haskana(string s) {
		foreach (var c in s) {
			if (c >= '\u3040' && c <= '\u309F') return true;
			if (c >= '\u30A0' && c <= '\u30FF') return true;
			if (c >= '\uFF66' && c <= '\uFF9D') return true;
		}
		return false;
	}

	static bool haskanji(string s) {
		for (var i = 0; i < s.Length; i++) {
			var c = s[i];
			if (c >= '\u4E00' && c <= '\u9FFF') return true;
			if (c >= '\u3400' && c <= '\u4DBF') return true;
			if (c >= '\uF900' && c <= '\uFAFF') return true;
			if (!char.IsHighSurrogate(c) || i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1])) continue;
			var cp = char.ConvertToUtf32(s, i);
			if (cp >= 0x20000 && cp <= 0x3FFFF) return true;
			i++;
		}
		return false;
	}

	/// <summary>日语列表标题：主表记加别表记，逗号分隔。丢掉 out-dated / obsolete 的写法，其它括注去掉只留表记。</summary>
	internal static string JaForms(string word, string kanji, bool uk) {
		return string.Join(", ", JaOrder(word, kanji, uk));
	}

	/// <summary>日语表记顺序：主表记在前，后面接其它写法；通常只写假名的词条把假名提到最前。</summary>
	internal static List<string> JaOrder(string word, string kanji, bool uk) {
		var forms = new List<string>();
		if (!string.IsNullOrEmpty(kanji)) {
			foreach (var raw in kanji.Split(',', '，'))
				pushform(forms, raw);
		}
		var parts = new List<string>();
		if (uk) {
			foreach (var f in forms)
				if (kanaonly(f)) pushform(parts, f);
			pushform(parts, word);
			foreach (var f in forms)
				if (!kanaonly(f)) pushform(parts, f);
		}
		else {
			pushform(parts, word);
			foreach (var f in forms) pushform(parts, f);
		}
		return parts;
	}

	/// <summary>usage 里带 word usually written using kana alone 就是 JMdict 的 uk。</summary>
	static bool isuk(JSONF n) {
		if (!n.IsArray) return false;
		foreach (var v in n)
			if (str(v).IndexOf("usually written using kana alone", StringComparison.OrdinalIgnoreCase) >= 0) return true;
		return false;
	}

	static void pushform(List<string> parts, string raw) {
		var s = (raw ?? "").Trim();
		if (s.Length == 0 || obsoleteform(s)) return;
		var i = s.IndexOf('\'');
		if (i >= 0) s = s.Substring(0, i).Trim();
		if (s.Length == 0) return;
		foreach (var p in parts)
			if (p == s) return;
		parts.Add(s);
	}

	static bool obsoleteform(string s) {
		var i = s.IndexOf('\'');
		if (i < 0) return false;
		var note = s.Substring(i);
		return note.IndexOf("out-dated", StringComparison.OrdinalIgnoreCase) >= 0
			|| note.IndexOf("outdated", StringComparison.OrdinalIgnoreCase) >= 0
			|| note.IndexOf("obsolete", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	/// <summary>列表回填只取词头、读音、词性和一行预览，不建完整词条。</summary>
	static string previewmeta(DictEntry e, string jsontext) {
		if (string.IsNullOrWhiteSpace(jsontext)) return "";
		JSONF n;
		try { n = JSONF.Parse(jsontext); }
		catch { return ""; }
		if (n.Type == JSONF.NodeType.NotExist) return "";
		var sb = new StringBuilder();
		if (iscompact(n)) {
			e.Word = str(n.get("w"));
			e.Pron = str(n.get("o"));
			e.Kanji = str(n.get("k"));
			e.Pos = str(n.get("p"));
			e.Extra = str(n.get("x"));
			if (e.Extra.Length == 0) e.Extra = str(n.get("r"));
			e.Uk = isuk(n.get("u"));
			var ns = n.get("n");
			if (ns.IsArray)
				foreach (var sn in ns) previewsense(sn, sb);
			var gs = n.get("g");
			if (gs.IsArray)
				foreach (var g in gs) {
					if (e.Pos.Length == 0 && g.IsArray && g.Count > 0) e.Pos = str(g.get(0));
					previewgroup(g, sb);
				}
			var ids = n.get("i");
			if (ids.IsArray)
				foreach (var id in ids) previewidiom(id, sb);
		}
		else {
			e.Word = str(n.get("word"));
			e.Kanji = str(n.get("kanji"));
			e.Pron = str(n.get("pron"));
			e.Pos = str(n.get("pos"));
			e.Extra = str(n.get("extra"));
			e.Uk = isuk(n.get("usage"));
			var senses = n.get("senses");
			if (senses.IsArray)
				foreach (var sn in senses) previewsense(sn, sb);
			var pgs = n.get("posGroups");
			if (pgs.IsArray)
				foreach (var g in pgs) {
					if (!g.IsObject) continue;
					if (e.Pos.Length == 0) e.Pos = str(g.get("pos"));
					previewblock(g.get("blocks"), sb);
				}
			var ids = n.get("idioms");
			if (ids.IsArray)
				foreach (var id in ids) previewidiom(id, sb);
		}
		return sb.Length > 0 ? trunc(sb.ToString(), PREVIEW_CAP) : trunc(e.Extra, 80);
	}

	static void previewsense(JSONF n, StringBuilder sb) {
		if (n.IsNull || sb.Length >= PREVIEW_CAP) return;
		var g = glossnode(n);
		if (g.Length == 0) return;
		if (sb.Length > 0) sb.Append("; ");
		sb.Append(g);
	}

	static string glossnode(JSONF n) {
		if (n.IsValue) return str(n);
		if (n.IsObject) {
			return pickgloss(eqtext(n.get("zh")), eqtext(n.get("en")), str(n.get("ko")), eqtext(n.get("ja")));
		}
		if (n.IsArray) {
			return pickgloss(str(n.get(0)), str(n.get(1)), str(n.get(4)), str(n.get(5)));
		}
		return "";
	}

	static string pickgloss(string zh, string en, string ko, string ja) {
		if (Loc.IsEn && en.Length > 0) return en;
		if (zh.Length > 0) return zh;
		if (en.Length > 0) return en;
		if (ko.Length > 0) return ko;
		return ja;
	}

	static void previewgroup(JSONF n, StringBuilder sb) {
		if (!n.IsArray) return;
		if (n.Count >= 3 && n.get(1).IsValue && n.get(2).IsArray) previewblock(n.get(2), sb);
		else if (n.Count >= 2 && n.get(1).IsArray) previewblock(n.get(1), sb);
	}

	static void previewblock(JSONF n, StringBuilder sb) {
		if (n.IsNull || sb.Length >= PREVIEW_CAP) return;
		if (issenseshape(n)) {
			previewsense(n, sb);
			return;
		}
		if (n.IsArray) {
			foreach (var x in n) previewblock(x, sb);
			return;
		}
		if (n.IsObject) {
			previewblock(n.get("main"), sb);
			previewblock(n.get("subs"), sb);
		}
	}

	static void previewidiom(JSONF n, StringBuilder sb) {
		JSONF blocks = default;
		if (n.IsObject) blocks = n.get("blocks");
		else if (n.IsArray && n.Count > 1) blocks = n.get(1);
		previewblock(blocks, sb);
	}

	static string trunc(string s, int n) {
		if (string.IsNullOrEmpty(s) || s.Length <= n) return s ?? "";
		return s.Substring(0, n);
	}

	/// <summary>中缀按 gram 查，代价很小；只要前缀没占满条数就查，别因为查询偏长漏掉前缀之外的词（如 dict）。</summary>
	static bool shouldruncontains(int prefixUnique, int limit) {
		return prefixUnique < limit;
	}

	static bool wantstem(string q, string dict, int n) {
		var ja = dict.Length == 0 ? JpStem.HasJapanese(q) && !KoStem.HasHangul(q) : dict == "ja";
		if (n >= 4 && !(ja && JpStem.LooksInflected(q))) return false;
		if (dict.Length > 0 && dict != "ko" && dict != "ja") return false;
		if (dict == "ko") return KoStem.HasHangul(q);
		if (dict == "ja") return JpStem.HasJapanese(q);
		return KoStem.HasHangul(q) || JpStem.HasJapanese(q);
	}

	static int uniquecount(List<DictHit> hits) {
		var s = new HashSet<long>();
		foreach (var h in hits) s.Add(h.Id);
		return s.Count;
	}

	static void sort(List<DictHit> hits) {
		hits.Sort((a, b) => {
			var r = a.Rank.CompareTo(b.Rank);
			if (r != 0) return r;
			r = a.ViaRank.CompareTo(b.ViaRank);
			if (r != 0) return r;
			r = b.IsHead.CompareTo(a.IsHead);
			if (r != 0) return r;
			r = dictrank(a.Dict).CompareTo(dictrank(b.Dict));
			if (r != 0) return r;
			r = countchars(a.Matched).CompareTo(countchars(b.Matched));
			if (r != 0) return r;
			r = string.CompareOrdinal(a.Matched, b.Matched);
			if (r != 0) return r;
			return a.Id.CompareTo(b.Id);
		});
	}

	static int dictrank(string d) {
		if (d == "zh") return 0;
		if (d == "en") return 1;
		if (d == "ja") return 2;
		if (d == "ko") return 3;
		return 9;
	}

	static int dictcode(string dict) {
		if (dict == "en") return 0;
		if (dict == "ja") return 1;
		if (dict == "ko") return 2;
		if (dict == "zh") return 3;
		return -1;
	}

	static string normdict(string dict) {
		var d = (dict ?? "").Trim().ToLowerInvariant();
		if (d == "zh" || d == "en" || d == "ja" || d == "ko") return d;
		return "";
	}

	static string normalize(string s) {
		var t = s.Trim().Trim('\u3000');
		var sb = new StringBuilder(t.Length);
		foreach (var c in t) {
			if (c >= '\uFF10' && c <= '\uFF19') sb.Append((char)(c - 0xFF10 + '0'));
			else if (c >= '\uFF21' && c <= '\uFF3A') sb.Append((char)(c - 0xFF21 + 'A'));
			else if (c >= '\uFF41' && c <= '\uFF5A') sb.Append((char)(c - 0xFF41 + 'a'));
			else sb.Append(c);
		}
		return sb.ToString().Replace('？', '?').ToLowerInvariant();
	}

	static int countchars(string s) {
		var n = 0;
		foreach (var _ in s) n++;
		return n;
	}

	// ==================== 词条 JSON ====================
	static void parsejson(DictEntry e, string jsontext) {
		if (string.IsNullOrWhiteSpace(jsontext)) return;
		try {
			var n = JSONF.Parse(jsontext);
			if (n.Type == JSONF.NodeType.NotExist) return;
			if (iscompact(n)) parsecmp(e, n);
			else parselong(e, n);
			if (e.Word.Length == 0) e.Word = e.Headword;
			if (e.Pron.Length == 0) e.Pron = e.Reading;
		}
		catch { }
	}

	static bool iscompact(JSONF n) {
		if (!n.IsObject) return false;
		if (n.ContainsKey("word") || n.ContainsKey("senses") || n.ContainsKey("posGroups")) return false;
		return n.ContainsKey("w") || n.ContainsKey("n") || n.ContainsKey("g") || n.ContainsKey("o") || n.ContainsKey("c");
	}

	static void parsecmp(DictEntry e, JSONF n) {
		e.Word = str(n.get("w"));
		e.Pron = str(n.get("o"));
		if (e.Kanji.Length == 0) e.Kanji = str(n.get("k"));
		if (e.Pos.Length == 0) e.Pos = str(n.get("p"));
		if (e.Etymology.Length == 0) e.Etymology = str(n.get("y"));
		var usage = n.get("u");
		if (e.Usage.Count == 0) addstrings(usage, e.Usage, 8);
		if (!e.Uk) e.Uk = isuk(usage);
		e.Extra = str(n.get("x"));
		if (e.Extra.Length == 0) e.Extra = str(n.get("r"));
		var cs = n.get("c");
		if (cs.IsArray) {
			foreach (var c in cs) {
				if (e.Conjugations.Count >= 12) break;
				string form = "", zh = "";
				if (c.IsArray) {
					form = str(c.get(0));
					zh = str(c.get(2));
				}
				else form = str(c);
				if (form.Length == 0) continue;
				e.Conjugations.Add(zh.Length > 0 ? form + "　" + zh : form);
			}
		}
		var ns = n.get("n");
		if (ns.IsArray) {
			foreach (var sn in ns) addsense(e, sn, "");
		}
		var gs = n.get("g");
		if (gs.IsArray) {
			foreach (var g in gs) addgroup(e, g);
		}
		var ids = n.get("i");
		if (ids.IsArray) {
			foreach (var id in ids) addidiom(e, id);
		}
	}

	static void parselong(DictEntry e, JSONF n) {
		e.Word = str(n.get("word"));
		e.Kanji = str(n.get("kanji"));
		e.Pron = str(n.get("pron"));
		if (e.Pos.Length == 0) e.Pos = str(n.get("pos"));
		e.Extra = str(n.get("extra"));
		e.Etymology = str(n.get("etymology"));
		addstrings(n.get("usage"), e.Usage, 8);
		if (!e.Uk) e.Uk = isuk(n.get("usage"));
		addstrings(n.get("see"), e.See, 8);
		var cs = n.get("conjugations");
		if (cs.IsArray) {
			foreach (var c in cs) {
				if (e.Conjugations.Count >= 12) break;
				var f = str(c.get("form"));
				if (f.Length == 0) f = str(c);
				var pron = str(c.get("pron"));
				var zh = str(c.get("zh"));
				if (f.Length == 0) continue;
				var line = f;
				if (pron.Length > 0) line += "　" + pron;
				if (zh.Length > 0) line += "　" + zh;
				e.Conjugations.Add(line);
			}
		}
		var ss = n.get("senses");
		if (ss.IsArray) {
			foreach (var sn in ss) addsense(e, sn, e.Pos);
		}
		var pgs = n.get("posGroups");
		if (pgs.IsArray) {
			foreach (var g in pgs) addposgroup(e, g);
		}
		var ids = n.get("idioms");
		if (ids.IsArray) {
			foreach (var id in ids) addidiom(e, id);
		}
	}

	static void addposgroup(DictEntry e, JSONF n) {
		if (!n.IsObject) return;
		var pos = str(n.get("pos"));
		if (e.Pos.Length == 0 && pos.Length > 0) e.Pos = pos;
		var blocks = n.get("blocks");
		if (!blocks.IsArray) return;
		var idiom = "";
		foreach (var b in blocks) addblock(e, b, pos, ref idiom);
	}

	// 长 JSON：{phrase, blocks}。短 JSON：`i` 里的 [词组, [义项块…]]。
	static void addidiom(DictEntry e, JSONF n) {
		var phrase = "";
		JSONF blocks = default;
		if (n.IsObject) {
			phrase = str(n.get("phrase"));
			blocks = n.get("blocks");
		}
		else if (n.IsArray && n.Count > 0) {
			phrase = str(n.get(0));
			if (n.Count > 1) blocks = n.get(1);
		}
		if (!blocks.IsArray) blocks = JSONF.newArray();
		var idiom = phrase ?? "";
		var before = e.Senses.Count;
		foreach (var b in blocks) addblock(e, b, "", ref idiom);
		if (e.Senses.Count == before && idiom.Length > 0) {
			e.Senses.Add(new DictSense { Sub = true, Idiom = idiom });
			return;
		}
		for (var i = before; i < e.Senses.Count; i++) e.Senses[i].Sub = true;
	}

	static void addblock(DictEntry e, JSONF b, string pos, ref string idiom) {
		if (b.IsObject && (b.ContainsKey("main") || b.ContainsKey("subs"))) {
			addlongblock(e, b, pos, ref idiom);
			return;
		}
		if (issenseshape(b)) {
			addsense(e, b, pos, false, ref idiom);
			return;
		}
		if (!b.IsArray) return;
		var sub = false;
		foreach (var x in b) {
			addsense(e, x, pos, sub, ref idiom);
			sub = true;
		}
	}

	static void addlongblock(DictEntry e, JSONF n, string pos, ref string idiom) {
		if (!n.IsObject) return;
		var main = n.get("main");
		if (main.IsNotNull) addsense(e, main, pos, false, ref idiom);
		var subs = n.get("subs");
		if (subs.IsArray) {
			foreach (var s in subs) addsense(e, s, pos, true, ref idiom);
		}
	}

	static void addgroup(DictEntry e, JSONF n) {
		if (!n.IsArray || n.Count == 0) return;
		if (e.Pos.Length == 0) e.Pos = str(n.get(0));
		JSONF blocks = default;
		if (n.Count >= 3 && n.get(1).IsValue && n.get(2).IsArray) blocks = n.get(2);
		else if (n.Count >= 2 && n.get(1).IsArray) blocks = n.get(1);
		if (!blocks.IsArray) return;
		var pos = str(n.get(0));
		var idiom = "";
		foreach (var b in blocks) addblock(e, b, pos, ref idiom);
	}

	static void addsense(DictEntry e, JSONF n, string pos) {
		var idiom = "";
		addsense(e, n, pos, false, ref idiom);
	}

	static void addsense(DictEntry e, JSONF n, string pos, bool sub, ref string idiom) {
		if (n.IsNull) return;
		var s = cmpsense(n);
		if (s.Pos.Length == 0) s.Pos = pos ?? "";
		s.Sub = sub;
		if (!string.IsNullOrEmpty(idiom)) {
			s.Idiom = idiom;
			s.Sub = true;
			idiom = "";
		}
		e.Senses.Add(s);
	}

	static bool issenseshape(JSONF n) {
		if (n.IsValue) return true;
		if (n.IsObject)
			return n.ContainsKey("en") || n.ContainsKey("zh") || n.ContainsKey("ko") || n.ContainsKey("ja");
		if (n.IsArray && n.Count > 0) return n.get(0).IsValue || n.get(0).IsNull;
		return false;
	}

	static DictSense cmpsense(JSONF n) {
		var s = new DictSense();
		if (n.IsValue) {
			spliteq(str(n), out s.En, out s.EnDef);
			return s;
		}
		if (n.IsObject) {
			fillsenseobj(s, n);
			return s;
		}
		if (!n.IsArray) return s;
		spliteq(str(n.get(0)), out s.Zh, out s.ZhDef);
		spliteq(str(n.get(1)), out s.En, out s.EnDef);
		fillbilingual(n.get(2), s.Phrases);
		fillbilingual(n.get(3), s.Sentences);
		s.Ko = str(n.get(4));
		spliteq(str(n.get(5)), out s.Ja, out s.JaDef);
		return s;
	}

	static void fillsenseobj(DictSense s, JSONF sn) {
		s.Ko = str(sn.get("ko"));
		spliteq(eqtext(sn.get("zh")), out s.Zh, out s.ZhDef);
		spliteq(eqtext(sn.get("en")), out s.En, out s.EnDef);
		spliteq(eqtext(sn.get("ja")), out s.Ja, out s.JaDef);
		fillbilingual(sn.get("phrases"), s.Phrases);
		fillbilingual(sn.get("sentences"), s.Sentences);
	}

	static string eqtext(JSONF n) {
		if (n.IsNull) return "";
		if (n.IsValue) return str(n);
		return join2(str(n.get("lemma")), str(n.get("definition")));
	}

	static void fillbilingual(JSONF n, List<DictText> list) {
		if (n.IsValue) {
			var t = str(n);
			if (t.Length > 0) list.Add(new DictText { Text = t });
			return;
		}
		if (!n.IsArray) return;
		foreach (var x in n) {
			var it = bilingual(x);
			if (it.Text.Length > 0) list.Add(it);
		}
	}

	static DictText bilingual(JSONF n) {
		var t = new DictText();
		if (n.IsArray) {
			t.Text = str(n.get(0));
			t.Zh = str(n.get(1));
		}
		else if (n.IsObject) {
			t.Text = str(n.get("text"));
			if (t.Text.Length == 0) t.Text = str(n.get("ko"));
			if (t.Text.Length == 0) t.Text = eqtext(n.get("en"));
			t.Zh = eqtext(n.get("zh"));
			if (t.Text.Length == 0) t.Text = str(n);
		}
		else t.Text = str(n);
		return t;
	}

	static void addstrings(JSONF n, List<string> list, int cap) {
		if (n.IsValue) {
			var t = str(n);
			if (t.Length > 0) list.Add(t);
			return;
		}
		if (!n.IsArray) return;
		foreach (var x in n) {
			if (list.Count >= cap) break;
			var t = str(x);
			if (t.Length > 0) list.Add(t);
		}
	}

	static void spliteq(string s, out string lemma, out string def) {
		lemma = "";
		def = "";
		if (string.IsNullOrEmpty(s)) return;
		var i = s.IndexOf("  ", StringComparison.Ordinal);
		if (i < 0) { lemma = s; return; }
		lemma = s.Substring(0, i).Trim();
		def = s.Substring(i + 2).Trim();
	}

	static string join2(string a, string b) {
		if (string.IsNullOrEmpty(a)) return b ?? "";
		if (string.IsNullOrEmpty(b)) return a;
		return a + "  " + b;
	}

	static string str(in JSONF n) {
		if (n.IsNull || n.IsArray || n.IsObject || n.Type == JSONF.NodeType.Ignore) return "";
		try { return n.Value ?? ""; }
		catch { return ""; }
	}
}
#endregion

