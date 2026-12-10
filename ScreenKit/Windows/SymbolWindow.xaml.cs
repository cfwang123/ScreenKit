using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ScreenKit;

/// <summary>符号输入面板：置顶、默认不激活，点符号插入到启动前的焦点位置。</summary>
public partial class SymbolWindow : Window {
	const int GWL_EXSTYLE = -20;
	const int WS_EX_NOACTIVATE = 0x08000000;
	const int WS_EX_TOOLWINDOW = 0x00000080;
	const int WM_MOUSEACTIVATE = 0x0021;
	const int MA_ACTIVATE = 1;
	const int MA_NOACTIVATE = 3;
	const int WH_MOUSE_LL = 14;
	const int WH_KEYBOARD_LL = 13;
	const int WM_LBUTTONDOWN = 0x0201;
	const int WM_RBUTTONDOWN = 0x0204;
	const int WM_MBUTTONDOWN = 0x0207;
	const int WM_KEYDOWN = 0x0100;
	const int WM_SYSKEYDOWN = 0x0104;
	const int LLKHF_INJECTED = 0x10;
	const int VK_BACK = 0x08;
	const int VK_RETURN = 0x0D;
	const int VK_SHIFT = 0x10;
	const int VK_CONTROL = 0x11;
	const int VK_MENU = 0x12;
	const int VK_ESCAPE = 0x1B;
	const int VK_SPACE = 0x20;
	const int VK_UP = 0x26;
	const int VK_DOWN = 0x28;
	const int VK_LWIN = 0x5B;
	const int VK_RWIN = 0x5C;
	const uint MONITOR_DEFAULTTONEAREST = 2;
	const uint SWP_NOSIZE = 0x0001;
	const uint SWP_NOMOVE = 0x0002;
	const uint SWP_NOACTIVATE = 0x0010;
	const uint SWP_SHOWWINDOW = 0x0040;
	static readonly IntPtr HwndTopmost = new(-1);

	IntPtr self;
	IntPtr target;
	HwndSource source;
	HookProc mouseproc, keyproc;
	IntPtr mousehook, keyhook;
	bool hooked;

	List<SymEntry> view = new();
	List<SymRow> rows = new();
	int selindex = -1;
	char cat = SymbolCatalog.All;
	int cellcols = 12;
	bool menuopen;

	public SymbolWindow() {
		InitializeComponent();
		SourceInitialized += (_, _) => initwin();
		Closed += (_, _) => {
			unhook();
			source?.RemoveHook(wndproc);
		};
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
		cellcols = calcCols();
		paint(keepsel: false);
		position();
		Show();
		SetWindowPos(self, HwndTopmost, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
		hook();
	}

	public void HidePanel() {
		if (!IsVisible) return;
		var wasactive = IsActive;
		unhook();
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
		cbcatviet.Content = Loc.T("sym.viet");
		cbcatthai.Content = Loc.T("sym.thai");
		cbcatrus.Content = Loc.T("sym.rus");
		cbcatkana.Content = Loc.T("sym.kana");
		cbcatzhuyin.Content = Loc.T("sym.zhuyin");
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
			case Key.Escape:
				e.Handled = true;
				HidePanel();
				break;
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

	void oncell(object sender, RoutedEventArgs e) {
		if (sender is Button b && b.Tag is SymEntry it) insert(it);
	}

	void oncellmenuopen(object sender, ContextMenuEventArgs e) {
		if (sender is Button b && b.Tag is SymEntry it && b.ContextMenu?.Items[0] is MenuItem mi)
			mi.Header = Loc.T(SymbolCatalog.IsFav(it.Text) ? "sym.unfav" : "sym.fav");
		menuopen = true;
	}

	void oncellmenuclose(object sender, ContextMenuEventArgs e) {
		menuopen = false;
	}

	void onfavclick(object sender, RoutedEventArgs e) {
		if (sender is not MenuItem mi || mi.Parent is not ContextMenu cm || cm.PlacementTarget is not Button b || b.Tag is not SymEntry it) return;
		SymbolCatalog.ToggleFav(it.Text);
		paint(keepsel: true);
	}

	void paint(bool keepsel) {
		var keep = keepsel && selindex >= 0 && selindex < view.Count ? view[selindex] : null;
		var q = esearch.Text ?? "";
		var searching = q.Trim().Length > 0;
		view = SymbolCatalog.Filter(q, cat);
		rows = SymbolCatalog.Rows(view, cellcols, !searching);
		lst.Tag = cat != SymbolCatalog.Fav;
		lst.ItemsSource = rows;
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
		scrollto(view[idx]);
		if (!keepsel) lst.ScrollIntoView(rows[0]);
	}

	void select(int idx) {
		if (selindex >= 0 && selindex < view.Count) view[selindex].Sel = false;
		selindex = idx;
		if (idx >= 0 && idx < view.Count) view[idx].Sel = true;
	}

	void move(int delta) {
		if (view.Count == 0) return;
		var next = selindex + delta;
		if (next < 0) next = 0;
		if (next >= view.Count) next = view.Count - 1;
		if (next == selindex) return;
		select(next);
		scrollto(view[next]);
	}

	void scrollto(SymEntry it) {
		if (it == null) return;
		foreach (var row in rows) {
			if (row.Cells == null || row.Cells.Count == 0) continue;
			if (!ReferenceEquals(row.Cells[row.Cells.Count - 1], it) && row.Cells.IndexOf(it) < 0) continue;
			lst.ScrollIntoView(row);
			return;
		}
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

	void appendchar(char ch) {
		var s = esearch.Text ?? "";
		if (s.Length > 200) return;
		esearch.Text = s + ch;
		esearch.CaretIndex = esearch.Text.Length;
	}

	void backspace() {
		var s = esearch.Text ?? "";
		if (s.Length == 0) return;
		var n = char.IsLowSurrogate(s[s.Length - 1]) && s.Length >= 2 && char.IsHighSurrogate(s[s.Length - 2]) ? 2 : 1;
		esearch.Text = s.Substring(0, s.Length - n);
		esearch.CaretIndex = esearch.Text.Length;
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

	void hook() {
		if (hooked) return;
		mouseproc = onmousehook;
		keyproc = onkeyhook;
		var mod = GetModuleHandle(null);
		mousehook = SetWindowsHookEx(WH_MOUSE_LL, mouseproc, mod, 0);
		keyhook = SetWindowsHookEx(WH_KEYBOARD_LL, keyproc, mod, 0);
		if (mousehook == IntPtr.Zero || keyhook == IntPtr.Zero) {
			try { CaptureLog.Info("SymbolWindow hook fail: " + Marshal.GetLastWin32Error()); } catch { }
			unhook();
			return;
		}
		hooked = true;
	}

	void unhook() {
		var m = mousehook;
		var k = keyhook;
		mousehook = IntPtr.Zero;
		keyhook = IntPtr.Zero;
		mouseproc = null;
		keyproc = null;
		hooked = false;
		if (m != IntPtr.Zero) try { UnhookWindowsHookEx(m); } catch { }
		if (k != IntPtr.Zero) try { UnhookWindowsHookEx(k); } catch { }
	}

	IntPtr onmousehook(int code, IntPtr w, IntPtr l) {
		if (code >= 0 && IsVisible && !menuopen) {
			try {
				var msg = w.ToInt32();
				if (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN || msg == WM_MBUTTONDOWN) {
					var x = Marshal.ReadInt32(l);
					var y = Marshal.ReadInt32(l, 4);
					if (!overpoint(x, y) && !(IsActive && imewindow(x, y)))
						Dispatcher.BeginInvoke(new Action(HidePanel), DispatcherPriority.Normal);
				}
			}
			catch { }
		}
		return CallNextHookEx(mousehook, code, w, l);
	}

	IntPtr onkeyhook(int code, IntPtr w, IntPtr l) {
		if (code < 0 || !IsVisible) return CallNextHookEx(keyhook, code, w, l);
		if (GetForegroundWindow() == self) return CallNextHookEx(keyhook, code, w, l);
		try {
			var msg = w.ToInt32();
			if (msg != WM_KEYDOWN && msg != WM_SYSKEYDOWN) return CallNextHookEx(keyhook, code, w, l);
			var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(l);
			if ((info.flags & LLKHF_INJECTED) != 0) return CallNextHookEx(keyhook, code, w, l);
			if (moddown()) return CallNextHookEx(keyhook, code, w, l);
			var vk = (int)info.vkCode;
			if (vk == VK_ESCAPE) {
				Dispatcher.BeginInvoke(new Action(HidePanel), DispatcherPriority.Normal);
				return (IntPtr)1;
			}
			if (vk == VK_BACK) {
				Dispatcher.BeginInvoke(new Action(backspace), DispatcherPriority.Normal);
				return (IntPtr)1;
			}
			if (vk == VK_RETURN) {
				Dispatcher.BeginInvoke(new Action(insertsel), DispatcherPriority.Normal);
				return (IntPtr)1;
			}
			if (vk == VK_UP) {
				Dispatcher.BeginInvoke(new Action(() => move(-cellcols)), DispatcherPriority.Normal);
				return (IntPtr)1;
			}
			if (vk == VK_DOWN) {
				Dispatcher.BeginInvoke(new Action(() => move(cellcols)), DispatcherPriority.Normal);
				return (IntPtr)1;
			}
			var ch = vkchar(vk);
			if (ch != '\0') {
				Dispatcher.BeginInvoke(new Action(() => appendchar(ch)), DispatcherPriority.Normal);
				return (IntPtr)1;
			}
		}
		catch { }
		return CallNextHookEx(keyhook, code, w, l);
	}

	static bool moddown() {
		if ((GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0) return true;
		if ((GetAsyncKeyState(VK_MENU) & 0x8000) != 0) return true;
		if ((GetAsyncKeyState(VK_LWIN) & 0x8000) != 0) return true;
		if ((GetAsyncKeyState(VK_RWIN) & 0x8000) != 0) return true;
		return false;
	}

	static char vkchar(int vk) {
		if (vk >= 0x41 && vk <= 0x5A) return (char)('a' + vk - 0x41);
		if (vk >= 0x30 && vk <= 0x39) return (char)('0' + vk - 0x30);
		if (vk >= 0x60 && vk <= 0x69) return (char)('0' + vk - 0x60);
		return vk switch {
			VK_SPACE => ' ',
			0xBD => '-', 0xBB => '=', 0xBC => ',', 0xBE => '.', 0xBF => '/',
			0xC0 => '`', 0xDB => '[', 0xDC => '\\', 0xDD => ']', 0xDE => '\'',
			0xBA => ';',
			_ => '\0',
		};
	}

	bool overpoint(int x, int y) {
		if (self == IntPtr.Zero) return false;
		if (!GetWindowRect(self, out var rc)) return false;
		return x >= rc.Left && x < rc.Right && y >= rc.Top && y < rc.Bottom;
	}

	static bool imewindow(int x, int y) {
		var h = WindowFromPoint(new POINT { X = x, Y = y });
		if (h == IntPtr.Zero) return false;
		var sb = new StringBuilder(128);
		if (GetClassName(h, sb, sb.Capacity) == 0) return false;
		return sb.ToString() is "IME" or "MSCTFIME UI" or "SoWB_UI" or "SoWB_Status"
			or "Sogou_TSF_UI" or "CiceroUIWndFrame" or "TextInputHostWnd";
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

	delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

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

	[StructLayout(LayoutKind.Sequential)]
	struct KBDLLHOOKSTRUCT {
		public uint vkCode;
		public uint scanCode;
		public uint flags;
		public uint time;
		public IntPtr dwExtraInfo;
	}

	[DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
	[DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
	[DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
	[DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
	[DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
	[DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
	[DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
	[DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT pt);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
	[DllImport("user32.dll")] static extern bool GetCursorPos(out POINT pt);
	[DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT rc);
	[DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
	[DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
	[DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
	[DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
	[DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint tid);
	[DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
	[DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
	[DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
}
