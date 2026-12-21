using System.Globalization;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ScreenKit;

/// <summary>符号面板虚拟列表：只自绘视口内的行，滚动时不创建控件。</summary>
sealed class SymbolGrid : UserControl {
	const double HEADER_H = 20;
	const double ROW_H = 28;
	const double PIC_SIZE = 18;
	const double HDR_FS = 9.5;
	const double SYM_FS = 17;

	readonly ScrollViewer scroll;
	readonly Canvas outer;
	readonly Surface surface;
	readonly Typeface faceui;
	readonly Typeface facedef;
	Typeface facesym;
	bool customfont;
	FontGlyphs fontglyphs;
	EmojiFace colorface;
	bool colorchecked;
	readonly SolidColorBrush brushmuted;
	readonly SolidColorBrush brushtext;
	readonly SolidColorBrush brushsel;
	readonly SolidColorBrush brushhov;
	readonly Pen pengold;
	readonly Dictionary<string, FormattedText> hdrtexts = new(StringComparer.Ordinal);
	readonly Dictionary<string, FormattedText> symtexts = new(StringComparer.Ordinal);

	List<SymRow> rows = new();
	double[] rowY = Array.Empty<double>();
	double[] rowH = Array.Empty<double>();
	double totalH;
	double restoreY = -1;
	int cols = 1;
	bool showfav = true;
	int hovrow = -1, hovcol = -1;
	SymEntry hovit;
	double pixelsPerDip = 1.0;
	ContextMenu menu;
	MenuItem mnfav;
	SymEntry ctxentry;

	public event Action<SymEntry> EntryClicked;
	public event Action FavChanged;
	public event Action<bool> MenuToggled;
	public event Action<SymEntry, Point> HoverChanged;

	public SymbolGrid() {
		Focusable = false;
		faceui = new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
		facedef = new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
		facesym = new Typeface(new FontFamily("Segoe UI Emoji, Segoe UI Symbol, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
		brushmuted = frozen(0x71, 0x80, 0x96);
		brushtext = frozen(0x1A, 0x20, 0x2C);
		brushsel = frozen(0xDB, 0xEA, 0xFE);
		brushhov = frozen(0xE8, 0xEE, 0xF4);
		pengold = new Pen(Brushes.Gold, 1.5);
		if (pengold.CanFreeze) pengold.Freeze();

		surface = new Surface(this) {
			SnapsToDevicePixels = true,
			UseLayoutRounding = true,
			ClipToBounds = true,
			Focusable = false,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
		};
		outer = new Canvas {
			Background = Brushes.Transparent,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			ClipToBounds = false,
			Focusable = false,
		};
		outer.Children.Add(surface);
		scroll = new ScrollViewer {
			Content = outer,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			CanContentScroll = false,
			Focusable = false,
			Background = Brushes.Transparent,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			VerticalAlignment = VerticalAlignment.Stretch,
			HorizontalContentAlignment = HorizontalAlignment.Left,
			VerticalContentAlignment = VerticalAlignment.Top,
		};
		scroll.ScrollChanged += (_, e) => {
			pin();
			applyscroll();
			if (e.VerticalChange != 0) clearhover();
			if (e.VerticalChange != 0 || e.ExtentHeightChange != 0 || e.ViewportHeightChange != 0 || e.ViewportWidthChange != 0)
				surface.InvalidateVisual();
		};
		scroll.SizeChanged += (_, _) => {
			pin();
			applyscroll();
			surface.InvalidateVisual();
		};
		Content = scroll;

		surface.MouseLeftButtonDown += onldown;
		surface.MouseRightButtonUp += onrup;
		surface.MouseMove += onmove;
		surface.MouseLeave += onleave;

		Loaded += (_, _) => {
			try { pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip; } catch { pixelsPerDip = 1.0; }
			if (pixelsPerDip < 0.5) pixelsPerDip = 1.0;
			hdrtexts.Clear();
			symtexts.Clear();
			pin();
			surface.InvalidateVisual();
		};
	}

	static SolidColorBrush frozen(byte r, byte g, byte b) {
		var br = new SolidColorBrush(Color.FromRgb(r, g, b));
		br.Freeze();
		return br;
	}

	public void SetRows(List<SymRow> newrows, int newcols, bool favborder) {
		rows = newrows ?? new List<SymRow>();
		cols = Math.Max(1, newcols);
		showfav = favborder;
		clearhover();
		rebuildy();
		applysize();
		pin();
		surface.InvalidateVisual();
	}

	public void SetFont(string family, FontGlyphs glyphs = null) {
		var name = (family ?? "").Trim();
		customfont = name.Length > 0;
		facesym = new Typeface(
			new FontFamily(customfont ? name : "Segoe UI Emoji, Segoe UI Symbol, Segoe UI"),
			FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
		fontglyphs = glyphs;
		colorface = null;
		colorchecked = false;
		symtexts.Clear();
		clearhover();
		surface.InvalidateVisual();
	}

	public void Refresh() => surface.InvalidateVisual();

	public double ScrollOffset => scroll.VerticalOffset;

	public void ScrollToOffset(double y) {
		restoreY = double.IsNaN(y) || y < 0 ? 0 : y;
		applyscroll();
	}

	public SymEntry FirstVisibleEntry() {
		if (rows.Count == 0) return null;
		var r = firstrow(scroll.VerticalOffset);
		for (; r < rows.Count; r++) {
			var cells = rows[r].Cells;
			if (cells != null && cells.Count > 0) return cells[0];
		}
		return null;
	}

	void applyscroll() {
		if (restoreY < 0) return;
		var vh = scroll.ViewportHeight;
		var eh = scroll.ExtentHeight;
		if (double.IsNaN(vh) || vh <= 0 || double.IsNaN(eh) || eh <= 0) return;
		var y = Math.Min(restoreY, Math.Max(0, eh - vh));
		restoreY = -1;
		scroll.ScrollToVerticalOffset(y);
		surface.InvalidateVisual();
	}

	public void ScrollToTop() {
		restoreY = -1;
		if (scroll.VerticalOffset > 0) scroll.ScrollToVerticalOffset(0);
		surface.InvalidateVisual();
	}

	public void ScrollToEntry(SymEntry it) {
		if (it == null || rows.Count == 0) return;
		restoreY = -1;
		var r = -1;
		for (var i = 0; i < rows.Count; i++) {
			var c = rows[i].Cells;
			if (c == null || c.Count == 0) continue;
			if (c.Contains(it)) {
				r = i;
				break;
			}
		}
		if (r < 0) return;
		var vh = scroll.ViewportHeight;
		if (double.IsNaN(vh) || vh < 2) vh = scroll.ActualHeight;
		if (double.IsNaN(vh) || vh < 2) return;
		var top = rowY[r];
		var bottom = top + rowH[r];
		var vo = scroll.VerticalOffset;
		if (top < vo) scroll.ScrollToVerticalOffset(top);
		else if (bottom > vo + vh) scroll.ScrollToVerticalOffset(bottom - vh);
	}

	void rebuildy() {
		var n = rows.Count;
		rowY = new double[n];
		rowH = new double[n];
		double y = 0;
		for (var i = 0; i < n; i++) {
			var h = rows[i].IsHeader ? HEADER_H : ROW_H;
			rowY[i] = y;
			rowH[i] = h;
			y += h;
		}
		totalH = y;
	}

	void applysize() {
		var vw = scroll.ViewportWidth;
		if (double.IsNaN(vw) || vw < 2) vw = ActualWidth > 2 ? ActualWidth : 300;
		var h = Math.Max(totalH, 1);
		if (double.IsNaN(outer.Width) || Math.Abs(outer.Width - vw) > 0.5) outer.Width = vw;
		if (double.IsNaN(outer.Height) || Math.Abs(outer.Height - h) > 0.5) outer.Height = h;
	}

	void pin() {
		var vw = scroll.ViewportWidth;
		var vh = scroll.ViewportHeight;
		if (double.IsNaN(vw) || vw < 2) vw = scroll.ActualWidth;
		if (double.IsNaN(vh) || vh < 2) vh = scroll.ActualHeight;
		if (double.IsNaN(vw) || vw < 2) vw = ActualWidth;
		if (double.IsNaN(vh) || vh < 2) vh = ActualHeight;
		if (double.IsNaN(vw) || vw < 2) vw = 300;
		if (double.IsNaN(vh) || vh < 2) vh = 300;
		if (double.IsNaN(outer.Width) || Math.Abs(outer.Width - vw) > 0.5) outer.Width = vw;
		Canvas.SetLeft(surface, 0);
		Canvas.SetTop(surface, scroll.VerticalOffset);
		if (double.IsNaN(surface.Width) || Math.Abs(surface.Width - vw) > 0.5) surface.Width = vw;
		if (double.IsNaN(surface.Height) || Math.Abs(surface.Height - vh) > 0.5) surface.Height = vh;
	}

	double cellw() {
		var w = surface.Width;
		if (double.IsNaN(w) || w < 2) w = ActualWidth;
		if (double.IsNaN(w) || w < 2) return 0;
		return w / cols;
	}

	int hitrow(double localy) {
		if (rowY.Length == 0) return -1;
		var y = localy + scroll.VerticalOffset;
		int lo = 0, hi = rowY.Length - 1;
		while (lo <= hi) {
			var mid = (lo + hi) / 2;
			if (y < rowY[mid]) hi = mid - 1;
			else if (y >= rowY[mid] + rowH[mid]) lo = mid + 1;
			else return mid;
		}
		return -1;
	}

	SymEntry hit(Point p) {
		if (rows.Count == 0) return null;
		var r = hitrow(p.Y);
		if (r < 0) return null;
		var row = rows[r];
		if (row.IsHeader || row.Cells == null || row.Cells.Count == 0) return null;
		var w = cellw();
		if (w <= 0) return null;
		var c = (int)(p.X / w);
		if (c < 0 || c >= row.Cells.Count) return null;
		return row.Cells[c];
	}

	int firstrow(double y) {
		int lo = 0, hi = rowY.Length - 1, ans = rowY.Length;
		while (lo <= hi) {
			var mid = (lo + hi) / 2;
			if (rowY[mid] + rowH[mid] > y) {
				ans = mid;
				hi = mid - 1;
			}
			else lo = mid + 1;
		}
		return ans;
	}

	void onldown(object sender, MouseButtonEventArgs e) {
		var it = hit(e.GetPosition(surface));
		if (it == null) return;
		e.Handled = true;
		try { EntryClicked?.Invoke(it); } catch { }
	}

	void onrup(object sender, MouseButtonEventArgs e) {
		var it = hit(e.GetPosition(surface));
		if (it == null) return;
		e.Handled = true;
		openmenu(it);
	}

	void openmenu(SymEntry it) {
		if (menu == null) {
			menu = new ContextMenu { Placement = PlacementMode.MousePoint };
			mnfav = new MenuItem();
			mnfav.Click += (_, _) => {
				var cur = ctxentry;
				if (cur == null) return;
				SymbolCatalog.ToggleFav(cur.Text);
				try { FavChanged?.Invoke(); } catch { }
			};
			menu.Items.Add(mnfav);
			menu.Opened += (_, _) => {
				try { MenuToggled?.Invoke(true); } catch { }
			};
			menu.Closed += (_, _) => {
				ctxentry = null;
				try { MenuToggled?.Invoke(false); } catch { }
				surface.InvalidateVisual();
			};
		}
		ctxentry = it;
		mnfav.Header = Loc.T(SymbolCatalog.IsFav(it.Text) ? "sym.unfav" : "sym.fav");
		menu.PlacementTarget = surface;
		menu.IsOpen = true;
	}

	void onmove(object sender, MouseEventArgs e) {
		var p = e.GetPosition(surface);
		var it = hit(p);
		if (!ReferenceEquals(it, hovit)) {
			hovit = it;
			if (it == null) {
				hovrow = -1;
				hovcol = -1;
			}
			else {
				hovrow = hitrow(p.Y);
				var w = cellw();
				hovcol = w > 0 ? (int)(p.X / w) : -1;
			}
			surface.InvalidateVisual();
		}
		try { HoverChanged?.Invoke(it, p); } catch { }
	}

	void onleave(object sender, MouseEventArgs e) {
		clearhover();
	}

	void clearhover() {
		if (hovit == null && hovrow < 0) return;
		hovit = null;
		hovrow = -1;
		hovcol = -1;
		surface.InvalidateVisual();
		try { HoverChanged?.Invoke(null, default); } catch { }
	}

	FormattedText headertext(string s) {
		if (string.IsNullOrEmpty(s)) return null;
		if (hdrtexts.TryGetValue(s, out var ft)) return ft;
		if (hdrtexts.Count > 2048) hdrtexts.Clear();
		ft = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, faceui, HDR_FS, brushmuted, pixelsPerDip);
		hdrtexts[s] = ft;
		return ft;
	}

	FormattedText symtext(string s, bool emoji) {
		if (string.IsNullOrEmpty(s)) return null;
		var key = (emoji ? "e:" : "d:") + s;
		if (symtexts.TryGetValue(key, out var ft)) return ft;
		if (symtexts.Count > 4096) symtexts.Clear();
		ft = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, emoji ? facesym : facedef, SYM_FS, brushtext, pixelsPerDip);
		symtexts[key] = ft;
		return ft;
	}

	ImageSource colorpic(string text) {
		if (fontglyphs == null) return null;
		if (!colorchecked) {
			colorchecked = true;
			try { colorface = new EmojiFace(fontglyphs.FaceGlyph); } catch { colorface = null; }
			if (colorface != null && !colorface.Ready) colorface = null;
		}
		if (colorface == null) return null;
		if (!fontglyphs.TryGlyph(text, out var gid)) return null;
		return colorface.GetGid(gid, (int)PIC_SIZE);
	}

	internal void paint(DrawingContext dc) {
		var vw = surface.Width;
		var vh = surface.Height;
		if (double.IsNaN(vw) || vw < 2) vw = ActualWidth;
		if (double.IsNaN(vh) || vh < 2) vh = ActualHeight;
		if (vw < 2 || vh < 2) return;
		dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, vw, vh));
		if (rows.Count == 0) return;
		var w = vw / cols;
		if (w <= 0) return;
		var vo = scroll.VerticalOffset;
		var yend = vo + vh;
		var r0 = firstrow(vo);
		for (var r = r0; r < rows.Count; r++) {
			var top = rowY[r];
			if (top >= yend) break;
			var row = rows[r];
			var yloc = top - vo;
			if (row.IsHeader) {
				var ft = headertext(row.Header);
				if (ft != null) dc.DrawText(ft, new Point(2, yloc + 5));
				continue;
			}
			var cells = row.Cells;
			if (cells == null || cells.Count == 0) continue;
			for (var c = 0; c < cells.Count; c++) {
				var it = cells[c];
				var x = c * w;
				var rect = new Rect(x, yloc, w, ROW_H);
				if (it.Sel) dc.DrawRoundedRectangle(brushsel, null, rect, 4, 4);
				else if (ReferenceEquals(it, hovit)) dc.DrawRoundedRectangle(brushhov, null, rect, 4, 4);
				if (showfav && SymbolCatalog.IsFav(it.Text))
					dc.DrawRoundedRectangle(null, pengold, new Rect(x + 0.75, yloc + 0.75, w - 1.5, ROW_H - 1.5), 4, 4);
				if (it.IsEmoji) {
					var pic = customfont ? colorpic(it.Text) : it.Pic;
					if (pic != null) {
						var ix = x + (w - PIC_SIZE) / 2;
						var iy = yloc + (ROW_H - PIC_SIZE) / 2;
						dc.DrawImage(pic, new Rect(ix, iy, PIC_SIZE, PIC_SIZE));
						continue;
					}
				}
				var ft = symtext(it.Text, it.IsEmoji);
				if (ft != null)
					dc.DrawText(ft, new Point(x + (w - ft.Width) / 2, yloc + (ROW_H - ft.Height) / 2));
			}
		}
	}

	sealed class Surface : FrameworkElement {
		readonly SymbolGrid host;

		public Surface(SymbolGrid host) {
			this.host = host;
			Focusable = false;
		}

		protected override void OnRender(DrawingContext dc) {
			host.paint(dc);
		}
	}
}
