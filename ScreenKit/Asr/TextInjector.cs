using System.Runtime.InteropServices;
using System.Text;
using Forms = System.Windows.Forms;

namespace ScreenKit;

/// <summary>
/// 将文本注入当前焦点窗口：优先 SendInput(Unicode)，失败则剪贴板 Ctrl+V。
/// </summary>
static class TextInjector {
	const int INPUT_KEYBOARD = 1;
	const uint KEYEVENTF_KEYUP = 0x0002;
	const uint KEYEVENTF_UNICODE = 0x0004;
	const uint WM_KEYDOWN = 0x0100;
	const uint WM_KEYUP = 0x0101;
	const uint WM_CHAR = 0x0102;
	const uint SMTO_ABORTIFHUNG = 0x0002;
	const ushort VK_RETURN = 0x0D;

	// x64 上 INPUT 必须按官方布局（type + 对齐 + 与 MOUSEINPUT 同大的 union）
	[StructLayout(LayoutKind.Sequential)]
	struct INPUT {
		public int type;
		public InputUnion u;
	}

	[StructLayout(LayoutKind.Explicit)]
	struct InputUnion {
		[FieldOffset(0)] public MOUSEINPUT mi;
		[FieldOffset(0)] public KEYBDINPUT ki;
		[FieldOffset(0)] public HARDWAREINPUT hi;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct KEYBDINPUT {
		public ushort wVk;
		public ushort wScan;
		public uint dwFlags;
		public uint time;
		public IntPtr dwExtraInfo;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct MOUSEINPUT {
		public int dx;
		public int dy;
		public uint mouseData;
		public uint dwFlags;
		public uint time;
		public IntPtr dwExtraInfo;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct HARDWAREINPUT {
		public uint uMsg;
		public ushort wParamL;
		public ushort wParamH;
	}

	[DllImport("user32.dll", SetLastError = true)]
	static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

	[DllImport("user32.dll")]
	static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	static extern uint GetClipboardSequenceNumber();

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	static extern int GetClassName(IntPtr hwnd, StringBuilder name, int count);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam,
		uint flags, uint timeout, out IntPtr result);

	[DllImport("user32.dll")]
	static extern uint MapVirtualKey(uint code, uint mapType);

	static readonly int InputSize = Marshal.SizeOf(typeof(INPUT));

	/// <summary>
	/// 向前台窗口发 Ctrl+C。剪贴板序号不变，或新内容是空白，视为没有选区，返回空。
	/// 不读原来的剪贴板文字。读完后恢复原剪贴板。
	/// </summary>
	public static string CopySelection() {
		Forms.IDataObject old = null;
		try { old = Forms.Clipboard.GetDataObject(); } catch { }
		var seq = GetClipboardSequenceNumber();
		releasemods();
		Thread.Sleep(30);
		var inputs = new List<INPUT>(4);
		addVk(inputs, (ushort)Forms.Keys.ControlKey, false);
		addVk(inputs, (ushort)Forms.Keys.C, false);
		addVk(inputs, (ushort)Forms.Keys.C, true);
		addVk(inputs, (ushort)Forms.Keys.ControlKey, true);
		if (!flush(inputs)) {
			restoreclip(old);
			return "";
		}
		var text = "";
		var copied = false;
		for (var i = 0; i < 10; i++) {
			Thread.Sleep(30);
			if (GetClipboardSequenceNumber() == seq) continue;
			copied = true;
			try {
				if (Forms.Clipboard.ContainsText())
					text = Forms.Clipboard.GetText() ?? "";
			}
			catch { }
			break;
		}
		restoreclip(old);
		if (!copied || string.IsNullOrWhiteSpace(text)) return "";
		text = text.Trim();
		if (text.Length > 500) text = text.Substring(0, 500);
		return text;
	}

	static void releasemods() {
		var inputs = new List<INPUT>(5);
		addVk(inputs, (ushort)Forms.Keys.ControlKey, true);
		addVk(inputs, (ushort)Forms.Keys.Menu, true);
		addVk(inputs, (ushort)Forms.Keys.ShiftKey, true);
		addVk(inputs, (ushort)Forms.Keys.LWin, true);
		addVk(inputs, (ushort)Forms.Keys.RWin, true);
		flush(inputs);
	}

	static void restoreclip(Forms.IDataObject old) {
		if (old == null) return;
		for (var i = 0; i < 3; i++) {
			try {
				Forms.Clipboard.SetDataObject(old, true);
				return;
			}
			catch { Thread.Sleep(30); }
		}
	}

	/// <summary>向焦点控件注入文本。先 Unicode 按键，失败再用剪贴板粘贴。</summary>
	public static bool TypeText(string text) {
		if (string.IsNullOrEmpty(text)) return true;
		text = text.Replace("\r\n", "\n").Replace('\r', '\n');

		var fg = GetForegroundWindow();
		if (iswezterm(fg) && tryWezText(fg, text)) return true;
		if (trySendInput(text)) return true;
		return tryPasteClipboard(text);
	}

	static bool iswezterm(IntPtr hwnd) {
		if (hwnd == IntPtr.Zero) return false;
		var name = new StringBuilder(64);
		if (GetClassName(hwnd, name, name.Capacity) <= 0) return false;
		return name.ToString() == "org.wezfurlong.wezterm";
	}

	// WezTerm 会丢掉 SendInput 送进去的按键，改把 WM_CHAR/WM_KEYDOWN 直接送到它的窗口
	static bool tryWezText(IntPtr hwnd, string text) {
		try {
			foreach (var ch in text) {
				if (ch == '\n') {
					if (!wezkey(hwnd, VK_RETURN, false)) return false;
					if (!wezkey(hwnd, VK_RETURN, true)) return false;
				}
				else if (!wezmsg(hwnd, WM_CHAR, (IntPtr)(ushort)ch, (IntPtr)1)) return false;
			}
			return true;
		}
		catch (Exception ex) {
			try { CaptureLog.Info("TextInjector.WezText ex: " + ex.Message); } catch { }
			return false;
		}
	}

	static bool wezkey(IntPtr hwnd, ushort vk, bool up) {
		var scan = MapVirtualKey(vk, 4);
		var lp = 1u | ((scan & 0xFFu) << 16);
		if ((scan & 0xFF00u) != 0) lp |= 1u << 24;
		if (up) lp |= (1u << 30) | (1u << 31);
		return wezmsg(hwnd, up ? WM_KEYUP : WM_KEYDOWN, (IntPtr)vk, (IntPtr)lp);
	}

	static bool wezmsg(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp) =>
		SendMessageTimeout(hwnd, msg, wp, lp, SMTO_ABORTIFHUNG, 80, out _) != IntPtr.Zero;

	/// <summary>
	/// 删除焦点处光标左侧 <paramref name="count"/> 个字符（Backspace）。
	/// 用于流式识别改写前文时撤掉已注入内容。
	/// </summary>
	public static bool Backspace(int count) {
		if (count <= 0) return true;
		if (count > 5000) count = 5000;
		try {
			var inputs = new List<INPUT>(Math.Min(count * 2, 128));
			for (int i = 0; i < count; i++) {
				addVk(inputs, (ushort)Forms.Keys.Back, false);
				addVk(inputs, (ushort)Forms.Keys.Back, true);
				if (inputs.Count >= 64) {
					if (!flush(inputs)) return false;
					inputs.Clear();
				}
			}
			return inputs.Count == 0 || flush(inputs);
		}
		catch (Exception ex) {
			try { CaptureLog.Info("TextInjector.Backspace ex: " + ex.Message); } catch { }
			return false;
		}
	}

	static bool trySendInput(string text) {
		try {
			var inputs = new List<INPUT>(Math.Min(text.Length * 2, 512));
			foreach (var ch in text) {
				if (ch == '\n') {
					addVk(inputs, (ushort)Forms.Keys.Return, false);
					addVk(inputs, (ushort)Forms.Keys.Return, true);
				}
				else {
					addUnicode(inputs, ch, false);
					addUnicode(inputs, ch, true);
				}
				if (inputs.Count >= 64) {
					if (!flush(inputs)) return false;
					inputs.Clear();
				}
			}
			if (inputs.Count > 0 && !flush(inputs)) return false;
			return true;
		}
		catch (Exception ex) {
			try { CaptureLog.Info("TextInjector.SendInput ex: " + ex.Message); } catch { }
			return false;
		}
	}

	static bool flush(List<INPUT> inputs) {
		if (inputs == null || inputs.Count == 0) return true;
		var arr = inputs.ToArray();
		var n = SendInput((uint)arr.Length, arr, InputSize);
		if (n != (uint)arr.Length) {
			var err = Marshal.GetLastWin32Error();
			try {
				CaptureLog.Info($"TextInjector.SendInput fail n={n}/{arr.Length} err={err} size={InputSize}");
			}
			catch { }
			return false;
		}
		return true;
	}

	static void addUnicode(List<INPUT> list, char ch, bool up) {
		list.Add(new INPUT {
			type = INPUT_KEYBOARD,
			u = new InputUnion {
				ki = new KEYBDINPUT {
					wVk = 0,
					wScan = ch,
					dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0u),
					time = 0,
					dwExtraInfo = IntPtr.Zero,
				},
			},
		});
	}

	static void addVk(List<INPUT> list, ushort vk, bool up) {
		list.Add(new INPUT {
			type = INPUT_KEYBOARD,
			u = new InputUnion {
				ki = new KEYBDINPUT {
					wVk = vk,
					wScan = 0,
					dwFlags = up ? KEYEVENTF_KEYUP : 0u,
					time = 0,
					dwExtraInfo = IntPtr.Zero,
				},
			},
		});
	}

	static bool tryPasteClipboard(string text) {
		try {
			Forms.IDataObject old = null;
			try { old = Forms.Clipboard.GetDataObject(); } catch { }

			var ok = false;
			for (int i = 0; i < 3 && !ok; i++) {
				try {
					Forms.Clipboard.SetText(text);
					ok = true;
				}
				catch {
					Thread.Sleep(30);
				}
			}
			if (!ok) {
				try { CaptureLog.Info("TextInjector.Clipboard.SetText fail"); } catch { }
				return false;
			}

			var inputs = new List<INPUT>(4);
			addVk(inputs, (ushort)Forms.Keys.ControlKey, false);
			addVk(inputs, (ushort)Forms.Keys.V, false);
			addVk(inputs, (ushort)Forms.Keys.V, true);
			addVk(inputs, (ushort)Forms.Keys.ControlKey, true);
			var sent = flush(inputs);

			Thread.Sleep(40);
			try {
				if (old != null) Forms.Clipboard.SetDataObject(old, true);
			}
			catch { }

			if (!sent) {
				try {
					CaptureLog.Info("TextInjector.Ctrl+V fail fg=" + GetForegroundWindow());
				}
				catch { }
			}
			return sent;
		}
		catch (Exception ex) {
			try { CaptureLog.Info("TextInjector.paste ex: " + ex.Message); } catch { }
			return false;
		}
	}
}
