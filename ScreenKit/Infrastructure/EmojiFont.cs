using System.Reflection;
using System.Text;

namespace ScreenKit;

/// <summary>
/// 默认 emoji 自绘入口：优先用 web\emoji.ttf（精简包按需安装的），其次随包 Assets\emoji.ttf（完整包带），
/// 都没有时回退到系统 Segoe UI Emoji（COLR v0）。
/// </summary>
static class EmojiFont {
	static readonly EmojiFace def = new();

	public static ImageSource Get(string text, int px) => def.Get(text, px);

	public static bool Ready => def.Ready;

	public static string Source => def.Source;

	public static string ProbeGlyph(int gid) => def.ProbeGlyph(gid);

	public static bool CanDraw(string text) => def.CanDraw(text);

	public static void Reset() => def.Reset();

	public static int Probe(string text, out int gid) => def.Probe(text, out gid);

	public static HashSet<int> Unsupported => def.Unsupported;
}

/// <summary>
/// emoji 自绘：遍历字体 COLR 图层 + CPAL 调色板，用 WPF 几何画彩色字形。
/// 不依赖位图图集，任意尺寸都清晰；没有彩色表时返回 null，调用方回退到文本渲染。
/// </summary>
sealed class EmojiFace {
	// 字形空间：GetGlyphOutline(emSize=1) 得到的是 upem 归一化后的坐标，基线为 0。
	bool tried;
	GlyphTypeface face;
	byte[] raw;
	int upem = 1024;
	int colr = -1, cpal = -1, bgl = -1, layerList = -1;
	int cpalColors, cpalColorOff;
	int colrVer;
	Dictionary<int, int> basePaint;      // COLR v1：基字形 gid -> Paint 绝对偏移
	Dictionary<int, int> v0base;         // COLR v0：基字形 gid -> (首层索引 << 16) | 层数
	int v0layers = -1;                   // COLR v0：LayerRecord 数组起始
	Dictionary<string, int> shaped;      // 码位序列 -> 整形后的 gid（构建期 uharfbuzz 生成）
	bool bundled;                        // 当前用的是随包 emoji.ttf（整形表与之对应）
	readonly Dictionary<string, ImageSource> cache = new(StringComparer.Ordinal);
	readonly Dictionary<long, ImageSource> gcache = new();
	readonly Dictionary<int, Geometry> geoms = new();
	double advanceEm = 1.245;

	public EmojiFace() { }

	/// <summary>按指定字体的 COLR/CPAL 表创建，用于预览所选字体（如 Segoe UI Emoji）的彩色字形。</summary>
	public EmojiFace(GlyphTypeface gt) {
		tried = true;
		if (gt == null) return;
		try {
			var path = gt.FontUri?.LocalPath;
			if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
			raw = File.ReadAllBytes(path);
			if (raw.Length >= 4 && raw[0] == 't' && raw[1] == 't' && raw[2] == 'c' && raw[3] == 'f') {
				raw = null;
				return;
			}
			face = gt;
			tried = true;
			parse();
		}
		catch (Exception ex) {
			face = null;
			raw = null;
			try { CaptureLog.Info("emoji font " + gt.FontUri + ": " + ex.Message); } catch { }
		}
	}

	/// <summary>自绘入口。text 可以是单个 emoji，也可以是 ZWJ 组合；字体内没有时返回 null。</summary>
	public ImageSource Get(string text, int px) {
		if (string.IsNullOrEmpty(text) || px < 4) return null;
		ensure();
		if (face == null) return null;
		lock (cache) {
			if (cache.TryGetValue(text, out var hit)) return hit;
		}
		ImageSource img = null;
		try {
			var gid = shape(text);
			if (gid > 0) img = drawGlyph(gid, px);
		}
		catch (Exception ex) {
			try { CaptureLog.Info("emoji draw: " + ex.Message); } catch { }
		}
		lock (cache) cache[text] = img;
		return img;
	}

	/// <summary>按整形后的字形 id 直接自绘，用于所选字体预览。</summary>
	public ImageSource GetGid(int gid, int px) {
		if (gid <= 0 || px < 4) return null;
		ensure();
		if (face == null) return null;
		var key = ((long)gid << 20) | (uint)px;
		lock (gcache) {
			if (gcache.TryGetValue(key, out var hit)) return hit;
		}
		ImageSource img = null;
		try {
			img = drawGlyph(gid, px);
		}
		catch (Exception ex) {
			try { CaptureLog.Info("emoji draw " + gid + ": " + ex.Message); } catch { }
		}
		lock (gcache) gcache[key] = img;
		return img;
	}

	public bool Ready {
		get { ensure(); return face != null; }
	}

	/// <summary>当前使用的字体来源：assets（随包 emoji.ttf）/ system（Segoe UI Emoji）/ none。</summary>
	public string Source {
		get { ensure(); return face == null ? "none" : bundled ? "assets" : "system"; }
	}

	/// <summary>测试用：直接取某个字形轮廓的包围盒（em 单位）。</summary>
	public string ProbeGlyph(int gid) {
		ensure();
		var g = geometry(gid);
		return g == null ? "none" : string.Format("x={0:0.###}..{1:0.###} y={2:0.###}..{3:0.###}",
			g.Bounds.Left, g.Bounds.Right, g.Bounds.Top, g.Bounds.Bottom);
	}

	/// <summary>字体里有没有这个字形的彩色图层：只查表不画几何，面板加载时用它筛掉画不出的 emoji。</summary>
	public bool CanDraw(string text) {
		if (string.IsNullOrEmpty(text)) return false;
		ensure();
		if (face == null) return false;
		try {
			var gid = shape(text);
			if (gid == 0) return false;
			return colrVer == 0
				? v0base != null && v0base.ContainsKey(gid)
				: basePaint != null && basePaint.ContainsKey(gid);
		}
		catch {
			return false;
		}
	}

	/// <summary>装/卸 web\emoji.ttf 之后重新挑字体，之前缓存的图和几何全部作废。</summary>
	public void Reset() {
		lock (cache) cache.Clear();
		lock (gcache) gcache.Clear();
		lock (geoms) geoms.Clear();
		shaped = null;
		basePaint = null;
		v0base = null;
		face = null;
		raw = null;
		bundled = false;
		colr = cpal = bgl = layerList = v0layers = -1;
		cpalColors = cpalColorOff = 0;
		colrVer = 0;
		upem = 1024;
		advanceEm = 1.245;
		tried = false;
	}

	/// <summary>测试用：返回 gid 和图层数（0 表示没画出来）。</summary>
	public int Probe(string text, out int gid) {
		ensure();
		gid = face == null ? 0 : shape(text);
		return gid;
	}

	void ensure() {
		if (tried) return;
		tried = true;
		foreach (var (path, isBundled) in candidates()) {
			try {
				if (!File.Exists(path)) continue;
				raw = File.ReadAllBytes(path);
				face = new GlyphTypeface(new Uri(path));
				bundled = isBundled;
				parse();
				if (face != null) return;
			}
			catch (Exception ex) {
				face = null;
				try { CaptureLog.Info("emoji font load " + path + ": " + ex.Message); } catch { }
			}
		}
		if (face == null) {
			try { CaptureLog.Info("emoji: 没有可用的 emoji 字体（web/emoji.ttf、Assets/emoji.ttf 与系统 Segoe UI Emoji）"); } catch { }
		}
	}

	/// <summary>
	/// 字体候选：精简包按需装到 web\emoji.ttf，完整包随带 Assets\emoji.ttf，
	/// 最后是系统 / 用户安装的 Segoe UI Emoji。前两个是同一份字体，整形表与之对应。
	/// </summary>
	static IEnumerable<(string path, bool bundled)> candidates() {
		yield return (Path.Combine(AppContext.BaseDirectory, "web", "emoji.ttf"), true);
		yield return (Path.Combine(AppContext.BaseDirectory, "Assets", "emoji.ttf"), true);
		var fonts = "";
		try { fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts); } catch { }
		if (!string.IsNullOrEmpty(fonts)) yield return (Path.Combine(fonts, "seguiemj.ttf"), false);
		var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		if (!string.IsNullOrEmpty(local))
			yield return (Path.Combine(local, "Microsoft", "Windows", "Fonts", "seguiemj.ttf"), false);
	}

	public HashSet<int> Unsupported { get; } = new();

#region 表解析
	int U16(byte[] b, int o) => (b[o] << 8) | b[o + 1];
	int I16(byte[] b, int o) => (short)U16(b, o);
	uint U32(byte[] b, int o) => (uint)((b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]);
	int U24(byte[] b, int o) => (b[o] << 16) | (b[o + 1] << 8) | b[o + 2];
	double F2(byte[] b, int o) => I16(b, o) / 16384.0;

	void parse() {
		var b = raw;
		var n = U16(b, 4);
		var head = -1;
		for (var i = 0; i < n; i++) {
			var o = 12 + 16 * i;
			var tag = Encoding.ASCII.GetString(b, o, 4);
			var off = (int)U32(b, o + 8);
			if (tag == "COLR") colr = off;
			else if (tag == "CPAL") cpal = off;
			else if (tag == "head") head = off;
		}
		if (head > 0) upem = U16(b, head + 18);
		if (upem <= 0) upem = 1024;
		if (colr < 0 || cpal < 0) {
			face = null;
			return;
		}
		// CPAL：调色板 0
		var numEntries = U16(b, cpal + 2);
		var numPalettes = U16(b, cpal + 4);
		cpalColorOff = cpal + (int)U32(b, cpal + 8);
		cpalColors = numEntries;
		if (numPalettes < 1) {
			face = null;
			return;
		}
		colrVer = U16(b, colr);
		if (colrVer == 0) {
			// COLR v0（系统 Segoe UI Emoji）：BaseGlyphRecord + LayerRecord
			var nb = U16(b, colr + 2);
			var baseOff = colr + (int)U32(b, colr + 4);
			v0layers = colr + (int)U32(b, colr + 8);
			v0base = new Dictionary<int, int>(nb);
			for (var i = 0; i < nb; i++) {
				var r = baseOff + 6 * i;
				v0base[U16(b, r)] = (U16(b, r + 2) << 16) | U16(b, r + 4);
			}
			loadshaped();
			setadvance();
			return;
		}
		if (colrVer != 1) {
			face = null;
			return;
		}
		// COLR v1：BaseGlyphList / LayerList
		bgl = colr + (int)U32(b, colr + 14);
		layerList = colr + (int)U32(b, colr + 18);
		basePaint = new Dictionary<int, int>(2048);
		var cnt = (int)U32(b, bgl);
		for (var i = 0; i < cnt; i++) {
			var r = bgl + 4 + 6 * i;
			var gid = U16(b, r);
			var paint = bgl + (int)U32(b, r + 2);
			basePaint[gid] = paint;
		}
		loadshaped();
		setadvance();
	}

	void setadvance() {
		try {
			var aw = face.AdvanceWidths;
			if (aw != null && aw.Count > 0) {
				var idx = aw.Keys.FirstOrDefault();
				if (aw[idx] > 0) advanceEm = aw[idx];
			}
		}
		catch { }
	}

	Color paletteColor(int index) {
		if (index == 0xFFFF) return Colors.Black;
		if (index < 0 || index >= cpalColors) return Colors.Black;
		var o = cpalColorOff + 4 * index;
		if (o + 3 >= raw.Length) return Colors.Black;
		return Color.FromArgb(raw[o + 3], raw[o + 2], raw[o + 1], raw[o]);
	}
#endregion

#region 整形
	/// <summary>取字形：先查构建期整形表（ZWJ/肤色组合），没命中用 cmap 的首个码位。
	/// 整形表的 gid 只对应随包 emoji.ttf，回退到系统字体时不适用。</summary>
	int shape(string text) {
		if (bundled && shaped != null && shaped.TryGetValue(key(text), out var g)) return g;
		var cp = char.ConvertToUtf32(text, 0);
		return face.CharacterToGlyphMap.TryGetValue(cp, out var g2) ? g2 : 0;
	}

	static string key(string text) {
		var sb = new StringBuilder(text.Length * 5);
		for (var i = 0; i < text.Length; i++) {
			var cp = (int)text[i];
			if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) {
				cp = char.ConvertToUtf32(text[i], text[++i]);
			}
			if (sb.Length > 0) sb.Append('-');
			sb.Append(cp.ToString("X4"));
		}
		return sb.ToString();
	}

	void loadshaped() {
		shaped = new Dictionary<string, int>(600, StringComparer.Ordinal);
		try {
			using var st = Assembly.GetExecutingAssembly()
				.GetManifestResourceStream("ScreenKit.Resources.emoji-shape.tsv");
			if (st == null) return;
			using var rd = new StreamReader(st, new UTF8Encoding(false));
			string line;
			while ((line = rd.ReadLine()) != null) {
				if (line.Length == 0 || line[0] == '#') continue;
				var t = line.IndexOf('\t');
				if (t <= 0) continue;
				if (int.TryParse(line.Substring(t + 1), out var gid)) shaped[line.Substring(0, t)] = gid;
			}
		}
		catch (Exception ex) {
			try { CaptureLog.Info("emoji shape table: " + ex.Message); } catch { }
		}
	}
#endregion

#region 绘制
	ImageSource drawGlyph(int gid, int px) {
		var d = colrVer == 0 ? drawV0(gid) : drawPaint(paintOfBase(gid), 0, null);
		if (d == null) return null;
		// 字体坐标（y 向上）-> 屏幕：缩放 + 翻转，再居中到 px 见方的画布
		var s = px / (advanceEm <= 0 ? 1.245 : advanceEm);
		var flip = new Matrix(s, 0, 0, -s, 0, 0);
		var inner = new DrawingGroup { Transform = new MatrixTransform(flip) };
		inner.Children.Add(d);
		var b = inner.Bounds;
		if (b.IsEmpty || b.Width < 0.5 || b.Height < 0.5) return null;
		inner.Transform = new MatrixTransform(Matrix.Multiply(flip,
			new Matrix(1, 0, 0, 1, px / 2 - (b.Left + b.Width / 2), px / 2 - (b.Top + b.Height / 2))));
		// 透明底：让图源尺寸固定为 px，Image 拉伸时不再放大墨迹
		var root = new DrawingGroup();
		root.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, px, px))));
		root.Children.Add(inner);
		root.Freeze();
		return new DrawingImage(root);
	}

	int paintOfBase(int gid) => basePaint != null && basePaint.TryGetValue(gid, out var p) ? p : -1;

	/// <summary>COLR v0（系统 Segoe UI Emoji）：逐层字形的纯色叠加。</summary>
	Drawing drawV0(int gid) {
		if (v0base == null || v0layers < 0 || !v0base.TryGetValue(gid, out var rec)) return null;
		var first = rec >> 16;
		var n = rec & 0xFFFF;
		var g = new DrawingGroup();
		for (var i = 0; i < n; i++) {
			var o = v0layers + 4 * (first + i);
			if (o + 3 >= raw.Length) break;
			var geom = geometry(U16(raw, o));
			if (geom == null) continue;
			var c = paletteColor(U16(raw, o + 2));
			var brush = new SolidColorBrush(c);
			brush.Freeze();
			g.Children.Add(new GeometryDrawing(brush, null, geom));
		}
		return g.Children.Count == 0 ? null : g;
	}

	/// <summary>
	/// 把一段 Paint 图变成 Drawing。shape 是当前被填色的轮廓：纯色/渐变只能填在 shape 上，
	/// 遇到 PaintGlyph 会换成自己的字形轮廓，遇到变换则带着 shape 一起进子坐标空间。
	/// </summary>
	Drawing drawPaint(int off, int depth, Geometry shape) {
		if (off < 0 || off >= raw.Length || depth > 16) return null;
		var b = raw;
		switch (b[off]) {
			case 1: {  // PaintColrLayers
				var n = b[off + 1];
				var first = (int)U32(b, off + 2);
				var g = new DrawingGroup();
				for (var i = 0; i < n; i++) {
					var p = layerList + 4 + 4 * (first + i);
					var d = drawPaint(layerList + (int)U32(b, p), depth + 1, shape);
					if (d != null) g.Children.Add(d);
				}
				return g;
			}
			case 2: case 4: case 6: {  // 纯色 / 线性渐变 / 径向渐变
				if (shape == null) return null;
				var brush = brushOf(off);
				return brush == null ? null : new GeometryDrawing(brush, null, shape);
			}
			case 10: {  // PaintGlyph：换成这个字形的轮廓再继续画
				var gid = U16(b, off + 4);
				var geom = geometry(gid);
				return geom == null ? null : drawPaint(off + U24(b, off + 1), depth + 1, geom);
			}
			case 11: {  // PaintColrGlyph：引用另一个基字形的 Paint 图
				var baseGid = U16(b, off + 1);
				var p = paintOfBase(baseGid);
				return p < 0 ? null : drawPaint(p, depth + 1, shape);
			}
			case 12: {  // PaintTransform（Affine2x3：xx yx xy yy dx dy）
				var paint = off + U24(b, off + 1);
				var t = off + U24(b, off + 4);
				var m = new Matrix(
					Fixed(b, t), Fixed(b, t + 4),
					Fixed(b, t + 8), Fixed(b, t + 12),
					Fixed(b, t + 16) / upem, Fixed(b, t + 20) / upem);
				return wrap(drawPaint(paint, depth + 1, shape), m);
			}
			case 14: {  // PaintTranslate
				var paint = off + U24(b, off + 1);
				var m = new Matrix(1, 0, 0, 1, I16(b, off + 4) / (double)upem, I16(b, off + 6) / (double)upem);
				return wrap(drawPaint(paint, depth + 1, shape), m);
			}
			case 16: {  // PaintScale
				var paint = off + U24(b, off + 1);
				var m = new Matrix(F2(b, off + 4), 0, 0, F2(b, off + 6), 0, 0);
				return wrap(drawPaint(paint, depth + 1, shape), m);
			}
			case 18: {  // PaintScaleAroundCenter
				var paint = off + U24(b, off + 1);
				double sx = F2(b, off + 4), sy = F2(b, off + 6);
				double cx = I16(b, off + 8) / (double)upem, cy = I16(b, off + 10) / (double)upem;
				var m = new Matrix(sx, 0, 0, sy, cx * (1 - sx), cy * (1 - sy));
				return wrap(drawPaint(paint, depth + 1, shape), m);
			}
			case 32: {  // PaintComposite：按 source-over 近似（backdrop 先画，source 后画）
				var srcPaint = off + U24(b, off + 1);
				var backdrop = off + U24(b, off + 5);
				var g = new DrawingGroup();
				var bd = drawPaint(backdrop, depth + 1, shape);
				if (bd != null) g.Children.Add(bd);
				var sc = drawPaint(srcPaint, depth + 1, shape);
				if (sc != null) g.Children.Add(sc);
				return g;
			}
			default:
				try { Unsupported.Add(b[off]); } catch { }
				return null;
		}
	}

	Drawing wrap(Drawing d, Matrix m) {
		if (d == null) return null;
		var g = new DrawingGroup { Transform = new MatrixTransform(m) };
		g.Children.Add(d);
		return g;
	}

	double Fixed(byte[] b, int o) => (int)U32(b, o) / 65536.0;

	/// <summary>PaintSolid / PaintLinearGradient / PaintRadialGradient → Brush。</summary>
	Brush brushOf(int off) {
		if (off < 0 || off >= raw.Length) return null;
		var b = raw;
		switch (b[off]) {
			case 2: {  // PaintSolid
				var a = F2(b, off + 3);
				var c = paletteColor(U16(b, off + 1));
				c.A = (byte)Math.Round(c.A * Math.Max(0, Math.Min(1, a)));
				var sb = new SolidColorBrush(c);
				sb.Freeze();
				return sb;
			}
			case 4: {  // PaintLinearGradient
				var line = off + U24(b, off + 1);
				var p0 = new Point(I16(b, off + 4) / (double)upem, I16(b, off + 6) / (double)upem);
				var p1 = new Point(I16(b, off + 8) / (double)upem, I16(b, off + 10) / (double)upem);
				var gb = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = p0, EndPoint = p1 };
				if (!fillStops(gb, line)) return null;
				gb.Freeze();
				return gb;
			}
			case 6: {  // PaintRadialGradient
				var line = off + U24(b, off + 1);
				var c0 = new Point(I16(b, off + 4) / (double)upem, I16(b, off + 6) / (double)upem);
				var c1 = new Point(I16(b, off + 10) / (double)upem, I16(b, off + 12) / (double)upem);
				var r1 = U16(b, off + 14) / (double)upem;
				if (r1 <= 0) return null;
				var rb = new RadialGradientBrush {
					MappingMode = BrushMappingMode.Absolute,
					Center = c1,
					GradientOrigin = c0,
					RadiusX = r1,
					RadiusY = r1,
				};
				if (!fillStops(rb, line)) return null;
				rb.Freeze();
				return rb;
			}
			default:
				return null;
		}
	}

	bool fillStops(GradientBrush br, int line) {
		var b = raw;
		var extend = b[line];
		var n = U16(b, line + 1);
		br.SpreadMethod = extend switch {
			1 => GradientSpreadMethod.Repeat,
			2 => GradientSpreadMethod.Reflect,
			_ => GradientSpreadMethod.Pad,
		};
		for (var i = 0; i < n; i++) {
			var o = line + 3 + 6 * i;
			var pos = Math.Max(0, Math.Min(1, F2(b, o)));
			var c = paletteColor(U16(b, o + 2));
			c.A = (byte)Math.Round(c.A * Math.Max(0, Math.Min(1, F2(b, o + 4))));
			br.GradientStops.Add(new GradientStop(c, pos));
		}
		return n > 0;
	}

	Geometry geometry(int gid) {
		lock (geoms) {
			if (geoms.TryGetValue(gid, out var hit)) return hit;
		}
		Geometry g;
		try {
			g = face.GetGlyphOutline((ushort)gid, 1.0, 1.0);
		}
		catch {
			return null;
		}
		if (g == null || g.IsEmpty()) return null;
		// WPF 的轮廓是 y 向下；COLR 的坐标是字体坐标（y 向上），翻回字体空间统一处理
		try { g.Transform = new MatrixTransform(1, 0, 0, -1, 0, 0); } catch { }
		g.Freeze();
		lock (geoms) {
			if (geoms.Count > 6000) geoms.Clear();
			geoms[gid] = g;
		}
		return g;
	}
#endregion
}
