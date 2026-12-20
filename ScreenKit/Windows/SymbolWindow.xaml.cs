using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ScreenKit;

public partial class SymbolWindow : Window {
	const int GWL_EXSTYLE = -20;
	const int WS_EX_NOACTIVATE = 0x08000000;
	const int WS_EX_TOOLWINDOW = 0x00000080;
	const int WM_MOUSEACTIVATE = 0x0021;
	const int MA_ACTIVATE = 1;
	const int MA_NOACTIVATE = 3;
	const uint MONITOR_DEFAULTTONEAREST = 2;
	const uint SWP_NOSIZE = 0x0001;
	const uint SWP_NOMOVE = 0x0002;
	const uint SWP_NOACTIVATE = 0x0010;
	const uint SWP_SHOWWINDOW = 0x0040;
	const int GRP_FAV = -2;
	const int GRP_ALL = -1;
	const double TIP_MAXW = 280;
	static readonly IntPtr HwndTopmost = new(-1);
	static int lastGroup = 0;
	static int lastChild = 0;
	static double lastScroll = 0;

	IntPtr self;
	IntPtr target;
	HwndSource source;

	List<SymEntry> view = new();
	SymbolGrid lst;
	int selindex = -1;
	int curGroup = 0;
	int curChild = 0;
	int cellcols = 12;
	SymEntry tiptentry;
	string symfont = "";
	HashSet<int> fontcps;

	public SymbolWindow() {
		InitializeComponent();
		lst = new SymbolGrid { Visibility = Visibility.Visible };
		AutomationProperties.SetAutomationId(lst, "symbol.list");
		Grid.SetColumn(lst, 2);
		Grid.SetRow(lst, 2);
		lgrid.Children.Insert(0, lst);
		lst.EntryClicked += it => insert(it);
		lst.FavChanged += () => paint(true);
		lst.HoverChanged += onhoverchanged;
		SourceInitialized += (_, _) => initwin();
		Closed += (_, _) => {
			savestate();
			source?.RemoveHook(wndproc);
		};
		esearch.LostKeyboardFocus += (_, _) => restorenonactivate();
		Deactivated += (_, _) => restorenonactivate();
		fillfonts();
		efont.SelectionChanged += onfontchanged;
		SizeChanged += (_, _) => {
			var n = calcCols();
			if (n == cellcols) return;
			cellcols = n;
			paint(true);
		};
	}

	void initwin() {
		self = new WindowInteropHelper(this).Handle;
		if (self == IntPtr.Zero) return;
		var ex = GetWindowLong(self, GWL_EXSTYLE);
		SetWindowLong(self, GWL_EXSTYLE, ex | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
		source = HwndSource.FromHwnd(self);
		source?.AddHook(wndproc);
	}

	public void ShowPanel() {
		if (IsVisible) {
			HidePanel();
			return;
		}
		hidetip();
		_ = new WindowInteropHelper(this).EnsureHandle();
		target = GetForegroundWindow();
		if (target == self) target = IntPtr.Zero;
		curGroup = lastGroup == GRP_FAV || lastGroup == GRP_ALL || (lastGroup >= 0 && lastGroup < SymbolCatalog.Groups.Count) ? lastGroup : 0;
		curChild = curGroup >= 0
			? Math.Max(0, Math.Min(lastChild, SymbolCatalog.Groups[curGroup].Children.Length - 1))
			: -1;
		esearch.Text = "";
		applylang();
		catscroll1.ScrollToTop();
		catscroll2.ScrollToTop();
		cellcols = calcCols();
		paint(false);
		position();
		Show();
		SetWindowPos(self, HwndTopmost, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
		if (lastScroll > 0) restorescroll(lastScroll);
	}

	public void HidePanel() {
		if (!IsVisible) return;
		hidetip();
		savestate();
		var wasactive = IsActive;
		restorenonactivate();
		Hide();
		if (wasactive && target != IntPtr.Zero) forceforeground(target);
	}

	void savestate() {
		lastGroup = curGroup;
		lastChild = curChild;
		lastScroll = lst?.ScrollOffset ?? 0;
	}

	void restorescroll(double y) {
		UpdateLayout();
		lst.ScrollToOffset(y);
		var first = lst.FirstVisibleEntry();
		if (first == null) return;
		var idx = view.IndexOf(first);
		if (idx >= 0) select(idx);
	}

	public void SelectGroup(string id, int child = 0) {
		for (var i = 0; i < SymbolCatalog.Groups.Count; i++) {
			if (SymbolCatalog.Groups[i].Id != id) continue;
			curGroup = i;
			curChild = Math.Max(0, Math.Min(child, SymbolCatalog.Groups[i].Children.Length - 1));
			buildnav();
			catscroll2.ScrollToTop();
			paint(false);
			return;
		}
	}

	public void SelectFont(string name) {
		name = (name ?? "").Trim();
		for (var i = 0; i < efont.Items.Count; i++) {
			if ((efont.Items[i] as ComboBoxItem)?.Tag as string != name) continue;
			efont.SelectedIndex = i;
			return;
		}
	}

	void fillfonts() {
		efont.Items.Add(new ComboBoxItem {
			Content = Loc.T("sym.font.default"),
			FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI"),
			Tag = "",
		});
		var names = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
		foreach (var f in Fonts.SystemFontFamilies) {
			var name = (f.Source ?? "").Trim();
			if (name.Length == 0 || name[0] == '@') continue;
			names.Add(name);
		}
		foreach (var name in names)
			efont.Items.Add(new ComboBoxItem {
				Content = name,
				FontFamily = new FontFamily(name),
				Tag = name,
			});
		efont.SelectedIndex = 0;
	}

	void onfontchanged(object sender, SelectionChangedEventArgs e) {
		var item = efont.SelectedItem as ComboBoxItem;
		symfont = item?.Tag as string ?? "";
		fontcps = symfont.Length == 0 ? null : GlyphCoverage.ForFont(symfont);
		efont.FontFamily = item?.FontFamily ?? new FontFamily("Segoe UI, Microsoft YaHei UI");
		hidetip();
		if (lst != null) lst.SetFont(symfont);
		buildnav();
		paint(false);
	}

	void applylang() {
		Title = Loc.T("sym.title");
		lbsearchhint.Text = Loc.T("sym.ph");
		lbhint.Text = Loc.T("sym.hint");
		lbnone.Text = Loc.T("sym.none");
		l2hint.Text = Loc.T("sym.fixedhint");
		if (efont.Items.Count > 0 && efont.Items[0] is ComboBoxItem first)
			first.Content = Loc.T("sym.font.default");
		efont.ToolTip = Loc.T("sym.font");
		buildnav();
	}

	void buildnav() {
		l1panel.Children.Clear();
		l2panel.Children.Clear();
		l1panel.Children.Add(navbtn(Loc.T("sym.fav"), "symbol.cat.fav", "syml1", -1, curGroup == GRP_FAV, () => {
			curGroup = GRP_FAV;
			curChild = -1;
			buildnav();
			catscroll2.ScrollToTop();
			paint(false);
		}));
		l1panel.Children.Add(navbtn(Loc.T("sym.all"), "symbol.cat.all", "syml1", -1, curGroup == GRP_ALL, () => {
			curGroup = GRP_ALL;
			curChild = -1;
			buildnav();
			catscroll2.ScrollToTop();
			paint(false);
		}));
		l1panel.Children.Add(new Border {
			Height = 1,
			Margin = new Thickness(3, 4, 4, 4),
			Background = (Brush)FindResource("BorderSoft"),
		});
		for (var i = 0; i < SymbolCatalog.Groups.Count; i++) {
			var gi = i;
			var g = SymbolCatalog.Groups[gi];
			l1panel.Children.Add(navbtn(g.Label, $"symbol.grp.{g.Id}", "syml1", -1, curGroup == gi, () => {
				curGroup = gi;
				curChild = 0;
				buildnav();
				catscroll2.ScrollToTop();
				paint(false);
			}));
		}
		if (curGroup >= 0) {
			var g = SymbolCatalog.Groups[curGroup];
			l2hint.Visibility = Visibility.Collapsed;
			for (var j = 0; j < g.Children.Length; j++) {
				var idx = j;
				var c = g.Children[idx];
				l2panel.Children.Add(navbtn(c.Label, $"symbol.cat.{g.Id}.{c.Id}", "syml2", SymbolCatalog.Count(c.Sel, fontcps), curChild == idx, () => {
					curChild = idx;
					paint(false);
				}));
			}
		}
		else {
			l2hint.Visibility = Visibility.Visible;
		}
	}

	RadioButton navbtn(string label, string aid, string group, int count, bool on, Action click) {
		var rb = new RadioButton {
			Style = (Style)FindResource("SymTabV"),
			GroupName = group,
			IsChecked = on,
		};
		AutomationProperties.SetAutomationId(rb, aid);
		if (count < 0) {
			rb.Content = new TextBlock {
				Text = label,
				VerticalAlignment = VerticalAlignment.Center,
				TextTrimming = TextTrimming.CharacterEllipsis,
			};
		}
		else {
			var g = new Grid();
			g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
			g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			var tb = new TextBlock {
				Text = label,
				VerticalAlignment = VerticalAlignment.Center,
				TextTrimming = TextTrimming.CharacterEllipsis,
			};
			var nb = new TextBlock {
				Text = count.ToString(),
				FontSize = 10,
				Foreground = (Brush)FindResource("TextMuted"),
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(4, 0, 0, 0),
			};
			Grid.SetColumn(tb, 0);
			Grid.SetColumn(nb, 1);
			g.Children.Add(tb);
			g.Children.Add(nb);
			rb.Content = g;
		}
		rb.Click += (_, _) => click();
		return rb;
	}

	SymSel selected() {
		if (curGroup == GRP_FAV) return SymSel.Of(SymbolCatalog.Fav);
		if (curGroup == GRP_ALL) return SymSel.Of(SymbolCatalog.All);
		return SymbolCatalog.Groups[curGroup].Children[curChild].Sel;
	}

	int calcCols() {
		var w = lgrid.ActualWidth > 0 ? lgrid.ActualWidth : Math.Max(200, Width - 254);
		return Math.Max(6, (int)((w - 8) / 30));
	}

	void onsearchchanged(object sender, TextChangedEventArgs e) {
		lbsearchhint.Visibility = string.IsNullOrEmpty(esearch.Text) ? Visibility.Visible : Visibility.Collapsed;
		paint(false);
	}

	void onsearchmousedown(object sender, MouseButtonEventArgs e) {
		if (GetForegroundWindow() == self) {
			esearch.Focus();
			return;
		}
		clearnoactivate();
		forceforeground(self);
		try { Activate(); } catch { }
		Dispatcher.BeginInvoke(new Action(() => {
			if (!esearch.IsKeyboardFocusWithin) esearch.Focus();
			if (GetForegroundWindow() != self) forceforeground(self);
		}), DispatcherPriority.Input);
	}

	void onsearchkey(object sender, KeyEventArgs e) {
		switch (e.Key) {
			case Key.Enter:
				e.Handled = true;
				insertsel();
				break;
			case Key.Down:
				e.Handled = true;
				move(calcCols());
				break;
			case Key.Up:
				e.Handled = true;
				move(-calcCols());
				break;
		}
	}

	void paint(bool keepsel) {
		var keep = keepsel && selindex >= 0 && selindex < view.Count ? view[selindex] : null;
		var q = esearch.Text ?? "";
		var searching = q.Trim().Length > 0;
		var sel = selected();
		view = SymbolCatalog.Filter(q, sel, fontcps);
		var rows = SymbolCatalog.Rows(view, cellcols, !searching && !sel.HasSub);
		lst.SetRows(rows, cellcols, !sel.FavOnly);
		lbcount.Text = SymbolCatalog.CountText(view.Count, searching);
		var empty = view.Count == 0;
		lbnone.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
		lst.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
		if (empty) {
			select(-1);
			return;
		}
		var idx = keep == null ? 0 : Math.Max(0, view.IndexOf(keep));
		select(idx);
		lst.ScrollToEntry(view[idx]);
		if (!keepsel) lst.ScrollToTop();
	}

	void select(int idx) {
		if (selindex >= 0 && selindex < view.Count) view[selindex].Sel = false;
		selindex = idx;
		if (idx >= 0 && idx < view.Count) view[idx].Sel = true;
		lst.Refresh();
	}

	void move(int delta) {
		if (view.Count == 0) return;
		var next = selindex + delta;
		if (next < 0) next = 0;
		if (next >= view.Count) next = view.Count - 1;
		if (next == selindex) return;
		select(next);
		lst.ScrollToEntry(view[next]);
	}

	void insertsel() {
		if (selindex < 0 || selindex >= view.Count) return;
		insert(view[selindex]);
	}

	void insert(SymEntry it) {
		if (it == null || string.IsNullOrEmpty(it.Text)) return;
		var text = it.Text;
		if (IsActive || GetForegroundWindow() == self) {
			restorenonactivate();
			forceforeground(target);
		}
		if (GetForegroundWindow() == self) {
			try { CaptureLog.Info("SymbolWindow insert: 前台仍是面板，跳过"); } catch { }
			return;
		}
		if (!TextInjector.TypeText(text))
			try { CaptureLog.Info("SymbolWindow insert fail: " + it.En); } catch { }
	}

	void onhoverchanged(SymEntry it, Point pt) {
		if (it == null || string.IsNullOrEmpty(it.Tip)) {
			hidetip();
			return;
		}
		if (!ReferenceEquals(it, tiptentry)) {
			tiptentry = it;
			lbtiptext.Text = it.Tip;
			lbtip.Visibility = Visibility.Visible;
			lbtip.Measure(new Size(TIP_MAXW, double.PositiveInfinity));
		}
		var w = lbtip.DesiredSize.Width;
		var h = lbtip.DesiredSize.Height;
		if (w <= 0 || h <= 0) return;
		var p = lst.TranslatePoint(pt, lgrid);
		double x = p.X + 14;
		double y = p.Y + 20;
		if (x + w > lgrid.ActualWidth - 4) x = p.X - w - 10;
		if (x < 4) x = 4;
		if (y + h > lgrid.ActualHeight - 4) y = p.Y - h - 10;
		if (y < 4) y = 4;
		Canvas.SetLeft(lbtip, x);
		Canvas.SetTop(lbtip, y);
		lbtip.Visibility = Visibility.Visible;
	}

	void hidetip() {
		if (tiptentry == null && lbtip.Visibility != Visibility.Visible) return;
		tiptentry = null;
		lbtip.Visibility = Visibility.Collapsed;
	}

	void position() {
		var px = 0;
		var py = 0;
		var anchor = ImeCaret.Shared;
		if (anchor == null || !anchor.TryAnchor(out px, out py)) {
			GetCursorPos(out var pt);
			px = pt.X;
			py = pt.Y;
		}
		var dpi = VisualTreeHelper.GetDpi(this);
		var sx = dpi.DpiScaleX <= 0 ? 1 : dpi.DpiScaleX;
		var sy = dpi.DpiScaleY <= 0 ? 1 : dpi.DpiScaleY;
		var mon = MonitorFromPoint(new POINT { X = px, Y = py }, MONITOR_DEFAULTTONEAREST);
		var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
		double wl = 0, wt = 0, wr = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth;
		double wb = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight;
		if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref mi)) {
			wl = mi.rcWork.Left / sx;
			wt = mi.rcWork.Top / sy;
			wr = mi.rcWork.Right / sx;
			wb = mi.rcWork.Bottom / sy;
		}
		double x = px / sx;
		double y = py / sy;
		if (y + Height + 12 > wb) y = py / sy - Height - 30;
		if (y < wt + 6) y = wt + 6;
		if (x + Width > wr - 6) x = wr - Width - 6;
		if (x < wl + 6) x = wl + 6;
		Left = x;
		Top = y;
	}

	bool overboxpt(FrameworkElement el, int sx, int sy) {
		if (el == null || !el.IsVisible) return false;
		try {
			var p = el.PointFromScreen(new Point(sx, sy));
			return p.X >= 0 && p.Y >= 0 && p.X <= el.ActualWidth && p.Y <= el.ActualHeight;
		}
		catch { return false; }
	}

	IntPtr wndproc(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled) {
		if (msg == WM_MOUSEACTIVATE) {
			var lp = (int)l.ToInt64();
			var sx = (short)(lp & 0xFFFF);
			var sy = (short)((lp >> 16) & 0xFFFF);
			if (overboxpt(esearch, sx, sy) || overboxpt(efont, sx, sy)) {
				clearnoactivate();
				handled = true;
				return (IntPtr)MA_ACTIVATE;
			}
			handled = true;
			return (IntPtr)MA_NOACTIVATE;
		}
		return IntPtr.Zero;
	}

	void clearnoactivate() {
		if (self == IntPtr.Zero) return;
		var ex = GetWindowLong(self, GWL_EXSTYLE);
		SetWindowLong(self, GWL_EXSTYLE, ex & ~WS_EX_NOACTIVATE);
	}

	void restorenonactivate() {
		if (self == IntPtr.Zero) return;
		var ex = GetWindowLong(self, GWL_EXSTYLE);
		SetWindowLong(self, GWL_EXSTYLE, ex | WS_EX_NOACTIVATE);
	}

	static void forceforeground(IntPtr hwnd) {
		if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
		var fg = GetForegroundWindow();
		if (fg == hwnd) return;
		var fgt = GetWindowThreadProcessId(fg, out _);
		var tgt = GetWindowThreadProcessId(hwnd, out _);
		var ok = false;
		try {
			if (fgt != 0 && tgt != 0 && fgt != tgt) {
				AttachThreadInput(fgt, tgt, true);
				ok = SetForegroundWindow(hwnd);
				AttachThreadInput(fgt, tgt, false);
			}
			else ok = SetForegroundWindow(hwnd);
		}
		catch { }
		if (!ok) try { SetForegroundWindow(hwnd); } catch { }
	}

	[StructLayout(LayoutKind.Sequential)]
	struct POINT { public int X, Y; }

	[StructLayout(LayoutKind.Sequential)]
	struct RECT { public int Left, Top, Right, Bottom; }

	[StructLayout(LayoutKind.Sequential)]
	struct MONITORINFO {
		public int cbSize;
		public RECT rcMonitor;
		public RECT rcWork;
		public uint dwFlags;
	}

	[DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
	[DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
	[DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
	[DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
	[DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
	[DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
	[DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
	[DllImport("user32.dll")] static extern bool GetCursorPos(out POINT pt);
	[DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
	[DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
	[DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
