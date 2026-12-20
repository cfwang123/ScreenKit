using System.Windows.Media;

namespace ScreenKit;

// 本机字体装了什么码位：WPF 没字形就画成方框，面板据此不显示画不出来的符号
static class GlyphCoverage {
	static readonly object gate = new();
	static readonly ManualResetEventSlim done = new(false);
	static HashSet<int> cps;
	static bool started;

	public static bool Ready => cps != null;

	public static int Count => cps?.Count ?? 0;

	public static void Start() {
		lock (gate) {
			if (started) return;
			started = true;
		}
		Task.Run(scan);
	}

	public static bool Covers(string text) {
		if (string.IsNullOrEmpty(text)) return false;
		Start();
		if (!done.Wait(4000)) return true;
		var set = cps;
		if (set == null) return true;
		for (var i = 0; i < text.Length; i++) {
			var cp = (int)text[i];
			if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				cp = char.ConvertToUtf32(text[i], text[++i]);
			if (cp is 0x200D or 0xFE0E or 0xFE0F) continue;
			if (!set.Contains(cp)) return false;
		}
		return true;
	}

	public static HashSet<int> ForFont(string family) {
		if (string.IsNullOrWhiteSpace(family)) return null;
		try {
			var ff = new FontFamily(family);
			var face = new Typeface(ff, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
			GlyphTypeface gt = null;
			if (!face.TryGetGlyphTypeface(out gt)) {
				foreach (var tf in ff.GetTypefaces()) {
					if (tf.TryGetGlyphTypeface(out var hit)) {
						gt = hit;
						break;
					}
				}
			}
			if (gt == null) return new HashSet<int>();
			var map = gt.CharacterToGlyphMap;
			var set = new HashSet<int>(map.Count);
			foreach (var cp in map.Keys) set.Add(cp);
			return set;
		}
		catch {
			return new HashSet<int>();
		}
	}

	static void scan() {
		var set = new HashSet<int>(1 << 18);
		foreach (var dir in fontdirs()) {
			try {
				if (!Directory.Exists(dir)) continue;
				foreach (var path in Directory.EnumerateFiles(dir)) {
					var ext = Path.GetExtension(path);
					if (!ext.Equals(".ttf", StringComparison.OrdinalIgnoreCase)
						&& !ext.Equals(".otf", StringComparison.OrdinalIgnoreCase)
						&& !ext.Equals(".ttc", StringComparison.OrdinalIgnoreCase)) continue;
					try { readfont(path, set); }
					catch { }
				}
			}
			catch (Exception ex) {
				try { CaptureLog.Info("glyph coverage " + dir + ": " + ex.Message); } catch { }
			}
		}
		cps = set;
		done.Set();
	}

	static List<string> fontdirs() {
		var dirs = new List<string>();
		try {
			var f = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
			if (f.Length > 0) dirs.Add(f);
		}
		catch { }
		try {
			var u = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			if (u.Length > 0) dirs.Add(Path.Combine(u, "Microsoft", "Windows", "Fonts"));
		}
		catch { }
		return dirs;
	}

	static void readfont(string path, HashSet<int> set) {
		using var fs = File.OpenRead(path);
		var head = readat(fs, 0, 12);
		if (head == null || head.Length < 12) return;
		var faces = new List<long> { 0 };
		if (head[0] == (byte)'t' && head[1] == (byte)'t' && head[2] == (byte)'c' && head[3] == (byte)'f') {
			var n = (int)(uint)be32(head, 8);
			if (n <= 0 || n > 0x100) return;
			var buf = readat(fs, 12, n * 4);
			if (buf == null || buf.Length < n * 4) return;
			faces.Clear();
			for (var i = 0; i < n; i++) faces.Add((uint)be32(buf, i * 4));
		}
		foreach (var off in faces) {
			try { readface(fs, off, set); }
			catch { }
		}
	}

	static void readface(FileStream fs, long off, HashSet<int> set) {
		var hdr = readat(fs, off, 12);
		if (hdr == null || hdr.Length < 12) return;
		var n = be16(hdr, 4);
		if (n <= 0 || n > 0x400) return;
		var dir = readat(fs, off + 12, n * 16);
		if (dir == null || dir.Length < n * 16) return;
		for (var i = 0; i < n; i++) {
			var o = i * 16;
			if (dir[o] != (byte)'c' || dir[o + 1] != (byte)'m' || dir[o + 2] != (byte)'a' || dir[o + 3] != (byte)'p') continue;
			var toff = (uint)be32(dir, o + 8);
			var tlen = (int)(uint)be32(dir, o + 12);
			if (tlen <= 0 || tlen > 8 * 1024 * 1024) return;
			var tbl = readat(fs, toff, tlen);
			if (tbl != null) parsecmap(tbl, set);
			return;
		}
	}

	static void parsecmap(byte[] t, HashSet<int> set) {
		var n = be16(t, 2);
		for (var i = 0; i < n; i++) {
			var r = 4 + 8 * i;
			if (r + 8 > t.Length) break;
			var plat = be16(t, r);
			var enc = be16(t, r + 2);
			var off = (int)(uint)be32(t, r + 4);
			if (plat != 0 && !(plat == 3 && (enc == 0 || enc == 1 || enc == 10))) continue;
			if (off <= 0 || off + 4 > t.Length) continue;
			try { parsesub(t, off, set); }
			catch { }
		}
	}

	static void parsesub(byte[] t, int o, HashSet<int> set) {
		switch (be16(t, o)) {
			case 0:
				for (var c = 0; c < 256; c++) {
					var p = o + 6 + c;
					if (p < t.Length && t[p] != 0) set.Add(c);
				}
				break;
			case 4: {
				var seg = be16(t, o + 6) / 2;
				if (seg <= 1 || seg > 0x2000) return;
				var endo = o + 14;
				var starto = endo + seg * 2 + 2;
				if (starto + seg * 2 > t.Length) return;
				for (var i = 0; i < seg; i++) addrange(set, be16(t, starto + i * 2), be16(t, endo + i * 2));
				break;
			}
			case 6: {
				var first = be16(t, o + 6);
				var cnt = be16(t, o + 8);
				if (cnt > 0) addrange(set, first, first + cnt - 1);
				break;
			}
			case 12:
			case 13: {
				var ng = (int)(uint)be32(t, o + 12);
				if (ng <= 0 || ng > 0x20000 || o + 16 + ng * 12 > t.Length) return;
				for (var i = 0; i < ng; i++) {
					var g = o + 16 + i * 12;
					addrange(set, (int)(uint)be32(t, g), (int)(uint)be32(t, g + 4));
				}
				break;
			}
		}
	}

	static void addrange(HashSet<int> set, int a, int b) {
		if (a <= 0 || b < a || b > 0x10FFFF || b - a > 0x10000) return;
		for (var cp = a; cp <= b; cp++) {
			if (cp is >= 0xD800 and <= 0xDFFF or 0xFFFF) continue;
			set.Add(cp);
		}
	}

	static byte[] readat(FileStream fs, long off, int len) {
		if (len <= 0 || off < 0 || off >= fs.Length) return null;
		if (off + len > fs.Length) len = (int)(fs.Length - off);
		if (len <= 0) return null;
		var buf = new byte[len];
		try { fs.Position = off; }
		catch { return null; }
		var got = 0;
		while (got < len) {
			var n = fs.Read(buf, got, len - got);
			if (n <= 0) break;
			got += n;
		}
		return got == len ? buf : (got > 0 ? buf.Take(got).ToArray() : null);
	}

	static int be16(byte[] b, int o) => o >= 0 && o + 1 < b.Length ? (b[o] << 8) | b[o + 1] : 0;

	static int be32(byte[] b, int o) => o >= 0 && o + 3 < b.Length
		? (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]
		: 0;
}
