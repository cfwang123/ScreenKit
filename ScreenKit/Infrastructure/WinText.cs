using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace ScreenKit;

/// <summary>窗口里读到的一条文本。Bounds 是屏幕物理像素，空表示拿不到位置。</summary>
sealed class WinTextLine {
	public string Text = "";
	public Rect Bounds = Rect.Empty;
	public bool Hidden;
	public string Kind = "";
}

/// <summary>一次文本提取的结果。Hidden 的照样收，交给界面决定显不显示。</summary>
sealed class WinTextResult {
	public List<WinTextLine> Lines = new();
	public int Elements;
	public int Ms;
	public bool TimedOut;
	public string Framework = "";
	public string Error = "";
}

/// <summary>
/// 用 UI Automation 读窗口文本：可见范围走 TextPattern，滚动区外和隐藏元素另外收一份；
/// UIA 读不到的老式控件再按子窗口类名补 WM_GETTEXT。
/// </summary>
static class WinText {
	const int MAXELEMENTS = 4000;
	const int MAXENTRY = 4000;
	const int MAXDOCLINES = 500;
	const int MAXDEPTH = 60;
	const int MAXHWND = 2000;
	const int MAXLINES = 2000;
	const uint WM_GETTEXT = 0x000D;
	const uint SMTO_ABORTIFHUNG = 0x0002;

	public static WinTextResult Extract(IntPtr hwnd, Func<bool> abort) {
		var res = new WinTextResult();
		var t0 = Environment.TickCount;
		var seen = new HashSet<string>(StringComparer.Ordinal);
		try {
			var root = AutomationElement.FromHandle(hwnd);
			if (root == null) res.Error = "UI Automation 打不开该窗口";
			else {
				try { res.Framework = root.Current.FrameworkId ?? ""; } catch { }
				walk(root, 0);
			}
		}
		catch (Exception ex) { res.Error = ex.Message; }
		if (!res.TimedOut && res.Error.Length == 0) hwndtext(hwnd);
		res.Ms = Math.Max(0, Environment.TickCount - t0);
		return res;

		void walk(AutomationElement el, int depth) {
			if (el == null || depth > MAXDEPTH) return;
			if (res.Lines.Count >= MAXLINES || ++res.Elements > MAXELEMENTS) return;
			if (abort != null && (res.Elements & 31) == 0 && abort()) {
				res.TimedOut = true;
				return;
			}
			AutomationElement.AutomationElementInformation cur;
			try { cur = el.Current; } catch { return; }
			Rect rc = Rect.Empty;
			var off = true;
			try {
				rc = clean(cur.BoundingRectangle);
				off = cur.IsOffscreen;
			}
			catch { }
			if (!cur.IsPassword) {
				var tp = textpattern(el, cur);
				if (tp != null) {
					adddoc(tp, rc, off);
					return;
				}
				string text = null;
				var kind = "Name";
				if (cur.ControlType == ControlType.Edit) {
					text = value(el);
					if (!string.IsNullOrWhiteSpace(text)) kind = "Value";
				}
				if (string.IsNullOrWhiteSpace(text)) {
					text = cur.Name;
					kind = "Name";
				}
				if (!string.IsNullOrWhiteSpace(text)) add(text, rc, off, kind);
			}
			var walker = TreeWalker.ControlViewWalker;
			AutomationElement child = null;
			try { child = walker.GetFirstChild(el); } catch { }
			while (child != null) {
				walk(child, depth + 1);
				if (res.TimedOut) return;
				AutomationElement next = null;
				try { next = walker.GetNextSibling(child); } catch { }
				child = next;
			}
		}

		void adddoc(TextPattern tp, Rect area, bool areaoff) {
			var have = new HashSet<string>(StringComparer.Ordinal);
			TextPatternRange[] ranges = null;
			try { ranges = tp.GetVisibleRanges(); } catch { }
			var any = false;
			if (ranges != null) {
				foreach (var r in ranges) {
					string t = null;
					var rb = Rect.Empty;
					try {
						t = r.GetText(MAXENTRY);
						rb = union(r.GetBoundingRectangles());
					}
					catch { }
					if (string.IsNullOrWhiteSpace(t)) continue;
					any = true;
					foreach (var ln in split(t)) {
						var k = ln.Trim();
						if (k.Length > 0) have.Add(k);
					}
					add(t, rb.IsEmpty ? area : rb, areaoff, "Text");
				}
			}
			string full = null;
			try { full = tp.DocumentRange.GetText(MAXENTRY * 200); } catch { }
			if (string.IsNullOrWhiteSpace(full)) return;
			if (!any) {
				add(full, area, areaoff, "Text");
				return;
			}
			var rest = new List<string>();
			foreach (var ln in split(full)) {
				var k = ln.Trim();
				if (k.Length == 0 || have.Contains(k)) continue;
				rest.Add(ln);
				if (rest.Count >= MAXDOCLINES) break;
			}
			if (rest.Count == 0) return;
			add(string.Join("\n", rest), area, true, "Doc");
		}

		void add(string text, Rect rc, bool off, string kind) {
			text = text ?? "";
			if (text.Length > MAXENTRY) text = text.Substring(0, MAXENTRY) + "…";
			res.Lines.Add(new WinTextLine {
				Text = text,
				Bounds = rc,
				Hidden = off || rc.IsEmpty,
				Kind = kind,
			});
		}

		void hwndtext(IntPtr root) {
			foreach (var l in res.Lines) seen.Add(norm(l.Text));
			var n = 0;
			try {
				EnumChildWindows(root, (h, _) => {
					if (++n > MAXHWND) return false;
					if (!textclass(classof(h))) return true;
					var t = wmtext(h);
					if (string.IsNullOrWhiteSpace(t)) return true;
					t = t.Trim();
					if (t.Length > MAXENTRY) t = t.Substring(0, MAXENTRY) + "…";
					if (!seen.Add(norm(t))) return true;
					GetWindowRect(h, out var rc);
					add(t, clean(new Rect(rc.Left, rc.Top, Math.Max(0, rc.Right - rc.Left), Math.Max(0, rc.Bottom - rc.Top))),
						!IsWindowVisible(h), "Hwnd");
					return true;
				}, IntPtr.Zero);
			}
			catch { }
		}
	}

	static TextPattern textpattern(AutomationElement el, AutomationElement.AutomationElementInformation cur) {
		if (cur.ControlType != ControlType.Document && cur.ControlType != ControlType.Edit) return null;
		try { return el.TryGetCurrentPattern(TextPattern.Pattern, out var p) ? p as TextPattern : null; }
		catch { return null; }
	}

	static string value(AutomationElement el) {
		try {
			if (!el.TryGetCurrentPattern(ValuePattern.Pattern, out var p) || p is not ValuePattern vp) return null;
			return vp.Current.Value;
		}
		catch { return null; }
	}

	static IEnumerable<string> split(string s) =>
		(s ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

	static string norm(string s) =>
		string.Join(" ", (s ?? "").Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));

	static Rect clean(Rect r) {
		if (r.IsEmpty) return Rect.Empty;
		if (double.IsNaN(r.X) || double.IsNaN(r.Y) || double.IsNaN(r.Width) || double.IsNaN(r.Height)) return Rect.Empty;
		if (double.IsInfinity(r.X) || double.IsInfinity(r.Y) || double.IsInfinity(r.Width) || double.IsInfinity(r.Height)) return Rect.Empty;
		return r.Width <= 0 || r.Height <= 0 ? Rect.Empty : r;
	}

	static Rect union(Rect[] rects) {
		if (rects == null || rects.Length == 0) return Rect.Empty;
		double l = double.MaxValue, t = double.MaxValue, r = double.MinValue, b = double.MinValue;
		foreach (var one in rects) {
			var rc = clean(one);
			if (rc.IsEmpty) continue;
			l = Math.Min(l, rc.Left);
			t = Math.Min(t, rc.Top);
			r = Math.Max(r, rc.Right);
			b = Math.Max(b, rc.Bottom);
		}
		return r <= l || b <= t ? Rect.Empty : new Rect(l, t, r - l, b - t);
	}

	static bool textclass(string cls) {
		if (string.IsNullOrEmpty(cls)) return false;
		return cls.StartsWith("Edit", StringComparison.OrdinalIgnoreCase)
			|| cls.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase)
			|| cls.StartsWith("Static", StringComparison.OrdinalIgnoreCase)
			|| cls.StartsWith("Button", StringComparison.OrdinalIgnoreCase);
	}

	static string classof(IntPtr h) {
		var sb = new StringBuilder(128);
		return GetClassName(h, sb, sb.Capacity) <= 0 ? "" : sb.ToString();
	}

	static string wmtext(IntPtr h) {
		var sb = new StringBuilder(4096);
		var ok = SendMessageTimeout(h, WM_GETTEXT, (IntPtr)sb.Capacity, sb, SMTO_ABORTIFHUNG, 200, out _);
		return ok == IntPtr.Zero ? "" : sb.ToString();
	}

	delegate bool EnumProc(IntPtr hwnd, IntPtr lp);

	[StructLayout(LayoutKind.Sequential)]
	struct RECT {
		public int Left, Top, Right, Bottom;
	}

	[DllImport("user32.dll")]
	static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr lp);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	static extern int GetClassName(IntPtr hwnd, StringBuilder buf, int max);

	[DllImport("user32.dll")]
	static extern bool GetWindowRect(IntPtr hwnd, out RECT rc);

	[DllImport("user32.dll")]
	static extern bool IsWindowVisible(IntPtr hwnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr wp, StringBuilder lp,
		uint flags, uint timeout, out IntPtr result);
}
