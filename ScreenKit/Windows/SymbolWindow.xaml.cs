using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ScreenKit;

/// <summary>符号输入面板：置顶、默认不激活，不抢键盘输入，点符号插入到启动前的焦点位置。</summary>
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
	static readonly IntPtr HwndTopmost = new(-1);

	IntPtr self;
	IntPtr target;
	HwndSource source;

	List<SymEntry> view = new();
	SymbolGrid lst;
	int selindex = -1;
	char cat = SymbolCatalog.All;
	int cellcols = 12;

	public SymbolWindow() {
		InitializeComponent();
		lst = new SymbolGrid { Visibility = Visibility.Visible };
		AutomationProperties.SetAutomationId(lst, "symbol.list");
		Grid.SetColumn(lst, 1);
		Grid.SetRow(lst, 2);
		lgrid.Children.Insert(0, lst);
		lst.EntryClicked += it => insert(it);
		lst.FavChanged += () => paint(keepsel: true);
		SourceInitialized += (_, _) => initwin();
		Closed += (_, _) => source?.RemoveHook(wndproc);
		esearch.LostKeyboardFocus += (_, _) => restorenonactivate();
		Deactivated += (_, _) => restorenonactivate();
		SizeChanged += (_, _) => {
			var n = calcCols();
			if (n == cellcols) return;
			cellcols = n;
			paint(keepsel: true);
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

	/// <summary>呼出；已显示则收起。启动时记下前台窗口，插入前再还回去。</summary>
	public void ShowPanel() {
		if (IsVisible) {
			HidePanel();
			return;
		}
		_ = new WindowInteropHelper(this).EnsureHandle();
		target = GetForegroundWindow();
		if (target == self) target = IntPtr.Zero;
		cat = SymbolCatalog.All;
		cbcatall.IsChecked = true;
		esearch.Text = "";
		applylang();
		catscroll.ScrollToTop();
		cellcols = calcCols();
		paint(keepsel: false);
		position();
		Show();
		SetWindowPos(self, HwndTopmost, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
	}

	public void HidePanel() {
		if (!IsVisible) return;
		var wasactive = IsActive;
		restorenonactivate();
		Hide();
		if (wasactive && target != IntPtr.Zero) forceforeground(target);
	}

	void applylang() {
		Title = Loc.T("sym.title");
		lbsearchhint.Text = Loc.T("sym.ph");
		lbhint.Text = Loc.T("sym.hint");
		lbnone.Text = Loc.T("sym.none");
		cbcatsfav.Content = Loc.T("sym.fav");
		cbcatall.Content = Loc.T("sym.all");
		cbcatemoji.Content = Loc.T("sym.emoji");
		cbcatsymbol.Content = Loc.T("sym.symbol");
		cbcatnumber.Content = Loc.T("sym.number");
		cbcatpunct.Content = Loc.T("sym.punct");
		cbcatpinyin.Content = Loc.T("sym.pinyin");
		cbcatgreek.Content = Loc.T("sym.greek");
		cbcatviet.Content = Loc.T("sym.viet");
		cbcatthai.Content = Loc.T("sym.thai");
		cbcatrus.Content = Loc.T("sym.rus");
		cbcatkana.Content = Loc.T("sym.kana");
		cbcatzhuyin.Content = Loc.T("sym.zhuyin");
		cbcatphonetic.Content = Loc.T("sym.phonetic");
		cbcatunit.Content = Loc.T("sym.unit");
		cbcatcur.Content = Loc.T("sym.currency");
		cbcatfrac.Content = Loc.T("sym.fraction");
		cbcatcircle.Content = Loc.T("sym.circled");
		cbcatsupsub.Content = Loc.T("sym.supsub");
		cbcatenclosed.Content = Loc.T("sym.enclosed");
		cbcatmath.Content = Loc.T("sym.math");
		cbcatarrow.Content = Loc.T("sym.arrow");
		cbcatshape.Content = Loc.T("sym.shape");
		cbcatstar.Content = Loc.T("sym.star");
		cbcatweather.Content = Loc.T("sym.weather");
		cbcatzodiac.Content = Loc.T("sym.zodiac");
		cbcatbagua.Content = Loc.T("sym.bagua");
		cbcatbox.Content = Loc.T("sym.box");
		cbcattech.Content = Loc.T("sym.tech");
		cbcatplay.Content = Loc.T("sym.play");
	}

	int calcCols() {
		var w = lst.ActualWidth > 0 ? lst.ActualWidth : Math.Max(200, Width - 86);
		return Math.Max(6, (int)((w - 8) / 30));
	}

	void oncat(object sender, RoutedEventArgs e) {
		if (sender is not RadioButton rb || rb.Tag is not string s || s.Length == 0) return;
		cat = s[0];
		paint(keepsel: false);
	}

	void onsearchchanged(object sender, TextChangedEventArgs e) {
		lbsearchhint.Visibility = string.IsNullOrEmpty(esearch.Text) ? Visibility.Visible : Visibility.Collapsed;
		paint(keepsel: false);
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
		view = SymbolCatalog.Filter(q, cat);
		var rows = SymbolCatalog.Rows(view, cellcols, !searching);
		lst.SetRows(rows, cellcols, cat != SymbolCatalog.Fav);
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
			if (overboxpt(esearch, sx, sy)) {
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
