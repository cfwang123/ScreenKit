using System.Diagnostics;
using System.Reflection;
using System.Windows.Threading;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using ScreenKit.Json;

namespace ScreenKit;

/// <summary>命令行模式：OCR 图像 / 探测 CUDA（无 GUI）。</summary>
static class Cli {
	const int ATTACH_PARENT_PROCESS = -1;
	const int STD_OUTPUT_HANDLE = -11;
	const int STD_ERROR_HANDLE = -12;

	static StreamWriter log;

	[DllImport("kernel32.dll", SetLastError = true)]
	static extern bool AttachConsole(int dwProcessId);

	[DllImport("kernel32.dll", SetLastError = true)]
	static extern bool AllocConsole();

	[DllImport("kernel32.dll", SetLastError = true)]
	static extern IntPtr GetStdHandle(int nStdHandle);

	[DllImport("user32.dll")]
	static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

	[DllImport("user32.dll")]
	static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

	[DllImport("kernel32.dll")]
	static extern uint GetCurrentThreadId();

	public static bool IsCli(string[] args) {
		if (args == null || args.Length == 0) return false;
		foreach (var a in args) {
			if (a is "--image" or "-i" or "--probe-cuda" or "--list-models" or "--list-tts"
				or "--list-sapi"
				or "--probe-tts-gender" or "--snap" or "--snap-all" or "--record-snap"
				or "--test-tts-sherpa" or "--test-edge-tts" or "--test-chrome-tts" or "--test-chrome-tr" or "--test-chrome-pack" or "--chrome-pack-adopt" or "--test-chrome-host" or "--list-edge-tts"
				or "--test-capture-during-record" or "--test-overlay-during-record"
				or "--test-overlay-layout" or "--test-overlay-span-adj" or "--test-ocr-overlay-fit"
				or "--test-record-avsync" or "--test-gif-record" or "--test-record-codec"
				or "--test-record-cursor"
				or "--test-clipboard-path" or "--test-clipboard-file"
				or "--test-sendfile"
				or "--test-lang"
				or "--test-apk-qr"
				or "--test-img-convert" or "--charart" or "--test-charart" or "--test-vid-convert" or "--test-vid-gif" or "--test-screenshot-dir" or "--test-qr-make" or "--test-rename"
				or "--test-media" or "--test-seek" or "--test-subtitle" or "--test-subtitle-hit" or "--test-karaoke" or "--test-playlist" or "--test-natsort" or "--test-player-clip"
				or "--test-hash" or "--test-codestat" or "--test-codestat-ui" or "--test-texttool" or "--test-fx" or "--test-pwgen" or "--test-fake" or "--test-pinyin" or "--test-hangul" or "--test-ime" or "--test-ime-dict" or "--test-ime-dict-ui" or "--test-ime-key" or "--ime-dict-import" or "--ime-db-clean" or "--ime-ja-expand" or "--test-ime-ja" or "--test-vim-caret" or "--test-ime-caret" or "--test-7za" or "--test-htmlui" or "--test-nettool" or "--test-tls" or "--test-usb" or "--test-sysinfo" or "--test-usbdesc" or "--test-systool" or "--test-fileprobe" or "--test-perfmon" or "--test-httpdbg"
				or "--test-update-notes" or "--test-update-url"
				or "--test-zhconv" or "--test-wincal" or "--test-jpyomi"
				or "--test-wintop" or "--test-sql" or "--test-sqlexport" or "--test-sqlconv" or "--sqlconv" or "--test-autokey" or "--test-fastcopy" or "--test-glyphmod" or "--test-mdread" or "--test-docview" or "--test-doclib" or "--test-portuse" or "--test-midisynth" or "--test-voicerec" or "--test-vmeter" or "--test-cam" or "--test-scicalc" or "--test-note" or "--test-mqtt" or "--test-wsdbg"
				or "--fc-copy" or "--fc-cut" or "--fc-delete" or "--fc-paths"
				or "--fc-symlink" or "--fc-hardlink" or "--fc-size" or "--fc-settings"
				or "--fc-paste" or "--fc-clear" or "--fc-register" or "--fc-unregister"
				or "--test-win-tts"
				or "--test-mem"
				or "--test-mem-win"
				or "--test-scroll-stitch"
				or "--test-mem-load"
				or "--test-ort-lazy"
				or "--test-ort-release"
				or "--test-dict-search" or "--test-dict-bench" or "--test-dict-count" or "--test-dict-conj" or "--test-dict-install" or "--test-dict-sel" or "--test-dict-word" or "--test-dict-tts"
				or "--test-emoji-font" or "--test-emoji-draw" or "--test-symbol-panel"
				or "--conj-json" or "--test-conj-parse"
				or "--test-dict-host" or "--test-dict-tr" or "--test-dict-web" or "--test-selbar"
				or "--test-dict-scroll" or "--test-dict-select"
				or "--test-dict-senseonly"
				or "--test-cast" or "--test-cast-recv" or "--test-aoa"
				or "--test-llm-continue"
				or "--test-llm-chat"
				or "--test-llm-agent"
				or "--test-llm-log"
				or "--test-http-tts"
				or "--test-http-chat"
				or "--test-chat"
				or "--test-rtsp"
				or "--test-rtspsrv"
				or "--test-ftp"
				or "--test-ftp-drag"
				or "--test-ftpsrv"
				or "--test-tftpsrv"
				or "--test-tftpcli"
				or "--test-xfertidy"
				or "--test-udpdbg"
				or "--test-face-overlay"
				or "--help" or "-h" or "/?"
				or "--toast"
				or "--zhconv" or "--pinyin" or "--calendar" or "--jpyomi"
				or "--asr" or "--list-asr"
				or "--translate" or "--translate-file" or "--list-translate"
				or "--list-install" or "--list-tts-install"
				or "--list-face"
				or "--sysdev-scan"
				or "--apply-update" or "--self-update")
				return true;
		}
		return false;
	}

	public static int Run(string[] args) {
		// 自更新：不初始化 CUDA（由 App 入口优先处理；此处兜底）
		if (AppUpdater.IsApplyUpdateArgs(args))
			return AppUpdater.RunApplyUpdate(args);
		for (var i = 0; i < args.Length; i++) {
			if (args[i] != "--sysdev-scan") continue;
			if (i + 2 >= args.Length) return 2;
			return SysDeviceAdmin.RunChild(args[i + 1], args[i + 2]);
		}

		try {
			var o = new OcrOptions();
			AppConfig.LoadInto(o);
			HttpProxy.ApplyFrom(o);
		}
		catch { }
		try { CudaBootstrap.Init(); } catch { }

		ensureconsole();
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		try {
			Console.OutputEncoding = new UTF8Encoding(false);
			Console.InputEncoding = new UTF8Encoding(false);
		}
		catch { }

		try {
			var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cli_last.log");
			log = new StreamWriter(logPath, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)) { AutoFlush = true };
			Out($"# cli_last.log {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
			Out($"# cwd={Environment.CurrentDirectory}");
			Out($"# base={AppDomain.CurrentDomain.BaseDirectory}");
			Out($"# args={string.Join(" ", args)}");
			Out($"# arch={ArchBootstrap.CurrentLabel} Is64BitProcess={Environment.Is64BitProcess}");
		}
		catch { }

		string image = null;
		string models = null;
		string packId = null;
		string winLang = null;
		string variant = null;
		string device = "auto";
		string snapOut = null;
		bool doSnap = false;
		bool doRecordSnap = false;
		bool doTestCaptureDuringRecord = false;
		bool doTestOverlayDuringRecord = false;
		bool doTestRecordAvsync = false;
		bool doTestGifRecord = false;
		bool doTestRecordCodec = false;
		bool doTestRecordCursor = false;
		bool doTestClipboardPath = false;
		bool doTestClipboardFile = false;
		string testRecordCodec = "av1";
		int testRecordRepeat = 1;
		string recordRegion = null; // L,T,W,H 物理像素
		int recordSnapWaitMs = 800;
		int recordAvsyncSec = 10;
		bool noCls = false;
		bool probeTtsGender = false;
		bool doTestTtsSherpa = false;
		bool doTestEdgeTts = false;
		bool doTestChromeTts = false;
		bool doTestChromeTr = false;
		bool doTestChromePack = false;
		bool doTestChromeHost = false;
		bool doChromePackAdopt = false;
		string testChromeTrPair = null;
		string testChromeTrText = "hello world";
		string testTtsModel = null;
		string testEdgeVoice = "zh-CN-XiaoxiaoNeural";
		string testTtsText = "안녕하세요. 한국어 음성 합성 테스트입니다.";
		bool writeConfig = true;
		string onlyTtsModel = null;
		int? detLimit = null;
		int? detPad = null;
		float? boxThresh = null;
		float? detThresh = null;
		string asrAudio = null;
		string asrModel = null;
		string asrLang = "auto";
		string asrDevice = "auto";
		bool asrNoItn = false;
		string translateText = null;
		string translateDir = "zh-en";
		string translateNative = null;
		string translateLearn = null;

		try {
			for (int i = 0; i < args.Length; i++) {
				var a = args[i];
				string Next() {
					if (i + 1 >= args.Length) throw new ArgumentException($"参数 {a} 缺少值");
					return args[++i];
				}
				string Opt() {
					if (i + 1 >= args.Length || args[i + 1].StartsWith("-")) return "";
					return args[++i];
				}
				switch (a) {
					case "--image": case "-i": image = Next(); break;
					case "--charart": return CharArt.View(Next());
					case "--test-charart": return CharArt.Test(Out, Err);
					case "--models": case "-m": models = Next(); break;
					case "--pack": case "-p": packId = Next(); break;
					case "--win-lang": winLang = Next(); break;
					case "--variant": case "-v": variant = Next(); break;
					case "--device": case "-d": device = Next().ToLowerInvariant(); break;
					case "--no-cls": noCls = true; break;
					case "--det-limit": detLimit = int.Parse(Next()); break;
					case "--det-pad": detPad = int.Parse(Next()); break;
					case "--box-thresh": boxThresh = float.Parse(Next()); break;
					case "--det-thresh": detThresh = float.Parse(Next()); break;
					case "--snap": case "--snap-all":
						doSnap = true;
						break;
					case "--record-snap":
						doRecordSnap = true;
						break;
					case "--test-capture-during-record":
						doTestCaptureDuringRecord = true;
						break;
					case "--test-overlay-during-record":
						doTestOverlayDuringRecord = true;
						break;
					case "--test-overlay-layout":
						return runtestoverlaylayout();
					case "--test-overlay-span-adj":
						return runtestoverlayspanadj();
					case "--test-ocr-overlay-fit":
						return testocroverlayfit();
					case "--test-record-avsync":
						doTestRecordAvsync = true;
						if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
							testRecordCodec = Next();
						break;
					case "--test-gif-record":
						doTestGifRecord = true;
						break;
					case "--test-record-codec":
						doTestRecordCodec = true;
						if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
							testRecordCodec = Next();
						break;
					case "--test-record-cursor":
						doTestRecordCursor = true;
						break;
					case "--test-clipboard-path":
						doTestClipboardPath = true;
						break;
					case "--test-clipboard-file":
						doTestClipboardFile = true;
						break;
					case "--repeat":
						testRecordRepeat = int.Parse(Next());
						break;
					case "--region":
						recordRegion = Next();
						break;
					case "--wait-ms":
						recordSnapWaitMs = int.Parse(Next());
						break;
					case "--seconds":
						recordAvsyncSec = int.Parse(Next());
						break;
					case "--out": case "-o":
						snapOut = Next();
						break;
					case "--list-models":
					return listmodels();
				case "--list-tts":
					return listtts();
				case "--list-sapi":
					return listsapi();
				case "--list-edge-tts":
					return listedgettvoices();
				case "--list-asr":
					return listasr();
				case "--list-face":
					return listface();
				case "--test-face-overlay":
					return testfaceoverlay();
				case "--test-llm-continue":
					return runtestllmcontinue();
				case "--test-llm-log":
					return testllmlog();
				case "--test-llm-chat":
					return runtestllmchat();
				case "--test-llm-agent":
					return runtestllmagent();
				case "--test-http-tts":
					return runtesthttptts();
				case "--test-http-chat":
					return runtesthttpchat();
				case "--test-chat":
					return ChatRoom.Test(Out, Err);
				case "--test-rtsp":
					return RtspFwd.Test(Out, Err);
				case "--test-ftp":
					return testftp(args, i);
				case "--test-ftp-drag":
					return testftpdrag(args, i);
				case "--test-ftpsrv":
					return testftpsrv();
				case "--test-tftpsrv":
					return testtftpsrv();
				case "--test-tftpcli":
					return testtftpcli();
				case "--test-xfertidy":
					return testxfertidy();
				case "--test-rtspsrv":
					return RtspTestSrv.Test(Out, Err);
				case "--test-sendfile":
					return testsendfile();
				case "--test-lang":
					return testlang();
				case "--test-apk-qr":
					return testapkqr();
				case "--test-img-convert":
					return testimgconvert();
				case "--test-vid-convert":
					return testvidconvert();
				case "--test-media": {
					MediaTest.Attach(Out, Err);
					var mf = i + 1 < args.Length ? args[i + 1] : "";
					return MediaTest.Media(mf);
				}
				case "--test-seek": {
					MediaTest.Attach(Out, Err);
					var kf = i + 1 < args.Length ? args[i + 1] : "";
					var kt = i + 2 < args.Length && double.TryParse(args[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var kd) ? kd : -1;
					return MediaTest.SeekTest(kf, kt);
				}
				case "--test-subtitle": {
					MediaTest.Attach(Out, Err);
					var sf = i + 1 < args.Length ? args[i + 1] : "";
					return MediaTest.Subtitle(sf);
				}
				case "--test-subtitle-hit": {
					MediaTest.Attach(Out, Err);
					var hf = i + 1 < args.Length ? args[i + 1] : "";
					var ci = i + 2 < args.Length && int.TryParse(args[i + 2], out var c1) ? c1 : 0;
					var ch = i + 3 < args.Length && int.TryParse(args[i + 3], out var c2) ? c2 : 0;
					return MediaTest.Hit(hf, ci, ch);
				}
				case "--test-karaoke": {
					MediaTest.Attach(Out, Err);
					var kf = i + 1 < args.Length ? args[i + 1] : "";
					var kt = i + 2 < args.Length && double.TryParse(args[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var kd) ? kd : -1;
					return MediaTest.KaraokeTest(kf, kt);
				}
				case "--test-playlist": {
					MediaTest.Attach(Out, Err);
					var pd = i + 1 < args.Length ? args[i + 1] : "";
					return MediaTest.PlaylistTest(pd);
				}
				case "--test-player-clip": {
					MediaTest.Attach(Out, Err);
					var cf = i + 1 < args.Length ? args[i + 1] : "";
					var cs = i + 2 < args.Length && double.TryParse(args[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var cd0) ? cd0 : -1;
					var ce = i + 3 < args.Length && double.TryParse(args[i + 3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var cd1) ? cd1 : -1;
					var cl = i + 4 < args.Length && double.TryParse(args[i + 4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var cd2) ? cd2 : -1;
					return MediaTest.ClipTest(cf, cs, ce, cl);
				}
				case "--test-natsort":
					MediaTest.Attach(Out, Err);
					return MediaTest.SortTest();
				case "--test-vid-gif":
					return testvidgif();
				case "--test-screenshot-dir":
					return testscreenshotdir();
				case "--test-qr-make":
					return testqrmake();
				case "--test-rename":
					return testrename();
				case "--test-hash":
					return testhash();
				case "--test-codestat":
					return testcodestat();
				case "--test-codestat-ui":
					return testcodestatui();
				case "--test-texttool":
					return testtexttool();
				case "--test-fx":
					return testfx();
				case "--test-pwgen":
					return testpwgen();
				case "--test-fake":
					return testfake();
				case "--test-pinyin":
					return testpinyin();
				case "--test-hangul":
					return testhangul();
				case "--test-ime":
					return testime();
				case "--test-ime-dict":
					return testimedic();
				case "--test-ime-dict-ui":
					return testimedictui();
				case "--test-ime-key":
					return testimekey();
				case "--test-ime-caret":
					return testimecaret();
				case "--ime-dict-import":
					return imedictimport(Next(), Next());
				case "--ime-db-clean":
					return imedbclean(Opt(), Opt());
				case "--ime-ja-expand":
					return imejaexpand();
				case "--test-ime-ja":
					return testimeja();
				case "--test-vim-caret":
					return testvimcaret();
				case "--test-7za":
					return test7za();
				case "--test-htmlui":
					return testhtmlui();
				case "--test-nettool":
					return testnettool();
				case "--test-usb":
					return testusb();
				case "--test-sysinfo":
					return testsysinfo();
				case "--test-usbdesc":
					return testusbdesc();
				case "--test-tls":
					return testtls(args);
				case "--test-systool":
					return SysTool.Test(Out, Err);
				case "--test-fileprobe":
					return FileProbe.Test(Out, Err);
				case "--test-perfmon":
					if (PerfMon.Test(Out, Err) != 0) return 1;
					return PerfMonWindow.Check(Out, Err);
				case "--test-httpdbg":
					return testhttpdbg();
				case "--test-update-notes":
					return testupdatenotes();
				case "--test-update-url":
					return testupdateurl(args);
				case "--test-zhconv":
					return testzhconv();
				case "--test-wincal":
					return testwincal();
				case "--test-jpyomi":
					return testjpyomi();
				case "--test-wintop":
					return testwintop();
				case "--test-sql":
					return testsql();
				case "--test-sqlexport":
					return testsqlexport(args, i);
				case "--test-sqlconv":
					return testsqlconv();
				case "--sqlconv":
					return sqlconvfile(args, i);
				case "--test-autokey":
					return testautokey();
				case "--test-fastcopy":
					return testfastcopy();
				case "--test-glyphmod":
					return testglyphmod();
				case "--test-mdread":
					return testmdread(Opt());
				case "--test-docview":
					return testdocview(args, i);
				case "--test-doclib":
					return testdoclib(args, i);
				case "--test-portuse":
					return testportuse();
				case "--test-midisynth":
					return testmidisynth();
				case "--test-voicerec":
					return testvoicerec();
				case "--test-vmeter":
					return testvmeter();
				case "--test-cam":
					return testcam();
				case "--test-scicalc":
					return testscicalc();
				case "--test-note":
					return testdesknote();
				case "--test-mqtt":
					return testmqtt();
				case "--test-wsdbg":
					return testwsdbg();
				case "--fc-copy":
				case "--fc-cut":
				case "--fc-delete":
				case "--fc-paths":
				case "--fc-symlink":
				case "--fc-hardlink":
				case "--fc-size":
				case "--fc-settings":
				case "--fc-paste":
				case "--fc-clear":
				case "--fc-register":
				case "--fc-unregister":
					return FastCopy.RunShell(args);
				case "--test-win-tts":
					return testwintts();
				case "--test-mem":
					return testmem();
				case "--test-mem-win":
					return testmemwin();
				case "--test-scroll-stitch":
					return testscrollstitch();
				case "--test-mem-load":
					string memFeat = null;
					string memDev = null;
					if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
						memFeat = Next();
					if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
						memDev = Next();
					return MemLoadTest.Run(memFeat, memDev);
				case "--test-ort-lazy":
					return testortlazy();
				case "--test-ort-release":
					return testortrelease();
				case "--test-dict-search":
					if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
						return testdict(Next());
					return testdict(null);
				case "--test-dict-bench": {
					var bq = Next();
					var bn = 1000;
					if (i + 1 < args.Length && int.TryParse(args[i + 1], out var bv)) { Next(); bn = bv; }
					var bd = i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-' ? Next() : "";
					return testdictbench(bq, bn, bd);
				}
				case "--test-dict-count":
					return testdictcount(args, i);
				case "--test-dict-conj": {
					var cw = Next();
					var ck = i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-' ? Next() : null;
					var cr = i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-' ? Next() : null;
					return testdictconj(cw, ck, cr);
				}
				case "--test-conj-parse": {
					var pw = Next();
					var pl = i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-' ? Next() : "auto";
					var pu = i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-' ? Next() : "zh";
					return testconjparse(pw, pl, pu);
				}
				case "--conj-json": {
					var jl = "ja";
					if (i + 1 < args.Length && args[i + 1] is "ja" or "ko" or "en" or "ru") jl = Next();
					var jp = "conj-export.json";
					var jw = new List<string>();
					while (i + 1 < args.Length) {
						var v = args[i + 1];
						if (v.Length == 0 || v[0] == '-') break;
						i++;
						if (jw.Count == 0 && v.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) jp = v;
						else jw.Add(v);
					}
					return ConjJsonExport.Run(jl, jp, jw, Out);
				}
				case "--test-dict-install":
					return testdictinstall();
				case "--test-emoji-font":
					return testemojifont();
				case "--test-emoji-draw": {
					var dir = Opt();
					var size = 64;
					if (i + 1 < args.Length && int.TryParse(args[i + 1], out var sz) && sz >= 8) { i++; size = sz; }
					return testemojidraw(dir, size);
				}
				case "--test-symbol-panel":
					return testsymbolpanel(Opt());
				case "--test-dict-sel":
					return testselcopy();				case "--test-dict-word":
					return testdictword();
				case "--test-dict-host":
					return testdicthost();
				case "--test-dict-scroll":
					return testdictscroll(Opt());
				case "--test-dict-select":
					return testdictselect(Opt());
				case "--test-dict-senseonly":
					return testdictsenseonly(args, i);
				case "--test-selbar":
					return SelBar.Test(Out);
				case "--test-dict-tr":
					return testdicttr();
				case "--test-dict-tts":
					return DictTts.TestCache();
				case "--test-dict-web":
					return testdictweb();
				case "--test-cast":
					return testcast();
				case "--test-cast-recv":
					return testcastrecv();
				case "--test-aoa":
					return testaoa();
				case "--list-install":
					return listinstall();
				case "--test-udpdbg":
					return testudpdbg();
				case "--list-tts-install":
					return listttsinstall();
				case "--asr":
					asrAudio = Next();
					break;
				case "--asr-model":
					asrModel = Next();
					break;
				case "--asr-lang":
					asrLang = Next();
					break;
				case "--asr-device":
					asrDevice = Next().ToLowerInvariant();
					break;
				case "--asr-no-itn":
					asrNoItn = true;
					break;
				case "--probe-tts-gender":
						probeTtsGender = true;
						break;
					case "--test-tts-sherpa":
						doTestTtsSherpa = true;
						testTtsModel = Next();
						break;
					case "--test-edge-tts":
						doTestEdgeTts = true;
						if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
							testEdgeVoice = Next();
						break;
					case "--test-chrome-tts":
						doTestChromeTts = true;
						break;
					case "--test-chrome-tr":
						doTestChromeTr = true;
						if (i + 1 < args.Length && args[i + 1].Length > 2 && args[i + 1][0] != '-') {
							testChromeTrPair = Next();
							if (i + 1 < args.Length && args[i + 1].Length > 0 && args[i + 1][0] != '-')
								testChromeTrText = Next();
						}
						break;
					case "--test-chrome-pack":
						doTestChromePack = true;
						break;
					case "--chrome-pack-adopt":
						doChromePackAdopt = true;
						break;
					case "--test-chrome-host":
						doTestChromeHost = true;
						break;
					case "--tts-text":
						testTtsText = Next();
						break;
					case "--no-write-config":
						writeConfig = false;
						break;
					case "--only-model":
						onlyTtsModel = Next();
						break;
					case "--probe-cuda":
						return probecuda();
					case "--list-translate":
						return listtranslate();
					case "--translate":
						translateText = Next();
						break;
					case "--translate-file":
						translateText = File.ReadAllText(Next(), Encoding.UTF8);
						break;
					case "--tr-dir":
						translateDir = Next().ToLowerInvariant();
						break;
					case "--tr-native":
						translateNative = Next();
						break;
					case "--tr-learn":
						translateLearn = Next();
						break;
					case "--help": case "-h": case "/?":
						printhelp();
						return 0;
					case "--toast":
						return runtoast(args, i);
					case "--zhconv":
						return runzhconv(args, i);
					case "--pinyin":
						return runpinyin(args, i);
					case "--calendar":
						return runcalendar(args, i);
					case "--jpyomi":
						return runjpyomi(args, i);
					default:
						if (a.StartsWith("-")) {
							Err($"未知参数: {a}");
							printhelp();
							return 2;
						}
						// 位置参数当图片
						image ??= a;
						break;
				}
			}
		}
		catch (Exception ex) {
			Err(ex.Message);
			printhelp();
			return 2;
		}

		if (doSnap) {
			try {
				return runsnap(snapOut);
			}
			catch (Exception ex) {
				Err($"截图失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doRecordSnap) {
			try {
				return runrecordsnap(snapOut, recordRegion, recordSnapWaitMs);
			}
			catch (Exception ex) {
				Err($"录屏截图失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestCaptureDuringRecord) {
			try {
				return runtestcaptureduringrecord(snapOut, recordRegion, recordSnapWaitMs);
			}
			catch (Exception ex) {
				Err($"录屏中截屏管线测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestOverlayDuringRecord) {
			try {
				return runtestoverlayduringrecord(recordRegion, recordSnapWaitMs);
			}
			catch (Exception ex) {
				Err($"录屏中遮罩测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestRecordAvsync) {
			try {
				return runtestrecordavsync(snapOut, recordRegion, recordAvsyncSec, testRecordCodec);
			}
			catch (Exception ex) {
				Err($"录屏音画同步测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestGifRecord) {
			try {
				// --seconds 未指定时默认录 2 秒（勿复用 avsync 默认 10）
				var gifSec = args.Any(a => a == "--seconds") ? Math.Max(1, recordAvsyncSec) : 2;
				return runtestgifrecord(snapOut, recordRegion, gifSec);
			}
			catch (Exception ex) {
				Err($"GIF 录屏测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestRecordCursor) {
			try {
				return RecordCursorTest.Run(snapOut, Out);
			}
			catch (Exception ex) {
				Err($"录屏鼠标叠加测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestRecordCodec) {
			try {
				var sec = args.Any(a => a == "--seconds") ? Math.Max(1, recordAvsyncSec) : 2;
				return RecordCodecTest.Run(testRecordCodec, snapOut, recordRegion, sec, testRecordRepeat, Out);
			}
			catch (Exception ex) {
				Err($"录屏编码测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (doTestClipboardFile) {
			try {
				return runtestclipboardfile();
			}
			catch (Exception ex) {
				Err($"剪贴板图片为文件测试失败: {ex.Message}");
				return 1;
			}
		}

		if (doTestClipboardPath) {
			try {
				return runtestclipboardpath();
			}
			catch (Exception ex) {
				Err($"剪贴板路径测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (probeTtsGender) {
			try {
				return probeTtsGenderRun(device, writeConfig, onlyTtsModel);
			}
			catch (Exception ex) {
				Err($"TTS 性别探测失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
		}

		if (doTestTtsSherpa) {
			try {
				return runtestttssherpa(testTtsModel, testTtsText, device);
			}
			catch (Exception ex) {
				Err($"Sherpa TTS 测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
		}

		if (doTestEdgeTts) {
			try {
				return runtestedgetts(testEdgeVoice, testTtsText);
			}
			catch (Exception ex) {
				Err($"Edge 在线 TTS 测试失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
		}

		if (doChromePackAdopt) {
			Out("=== Chrome 翻译模型从本机 Chrome 补回 ===");
			var n = ChromePack.AdoptMissing(s => Out("  " + s));
			Out(n > 0 ? $"OK 补回 {n} 个模型" : "没有可补回的模型（本机 Chrome 里没有同版本）");
			return 0;
		}

		if (doTestChromeTts) {
			var code = ChromeTts.Test();
			if (code == 0) Out($"OK chrome voices={ChromeTts.Voices.Count}");
			else Err("FAIL chrome tts");
			return code;
		}

		if (doTestChromeTr) {
			var code = ChromeTr.Test();
			if (code != 0) {
				Err("FAIL chrome tr");
				return code;
			}
			if (testChromeTrPair != null) {
				var bits = (testChromeTrPair ?? "").Split('-');
				var from = bits.Length > 0 ? bits[0] : "en";
				var to = bits.Length > 1 ? bits[1] : "zh";
				Out($"翻译 {from} → {to} …");
				code = ChromeTr.TestTranslate(from, to, testChromeTrText);
				if (code == 0) Out($"OK chrome tr {from} → {to}");
				else Err($"FAIL chrome tr {from} → {to}");
				return code;
			}
			Out("OK chrome tr");
			return code;
		}

		if (doTestChromePack) {
			var code = ChromePack.Test();
			if (code == 0) Out("OK chrome pack");
			else Err("FAIL chrome pack");
			return code;
		}

		if (doTestChromeHost) {
			var code = ChromeHost.Test();
			if (code != 0) {
				Err("FAIL chrome host");
				return code;
			}
			code = ChromeHost.TestLive();
			if (code == 0) Out("OK chrome host");
			else Err("FAIL chrome host");
			return code;
		}

		if (translateText != null) {
			try {
				return runtranslate(translateText, translateDir, device, translateNative, translateLearn);
			}
			catch (Exception ex) {
				Err($"翻译失败: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (!string.IsNullOrWhiteSpace(asrAudio)) {
			try {
				return runasr(asrAudio, asrModel, asrLang, asrDevice, asrNoItn);
			}
			catch (Exception ex) {
				Err($"ASR 错误: {ex.Message}");
				Err(ex.ToString());
				return 1;
			}
			finally {
				try { log?.Dispose(); } catch { }
			}
		}

		if (string.IsNullOrWhiteSpace(image)) {
			printhelp();
			return 2;
		}

		try {
			return runocr(image, models, packId, variant, device, noCls, detLimit, detPad, boxThresh, detThresh, winLang);
		}
		catch (Exception ex) {
			Err($"错误: {ex.Message}");
			Err(ex.ToString());
			return 1;
		}
		finally {
			try { log?.Dispose(); } catch { }
		}
	}

	static int runocr(string image, string models, string packId, string variant, string device, bool noCls,
		int? detLimit, int? detPad, float? boxThresh, float? detThresh, string winLang = null) {
		image = Path.GetFullPath(image);
		if (!File.Exists(image)) {
			Err($"图像不存在: {image}");
			return 1;
		}

		var opt = buildoptions(models, packId, variant, device, noCls, detLimit, detPad, boxThresh, detThresh);
		if (!string.IsNullOrWhiteSpace(winLang)) opt.WinOcrLangs = winLang.Trim();
		Out($"模型包: {opt.ModelPackId}");
		Out($"变体: {opt.ModelVariant}");
		Out($"模型目录: {opt.ModelsDir}");
		Out($"图像: {image}");
		Out($"设备: {device}");
		Out($"det: limit={opt.DetLimitSideLen} pad={opt.DetPadding} thresh={opt.DetThresh} box={opt.DetBoxThresh} dilate={opt.DetUseDilation}");

		OcrResult result;
		if (WinOcr.Is(opt)) {
			Out($"Windows OCR 语言: {opt.WinOcrLangs}");
			var t0 = Environment.TickCount;
			result = WinOcr.RecognizeFile(opt, image);
			result.LoadMs = 0;
			Out($"会话就绪: model={result.ModelLabel}, device={result.DeviceUsed}, load={Environment.TickCount - t0}ms");
		}
		else {
			var tLoad0 = Environment.TickCount;
			using var engine = new OcrEngine(opt);
			var loadMs = Environment.TickCount - tLoad0;
			Out($"会话就绪: model={engine.ModelLabel}, device={engine.DeviceUsed}, load={loadMs}ms");
			result = engine.Run(image);
			result.LoadMs = loadMs;
		}

		Out($"识别完成: lines={result.Lines.Count}, infer={result.InferMs}ms, device={result.DeviceUsed}");
		Out("---");
		if (result.Lines.Count == 0) {
			Out("(无文本)");
		}
		else {
			for (int i = 0; i < result.Lines.Count; i++) {
				var ln = result.Lines[i];
				var box = string.Join(" ", ln.Box.Select(p => $"{p.X:F0},{p.Y:F0}"));
				Out($"[{i}] score={ln.Score:F3} box=[{box}] {ln.Text}");
			}
			Out("---");
			Out(result.FullText);
		}
		return 0;
	}

	static int listmodels() {
		try {
			var opt = new OcrOptions();
			AppConfig.LoadInto(opt);
			Loc.SetFromConfig(opt.UiLang);
		}
		catch { }
		var packs = ModelCatalog.Scan();
		Out("=== 可用模型包 ===");
		if (packs.Count == 0)
			Out("(无 ONNX 模型包)");
		foreach (var p in packs) {
			Out($"[{p.Id}] {p.DisplayName}");
			Out($"  目录: {p.Dir}");
			foreach (var v in p.Variants)
				Out($"  - {v.DisplayName}  (det={v.DetFile}, rec={v.RecFile})");
		}
		var win = WinOcr.Pack();
		Out($"[{win.Id}] {win.DisplayName}");
		var langs = WinOcr.Languages();
		if (langs.Count == 0)
			Out("  (本机无 Windows OCR 语言)");
		else {
			foreach (var lang in langs)
				Out($"  - {lang.Tag}  {lang.Name}");
		}
		if (packs.Count == 0 && langs.Count == 0) {
			Err("未发现模型包");
			return 1;
		}
		return 0;
	}

	static int listtts() {
		Out("=== TTS 模型扫描 ===");
		Out($"ModelsRoot={TtsModelScanner.ModelsRoot()}");
		Out($"Exists={Directory.Exists(TtsModelScanner.ModelsRoot())}");
		var list = TtsModelScanner.Scan();
		Out($"Count={list.Count}");
		if (list.Count == 0) {
			Err("未发现 TTS 模型（请放到程序目录 ttsmodels）");
			return 1;
		}
		foreach (var m in list) {
			Out($"  [{m.Type}] {m.DisplayName} lang={m.Lang} gender={m.Gender} vol={m.Volume} speakers={m.Speakers.Count}");
			foreach (var s in m.Speakers.Take(8))
				Out($"      id={s.Id} {s.DisplayName}  [lang={s.Lang} gender={s.Gender}]");
			if (m.Speakers.Count > 8)
				Out($"      ... +{m.Speakers.Count - 8} more");
		}
		return 0;
	}

	static int runtestttssherpa(string modelName, string text, string device) {
		var models = TtsModelScanner.Scan();
		var model = models.FirstOrDefault(m =>
			string.Equals(m.DisplayName, modelName, StringComparison.OrdinalIgnoreCase))
			?? models.FirstOrDefault(m => Compat.Contains(m.DisplayName, modelName, StringComparison.OrdinalIgnoreCase));
		if (model == null) throw new ArgumentException("未找到 TTS 模型: " + modelName);
		var mode = device switch {
			"gpu" or "cuda" => TtsComputeMode.Gpu,
			"cpu" => TtsComputeMode.Cpu,
			"igpu" or "dml" or "directml" => TtsComputeMode.Igpu,
			_ => TtsComputeMode.Auto,
		};
		Out($"模型: {model.DisplayName} · lang={model.Lang} · request={mode}");
		using var engine = new TtsEngine { Mode = mode };
		engine.LoadModel(model);
		var (samples, sampleRate) = engine.Synthesize(text, 0, 1f, false);
		if (samples == null || samples.Length == 0 || sampleRate <= 0)
			throw new InvalidOperationException("合成结果为空");
		Out($"OK provider={engine.Provider} sampleRate={sampleRate} samples={samples.Length} "
			+ $"seconds={samples.Length / (double)sampleRate:F2}");
		if (!string.IsNullOrEmpty(engine.GpuFallbackReason))
			Out("Fallback: " + engine.GpuFallbackReason);
		var before = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
		engine.UnloadSafe();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		CudaBootstrap.ReleaseNow();
		var after = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
		Out($"mem heavy={CudaBootstrap.HeavyMapped()} priv={before} -> {after}");
		if (CudaBootstrap.HeavyMapped()) {
			Err("FAIL: CUDA 库仍映射");
			return 2;
		}
		return 0;
	}

	static int listedgettvoices() {
		using var edge = new EdgeOnlineTts();
		var voices = edge.LoadVoicesAsync(CancellationToken.None).GetAwaiter().GetResult();
		Out($"=== Edge 在线语音 · Count={voices.Count} ===");
		foreach (var voice in voices)
			Out($"{voice.Key} · {voice.Culture} · {voice.Gender}");
		return voices.Count > 0 ? 0 : 1;
	}

	static int runtestedgetts(string voice, string text) {
		using var edge = new EdgeOnlineTts();
		var voices = edge.LoadVoicesAsync(CancellationToken.None).GetAwaiter().GetResult();
		if (!edge.SelectVoice(voice))
			throw new ArgumentException($"未找到 Edge 在线语音: {voice}（目录共 {voices.Count} 个）");
		edge.SetRateVolume(1, 100);
		var (samples, sampleRate) = edge.Synthesize(text).GetAwaiter().GetResult();
		if (samples == null || samples.Length == 0 || sampleRate <= 0)
			throw new InvalidOperationException("合成结果为空");
		Out($"OK voice={voice} sampleRate={sampleRate} samples={samples.Length} "
			+ $"seconds={samples.Length / (double)sampleRate:F2}");
		return 0;
	}

	/// <summary>列出本进程 SAPI +（x64 时）经 x86 Web 的 32 位发音人。</summary>
	static int listsapi() {
		Out("=== SAPI 本进程语音 ===");
		Out($"ProcessArch={ArchBootstrap.CurrentLabel} Is64BitProcess={Environment.Is64BitProcess}");
		var nLocal = 0;
		try {
			using var sapi = new SapiTts();
			var voices = sapi.Voices;
			nLocal = voices.Count;
			Out($"Count={nLocal}");
			foreach (var v in voices) {
				var cult = v.Culture?.Name ?? "";
				Out($"  [local] {v.Name}  culture={cult} gender={v.Gender} age={v.Age}");
			}
		}
		catch (Exception ex) {
			Err("本进程枚举失败: " + ex.Message);
		}

		if (Environment.Is64BitProcess) {
			Out("=== SAPI x86 Web 语音（按需启动 x86host.exe）===");
			if (!SapiX86Client.ExeAvailable) {
				Out("未找到 x86host.exe，跳过 x86 列表");
			}
			else {
				try {
					var x86 = SapiX86Client.ListVoices();
					Out($"Count={x86.Count}");
					foreach (var v in x86)
						Out($"  [x86] {v.Name}  culture={v.Culture} gender={v.Gender} lang={v.Lang}");
				}
				catch (Exception ex) {
					Err("x86host 枚举失败: " + ex.Message);
				}
			}
		}
		return nLocal > 0 ? 0 : 1;
	}

	static int listasr() {
		Out("=== ASR 模型扫描 ===");
		Out($"ModelsRoot={AsrModelScanner.ModelsRoot()}");
		Out($"Exists={Directory.Exists(AsrModelScanner.ModelsRoot())}");
		var list = AsrModelScanner.Scan();
		list.AddRange(WindowsAsr.Scan());
		Out($"Count={list.Count}");
		if (list.Count == 0) {
			Err("未发现 Sherpa 模型或 Windows 系统语音识别器");
			return 1;
		}
		foreach (var m in list) {
			if (m.IsWindows)
				Out($"  [Windows] {m.DisplayName} culture={m.Culture} id={m.SystemRecognizerId}");
			else
				Out($"  [{m.Type}] {m.DisplayName} sr={m.SampleRate} dir={m.ModelDir}");
		}
		return 0;
	}

	static int listface() {
		Out("=== 人脸模型扫描 ===");
		Out($"ModelsRoot={FaceModels.ModelsRoot()}");
		Out($"Exists={Directory.Exists(FaceModels.ModelsRoot())}");
		var onnx = FaceModels.ListOnnx();
		Out($"Count={onnx.Count}");
		if (onnx.Count == 0) {
			Err("未发现人脸 ONNX（请放到程序目录 facemodels）");
			return 1;
		}
		Out("检测: " + string.Join(", ", FaceModels.DetModels(onnx)));
		Out("识别: " + string.Join(", ", FaceModels.RegModels(onnx)));
		Out("关键点: " + string.Join(", ", FaceModels.LmkModels(onnx)));
		Out("属性: " + string.Join(", ", FaceModels.AttrModels(onnx)));
		foreach (var n in onnx)
			Out("  " + n);
		return 0;
	}

	/// <summary>用 GDI+ 在 Bitmap 上写「女 22岁」。不加载 OpenCV。</summary>
	static int testfaceoverlay() {
		Out("=== 人脸叠加中文 --test-face-overlay ===");
		const string label = "女 22岁";
		using var bmp = new System.Drawing.Bitmap(400, 80, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
		using (var g = System.Drawing.Graphics.FromImage(bmp))
			g.Clear(System.Drawing.Color.FromArgb(255, 30, 30, 30));
		var fontName = ImageUtil.Putcjk(bmp, label, 16, 56) ?? "";
		Out("font=" + fontName);
		bool cjkFont = fontName.IndexOf("YaHei", StringComparison.OrdinalIgnoreCase) >= 0
			|| fontName.Contains("雅黑") || fontName.Contains("黑体")
			|| fontName.IndexOf("SimHei", StringComparison.OrdinalIgnoreCase) >= 0;
		if (!cjkFont) {
			Err("未找到中文字体（微软雅黑/黑体），实际=" + fontName);
			return 1;
		}
		int ink = countargbink(bmp, 30);
		Out($"ink={ink}");
		var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log");
		Directory.CreateDirectory(dir);
		var path = Path.Combine(dir, "face_overlay_cjk.png");
		bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
		Out("saved " + path);
		if (ink < 200) {
			Err("中文像素过少，可能未画出");
			return 1;
		}
		Out("=== OK：人脸叠加中文 ===");
		return 0;
	}

	static int countargbink(System.Drawing.Bitmap bmp, int bg) {
		int n = 0;
		var rect = new System.Drawing.Rectangle(0, 0, bmp.Width, bmp.Height);
		var data = bmp.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly,
			System.Drawing.Imaging.PixelFormat.Format32bppArgb);
		try {
			int stride = data.Stride;
			var buf = new byte[stride * bmp.Height];
			System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
			for (int y = 0; y < bmp.Height; y++) {
				int row = y * stride;
				for (int x = 0; x < bmp.Width; x++) {
					int i = row + x * 4;
					if (Math.Abs(buf[i] - bg) > 8 || Math.Abs(buf[i + 1] - bg) > 8 || Math.Abs(buf[i + 2] - bg) > 8)
						n++;
				}
			}
		}
		finally { bmp.UnlockBits(data); }
		return n;
	}

	/// <summary>列出应用内「安装功能」目录项与安装状态、镜像策略。</summary>
	static int listinstall() {
		Out("=== 安装功能目录 ===");
		Out(FeatureInstaller.MirrorHint());
		Out($"PreferCn={FeatureInstaller.PreferCnMirrors()}");
		Out($"BaseDir={FeatureInstaller.BaseDir}");
		// 样例：GitHub URL 展开顺序
		var sample = FeatureInstaller.ExpandUrls(
			"https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx");
		Out("GitHub URL 展开:");
		foreach (var u in sample)
			Out("  " + u);
		var list = FeatureInstaller.BuildCatalog();
		Out($"Items={list.Count}");
		foreach (var it in list)
			Out($"  [{it.StateText}] {(it.Selected ? "x" : " ")} {it.SizeText,-12} {it.Title}  ({it.Id})");
		var tree = FeaturePick.BuildTree();
		FeaturePick.ApplyInstalled(tree);
		FeaturePick.RefreshDiff(tree);
		FeaturePick.DiffSelection(tree, out var addN, out var addSz, out var delN, out var delSz);
		Out($"Pick installed add={addN}/{FeatureInstaller.FormatBytes(addSz)} del={delN}/{FeatureInstaller.FormatBytes(delSz)}");
		void dumptree(IEnumerable<FeaturePickNode> nodes, int depth) {
			foreach (var n in nodes) {
				var pad = new string(' ', depth * 2);
				if (n.IsGroup)
					Out($"  {pad}+ {n.Title}  ({n.Id})");
				else
					Out($"  {pad}[{(n.IsChecked == true ? "x" : " ")}] {n.Diff,-4} {n.SizeLabel,-12} {n.Title}  ({n.Id})");
				dumptree(n.Children, depth + 1);
			}
		}
		dumptree(tree, 0);
		var only = FeaturePick.BuildTree();
		FeaturePick.SelectAll(only, false);
		foreach (var n in FeaturePick.Leaves(only))
			if (n.Id == "ocr.ch") n.SetCheck(true, fromUi: true);
		FeaturePick.SyncShared(only);
		FeaturePick.RefreshDiff(only);
		FeaturePick.CollectDelta(only, out var addOnly, out var delOnly, false);
		var ch = FeaturePick.Leaves(only).First(n => n.Id == "ocr.ch");
		var cpu = FeaturePick.Leaves(only).First(n => n.Id == "accel.cpu");
		Out($"Pick ocr.ch only: ch={ch.SizeLabel} cpu checked={cpu.IsChecked == true} diff={cpu.Diff} size={cpu.SizeLabel} addCpu={addOnly.Contains(FeatureKind.OrtCpu)} delCpu={delOnly.Contains(FeatureKind.OrtCpu)}");
		// 整包节点（文档阅读器 / 数据库驱动）勾一行应装齐所有组件
		var pack = FeaturePick.BuildTree();
		FeaturePick.SelectAll(pack, false);
		FeaturePick.Leaves(pack).First(n => n.Id == "docview").SetCheck(true, fromUi: true);
		FeaturePick.Leaves(pack).First(n => n.Id == "db").SetCheck(true, fromUi: true);
		// 勾一行应把整包的所有组件都选上（不看是否已装）
		var packsSel = new HashSet<FeatureKind>();
		FeaturePick.CollectKinds(pack, packsSel);
		var packOk = packsSel.Contains(FeatureKind.DocOfficeOoxml)
			&& packsSel.Contains(FeatureKind.DocOfficeLegacy)
			&& packsSel.Contains(FeatureKind.NativeSqlite)
			&& packsSel.Contains(FeatureKind.DbMysql)
			&& packsSel.Contains(FeatureKind.DbOracle);
		Out($"Pick whole packs: docview={packsSel.Contains(FeatureKind.DocOfficeOoxml)}/"
			+ $"{packsSel.Contains(FeatureKind.DocOfficeLegacy)} db={packsSel.Contains(FeatureKind.NativeSqlite)}/"
			+ $"{packsSel.Contains(FeatureKind.DbMysql)}/{packsSel.Contains(FeatureKind.DbOracle)}");
		if (!packOk) return 1;
		var dml = FeatureInstaller.ExpectedSize(FeatureKind.DirectMl);
		var dmlNow = InstallFeaturesWindow.ProgressTotal(dml, 0, dml, 164L * 1024 * 1024, 193L * 1024 * 1024);
		var dmlWas = InstallFeaturesWindow.ProgressTotal(18L * 1024 * 1024, 0, 18L * 1024 * 1024, 164L * 1024 * 1024, 193L * 1024 * 1024);
		Out($"DirectMl size={FeatureInstaller.FormatBytes(dml)} progress={FeatureInstaller.FormatBytes(dmlNow)} grown={FeatureInstaller.FormatBytes(dmlWas)}");
		if (dml < 180L * 1024 * 1024 || dmlNow < dml || dmlWas < 190L * 1024 * 1024)
			return 1;
		// 流式 Zipformer 的目录名带 -int8-，不能被 SenseVoice / Whisper 的模型名认走
		var zipName = "sherpa-onnx-streaming-zipformer-zh-int8-2025-06-30";
		var nameOk = FeatureInstaller.AsrNameHas(zipName, "streaming-zipformer")
			&& !FeatureInstaller.AsrNameHas(zipName, "sense-voice")
			&& !FeatureInstaller.AsrNameHas(zipName, "whisper-tiny")
			&& !FeatureInstaller.AsrNameHas(zipName, "whisper-base")
			&& FeatureInstaller.AsrNameHas("sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17", "sense-voice")
			&& FeatureInstaller.AsrNameHas("sherpa-onnx-whisper-tiny", "whisper-tiny")
			&& !FeatureInstaller.AsrNameHas("sherpa-onnx-whisper-tiny", "whisper-base");
		Out($"Asr name match={nameOk}");
		if (!nameOk) return 1;
		// 文本归一化已装、语音模型没装：模型行不能因为带上了归一化就被勾上标绿。
		// 模型已装、归一化没装：这一行要标绿，底部行数与绿色行相同，体积是确认时实际下载的组件。
		var saved = FeaturePick.Installed;
		try {
			var nomodel = new HashSet<FeatureKind> {
				FeatureKind.AsrSenseVoice, FeatureKind.AsrWhisperTiny, FeatureKind.AsrWhisperBase,
			};
			FeaturePick.Installed = k => !nomodel.Contains(k);
			var bare = FeaturePick.BuildTree();
			FeaturePick.ApplyInstalled(bare);
			FeaturePick.RefreshDiff(bare);
			var wrongly = FeaturePick.Leaves(bare)
				.Where(n => n.Id is "asr.sv" or "asr.wtiny" or "asr.wbase" && n.IsChecked == true)
				.Select(n => n.Id).ToList();
			Out($"Pick missing models checked={string.Join(",", wrongly)}");
			if (wrongly.Count > 0) return 1;

			var gone = new HashSet<FeatureKind> { FeatureKind.WetextItn };
			FeaturePick.Installed = k => !gone.Contains(k);
			var half = FeaturePick.BuildTree();
			FeaturePick.ApplyInstalled(half);
			FeaturePick.RefreshDiff(half);
			FeaturePick.DiffSelection(half, out var halfN, out var halfSz, out var halfDel, out _);
			var green = FeaturePick.Leaves(half).Where(n => n.Diff == "add").Select(n => n.Id).ToList();
			Out($"Pick pending deps: add={halfN}/{FeatureInstaller.FormatBytes(halfSz)} green={string.Join(",", green)} del={halfDel}");
			var wantSz = FeatureInstaller.ExpectedSize(FeatureKind.WetextItn);
			if (halfN != green.Count || halfDel != 0 || halfSz != wantSz
				|| !green.Contains("asr.sv") || !green.Contains("asr.zip"))
				return 1;
		}
		finally {
			FeaturePick.Installed = saved;
		}
		return 0;
	}

	/// <summary>UDP 调试的报文解析和回环收发。</summary>
	static int testudpdbg() {
		var err = UdpDebug.SelfTest();
		if (err.Length > 0) {
			Err("FAIL udpdbg: " + err);
			return 1;
		}
		Out("udpdbg ok");
		return 0;
	}

	/// <summary>列出可下载 TTS 发音人包（GitHub tts-models）。</summary>
	static int listttsinstall() {
		Out("=== 发音人安装目录 (tts-models) ===");
		var log = new Progress<string>(s => Out("  . " + s));
		List<TtsInstallItem> list;
		try {
			list = TtsInstallCatalog.LoadAllAsync(log, CancellationToken.None, forceRefresh: false)
				.GetAwaiter().GetResult();
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		Out($"Source={TtsInstallCatalog.LastSource}");
		Out($"Count={list.Count}");
		var optJa = TtsInstallCatalog.LanguageOptions(list).Any(x => x.Code == "ja");
		var jaN = list.Count(x => x.AppSupported && TtsLang.Match(x.Lang, "ja"));
		Out($"option-ja={optJa} ja-supported={jaN}");
		var byLang = list.GroupBy(x => x.Lang).OrderBy(g => g.Key);
		foreach (var g in byLang)
			Out($"  lang[{g.Key}]={g.Count()}");
		var show = list.Where(x => x.Lang is "zh" or "zh,en" or "en" or "multi").Take(30);
		Out("--- sample zh/en ---");
		foreach (var it in show)
			Out($"  [{it.StateText}] {it.SizeText,-12} {it.LangLabel,-14} {it.Engine,-8} {it.Title}");
		return 0;
	}

	/// <summary>命令行 ASR：加载模型识别音频文件，输出文本与耗时。</summary>
	static int runasr(string audioPath, string modelHint, string lang, string device, bool noItn) {
		audioPath = Path.GetFullPath(audioPath);
		if (!File.Exists(audioPath)) {
			Err($"音频不存在: {audioPath}");
			return 1;
		}

		var models = AsrModelScanner.Scan();
		models.AddRange(WindowsAsr.Scan());
		if (models.Count == 0) {
			Err("未发现 ASR 模型（用 --list-asr 查看）");
			return 1;
		}
		AsrModelInfo model = null;
		if (!string.IsNullOrWhiteSpace(modelHint))
			model = models.FirstOrDefault(m => Compat.Contains(m.DisplayName, modelHint, StringComparison.OrdinalIgnoreCase));
		model ??= WindowsAsr.PickOffline(models, "");

		Out($"模型: [{(model.IsWindows ? "Windows" : model.Type.ToString())}] {model.DisplayName}");
		Out($"音频: {audioPath}");
		Out($"语言: {lang} · ITN: {!noItn} · 设备: {device}");

		var compute = device switch {
			"gpu" or "cuda" => TtsComputeMode.Gpu,
			"igpu" or "dml" or "directml" => TtsComputeMode.Igpu,
			"cpu" => TtsComputeMode.Cpu,
			_ => TtsComputeMode.Auto,
		};

		var (samples, sr) = AsrAudio.LoadFile(audioPath);
		var audioSec = samples.Length / (double)Math.Max(1, sr);
		Out($"音频: {sr}Hz · {audioSec:0.00}s · {samples.Length} samples");

		var t0 = Environment.TickCount;
		string text;
		var tRec = Environment.TickCount;
		if (model.IsWindows) {
			Out($"系统识别器: {model.Culture} · provider=Windows");
			text = WindowsAsr.Recognize(model, samples, sr);
		}
		else {
			using var engine = new AsrEngine();
			engine.Mode = compute;
			var tLoad = Environment.TickCount;
			engine.LoadModel(model, lang, !noItn);
			var loadMs = Environment.TickCount - tLoad;
			Out($"模型加载: {loadMs}ms · provider={engine.Provider}"
				+ (engine.GpuFallbackReason != null ? $" · 回退: {engine.GpuFallbackReason}" : ""));
			tRec = Environment.TickCount;
			text = engine.Recognize(samples, sr);
		}
		var recMs = Environment.TickCount - tRec;
		var totalMs = Environment.TickCount - t0;
		Out($"识别耗时: {recMs}ms · 合计: {totalMs}ms");
		Out("---");
		Out(string.IsNullOrWhiteSpace(text) ? "(无文本)" : text);
		return 0;
	}

	/// <summary>合成短句，按 F0 判定所有发音人男女，默认写回 tts_config.json。</summary>
	static int probeTtsGenderRun(string device, bool writeConfig, string onlyModel) {
		Out("=== TTS 发音人性别探测（F0 音高）===");
		var report = TtsGenderProbe.Run(
			writeConfig: writeConfig,
			device: device,
			onlyModel: onlyModel,
			log: Out);
		Out($"汇总 ok={report.OkCount} fail={report.FailCount} config={report.ConfigPath} wrote={report.WroteConfig}");
		// 按模型统计男女
		foreach (var g in report.Items.Where(i => string.IsNullOrEmpty(i.Error))
			.GroupBy(i => i.Model)) {
			var male = g.Count(x => x.Gender == TtsGender.Male);
			var female = g.Count(x => x.Gender == TtsGender.Female);
			Out($"  {g.Key}: 男={male} 女={female}");
		}
		return report.FailCount > 0 && report.OkCount == 0 ? 1 : 0;
	}

	static int probecuda() {
		Out("=== CUDA / ORT 探测 ===");
		Out($"HasOnnxGpu64Dir={CudaBootstrap.HasOnnxGpu64Dir}");
		Out($"IsGpuReady={CudaBootstrap.IsGpuReady}");
		Out($"GpuStatus={CudaBootstrap.GpuStatus}");
		Out(CudaBootstrap.LastReport);
		if (!CudaBootstrap.IsGpuReady) {
			Err("GPU 不可用，将不会使用 CUDA EP");
			return 1;
		}
		try {
			var opt = buildoptions(null, null, null, "gpu", false);
			Out($"试建 GPU session: pack={opt.ModelPackId} variant={opt.ModelVariant}");
			var t0 = Environment.TickCount;
			using var engine = new OcrEngine(opt);
			Out($"OK model={engine.ModelLabel}, device={engine.DeviceUsed}, load={Environment.TickCount - t0}ms");
			return 0;
		}
		catch (Exception ex) {
			Err($"GPU 失败: {ex.Message}");
			Err(ex.ToString());
			return 1;
		}
	}

	static int listtranslate() {
		Out("=== 翻译 ONNX 模型 ===");
		Out($"ModelsRoot={TranslateModelScanner.ModelsRoot()}");
		Out($"Exists={Directory.Exists(TranslateModelScanner.ModelsRoot())}");
		var list = TranslateModelScanner.Scan();
		if (list.Count == 0) {
			Err("未找到模型");
			return 1;
		}
		foreach (var m in list)
			Out($"  [{(m.IsReady ? "OK" : "--")}] {m.DirKey}  onnx={m.IsOnnx}  {m.ModelDir}");
		return list.Any(m => m.IsReady) ? 0 : 1;
	}

	static int runtranslate(string text, string dirKey, string device, string native, string learn) {
		Out("=== 翻译（进程内 ONNX）===");
		dirKey = (dirKey ?? "").Trim().ToLowerInvariant();
		if (dirKey.Length == 0 || dirKey == "auto") {
			if (string.IsNullOrWhiteSpace(native) || string.IsNullOrWhiteSpace(learn)) {
				var cfg = new OcrOptions();
				try { AppConfig.LoadInto(cfg); } catch { }
				cfg.AutoTranslatePair(out var nat, out var lrn);
				if (string.IsNullOrWhiteSpace(native)) native = nat;
				if (string.IsNullOrWhiteSpace(learn)) learn = lrn;
			}
			LangDetect.DetectPair(text, native, learn, out var asrc, out var adst);
			dirKey = LangDetect.DirKey(asrc, adst);
			Out($"auto {TrLang.Label(native)}->{TrLang.Label(learn)} => {dirKey}");
		}
		if (dirKey.Length == 0) dirKey = "zh-en";
		var prefer = (device ?? "auto").Trim().ToLowerInvariant() switch {
			"gpu" or "cuda" or "nvidia" => "cuda",
			"intel" or "igpu" or "dml" or "directml" => "dml",
			"cpu" => "cpu",
			_ => "auto",
		};
		var models = TranslateModelScanner.Scan();
		var m = models.FirstOrDefault(x => x.IsReady
			&& string.Equals(x.DirKey, dirKey, StringComparison.OrdinalIgnoreCase));
		if (m == null) {
			Err($"缺少就绪模型 {dirKey}。可用:");
			foreach (var x in models) Err("  " + x.DirKey + " ready=" + x.IsReady);
			return 1;
		}
		Out($"model={m.ModelDir}");
		Out($"prefer={prefer}");
		Out($"text={text}");
		using var eng = new TranslateEngine();
		var t0 = Environment.TickCount;
		if (!eng.EnsureLoaded(dirKey, m.ModelDir, prefer)) {
			Err("加载失败: " + eng.LastError);
			return 1;
		}
		Out($"loaded device={eng.LastDevice} backend={eng.LastBackend} loadMs={Environment.TickCount - t0}");
		t0 = Environment.TickCount;
		var outText = eng.Translate(dirKey, text);
		Out($"out={outText}");
		Out($"inferMs={Environment.TickCount - t0} device={eng.LastDevice}");
		return 0;
	}

	static OcrOptions buildoptions(string models, string packId, string variant, string device, bool noCls,
		int? detLimit = null, int? detPad = null, float? boxThresh = null, float? detThresh = null) {
		var dev = device switch {
			"gpu" or "cuda" or "nvidia" => OcrDevice.Gpu,
			"intel" or "intelgpu" or "dml" or "directml" => OcrDevice.IntelGpu,
			_ => OcrDevice.Cpu,
		};

		var opt = new OcrOptions {
			Device = dev,
			UseCls = !noCls,
			ModelPackId = string.IsNullOrWhiteSpace(packId) ? "winocr" : packId,
			ModelVariant = variant ?? "",
		};
		if (WinOcr.Is(opt)) {
			opt.ModelPackId = WinOcr.PackId;
			opt.ModelsDir = "";
			try {
				var saved = new OcrOptions();
				AppConfig.LoadInto(saved);
				opt.WinOcrLangs = saved.WinOcrLangs ?? "";
			}
			catch { }
			if (detLimit.HasValue) opt.DetLimitSideLen = detLimit.Value;
			return opt;
		}
		if (detLimit.HasValue) opt.DetLimitSideLen = detLimit.Value;
		if (detPad.HasValue) opt.DetPadding = detPad.Value;
		if (boxThresh.HasValue) opt.DetBoxThresh = boxThresh.Value;
		if (detThresh.HasValue) opt.DetThresh = detThresh.Value;

		if (!string.IsNullOrWhiteSpace(models)) {
			var p = Path.GetFullPath(models);
			if (!Directory.Exists(p))
				throw new DirectoryNotFoundException($"模型目录不存在: {p}");
			opt.ModelsDir = p;
			var pack = ModelCatalog.TryLoad(p);
			if (pack != null) {
				opt.ModelPackId = pack.Id;
				var v = pack.FindVariant(variant);
				if (v != null) opt.ModelVariant = v.Title;
			}
			return opt;
		}

		var found = ModelCatalog.Find(opt.ModelPackId);
		if (found == null)
			throw new DirectoryNotFoundException("找不到模型包，请用 --list-models 查看或 --models 指定目录");
		opt.ModelPackId = found.Id;
		opt.ModelsDir = found.Dir;
		var vv = found.FindVariant(variant);
		if (vv != null) opt.ModelVariant = vv.Title;
		return opt;
	}

	/// <summary>
	/// 有声 0.1s / 静音 0.1s 循环播放 → 录屏 N 秒 → 分析音画时长与脉冲周期是否漂移。
	/// </summary>
	static int runtestrecordavsync(string outDir, string regionArg, int seconds, string codec) {
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try {
				code = RecordAvSyncTest.Run(outDir, regionArg, seconds, Out, codec);
			}
			catch (Exception ex) {
				threadEx = ex;
				code = 1;
			}
		});
		t.SetApartmentState(ApartmentState.STA);
		t.IsBackground = false;
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	/// <summary>叠字短行不拉满行宽，长行仍占满，行高加倍时字宽跟着加。</summary>
	static int testocroverlayfit() {
		Out("=== 叠字比例 --test-ocr-overlay-fit ===");
		var shortSpan = MainWindow.overlayspan("目的地", 800, 40);
		var longSpan = MainWindow.overlayspan("目的地门口城市配送中心这一行特别长", 160, 36);
		var h20 = MainWindow.overlayspan("目", 500, 20);
		var h40 = MainWindow.overlayspan("目", 500, 40);
		Out($"short={shortSpan:0.###} long={longSpan:0.###} h20={h20:0.###} h40={h40:0.###}");
		if (shortSpan <= 0 || shortSpan >= 0.45) {
			Err("短行被拉满行宽");
			return 1;
		}
		if (longSpan < 0.9) {
			Err("长行没有占满行宽");
			return 1;
		}
		if (h40 < h20 * 1.6) {
			Err("行高加倍后字宽没有跟着加");
			return 1;
		}
		Out("=== OK ===");
		return 0;
	}

	/// <summary>跨屏虚拟选区进入标注，检查副屏是否显示缩放手柄。</summary>
	static int runtestoverlayspanadj() {
		AppConfig.applylogswitch(true);
		CaptureLog.SessionStart("CLI --test-overlay-span-adj");
		Out("=== 跨屏选区拖动 --test-overlay-span-adj ===");
		var screens = System.Windows.Forms.Screen.AllScreens
			.Where(s => s.Bounds.Width > 8 && s.Bounds.Height > 8)
			.ToArray();
		if (screens.Length < 2) {
			Out("SKIP 需要至少两块屏");
			return 0;
		}
		var a = screens[0].Bounds;
		var b = screens[1].Bounds;
		var left = Math.Min(a.Left + a.Width / 4, b.Left + b.Width / 4);
		var right = Math.Max(a.Right - a.Width / 4, b.Right - b.Width / 4);
		var top = Math.Max(a.Top, b.Top) + 40;
		var bot = Math.Min(a.Bottom, b.Bottom) - 40;
		if (bot - top < 80) {
			top = Math.Min(a.Top, b.Top) + 20;
			bot = top + 160;
		}
		var rw = Math.Max(80, right - left);
		var rh = Math.Max(80, bot - top);
		Out($"span virt=({left},{top},{rw},{rh}) screens={screens.Length}");

		var bad = 0;
		var dumped = false;
		var t1 = new System.Windows.Threading.DispatcherTimer {
			Interval = TimeSpan.FromMilliseconds(800)
		};
		t1.Tick += (_, __) => {
			t1.Stop();
			try {
				var n = CaptureOverlay.TestCommitSpan(left, top, rw, rh, Out);
				Out("guests-with-handles=" + n);
				dumped = true;
				if (n < 1) {
					Err("FAIL: 跨屏副屏没有缩放手柄");
					bad++;
				}
			}
			catch (Exception ex) {
				Err("commit span EX: " + ex);
				bad++;
			}
		};
		var t2 = new System.Windows.Threading.DispatcherTimer {
			Interval = TimeSpan.FromMilliseconds(1800)
		};
		t2.Tick += (_, __) => {
			t2.Stop();
			try {
				var n = 0;
				var app = Application.Current;
				if (app != null) {
					foreach (Window w in app.Windows) {
						if (w is CaptureOverlay) {
							try { w.Close(); n++; } catch { }
						}
					}
				}
				Out("auto-close CaptureOverlay n=" + n);
			}
			catch (Exception ex) { Out("auto-close EX: " + ex.Message); }
		};
		t1.Start();
		t2.Start();
		try {
			var result = CaptureOverlay.Run(annotate: true);
			Out($"Run done Confirmed={result.Confirmed}");
		}
		catch (Exception ex) {
			Err("Run EX: " + ex);
			bad++;
		}
		if (!dumped) {
			Err("FAIL: 未进入标注");
			bad++;
		}
		Out(bad == 0 ? "=== overlay-span-adj 完成 ===" : "=== overlay-span-adj 失败 ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>弹出截屏遮罩约 1.6s，把各屏 HWND 与 Bounds 写入 cli_last.log / capture.log。</summary>
	static int runtestoverlaylayout() {
		AppConfig.applylogswitch(true);
		CaptureLog.SessionStart("CLI --test-overlay-layout");
		Out("=== 截屏遮罩布局 --test-overlay-layout ===");
		Out(ScreenDpi.BuildReport());

		var bad = 0;
		var esc = new System.Windows.Threading.DispatcherTimer {
			Interval = TimeSpan.FromMilliseconds(1600)
		};
		esc.Tick += (_, __) => {
			esc.Stop();
			try {
				var i = 0;
				foreach (var s in System.Windows.Forms.Screen.AllScreens) {
					i++;
					Out($"Screen#{i} {(s.Primary ? "Primary" : "Sec")} Bounds={s.Bounds} scale={ScreenDpi.GetMonitorScale(s.Bounds.Left + 1, s.Bounds.Top + 1):0.###}");
				}
				var app = Application.Current;
				if (app != null) {
					foreach (Window w in app.Windows) {
						if (w is not CaptureOverlay) continue;
						var hwnd = new System.Windows.Interop.WindowInteropHelper(w).Handle;
						var hs = ScreenDpi.WindowScale(hwnd);
						Out($"overlay LeftTop={w.Left:0},{w.Top:0} DIP={w.Width:0.#}x{w.Height:0.#} Actual={w.ActualWidth:0.#}x{w.ActualHeight:0.#} hwndScale={hs:0.###}");
					}
				}
			}
			catch (Exception ex) { Out("layout dump EX: " + ex.Message); }
			try {
				var n = 0;
				var app = Application.Current;
				if (app != null) {
					foreach (Window w in app.Windows) {
						if (w is CaptureOverlay) {
							try { w.Close(); n++; } catch { }
						}
					}
				}
				Out("auto-close CaptureOverlay n=" + n);
			}
			catch (Exception ex) { Out("auto-close EX: " + ex.Message); }
		};
		esc.Start();
		try {
			var result = CaptureOverlay.Run();
			Out($"Run done Confirmed={result.Confirmed}");
		}
		catch (Exception ex) {
			Err("Run EX: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== overlay-layout 完成，详见 log/capture.log ===" : "=== overlay-layout 失败 ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>
	/// GUI：开录 + RecordHud → SuspendForCapture → CaptureOverlay.Run（约 1.2s 后 ESC）。
	/// 在已有 WPF Application（App.OnStartup → Cli.Run）的 UI 线程上执行，勿新建 Application。
	/// </summary>
	static int runtestoverlayduringrecord(string regionArg, int waitMs) {
		AppConfig.applylogswitch(true);
		CaptureLog.SessionStart("CLI --test-overlay-during-record");
		RecordLog.Begin("CLI-overlay-during-record");
		Out("=== 录屏中弹出截图遮罩测试 --test-overlay-during-record ===");

		System.Drawing.Rectangle region;
		if (!string.IsNullOrWhiteSpace(regionArg)) {
			var parts = regionArg.Split(new[] { ',', 'x', 'X', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			region = new System.Drawing.Rectangle(
				int.Parse(parts[0]), int.Parse(parts[1]),
				int.Parse(parts[2]), int.Parse(parts[3]));
		}
		else {
			var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
			var w = Math.Min(640, s.Width / 2 * 2);
			var h = Math.Min(360, s.Height / 2 * 2);
			region = new System.Drawing.Rectangle(
				s.Left + (s.Width - w) / 2, s.Top + (s.Height - h) / 2, w, h);
		}
		if (region.Width % 2 != 0) region.Width--;
		if (region.Height % 2 != 0) region.Height--;
		Out($"region={region.X},{region.Y} {region.Width}x{region.Height}");

		RecordHud hud = null;
		var exitCode = 1;
		try {
			var ro = new RecordOptions { Fps = 10, Crf = 40, AudioEnabled = false, Codec = "x264" };
			ro.Clamp();
			hud = new RecordHud(region, ro);
			hud.Show();
			// 模拟点「开始」
			var onstart = typeof(RecordHud).GetMethod("onstart",
				System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
			onstart?.Invoke(hud, null);
			Out("HUD shown + onstart invoked");
			// 泵几帧让 HUD 布局
			var pump = new System.Windows.Threading.DispatcherFrame();
			var pumpT = new System.Windows.Threading.DispatcherTimer {
				Interval = TimeSpan.FromMilliseconds(Math.Max(300, waitMs))
			};
			pumpT.Tick += (_, __) => { pumpT.Stop(); pump.Continue = false; };
			pumpT.Start();
			System.Windows.Threading.Dispatcher.PushFrame(pump);

			hud.SuspendForCapture();
			Out("SuspendForCapture done, IsVisible=" + hud.IsVisible);

			// 遮罩弹出后用关窗取消（比 SendKeys 可靠：CLI 无焦点时 ESC 丢）
			var esc = new System.Windows.Threading.DispatcherTimer {
				Interval = TimeSpan.FromMilliseconds(1200)
			};
			esc.Tick += (_, __) => {
				esc.Stop();
				try {
					var app = System.Windows.Application.Current;
					var n = 0;
					if (app != null) {
						foreach (Window w in app.Windows) {
							if (w is CaptureOverlay) {
								try { w.Close(); n++; } catch { }
							}
						}
					}
					Out("auto-close CaptureOverlay windows n=" + n);
				}
				catch (Exception ex) { Out("auto-close EX: " + ex.Message); }
			};
			esc.Start();

			var t0 = Environment.TickCount;
			var cap = CaptureOverlay.Run(annotate: false);
			var cost = Environment.TickCount - t0;
			Out($"CaptureOverlay.Run done cost={cost}ms Confirmed={cap.Confirmed} img={CaptureLog.Bmp(cap.Image)}");

			hud.ResumeAfterCapture();
			Out("ResumeAfterCapture done, IsVisible=" + hud.IsVisible);

			if (cost >= 400) {
				Out("=== OK：录屏中 CaptureOverlay 可弹出并正常关闭 ===");
				exitCode = 0;
			}
			else {
				Out("=== FAIL：Overlay 返回过快，可能未真正显示 ===");
				exitCode = 1;
			}
		}
		catch (Exception ex) {
			Err(ex.ToString());
			exitCode = 1;
		}
		finally {
			try { hud?.Close(); } catch { }
			try { RecordLog.End(exitCode == 0 ? "ok" : "fail"); } catch { }
		}
		return exitCode;
	}

	/// <summary>
	/// 模拟「录屏过程中仍可截图识别」：开录 → 用 CaptureOverlay 同款多屏冻结抓图 → 停录。
	/// 验证录制中 DXGI/GDI 冻结链路可用（不测 UI 交互）。
	/// </summary>
	static int runtestcaptureduringrecord(string outDir, string regionArg, int waitMs) {
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try { code = runtestcaptureduringrecordCore(outDir, regionArg, waitMs); }
			catch (Exception ex) { threadEx = ex; code = 1; }
		});
		t.SetApartmentState(ApartmentState.STA);
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	static int runtestcaptureduringrecordCore(string outDir, string regionArg, int waitMs) {
		AppConfig.applylogswitch(true);
		CaptureLog.SessionStart("CLI --test-capture-during-record");
		RecordLog.Begin("CLI-capture-during-record");
		if (string.IsNullOrWhiteSpace(outDir))
			outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log", "capture_during_record");
		outDir = Path.GetFullPath(outDir);
		Directory.CreateDirectory(outDir);

		Out("=== 录屏中截图识别管线测试 --test-capture-during-record ===");
		Out(ScreenDpi.BuildReport());
		Out($"输出: {outDir}");

		System.Drawing.Rectangle region;
		if (!string.IsNullOrWhiteSpace(regionArg)) {
			var parts = regionArg.Split(new[] { ',', 'x', 'X', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length < 4) {
				Err("--region 格式: L,T,W,H");
				return 2;
			}
			region = new System.Drawing.Rectangle(
				int.Parse(parts[0]), int.Parse(parts[1]),
				int.Parse(parts[2]), int.Parse(parts[3]));
		}
		else {
			var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
			var w = Math.Min(800, s.Width / 2 * 2);
			var h = Math.Min(450, s.Height / 2 * 2);
			region = new System.Drawing.Rectangle(
				s.Left + (s.Width - w) / 2, s.Top + (s.Height - h) / 2, w, h);
		}
		if (region.Width % 2 != 0) region.Width--;
		if (region.Height % 2 != 0) region.Height--;
		Out($"record region={region.X},{region.Y} {region.Width}x{region.Height}");

		ScreenRecorder rec = null;
		string videoPath = null;
		var bad = 0;
		try {
			var opt = new RecordOptions { Fps = 10, Crf = 40, AudioEnabled = false, Codec = "x264" };
			opt.Clamp();
			rec = new ScreenRecorder(region, RecordAudioMode.Off, opt);
			videoPath = rec.TempPath;
			rec.Start();
			Out("recorder started: " + rec.Backend);
			var t0 = Environment.TickCount;
			while (Environment.TickCount - t0 < Math.Max(300, waitMs))
				Thread.Sleep(40);

			// 与 CaptureOverlay.Run 相同：并行冻结各显示器
			Out("--- freeze all monitors while recording (CaptureOverlay path) ---");
			var screens = System.Windows.Forms.Screen.AllScreens
				.Where(s => s.Bounds.Width > 0 && s.Bounds.Height > 0)
				.ToArray();
			var freezes = new System.Windows.Media.Imaging.BitmapSource[screens.Length];
			var tCap = Environment.TickCount;
			System.Threading.Tasks.Parallel.For(0, screens.Length, i => {
				try {
					freezes[i] = CaptureOverlay.CaptureMonitor(screens[i], out _, out _);
				}
				catch (Exception ex) {
					Out($"  mon#{i + 1} EX: {ex.Message}");
				}
			});
			Out($"parallel freeze cost={Environment.TickCount - tCap}ms screens={screens.Length}");

			for (var i = 0; i < screens.Length; i++) {
				var bmp = freezes[i];
				if (bmp == null) {
					Out($"  mon#{i + 1} FAIL null");
					bad++;
					continue;
				}
				var path = Path.Combine(outDir, $"freeze_mon{i + 1}_{bmp.PixelWidth}x{bmp.PixelHeight}.png");
				ImageUtil.Savefile(bmp, path);
				var nb = sampleNonBlack(bmp);
				Out($"  mon#{i + 1} {bmp.PixelWidth}x{bmp.PixelHeight} nonBlack={nb:P1} -> {path}");
				if (nb < 0.05) bad++;
			}

			// 主路径：录制区域仍应可抓
			var still = ScreenRecorder.CaptureRegion(region);
			if (still == null) {
				Out("CaptureRegion FAIL");
				bad++;
			}
			else {
				var p = Path.Combine(outDir, $"region_{still.PixelWidth}x{still.PixelHeight}.png");
				ImageUtil.Savefile(still, p);
				Out($"region still nonBlack={sampleNonBlack(still):P1} -> {p}");
			}
		}
		finally {
			try { rec?.Dispose(); } catch { }
			try {
				if (!string.IsNullOrEmpty(videoPath) && File.Exists(videoPath))
					File.Delete(videoPath);
			}
			catch { }
		}

		Out(bad == 0
			? "=== OK：录屏中截图冻结管线可用；GUI 侧录屏时截图识别/标注应挂起 HUD 后走 CaptureOverlay ==="
			: $"=== FAIL bad={bad} ===");
		RecordLog.End(bad == 0 ? "ok" : "fail");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>
	/// 模拟「录屏过程中截图」：开录 → CaptureStill → 存盘/剪贴板 → 停录。
	/// 用于无 GUI 自测抓图链路。
	/// </summary>
	static int runrecordsnap(string outDir, string regionArg, int waitMs) {
		// 剪贴板需 STA
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try {
				code = runrecordsnapCore(outDir, regionArg, waitMs);
			}
			catch (Exception ex) {
				threadEx = ex;
				code = 1;
			}
		});
		t.SetApartmentState(ApartmentState.STA);
		t.IsBackground = false;
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	static int runrecordsnapCore(string outDir, string regionArg, int waitMs) {
		AppConfig.applylogswitch(true);
		CaptureLog.SessionStart("CLI --record-snap");
		RecordLog.Begin("CLI-record-snap");
		if (string.IsNullOrWhiteSpace(outDir))
			outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log", "record_snap");
		outDir = Path.GetFullPath(outDir);
		Directory.CreateDirectory(outDir);

		Out("=== 录屏中截图测试 --record-snap ===");
		Out(ScreenDpi.BuildReport());
		Out($"输出目录: {outDir}");
		Out($"waitMs={waitMs}");

		System.Drawing.Rectangle region;
		if (!string.IsNullOrWhiteSpace(regionArg)) {
			// L,T,W,H
			var parts = regionArg.Split(new[] { ',', 'x', 'X', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length < 4) {
				Err("--region 格式: L,T,W,H（物理像素）");
				return 2;
			}
			region = new System.Drawing.Rectangle(
				int.Parse(parts[0]), int.Parse(parts[1]),
				int.Parse(parts[2]), int.Parse(parts[3]));
		}
		else {
			// 主屏中心 640x360
			var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
			var w = Math.Min(640, s.Width / 2 * 2);
			var h = Math.Min(360, s.Height / 2 * 2);
			region = new System.Drawing.Rectangle(
				s.Left + (s.Width - w) / 2,
				s.Top + (s.Height - h) / 2,
				w, h);
		}
		if (region.Width % 2 != 0) region.Width--;
		if (region.Height % 2 != 0) region.Height--;
		Out($"region={region.X},{region.Y} {region.Width}x{region.Height}");

		var pathStill = Path.Combine(outDir, $"while_rec_{DateTime.Now:HHmmss}.png");
		var pathPlain = Path.Combine(outDir, $"plain_{DateTime.Now:HHmmss}.png");

		Out("--- A) 未开录 CaptureRegion ---");
		var plain = RecordSnap.Capture(region, pathPlain);
		Out($"  ok={plain.Ok} {plain.Width}x{plain.Height} nonBlack={plain.NonBlack:P1} clip={plain.ClipboardOk}");
		Out($"  path={plain.Path}");
		if (!string.IsNullOrEmpty(plain.Error)) Out($"  err={plain.Error}");

		Out("--- B) 录制中 CaptureStill（与 HUD 相同）---");
		var recSnap = RecordSnap.CaptureWhileRecording(region, pathStill, waitMs, Out);
		Out($"  ok={recSnap.Ok} {recSnap.Width}x{recSnap.Height} nonBlack={recSnap.NonBlack:P1} clip={recSnap.ClipboardOk}");
		Out($"  path={recSnap.Path}");
		if (!string.IsNullOrEmpty(recSnap.Error)) Out($"  err={recSnap.Error}");

		var bad = 0;
		if (!plain.Ok || plain.NonBlack < 0.05) bad++;
		if (!recSnap.Ok || recSnap.NonBlack < 0.05) bad++;

		Out(bad == 0
			? "=== record-snap 完成 OK（抓图链路正常，若 GUI 仍不能截图则是 HUD 点击/命中问题）==="
			: $"=== record-snap 完成，失败项={bad} ===");
		Out($"RecordLog={RecordLog.LogPath}");
		Out($"cli_last.log + log/capture.log");
		RecordLog.End(bad == 0 ? "ok" : "fail");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>命令行截各显示器全屏，保存 PNG 并写诊断（不弹 UI）。</summary>
	static int runsnap(string outDir) {
		CaptureLog.SessionStart("CLI --snap");
		if (string.IsNullOrWhiteSpace(outDir))
			outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log", "snap");
		outDir = Path.GetFullPath(outDir);
		Directory.CreateDirectory(outDir);

		Out("=== 截屏测试 --snap ===");
		Out(ScreenDpi.BuildReport());
		Out($"输出目录: {outDir}");

		var screens = System.Windows.Forms.Screen.AllScreens;
		var i = 0;
		var bad = 0;
		foreach (var s in screens) {
			i++;
			var b = s.Bounds;
			Out($"--- Screen#{i} {(s.Primary ? "Primary" : "Sec")} {s.DeviceName} Bounds={b} ---");
			try {
				var bmp = CaptureOverlay.CaptureMonitor(s, out var pw, out var ph);
				var path = Path.Combine(outDir, $"mon{i}_{(s.Primary ? "pri" : "sec")}_{pw}x{ph}.png");
				ImageUtil.Savefile(bmp, path);
				// 采样非黑
				var nb = sampleNonBlack(bmp);
				Out($"  capture: {pw}x{ph} nonBlack~{nb:P1} -> {path}");
				CaptureLog.Info($"CLI snap mon#{i} {pw}x{ph} nonBlack~{nb:P1} {path}");
				if (nb < 0.15) {
					Out($"  WARN: nonBlack 过低，可能仍是半屏黑图");
					bad++;
				}
				// 再按四象限采样，便于看是否挤在左上
				var q = sampleQuads(bmp);
				Out($"  quads nonBlack L-top={q[0]:P0} R-top={q[1]:P0} L-bot={q[2]:P0} R-bot={q[3]:P0}");
			}
			catch (Exception ex) {
				Err($"  FAIL: {ex.Message}");
				CaptureLog.Ex($"CLI snap mon#{i}", ex);
				bad++;
			}
		}

		// 虚拟全屏
		try {
			var vs = CaptureOverlay.CaptureVirtualScreen(out var vw, out var vh);
			var path = Path.Combine(outDir, $"virtual_{vw}x{vh}.png");
			ImageUtil.Savefile(vs, path);
			Out($"VirtualScreen: {vw}x{vh} nonBlack~{sampleNonBlack(vs):P1} -> {path}");
		}
		catch (Exception ex) {
			Err("VirtualScreen FAIL: " + ex.Message);
			bad++;
		}

		Out(bad == 0 ? "=== snap 完成 OK ===" : $"=== snap 完成，警告/失败 {bad} ===");
		Out($"详见 log/capture.log");
		return bad == 0 ? 0 : 1;
	}

	static double sampleNonBlack(System.Windows.Media.Imaging.BitmapSource src) {
		if (src == null) return 0;
		var w = src.PixelWidth;
		var h = src.PixelHeight;
		if (w < 1 || h < 1) return 0;
		var stride = w * 4;
		var px = new byte[stride * h];
		var bgra = src;
		if (src.Format != System.Windows.Media.PixelFormats.Bgra32)
			bgra = new System.Windows.Media.Imaging.FormatConvertedBitmap(src, System.Windows.Media.PixelFormats.Bgra32, null, 0);
		bgra.CopyPixels(px, stride, 0);
		long nb = 0, n = 0;
		var step = Math.Max(4, (w * h / 3000) * 4);
		if (step % 4 != 0) step = (step / 4) * 4;
		for (int i = 0; i + 3 < px.Length; i += step) {
			n++;
			if (px[i] > 12 || px[i + 1] > 12 || px[i + 2] > 12) nb++;
		}
		return n > 0 ? nb / (double)n : 0;
	}

	/// <summary>四象限非黑比例：LT RT LB RB</summary>
	static double[] sampleQuads(System.Windows.Media.Imaging.BitmapSource src) {
		var r = new double[4];
		if (src == null) return r;
		var w = src.PixelWidth;
		var h = src.PixelHeight;
		var stride = w * 4;
		var px = new byte[stride * h];
		var bgra = src;
		if (src.Format != System.Windows.Media.PixelFormats.Bgra32)
			bgra = new System.Windows.Media.Imaging.FormatConvertedBitmap(src, System.Windows.Media.PixelFormats.Bgra32, null, 0);
		bgra.CopyPixels(px, stride, 0);
		var midX = w / 2;
		var midY = h / 2;
		long[] nb = new long[4], n = new long[4];
		var step = Math.Max(1, Math.Min(w, h) / 80);
		for (int y = 0; y < h; y += step) {
			for (int x = 0; x < w; x += step) {
				var i = y * stride + x * 4;
				var lit = px[i] > 12 || px[i + 1] > 12 || px[i + 2] > 12;
				var q = (y < midY ? 0 : 2) + (x < midX ? 0 : 1);
				n[q]++;
				if (lit) nb[q]++;
			}
		}
		for (int q = 0; q < 4; q++)
			r[q] = n[q] > 0 ? nb[q] / (double)n[q] : 0;
		return r;
	}

	/// <summary>开录 GIF 数秒 → 保存 → 校验文件头。</summary>
	static int runtestgifrecord(string outDir, string regionArg, int seconds) {
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try { code = runtestgifrecordCore(outDir, regionArg, seconds); }
			catch (Exception ex) { threadEx = ex; code = 1; }
		});
		t.SetApartmentState(ApartmentState.STA);
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	static int runtestgifrecordCore(string outDir, string regionArg, int seconds) {
		AppConfig.applylogswitch(true);
		CaptureLog.SessionStart("CLI --test-gif-record");
		RecordLog.Begin("CLI-gif-record");
		if (string.IsNullOrWhiteSpace(outDir))
			outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log", "gif_record");
		outDir = Path.GetFullPath(outDir);
		Directory.CreateDirectory(outDir);

		Out("=== GIF 录屏测试 --test-gif-record ===");
		seconds = Compat.Clamp(seconds, 1, 30);
		Out($"秒数={seconds}");

		System.Drawing.Rectangle region;
		if (!string.IsNullOrWhiteSpace(regionArg)) {
			var parts = regionArg.Split(new[] { ',', 'x', 'X', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length < 4) {
				Err("--region 格式: L,T,W,H");
				return 2;
			}
			region = new System.Drawing.Rectangle(
				int.Parse(parts[0]), int.Parse(parts[1]),
				int.Parse(parts[2]), int.Parse(parts[3]));
		}
		else {
			var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
			var w = Math.Min(640, s.Width);
			var h = Math.Min(360, s.Height);
			region = new System.Drawing.Rectangle(
				s.Left + (s.Width - w) / 2, s.Top + (s.Height - h) / 2, w, h);
		}
		Out($"region={region.X},{region.Y} {region.Width}x{region.Height}");

		var opt = new GifOptions {
			Fps = 8,
			MaxSizeEnabled = true,
			MaxWidth = 640,
			MaxHeight = 360,
		};
		opt.Clamp();
		GifScreenRecorder rec = null;
		try {
			rec = new GifScreenRecorder(region, opt);
			Out("Start… backend pending");
			rec.Start();
			Out("backend=" + (rec.Backend ?? ""));
			Thread.Sleep(seconds * 1000);
			Out($"elapsed={rec.Elapsed} Stop…");
			rec.Stop();
			rec.WaitFinalize();
			var src = rec.VideoPath;
			if (string.IsNullOrEmpty(src) || !File.Exists(src)) {
				Err("临时视频不存在");
				return 1;
			}
			Out($"video={src} bytes={new FileInfo(src).Length} captureFps={rec.Fps}");
			var dest = Path.Combine(outDir, $"gif_test_{DateTime.Now:yyyyMMdd_HHmmss}.gif");
			GifOptions.SizeByScale(rec.SrcWidth, rec.SrcHeight, 100, out var ow, out var oh);
			if (opt.MaxSizeEnabled)
				opt.FitSize(rec.SrcWidth, rec.SrcHeight, out ow, out oh);
			Out($"encode GIF {ow}x{oh} outFps=8 colors=128 (src={rec.Fps})…");
			GifFile.FromVideo(src, dest, ow, oh, 8, 128, rec.Fps);
			var len = new FileInfo(dest).Length;
			Out($"saved={dest} bytes={len}");
			// GIF89a / GIF87a
			var hdr = new byte[6];
			using (var fs = File.OpenRead(dest))
				if (fs.Read(hdr, 0, 6) < 6) {
					Err("GIF 头过短");
					return 1;
				}
			var sig = Encoding.ASCII.GetString(hdr);
			Out("header=" + sig);
			if (sig != "GIF89a" && sig != "GIF87a") {
				Err("不是有效 GIF 头: " + sig);
				return 1;
			}
			if (len < 64) {
				Err("GIF 过小");
				return 1;
			}
			using (var img = System.Drawing.Image.FromFile(dest)) {
				var dim = new System.Drawing.Imaging.FrameDimension(img.FrameDimensionsList[0]);
				var frames = img.GetFrameCount(dim);
				Out($"gifFrames={frames} {img.Width}x{img.Height}");
				if (frames < 1 || img.Width < 16 || img.Height < 16) {
					Err("GIF 帧或尺寸无效");
					return 1;
				}
			}
			Out("=== OK：GIF 录屏可用 ===");
			return 0;
		}
		finally {
			try { rec?.DiscardTemps(); } catch { }
			try { rec?.Dispose(); } catch { }
			RecordLog.End("cli-gif");
		}
	}

	/// <summary>HTTP /api/chat：无 LLM 时期望 960；有配置则可带 tts=sapi。</summary>
	static int runtesthttpchat() {
		Out("=== HTTP LLM 对话 --test-http-chat ===");
		var bad = 0;
		void fail(string m) {
			Err("FAIL " + m);
			bad++;
		}
		HttpOcrServer srv = null;
		OcrRunner runner = null;
		try {
			var cfg = new OcrOptions();
			AppConfig.LoadInto(cfg);
			runner = new OcrRunner();
			srv = new HttpOcrServer(() => cfg, runner);
			srv.SetServices(new HttpApiServices {
				GetOpts = () => cfg,
				ScanTts = () => new List<TtsModelInfo>(),
				ScanAsr = () => new List<AsrModelInfo>(),
			});
			var port = 0;
			for (var p = 18770; p <= 18774; p++) {
				try {
					srv.Start("127.0.0.1", p);
					port = p;
					break;
				}
				catch (Exception ex) {
					Out($"bind {p} fail: {ex.Message}");
				}
			}
			if (port == 0) {
				fail("无法绑定 127.0.0.1:18770-18774");
				return 1;
			}
			var baseUrl = $"http://127.0.0.1:{port}";
			Out("listen " + baseUrl);
			using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };

			var st = Task.Run(() => http.GetStringAsync(baseUrl + "/api/status").GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			Out("status " + (st.Length > 300 ? st.Substring(0, 300) + "…" : st));
			{ var sd = JSONF.Parse(st);
				if (sd.get("code").AsInt != 100)
					fail("status code");
				if (!sd.get("data").tryget("llm_chat", out _))
					fail("status missing llm_chat");
				else
					Out("llm_chat=" + sd.get("data").get("llm_chat"));
			}

			// 空请求 → 960 或 961
			var emptyBody = new StringContent("{}", Encoding.UTF8, "application/json");
			var emptyResp = Task.Run(() => http.PostAsync(baseUrl + "/api/chat", emptyBody).GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			var emptyJson = emptyResp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
			Out("empty " + emptyJson);
			{ var ed = JSONF.Parse(emptyJson);
				var code = ed.get("code").AsInt;
				if (code is not 960 and not 961)
					fail("empty expect 960/961 got " + code);
				else
					Out("empty OK code=" + code);
			}

			if (AsrLlmClient.IsChatReady(cfg)) {
				Out("--- live chat (LLM configured) ---");
				var body = new StringContent(
					"{\"text\":\"用三个字回答：你好\",\"tts\":true,\"engine\":\"sapi\",\"agent\":false}",
					Encoding.UTF8, "application/json");
				var resp = Task.Run(() => http.PostAsync(baseUrl + "/api/chat", body).GetAwaiter().GetResult())
					.GetAwaiter().GetResult();
				var json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
				Out("chat " + (json.Length > 500 ? json.Substring(0, 500) + "…" : json));
				var cd = JSONF.Parse(json);
				if (cd.get("code").AsInt != 100)
					fail("live chat code");
				else {
					var data = cd.get("data");
					var text = data.get("text").Value ?? "";
					if (text.Length == 0) fail("live chat empty text");
					else Out("reply OK len=" + text.Length);
					if (data.tryget("wav_base64", out var b64)
						&& b64.IsString
						&& (b64.Value?.Length ?? 0) > 100)
						Out("tts wav_base64 OK");
					else if (data.tryget("tts_error", out var te))
						Out("tts_error (可接受): " + te);
					else
						Out("WARN: no wav_base64");
				}
			}
			else
				Out("SKIP live chat（未配置 chat LLM）");
		}
		catch (Exception ex) {
			fail(ex.Message);
			Err(ex.ToString());
		}
		finally {
			try { srv?.Dispose(); } catch { }
			try { runner?.Dispose(); } catch { }
		}
		Out(bad == 0 ? "=== OK：HTTP chat ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>HTTP /api/tts：SAPI、Windows 与 Edge 在线合成 WAV。</summary>
	static int runtesthttptts() {
		Out("=== HTTP TTS SAPI/WinRT/Edge --test-http-tts ===");
		var bad = 0;
		void fail(string m) {
			Err("FAIL " + m);
			bad++;
		}
		HttpOcrServer srv = null;
		OcrRunner runner = null;
		try {
			runner = new OcrRunner();
			srv = new HttpOcrServer(() => new OcrOptions(), runner);
			srv.SetServices(new HttpApiServices {
				GetOpts = () => new OcrOptions(),
				ScanTts = () => new List<TtsModelInfo>(),
			});
			var port = 0;
			for (var p = 18765; p <= 18769; p++) {
				try {
					srv.Start("127.0.0.1", p);
					port = p;
					break;
				}
				catch (Exception ex) {
					Out($"bind {p} fail: {ex.Message}");
				}
			}
			if (port == 0) {
				fail("无法绑定 127.0.0.1:18765-18769");
				return 1;
			}
			var baseUrl = $"http://127.0.0.1:{port}";
			Out("listen " + baseUrl);
			using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };

			var modelsJson = Task.Run(() =>
				http.GetStringAsync(baseUrl + "/api/tts/models").GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			Out("models " + (modelsJson.Length > 400 ? modelsJson.Substring(0, 400) + "…" : modelsJson));
			var doc = JSONF.Parse(modelsJson);
			if (doc.get("code").AsInt != 100)
				fail("models code != 100");
			var hasSapi = false;
			var hasWin = false;
			var hasEdge = false;
			if (doc.tryget("data", out var data)
				&& data.IsArray) {
				foreach (var m in data) {
					var eng = m.tryget("engine", out var e) ? e.Value ?? "" : "";
					if (eng == "sapi") hasSapi = true;
					if (eng == "winrt") hasWin = true;
					if (eng == "edge") hasEdge = true;
				}
			}
			Out($"hasSapi={hasSapi} hasWinrt={hasWin} hasEdge={hasEdge}");
			if (!hasSapi && !hasWin) fail("models 无 SAPI / Windows 条目");
			if (SapiX86Client.ExeAvailable) {
				foreach (var v in SapiX86Client.ListVoices()) {
					if (string.IsNullOrEmpty(v.Name)) continue;
					if (modelsJson.IndexOf(v.Name, StringComparison.OrdinalIgnoreCase) < 0)
						fail("models 缺少 x86 发音人 " + v.Name);
				}
			}
			if (!hasEdge) fail("models 无 Edge Online 条目");
			var again = Task.Run(() =>
				http.GetStringAsync(baseUrl + "/api/tts/models").GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			{ var againDoc = JSONF.Parse(again);
				if (!againDoc.tryget("cached", out var cachedEl) || !cachedEl.AsBool)
					fail("第二次 /api/tts/models 未用缓存");
			}
			var engines = Task.Run(() =>
				http.GetStringAsync(baseUrl + "/api/tts/engines").GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			{ var engDoc = JSONF.Parse(engines);
				if (engDoc.get("code").AsInt != 100)
					fail("engines code != 100");
				var n = engDoc.get("data").Count;
				if (n != 5) fail("engines 不是 5 个");
			}
			var one = Task.Run(() =>
				http.GetStringAsync(baseUrl + "/api/tts/models?engine=edge").GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			{ var oneDoc = JSONF.Parse(one);
				if (!oneDoc.tryget("cached", out var oneCached) || !oneCached.AsBool)
					fail("engine=edge 未走全量缓存");
				foreach (var m in oneDoc.get("data")) {
					var eng = m.get("engine").Value ?? "";
					if (eng != "edge") fail("engine=edge 混入了 " + eng);
				}
			}

			if (hasSapi) testhttpttspost(http, baseUrl, "sapi", fail);
			if (hasWin) testhttpttspost(http, baseUrl, "winrt", fail);
			if (hasEdge) testhttpttspost(http, baseUrl, "edge", fail);
			if (hasSapi || hasWin) {
				var fb = httpttspost(http, baseUrl, "{\"text\":\"你好\"}");
				var dFb = JSONF.Parse(fb);
				if (dFb.get("code").AsInt != 100)
					fail("省略 engine 回落失败 " + fb);
				else Out("omit engine OK " + dFb.get("data").get("engine"));
			}

			var unknown = httpttspost(http, baseUrl, "{\"text\":\"hi\",\"engine\":\"nope\"}");
			{ var d2 = JSONF.Parse(unknown);
				if (d2.get("code").AsInt != 925)
					fail("未知 engine 应为 925 got=" + unknown);
				else Out("unknown engine 925 OK");
			}

			var devJson = Task.Run(() =>
				http.GetStringAsync(baseUrl + "/api/tts/devices").GetAwaiter().GetResult())
				.GetAwaiter().GetResult();
			{ var devDoc = JSONF.Parse(devJson);
				if (devDoc.get("code").AsInt != 100)
					fail("devices code != 100 " + devJson);
				else {
					var dataDev = devDoc.get("data");
					var nDev = dataDev.Count;
					Out("devices " + nDev);
					var badPlay = httppost(http, baseUrl + "/api/tts/speak", "{\"text\":\"hi\",\"play\":\"nope\"}");
					{ var bp = JSONF.Parse(badPlay);
						if (bp.get("code").AsInt != 802)
							fail("play 非法应为 802 got=" + badPlay);
						else Out("bad play 802 OK");
					}
					var badDev = httppost(http, baseUrl + "/api/tts/speak",
						"{\"text\":\"hi\",\"play\":\"queue\",\"devices\":[\"__no_such_device__\"]}");
					{ var bd = JSONF.Parse(badDev);
						if (bd.get("code").AsInt != 802)
							fail("未知设备应为 802 got=" + badDev);
						else Out("bad device 802 OK");
					}
					if (nDev == 0 || !hasSapi)
						Out("SKIP speak（无设备或无 SAPI）");
					else {
						var ids = new List<string>();
						foreach (var devEl in dataDev) {
							ids.Add(devEl.get("id").Value ?? "");
							if (ids.Count >= 2) break;
						}
						var devArr = string.Join(",", ids.Select(s => JSONF.newData(s).ToJSONString(-1)));
						var qBody = "{\"text\":\"嗯\",\"engine\":\"sapi\",\"play\":\"queue\",\"devices\":[" + devArr + "]}";
						var spoke = httppost(http, baseUrl + "/api/tts/speak", qBody);
						var sp = JSONF.Parse(spoke);
						if (sp.get("code").AsInt != 100)
							fail("speak queue " + spoke);
						else {
							var sd = sp.get("data");
							if (sd.get("play").Value != "queue")
								fail("speak play 不是 queue");
							if (sd.get("devices").Count != ids.Count)
								fail("speak 设备数 " + sd.get("devices").Count);
							else Out("speak queue ahead=" + sd.get("ahead") + " devs=" + ids.Count);
						}
						var nowBody = "{\"text\":\"嗯\",\"engine\":\"sapi\",\"play\":\"now\",\"devices\":[" + devArr + "]}";
						var cut = httppost(http, baseUrl + "/api/tts/speak", nowBody);
						var cutDoc = JSONF.Parse(cut);
						if (cutDoc.get("code").AsInt != 100)
							fail("speak now " + cut);
						else if (cutDoc.get("data").get("play").Value != "now")
							fail("speak play 不是 now");
						else if (cutDoc.get("data").get("ahead").AsInt != 0)
							fail("speak now ahead 不是 0");
						else Out("speak now OK");
					}
				}
			}
		}
		catch (Exception ex) {
			fail(ex.ToString());
		}
		finally {
			try { srv?.Dispose(); } catch { }
			try { runner?.Dispose(); } catch { }
		}
		Out(bad == 0 ? "=== OK：HTTP TTS SAPI/WinRT/Edge ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static void testhttpttspost(HttpClient http, string baseUrl, string engine, Action<string> fail) {
		var json = httpttspost(http, baseUrl, $"{{\"text\":\"你好\",\"engine\":\"{engine}\"}}");
		var doc = JSONF.Parse(json);
		var code = doc.get("code").AsInt;
		if (code != 100) {
			fail($"{engine} code={code} {json}");
			return;
		}
		var data = doc.get("data");
		var b64 = data.get("wav_base64").Value ?? "";
		var wav = Convert.FromBase64String(b64);
		if (wav.Length < 100 || wav[0] != (byte)'R' || wav[1] != (byte)'I') {
			fail($"{engine} wav 不是 RIFF len={wav.Length}");
			return;
		}
		Out($"{engine} OK wav={wav.Length} sr={data.get("sample_rate").Value} provider={data.get("provider").Value}");
	}

	static string httpttspost(HttpClient http, string baseUrl, string json) {
		return httppost(http, baseUrl + "/api/tts", json);
	}

	static string httppost(HttpClient http, string url, string json) {
		return Task.Run(() => {
			using var content = new StringContent(json, Encoding.UTF8, "application/json");
			using var resp = http.PostAsync(url, content).GetAwaiter().GetResult();
			return resp.Content.ReadAsStringAsync().GetAwaiter().GetResult() ?? "";
		}).GetAwaiter().GetResult();
	}

	/// <summary>Agent 沙箱路径、tool_call 解析、读写/脚本（默认不去网）。</summary>
	static int runtestllmagent() {
		Out("=== LLM Agent --test-llm-agent ===");
		var bad = 0;
		void fail(string m) {
			Err("FAIL " + m);
			bad++;
		}

		_ = LlmAgentPaths.Root;
		Out("root=" + LlmAgentPaths.Root);
		if (!LlmAgentPaths.TryResolve("a/b.txt", out var fullOk, out var relOk, out var errOk) || errOk != null)
			fail("resolve a/b.txt: " + errOk);
		else
			Out("resolve ok rel=" + relOk + " full=" + fullOk);
		if (LlmAgentPaths.TryResolve("../x.txt", out _, out _, out var errEsc))
			fail("resolve ../x.txt should fail");
		else
			Out("escape rejected: " + errEsc);
		if (LlmAgentPaths.TryResolve(@"C:\Windows\notepad.exe", out _, out _, out var errAbs))
			fail("resolve absolute outside should fail");
		else
			Out("abs outside rejected: " + errAbs);

		var calls = LlmAgentTools.ParseCalls(
			"先搜一下 <tool_call>{\"name\":\"web_search\",\"arguments\":{\"query\":\"ScreenKit\"}}</tool_call>\n" +
			"<tool_call>{\"name\":\"list_dir\",\"arguments\":{\"path\":\".\"}}</tool_call> 再答");
		if (calls.Count != 2) fail("ParseCalls count=" + calls.Count);
		else {
			Out("ParseCalls n=2 names=" + calls[0].Name + "," + calls[1].Name);
			if (calls[0].Name != "web_search") fail("name0");
			if (calls[1].Name != "list_dir") fail("name1");
		}

		// 天气查询（wttr.in，需联网/代理）
		try {
			var wx = LlmAgentTools.Execute(new LlmToolCall {
				Name = "web_search",
				ArgsJson = "{\"query\":\"太仓天气\"}",
			}, CancellationToken.None);
			Out("weather search: " + clipcli(wx, 200));
			if (wx == null || (wx.IndexOf("weather:", StringComparison.OrdinalIgnoreCase) < 0
				&& wx.IndexOf("°C", StringComparison.Ordinal) < 0
				&& wx.IndexOf("detail:", StringComparison.OrdinalIgnoreCase) < 0))
				Out("WARN: weather search 无温度结果（检查代理/网络）");
			else
				Out("weather search OK");
		}
		catch (Exception ex) {
			Out("WARN weather: " + ex.Message);
		}
		var stripped = LlmAgentTools.StripCalls(
			"<tool_call>{\"name\":\"x\",\"arguments\":{}}</tool_call>hello");
		if (stripped != "hello") fail("StripCalls got=" + stripped);

		var writeCall = new LlmToolCall {
			Name = "write_file",
			ArgsJson = "{\"path\":\"agent_test_note.txt\",\"content\":\"hello-agent\"}",
		};
		var wr = LlmAgentTools.Execute(writeCall, CancellationToken.None);
		Out("write: " + wr);
		if (wr == null || !wr.StartsWith("ok", StringComparison.OrdinalIgnoreCase))
			fail("write_file: " + wr);
		var rd = LlmAgentTools.Execute(new LlmToolCall {
			Name = "read_file",
			ArgsJson = "{\"path\":\"agent_test_note.txt\"}",
		}, CancellationToken.None);
		Out("read: " + clipcli(rd, 80));
		if (rd == null || rd.IndexOf("hello-agent", StringComparison.Ordinal) < 0)
			fail("read_file mismatch");
		var ls = LlmAgentTools.Execute(new LlmToolCall {
			Name = "list_dir",
			ArgsJson = "{\"path\":\".\"}",
		}, CancellationToken.None);
		Out("list: " + clipcli(ls, 120));
		if (ls == null || ls.IndexOf("agent_test_note.txt", StringComparison.Ordinal) < 0)
			fail("list_dir missing note");

		// 可选：本机 python
		try {
			File.WriteAllText(Path.Combine(LlmAgentPaths.Root, "agent_echo.py"),
				"import sys\nprint('pyok', sys.argv[1] if len(sys.argv)>1 else '')\n",
				Encoding.UTF8);
			var py = LlmAgentTools.Execute(new LlmToolCall {
				Name = "run_script",
				ArgsJson = "{\"path\":\"agent_echo.py\",\"args\":[\"hi\"]}",
			}, CancellationToken.None);
			Out("run_script py: " + clipcli(py, 160));
			if (py != null && py.IndexOf("pyok", StringComparison.Ordinal) >= 0)
				Out("python script OK");
			else
				Out("SKIP/WARN python script (python 可能未在 PATH): " + clipcli(py, 120));
		}
		catch (Exception ex) {
			Out("SKIP python: " + ex.Message);
		}

		Out(bad == 0 ? "=== OK：LLM Agent 沙箱/解析 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static string clipcli(string s, int max) {
		s = s ?? "";
		if (s.Length <= max) return s;
		return s.Substring(0, max) + "…";
	}

	/// <summary>传输队列自测：跑一成一败两个任务，确认成功的从列表撤掉、失败的保留。</summary>
	static int testxfertidy() {
		Out("=== 传输队列完成后撤条目 ===");
		var rc = FtpXferSelfTest.Run(Out, Err);
		Out(rc == 0 ? "全部通过" : $"自测失败 rc={rc}");
		return rc;
	}

	/// <summary>FTP 文件管理里的 TFTP 客户端自测：本机起服务端，跑上传、下载、大小探测与不支持的操作。</summary>
	static int testtftpcli() {
		Out("=== TFTP 客户端自测 ===");
		var rc = TftpClientSelfTest.Run(Out, Err);
		Out(rc == 0 ? "全部通过" : $"自测失败 rc={rc}");
		return rc;
	}

	/// <summary>简易 TFTP 服务端自测：临时目录起服务，用自写客户端走下载、上传、选项协商、多块与越界。</summary>
	static int testtftpsrv() {
		Out("=== TFTP 服务端自测 ===");
		var rc = TftpServerSelfTest.Run(Out, Err);
		Out(rc == 0 ? "全部通过" : $"自测失败 rc={rc}");
		return rc;
	}

	/// <summary>简易 FTP 服务端自测：临时目录起服务，用原始命令走完登录、列目录、上下传、改名、删除。</summary>
	static int testftpsrv() {
		Out("=== FTP 服务端自测 ===");
		var rc = FtpServerSelfTest.Run(Out, Err);
		Out("=== FTP 端到端互通（FluentFTP 客户端） ===");
		var rc2 = FtpServerSelfTest.RunClient(Out, Err);
		Out("=== FTP 服务页界面 ===");
		var rc3 = FtpServerSelfTest.UiSmoke(Out, Err);
		var bad = rc != 0 ? rc : rc2 != 0 ? rc2 : rc3;
		Out(bad == 0 ? "全部通过" : $"自测失败 rc={bad}");
		return bad;
	}

	static int testftp(string[] args, int at) {
		string arg(int off) => at + off < args.Length ? args[at + off] : null;
		// --test-ftp-ui：只造窗口验证 XAML 与文案，不连网
		if (arg(1) == "ui") {
			Out("=== FTP 窗口自测 ===");
			var rcui = FtpSelfTest.UiSmoke(Out, Err);
			Out(rcui == 0 ? "窗口自测通过" : $"窗口自测失败 rc={rcui}");
			return rcui;
		}
		return testftp(arg(1), arg(2), arg(3), arg(4), arg(5), arg(6));
	}

	/// <summary>--test-ftp-drag &lt;kind&gt; &lt;host&gt; &lt;port&gt; &lt;user&gt; &lt;pass&gt; &lt;remoteFile&gt;</summary>
	static int testftpdrag(string[] args, int at) {
		string arg(int off) => at + off < args.Length ? args[at + off] : null;
		var kind = arg(1);
		var host = arg(2);
		var rem = arg(6);
		if (string.IsNullOrWhiteSpace(kind) || string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(rem)) {
			Err("用法: ScreenKit --test-ftp-drag <ftp|ftps|ftpsi|sftp> <host> <port> <user> <pass> <remoteFile>");
			return 2;
		}
		if (!int.TryParse(arg(3), out var port) || port <= 0) port = FtpProto.DefPort(FtpProto.Norm(kind));
		var site = new FtpSite {
			Kind = FtpProto.Norm(kind),
			Host = host,
			Port = port,
			User = arg(4) ?? ""
		};
		Out("=== FTP 拖出（虚拟文件）自测 ===");
		var rc = FtpDragOut.SelfTest(site, arg(5) ?? "", rem, Out, Err);
		Out(rc == 0 ? "自测通过" : $"自测失败 rc={rc}");
		return rc;
	}

	/// <summary>
	/// 连本地 FTP/SFTP 走一遍：列目录、上传、下载比对、从断点续传、改名删除。
	/// </summary>
	static int testftp(string kind, string host, string port, string user, string pw, string rem) {
		if (string.IsNullOrWhiteSpace(kind) || string.IsNullOrWhiteSpace(host)) {
			Err("用法: ScreenKit --test-ftp <ftp|ftps|ftpsi|sftp> <host> <port> <user> <pass> [remoteDir]");
			return 2;
		}
		if (!int.TryParse(port, out var portNo)) portNo = 0;
		Out($"=== FTP 自测 {kind}://{host}:{portNo} ===");
		var rc = FtpSelfTest.Run(kind, host, portNo, user ?? "", pw ?? "", rem, Out, Err);
		Out(rc == 0 ? "自测通过" : $"自测失败 rc={rc}");
		return rc;
	}

	/// <summary>最近 1000 条 LLM 请求：用量、地址去查询串、落盘顺序（不去网）。</summary>
	static int testllmlog() {
		var dir = Path.Combine(Path.GetTempPath(), "sk-llmlog-" + Guid.NewGuid().ToString("N"));
		var file = Path.Combine(dir, "llm-calls.jsonl");
		try {
			LlmCalls.UseFile(file);
			LlmCalls.Add("https://api.example/v1/chat/completions?key=secret",
				"{\"model\":\"demo\"}", 200, 12,
				"{\"usage\":{\"prompt_tokens\":3,\"completion_tokens\":5,\"total_tokens\":8}}", null);
			var one = LlmCalls.Latest();
			if (one.Length != 1) {
				Out($"fail count {one.Length}");
				return 2;
			}
			if (one[0].Model != "demo" || one[0].Ms != 12 || one[0].Code != 200) {
				Out($"fail row model={one[0].Model} ms={one[0].Ms} code={one[0].Code}");
				return 3;
			}
			if (one[0].Prompt != 3 || one[0].Completion != 5 || one[0].Total != 8) {
				Out($"fail usage {one[0].Prompt}/{one[0].Completion}/{one[0].Total}");
				return 4;
			}
			if (one[0].Url.IndexOf('?') >= 0 || one[0].Url.IndexOf("key=", StringComparison.Ordinal) >= 0) {
				Out($"fail url {one[0].Url}");
				return 5;
			}
			LlmCalls.Add("https://api.example/v1/chat", "{\"model\":\"alt\"}", 200, 1,
				"{\"usage\":{\"input_tokens\":1,\"output_tokens\":2}}", null);
			var alt = LlmCalls.Latest()[0];
			if (alt.Prompt != 1 || alt.Completion != 2 || alt.Total != 3) {
				Out($"fail alt usage {alt.Prompt}/{alt.Completion}/{alt.Total}");
				return 6;
			}
			LlmCalls.Add("https://api.example/v1/chat", "{\"model\":\"err\"}", 0, 4, "",
				new InvalidOperationException("down"));
			var err = LlmCalls.Latest()[0];
			if (err.Error != "down" || err.Prompt != -1) {
				Out($"fail err {err.Error} prompt={err.Prompt}");
				return 7;
			}
			LlmCalls.UseFile(file);
			for (var i = 0; i < 1005; i++)
				LlmCalls.Add("https://api.example/v1/chat", $"{{\"model\":\"m{i}\"}}", 200, i, "{}", null);
			var all = LlmCalls.Latest();
			if (all.Length != LlmCalls.CAP) {
				Out($"fail cap {all.Length}");
				return 8;
			}
			if (all[0].Model != "m1004" || all[LlmCalls.CAP - 1].Model != "m5") {
				Out($"fail order newest={all[0].Model} oldest={all[LlmCalls.CAP - 1].Model}");
				return 9;
			}
			var lines = File.ReadAllLines(file);
			if (lines.Length != LlmCalls.CAP) {
				Out($"fail file {lines.Length}");
				return 10;
			}
			var first = JSONF.Parse(lines[0]).ToObject<LlmCall>();
			var last = JSONF.Parse(lines[lines.Length - 1]).ToObject<LlmCall>();
			if (first == null || last == null || first.Model != "m5" || last.Model != "m1004") {
				Out($"fail disk {(first == null ? "" : first.Model)}..{(last == null ? "" : last.Model)}");
				return 11;
			}
			var shown = LlmCalls.Pretty("{\"content\":\"\\u8BF7\\u5C06\"}");
			if (shown.IndexOf("请将", StringComparison.Ordinal) < 0 || shown.IndexOf("\\u8BF7", StringComparison.Ordinal) >= 0) {
				Out($"fail pretty {shown}");
				return 12;
			}
			Out($"llm log ok n={all.Length}");
			return 0;
		}
		finally {
			try {
				if (Directory.Exists(dir)) Directory.Delete(dir, true);
			}
			catch { }
		}
	}

	/// <summary>LLM 对话历史裁剪与续写数组形状（不去网）。</summary>
	static int runtestllmchat() {
		Out("=== LLM 对话 --test-llm-chat ===");
		var bad = 0;
		void fail(string m) {
			Err("FAIL " + m);
			bad++;
		}
		if (!AsrLlmClient.IsOpenCodeUrl("https://opencode.ai/zen/go/v1/chat/completions"))
			fail("IsOpenCodeUrl go");
		if (!AsrLlmClient.IsOpenCodeUrl("https://opencode.ai/zen/v1/chat/completions"))
			fail("IsOpenCodeUrl zen");
		if (AsrLlmClient.IsOpenCodeUrl("https://api.siliconflow.cn/v1/chat/completions"))
			fail("IsOpenCodeUrl should be false for siliconflow");
		else
			Out("IsOpenCodeUrl OK");
		var h = new LlmChatHistory();
		for (var i = 1; i <= 40; i++) {
			h.Add("user", $"u{i}");
			h.Add("assistant", $"a{i}");
		}
		var snap = h.Snapshot();
		if (snap.Count > LlmChatHistory.MAXTURNS)
			fail($"turns {snap.Count} > {LlmChatHistory.MAXTURNS}");
		if (snap.Count == 0) fail("snapshot empty");
		if (snap[0].Role != "user") fail("trim 后须以 user 开头 got=" + snap[0].Role);
		if (snap[snap.Count - 1].Role != "assistant") fail("末条应为 assistant");
		var msgs = h.ToMessages();
		if (msgs.Count != snap.Count) fail("ToMessages count");
		if (msgs[0].role != "user" || msgs[msgs.Count - 1].role != "assistant")
			fail("ToMessages roles");

		h.Clear();
		if (h.Count != 0) fail("Clear");
		h.Add("assistant", "orphan");
		h.Add("user", "u1");
		h.Add("user", "u2");
		h.Add("assistant", "a2");
		for (var i = 0; i < 40; i++) {
			h.Add("user", new string('x', 400));
			h.Add("assistant", new string('y', 400));
		}
		snap = h.Snapshot();
		if (snap.Count > LlmChatHistory.MAXTURNS) fail("MAXTURNS after long");
		if (snap.Count > 0 && snap[0].Role != "user")
			fail("连续 user 裁剪后不得 assistant-first got=" + snap[0].Role);

		object orig = new object[] {
			new { role = "system", content = "s" },
			new { role = "user", content = "u1" },
			new { role = "assistant", content = "a1" },
			new { role = "user", content = "u2" },
		};
		var c1 = AsrLlmClient.AppendContinue(orig, "p1") as object[];
		var c2 = AsrLlmClient.AppendContinue(orig, "p2") as object[];
		if (c1 == null || c1.Length != 6) fail("AppendContinue len1=" + (c1?.Length ?? -1));
		if (c2 == null || c2.Length != 6) fail("AppendContinue 须拷贝原始数组 len2=" + (c2?.Length ?? -1));
		var acc = orig;
		acc = AsrLlmClient.AppendContinue(acc, "p1");
		acc = AsrLlmClient.AppendContinue(orig, "p1p2") as object[];
		if (acc is not object[] a3 || a3.Length != 6)
			fail("二次续写仍应对原始拷贝");

		Out(bad == 0 ? "=== OK：对话历史与续写 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>LLM 超长续写：finish_reason 判定与片段拼接（不去网）。</summary>
	static int runtestllmcontinue() {
		Out("=== LLM 超长续写 --test-llm-continue ===");
		var bad = 0;
		void fail(string m) {
			Err("FAIL " + m);
			bad++;
		}
		if (!AsrLlmClient.FinishIsTruncated("length")) fail("length 应为截断");
		if (!AsrLlmClient.FinishIsTruncated("max_tokens")) fail("max_tokens 应为截断");
		if (!AsrLlmClient.FinishIsTruncated("MAX_OUTPUT_TOKENS")) fail("max_output_tokens 应为截断");
		if (AsrLlmClient.FinishIsTruncated("stop")) fail("stop 不应为截断");
		if (AsrLlmClient.FinishIsTruncated("")) fail("空 finish 不应为截断");

		var merged = AsrLlmClient.MergeContinue("abcdefghijklMNOPQRST", "MNOPQRSTuvwxyz");
		if (merged != "abcdefghijklMNOPQRSTuvwxyz") fail("重叠拼接 got=" + merged);
		merged = AsrLlmClient.MergeContinue("hello", " world");
		if (merged != "hello world") fail("无重叠拼接 got=" + merged);
		merged = AsrLlmClient.MergeContinue("", "only");
		if (merged != "only") fail("空 acc got=" + merged);

		var json = "{\"choices\":[{\"finish_reason\":\"length\",\"message\":{\"role\":\"assistant\",\"content\":\"HELLO\"}}]}";
		var (text, finish) = AsrLlmClient.ParseChoice(json);
		if (text != "HELLO") fail("ParseChoice text got=" + text);
		if (!AsrLlmClient.FinishIsTruncated(finish)) fail("ParseChoice finish=" + finish);

		json = "{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":\"done\"}}]}";
		(text, finish) = AsrLlmClient.ParseChoice(json);
		if (text != "done" || AsrLlmClient.FinishIsTruncated(finish))
			fail($"ParseChoice stop text={text} finish={finish}");

		var numbered = AsrLlmClient.ParseNumbered("1. Hello\n2. World\n3. Third", 3);
		if (numbered.Count != 3 || numbered[0] != "Hello" || numbered[1] != "World" || numbered[2] != "Third")
			fail("ParseNumbered 1-3 got=" + string.Join("|", numbered));
		numbered = AsrLlmClient.ParseNumbered("1. only first\n3. skipped two", 3);
		if (numbered[0] != "only first" || numbered[1] != null || numbered[2] != "skipped two")
			fail("ParseNumbered miss got=" + string.Join("|", numbered.Select(x => x ?? "(null)")));

		Out(bad == 0 ? "=== OK：续写判定与拼接 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>已在截图目录的图片文件直接复制，不另存；位图则落盘后再复制。</summary>
	static int runtestclipboardfile() {
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try { code = runtestclipboardfileCore(); }
			catch (Exception ex) {
				threadEx = ex;
				code = 1;
			}
		});
		t.SetApartmentState(ApartmentState.STA);
		t.IsBackground = false;
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	static int runtestclipboardfileCore() {
		Out("=== 剪贴板图片为文件 --test-clipboard-file ===");
		var bad = 0;
		var dir = ImageUtil.ScreenshotsDir;
		var bmp = new WriteableBitmap(8, 8, 96, 96, PixelFormats.Bgra32, null);
		bmp.Freeze();
		var inside = Path.Combine(dir, "clipfile_in_" + Environment.TickCount + ".png");
		var outside = Path.Combine(Path.GetTempPath(), "clipfile_out_" + Environment.TickCount + ".png");
		try {
			ImageUtil.Savefile(bmp, inside);
			ImageUtil.Savefile(bmp, outside);
			var before = Directory.GetFiles(dir).Length;

			var data = new DataObject();
			data.SetFileDropList(new System.Collections.Specialized.StringCollection { inside });
			Clipboard.SetDataObject(data, true);
			var got = ImageUtil.ClipboardImageAsFile();
			Out("inside -> " + got);
			if (!string.Equals(got, Path.GetFullPath(inside), StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL: 截图目录内的文件被另存了");
				bad++;
			}
			if (Directory.GetFiles(dir).Length != before) {
				Err("FAIL: 截图目录文件数变了");
				bad++;
			}

			data = new DataObject();
			data.SetFileDropList(new System.Collections.Specialized.StringCollection { outside });
			Clipboard.SetDataObject(data, true);
			got = ImageUtil.ClipboardImageAsFile();
			Out("outside -> " + got);
			if (string.IsNullOrEmpty(got) || string.Equals(got, Path.GetFullPath(outside), StringComparison.OrdinalIgnoreCase)
				|| !File.Exists(got)) {
				Err("FAIL: 目录外的文件没有存进截图目录");
				bad++;
			}

			Clipboard.SetImage(bmp);
			got = ImageUtil.ClipboardImageAsFile();
			Out("bitmap -> " + got);
			if (string.IsNullOrEmpty(got) || !File.Exists(got)) {
				Err("FAIL: 位图没有落盘");
				bad++;
			}
		}
		finally {
			try { File.Delete(inside); } catch { }
			try { File.Delete(outside); } catch { }
		}
		Out(bad == 0 ? "=== OK：截图目录内直接复制 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>
	/// 先放入位图再「复制为路径」，确认剪贴板只剩路径文本、无残留图。
	/// 残留 CF_DIB 时部分输入框会把图粘成「▀」。
	/// </summary>
	static int runtestclipboardpath() {
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try { code = runtestclipboardpathCore(); }
			catch (Exception ex) {
				threadEx = ex;
				code = 1;
			}
		});
		t.SetApartmentState(ApartmentState.STA);
		t.IsBackground = false;
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	static int runtestclipboardpathCore() {
		Out("=== 剪贴板复制为路径 --test-clipboard-path ===");
		CaptureLog.Enabled = true;
		var bad = 0;
		// 小图：正确性
		var bmp = new WriteableBitmap(16, 16, 96, 96, PixelFormats.Bgra32, null);
		bmp.Freeze();
		for (var n = 1; n <= 3; n++) {
			Out($"--- round {n} save-as-path after image ---");
			try { ImageUtil.Toclipboard(bmp); }
			catch (Exception ex) {
				Out("pre Toclipboard: " + ex.Message);
			}
			Out("pre formats: " + ImageUtil.ClipboardFormatList());

			string path;
			try {
				path = ImageUtil.SaveScreenshotAndCopy(bmp, "clippath",
					copyAsImage: false, copyAsFile: false, copyAsPath: true);
			}
			catch (Exception ex) {
				Err($"SaveScreenshotAndCopy fail: {ex.Message}");
				bad++;
				continue;
			}
			Out("saved " + path);
			Out("post formats: " + ImageUtil.ClipboardFormatList());
			var onlyPath = false;
			try { onlyPath = ImageUtil.ClipboardIsPathOnly(path); }
			catch (Exception ex) { Out("ClipboardIsPathOnly: " + ex.Message); }
			Out($"post ClipboardIsPathOnly={onlyPath}");
			if (!onlyPath) {
				Err("FAIL: 剪贴板不是纯路径文本（仍含位图/文件，粘贴会变成 ▀）");
				bad++;
			}
			else Out("round OK");
		}

		Out("--- recopy last as path after image ---");
		try { ImageUtil.Toclipboard(bmp); }
		catch (Exception ex) { Out("pre Toclipboard: " + ex.Message); }
		Out("pre formats: " + ImageUtil.ClipboardFormatList());
		string recopy = null;
		try { recopy = ImageUtil.RecopyLastScreenshot(false, false, true); }
		catch (Exception ex) {
			Err("RecopyLastScreenshot fail: " + ex.Message);
			bad++;
		}
		Out("recopy " + recopy);
		Out("post formats: " + ImageUtil.ClipboardFormatList());
		var recopyOk = false;
		try {
			recopyOk = !string.IsNullOrWhiteSpace(recopy) && ImageUtil.ClipboardIsPathOnly(recopy);
		}
		catch (Exception ex) { Out("ClipboardIsPathOnly: " + ex.Message); }
		if (!recopyOk) {
			Err("FAIL: 重新复制为路径未成功");
			bad++;
		}
		else Out("recopy OK");

		// 大图：延迟位图后改路径，clip 阶段应仍很快（不再 OleFlush 旧图）
		Out("--- large delayed-image then path (timing) ---");
		var big = new WriteableBitmap(3840, 2160, 96, 96, PixelFormats.Bgra32, null);
		big.Freeze();
		var tImg = Environment.TickCount;
		try { ImageUtil.Toclipboard(big); }
		catch (Exception ex) { Out("large Toclipboard: " + ex.Message); }
		Out($"large Toclipboard(persist:false) {Environment.TickCount - tImg}ms");
		Out("pre formats: " + ImageUtil.ClipboardFormatList());
		string bigPath = null;
		var tPath = Environment.TickCount;
		try {
			bigPath = ImageUtil.SaveScreenshotAndCopy(big, "clippathbig",
				copyAsImage: false, copyAsFile: false, copyAsPath: true);
		}
		catch (Exception ex) {
			Err("large SaveScreenshotAndCopy fail: " + ex.Message);
			bad++;
		}
		var pathTotal = Environment.TickCount - tPath;
		Out($"large save-as-path total={pathTotal}ms path={bigPath}");
		Out("post formats: " + ImageUtil.ClipboardFormatList());
		var bigOk = false;
		try {
			bigOk = !string.IsNullOrWhiteSpace(bigPath) && ImageUtil.ClipboardIsPathOnly(bigPath);
		}
		catch (Exception ex) { Out("ClipboardIsPathOnly: " + ex.Message); }
		if (!bigOk) {
			Err("FAIL: 大图后复制为路径未成功");
			bad++;
		}
		else Out("large path OK");
		// 对比：延迟大图后 Clipboard.SetText（旧路径，常会 OleFlush 旧图）vs Win32 CopyPath
		var dummy = bigPath ?? @"C:\tmp\dummy.png";
		try { ImageUtil.Toclipboard(big); } catch { }
		var tSetText = Environment.TickCount;
		try { Clipboard.SetText(dummy + ".settext"); }
		catch (Exception ex) { Out("Clipboard.SetText after large: " + ex.Message); }
		var setTextMs = Environment.TickCount - tSetText;
		Out($"Clipboard.SetText after delayed large image: {setTextMs}ms (旧路径对照)");

		try { ImageUtil.Toclipboard(big); } catch { }
		var tClip = Environment.TickCount;
		try { ImageUtil.CopyPathToClipboard(dummy); }
		catch (Exception ex) {
			Err("CopyPathToClipboard after large image: " + ex.Message);
			bad++;
		}
		var clipOnly = Environment.TickCount - tClip;
		Out($"CopyPathToClipboard after delayed large image: {clipOnly}ms");
		if (clipOnly >= 2000) {
			Err($"FAIL: 路径写入过慢 {clipOnly}ms（疑似仍 Flush 旧位图）");
			bad++;
		}
		else Out("path-after-image timing OK");

		Out(bad == 0 ? "=== OK：复制为路径不残留位图 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testscicalc() {
		Out("=== 科学计算器 --test-scicalc ===");
		var bad = 0;
		void check(string name, string src, bool deg, double expect) {
			if (!SciCalc.TryEval(src, deg, out var v) || Math.Abs(v - expect) > 1e-8) {
				var got = SciCalc.TryEval(src, deg, out var g) ? g.ToString(System.Globalization.CultureInfo.InvariantCulture) : "bad";
				Err($"FAIL {name}: got={got} expect={expect}");
				bad++;
			}
			else Out("OK " + name);
		}
		check("sin30", "sin(30)", true, 0.5);
		check("sinpi2", "sin(π/2)", false, 1);
		check("paren", "(2+3)*4", true, 20);
		check("pow", "2^10", true, 1024);
		check("fact", "5!", true, 120);
		check("log", "log(1000)", true, 3);
		check("ln", "ln(e)", true, 1);
		check("pct", "50+10%", true, 55);
		check("sqrt", "sqrt(9)", true, 3);
		check("asin", "asin(0.5)", true, 30);
		check("nroot", "3√8", true, 2);
		check("nrootneg", "3√-8", true, -2);
		check("expn", "1.5E2", true, 150);
		check("prec", "2+3*4", true, 14);
		check("unarypow", "-2^2", true, -4);
		var pad = new SciCalc();
		pad.Press("2");
		pad.Press("+");
		pad.Press("3");
		pad.Press("eq");
		if (!pad.Ok || pad.Value != "5") {
			Err("FAIL press 2+3: " + pad.Value);
			bad++;
		}
		else Out("OK press 2+3");
		pad = new SciCalc();
		pad.Press("second");
		pad.Press("asin", true);
		pad.Press("0");
		pad.Press(".");
		pad.Press("5");
		pad.Press(")");
		pad.Press("eq");
		if (!pad.Ok || Math.Abs(pad.Ans - 30) > 1e-6) {
			Err("FAIL press asin: " + pad.Value);
			bad++;
		}
		else Out("OK press asin");
		var jsPath = Path.Combine(NativeRuntime.BaseDir, "web", "tools", "u-scicalc.js");
		var pagePath = Path.Combine(NativeRuntime.BaseDir, "web", "tools", "00-home.js");
		if (!File.Exists(jsPath) || !File.Exists(pagePath)) {
			Err("FAIL missing web");
			bad++;
		}
		else {
			var js = File.ReadAllText(jsPath);
			var page = File.ReadAllText(pagePath);
			if (!page.Contains("\"data-tool\":\"u-scicalc\"") || !js.Contains("sin⁻¹")) {
				Err("FAIL web card");
				bad++;
			}
			else Out("OK web card");
		}
		Out(bad == 0 ? "=== OK：科学计算器 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testdesknote() {
		Out("=== 桌面便笺 --test-note ===");
		var bad = 0;
		var items = DeskNote.Parse("买菜\n[x] 写完\n[ ] 还没");
		if (items.Count != 3 || items[0].Done || items[0].Text != "买菜" || !items[1].Done || items[1].Text != "写完" || items[2].Done || items[2].Text != "还没") {
			Err("FAIL parse");
			bad++;
		}
		else Out("OK parse");
		var back = DeskNote.Parse(DeskNote.Format(items));
		if (back.Count != 3 || back[0].Text != "买菜" || !back[1].Done || back[2].Text != "还没") {
			Err("FAIL roundtrip " + DeskNote.Format(items));
			bad++;
		}
		else Out("OK roundtrip");
		var path = Path.Combine(Path.GetTempPath(), "sk-note-" + Environment.TickCount + ".json");
		try {
			var note = new DeskNote {
				Todo = true,
				Text = DeskNote.Format(items),
				Items = items,
				Left = 12,
				Top = 34,
				Width = 300,
				Height = 220,
				HasPos = true,
				Topmost = true,
			};
			note.Save(path);
			var loaded = DeskNote.Load(path);
			if (!loaded.Todo || !loaded.HasPos || !loaded.Topmost || loaded.Left != 12 || loaded.Top != 34 || loaded.Width != 300
				|| loaded.Items.Count != 3 || !loaded.Items[1].Done || loaded.Items[1].Text != "写完") {
				Err("FAIL save");
				bad++;
			}
			else Out("OK save");
			File.WriteAllText(path, "{");
			var broken = DeskNote.Load(path);
			if (broken.Todo || broken.Text.Length != 0 || broken.Items.Count != 0) {
				Err("FAIL bad json");
				bad++;
			}
			else Out("OK bad json");
			var plain = new DeskNote { Text = "hello\nworld" };
			plain.Save(path);
			var text = DeskNote.Load(path);
			if (text.Todo || text.Text != "hello\nworld") {
				Err("FAIL text " + text.Text);
				bad++;
			}
			else Out("OK text");
		}
		finally {
			try { if (File.Exists(path)) File.Delete(path); } catch { }
		}
		if (DeskNote.Load(path + ".missing").Text.Length != 0) {
			Err("FAIL missing");
			bad++;
		}
		else Out("OK missing");
		if (DeskNote.NormColor("") != DeskNote.DefaultColor
			|| DeskNote.NormColor("#112233") != "#E6112233"
			|| DeskNote.NormColor("#80112233") != "#80112233"
			|| DeskNote.NormColor("zz") != DeskNote.DefaultColor) {
			Err("FAIL color " + DeskNote.NormColor("#112233"));
			bad++;
		}
		else Out("OK color");
		Out(bad == 0 ? "=== OK：桌面便笺 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testscreenshotdir() {
		Out("=== 截图保存目录 --test-screenshot-dir ===");
		var bad = 0;
		var beside = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "screenshots"));
		var hasD = Directory.Exists(@"D:\");
		var def = hasD ? @"D:\s" : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "screenshots");
		void check(string name, string raw, string expect) {
			string got;
			try { got = ImageUtil.ResolveScreenshotDir(raw); }
			catch (Exception ex) {
				Err($"FAIL {name}: {ex.Message}");
				bad++;
				return;
			}
			if (!string.Equals(got, expect, StringComparison.OrdinalIgnoreCase)) {
				Err($"FAIL {name}: got={got} expect={expect}");
				bad++;
			}
			else Out($"OK {name} {got}");
		}
		check("empty", "", def);
		check("name", "screenshots", beside);
		check("slash", "screenshots/", beside);
		check("dot", ".\\screenshots", beside);
		check("abs", "D:/s/", @"D:\s");
		check("abs2", @"D:\s\", @"D:\s");
		check("root", "D:/", @"D:\");
		var rel = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shotbox"));
		check("rel", "shotbox", rel);
		try {
			ImageUtil.NormScreenshotDir("D:/bad|name");
			Err("FAIL invalid: 应拒绝非法路径");
			bad++;
		}
		catch { Out("OK invalid"); }
		if (ImageUtil.NormScreenshotDir("  D:/s/ ") != @"D:\s"
			|| ImageUtil.NormScreenshotDir("screenshots") != "screenshots"
			|| ImageUtil.NormScreenshotDir("screenshots/") != "screenshots") {
			Err("FAIL norm: " + ImageUtil.NormScreenshotDir("  D:/s/ ")
				+ " / " + ImageUtil.NormScreenshotDir("screenshots"));
			bad++;
		}
		else Out(@"OK norm D:\s");
		var defText = hasD ? "D:/s/" : "screenshots/";
		if (ImageUtil.DisplayScreenshotDir("") != defText
			|| ImageUtil.DisplayScreenshotDir("screenshots/") != "screenshots/"
			|| ImageUtil.DisplayScreenshotDir(@"D:\s") != "D:/s/"
			|| ImageUtil.DisplayScreenshotDir("D:/s/") != "D:/s/"
			|| ImageUtil.DisplayScreenshotDir(@"C:\temp\shot") != "C:/temp/shot/") {
			Err("FAIL display dir " + ImageUtil.DisplayScreenshotDir("")
				+ " / " + ImageUtil.DisplayScreenshotDir(@"C:\temp\shot"));
			bad++;
		}
		else Out("OK display dir");
		if (ImageUtil.ScreenshotNameDefault != "dd_##") {
			Err("FAIL defaults name=" + ImageUtil.ScreenshotNameDefault);
			bad++;
		}
		else Out("OK defaults dd_##");
		if (ImageUtil.NormScreenshotName("0001") != "####"
			|| ImageUtil.NormScreenshotName("") != ImageUtil.ScreenshotNameDefault
			|| ImageUtil.NormScreenshotName("time") != ImageUtil.ScreenshotNameDefault
			|| ImageUtil.NormScreenshotName(" yyyyMMdd_### ") != "yyyyMMdd_###") {
			Err("FAIL name style");
			bad++;
		}
		else Out("OK name style");
		if (AppConfig.ParseScalarForTest("screenshot_name = \"dd_#\"", "screenshot_name") != "dd_#"
			|| AppConfig.ParseScalarForTest("screenshot_name = \"dd_###\" # 注释", "screenshot_name") != "dd_###"
			|| AppConfig.ParseScalarForTest("screenshot_name = \"plain\" # tail", "screenshot_name") != "plain"
			|| AppConfig.ParseScalarForTest("asr_cap_fg = \"#FFFFFFFF\"", "asr_cap_fg") != "#FFFFFFFF") {
			Err("FAIL name hash");
			bad++;
		}
		else Out("OK name hash");
		try {
			ImageUtil.NormScreenshotName("a:b");
			Err("FAIL name invalid");
			bad++;
		}
		catch { Out("OK name invalid"); }
		var ndir = Path.Combine(Path.GetTempPath(), "sk_shotname_" + Guid.NewGuid().ToString("N")[..8]);
		try {
			Directory.CreateDirectory(ndir);
			var first = ImageUtil.MakeScreenshotPath(ndir, "shot", ".png", "num");
			if (!string.Equals(Path.GetFileName(first), "0001.png", StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL num empty: " + first);
				bad++;
			}
			else Out("OK num empty " + Path.GetFileName(first));
			File.WriteAllText(Path.Combine(ndir, "0001.png"), "x");
			File.WriteAllText(Path.Combine(ndir, "0003.jpg"), "x");
			File.WriteAllText(Path.Combine(ndir, "shot_1.png"), "x");
			var next = ImageUtil.MakeScreenshotPath(ndir, "ocr", ".png", "####");
			if (!string.Equals(Path.GetFileName(next), "0004.png", StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL num next: " + next);
				bad++;
			}
			else Out("OK num next " + Path.GetFileName(next));
			var day = DateTime.Now.ToString("yyyyMMdd");
			File.WriteAllText(Path.Combine(ndir, day + "_001.png"), "x");
			File.WriteAllText(Path.Combine(ndir, day + "_007.jpg"), "x");
			File.WriteAllText(Path.Combine(ndir, day + "_009_x.png"), "x");
			File.WriteAllText(Path.Combine(ndir, "other_" + day + "_050.png"), "x");
			var dayNext = ImageUtil.MakeScreenshotPath(ndir, "shot", ".png", "yyyyMMdd_###");
			var dayExpect = day + "_008.png";
			if (!string.Equals(Path.GetFileName(dayNext), dayExpect, StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL day seq: " + dayNext);
				bad++;
			}
			else Out("OK day seq " + Path.GetFileName(dayNext));
			var dd = DateTime.Now.ToString("dd");
			var timed = Path.GetFileName(ImageUtil.MakeScreenshotPath(ndir, "ocr", ".png", "time"));
			if (!string.Equals(timed, dd + "_01.png", StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL time name: " + timed);
				bad++;
			}
			else Out("OK time " + timed);
			File.WriteAllText(Path.Combine(ndir, dd + "_01.png"), "x");
			File.WriteAllText(Path.Combine(ndir, dd + "_03.jpg"), "x");
			var ddNext = ImageUtil.MakeScreenshotPath(ndir, "shot", ".png", "dd_##");
			if (!string.Equals(Path.GetFileName(ddNext), dd + "_04.png", StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL dd seq: " + ddNext);
				bad++;
			}
			else Out("OK dd seq " + Path.GetFileName(ddNext));
			var rand = Path.GetFileNameWithoutExtension(ImageUtil.MakeScreenshotPath(ndir, "shot", ".png", "shot_yyyyMMdd_HHmmss_rrr"));
			if (rand == null || !rand.StartsWith("shot_" + day + "_", StringComparison.Ordinal) || rand.Length != 24) {
				Err("FAIL rand name: " + rand);
				bad++;
			}
			else {
				var tail = rand.Substring(rand.Length - 3);
				var digits = true;
				foreach (var ch in tail)
					if (ch < '0' || ch > '9') digits = false;
				if (!digits || rand[rand.Length - 4] != '_') {
					Err("FAIL rand tail: " + rand);
					bad++;
				}
				else Out("OK rand " + rand);
			}
		}
		finally {
			try { Directory.Delete(ndir, true); } catch { }
		}
		Out(bad == 0 ? "=== OK：截图保存目录 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testvidgif() {
		Out("=== 视频转 GIF --test-vid-gif ===");
		var bad = 0;
		if (VidGif.NormColors(100) != 128 || VidGif.NormColors(40) != 32 || VidGif.NormFps(0) != 8) {
			Err("FAIL 调色板或帧率");
			bad++;
		}
		else Out("调色板与帧率");
		if (VidGif.TryRange(120, 0, 90, out _, out _, out var why) || why != "long") {
			Err("FAIL 超长 " + why);
			bad++;
		}
		else Out("超长拒绝");
		if (!VidGif.TryRange(20, 1.5, 6, out var s, out var e, out _) || Math.Abs(s - 1.5) > 0.001 || Math.Abs(e - 6) > 0.001) {
			Err($"FAIL 区间 {s}-{e}");
			bad++;
		}
		else Out("区间 1.5-6");
		VidConvert.Fit(320, 240, 480, out var ow, out var oh);
		if (ow != 320 || oh != 240) {
			Err($"FAIL 短边不放大 {ow}x{oh}");
			bad++;
		}
		else Out("短边不放大");
		Out(bad == 0 ? "=== OK：视频转 GIF ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testvidconvert() {
		Out("=== 视频批量转换 --test-vid-convert ===");
		var bad = 0;
		bool haspair(List<string> a, string k, string v) {
			for (var i = 0; i + 1 < a.Count; i++)
				if (a[i] == k && a[i + 1] == v) return true;
			return false;
		}
		VidConvert.Fit(320, 240, 80, out var ow, out var oh);
		if (ow != 106 || oh != 80) {
			Err($"FAIL fit {ow}x{oh} 期望 106x80");
			bad++;
		}
		else Out("fit 320x240 -> 106x80");
		VidConvert.Fit(320, 240, 400, out ow, out oh);
		if (ow != 320 || oh != 240) {
			Err($"FAIL 不应放大 {ow}x{oh}");
			bad++;
		}
		else Out("不放大");
		var dir = Path.Combine(Path.GetTempPath(), "sk_vidconv_" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(dir);
		try {
			var src = Path.Combine(dir, "a.avi");
			File.WriteAllBytes(src, new byte[] { 1 });
			var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var dst = VidConvert.MakeOutPath(src, "mp4", VidConvert.OUTBESIDE, null, reserved);
			var expect = Path.Combine(dir, "output", "a.mp4");
			if (!string.Equals(dst, expect, StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL 路径 " + dst);
				bad++;
			}
			else Out("路径 " + dst);
			var webm = VidConvert.Args(src, dst, "webm", "x265", 30, true, 80, true, 96, 48000, true, true, 320, 240);
			if (!webm.Contains("libvpx-vp9") || webm.Contains("libx265") || !webm.Contains("scale=106:80") || !webm.Contains("libopus")
				|| !haspair(webm, "-b:a", "96k") || !haspair(webm, "-ar", "48000") || !haspair(webm, "-ac", "1")) {
				Err("FAIL webm 参数 " + string.Join(" ", webm));
				bad++;
			}
			else Out("webm 参数");
			var hevc = VidConvert.Args(src, dst, "mp4", "x265", 40, true, 480, true, 64, 22050, true, true, 320, 240);
			if (!haspair(hevc, "-c:v", "libx265") || !haspair(hevc, "-crf", "40") || !haspair(hevc, "-tag:v", "hvc1")
				|| !haspair(hevc, "-b:a", "64k") || !haspair(hevc, "-ar", "22050") || !haspair(hevc, "-ac", "1")
				|| hevc.Contains("libx264")) {
				Err("FAIL x265 参数 " + string.Join(" ", hevc));
				bad++;
			}
			else Out("x265 参数");
			var hw264 = VidConvert.Args(src, dst, "mp4", "x264", 30, false, 480, true, 64, 22050, true, true, 320, 240, "nvenc");
			if (!haspair(hw264, "-c:v", "h264_nvenc") || !haspair(hw264, "-cq", "30") || hw264.Contains("libx264")) {
				Err("FAIL NVENC 参数 " + string.Join(" ", hw264));
				bad++;
			}
			else Out("NVENC 参数");
			var hw265 = VidConvert.Args(src, dst, "mkv", "x265", 28, false, 480, true, 64, 22050, true, true, 320, 240, "qsv", true);
			if (!haspair(hw265, "-c:v", "hevc_qsv") || !haspair(hw265, "-global_quality", "28")
				|| !hw265.Contains("-progress") || !hw265.Contains("-nostats")) {
				Err("FAIL QSV/进度 参数 " + string.Join(" ", hw265));
				bad++;
			}
			else Out("QSV/进度 参数");
			var mute = VidConvert.Args(src, dst, "mp4", "x264", 23, false, 1080, false, 128, 44100, false, true, 320, 240);
			if (!mute.Contains("-an") || mute.Contains("aac") || mute.Contains("-ar") || mute.Contains("-ac")) {
				Err("FAIL 静音参数 " + string.Join(" ", mute));
				bad++;
			}
			else Out("静音参数");
			// 帧率上限：源更快时抽帧，源更慢时不动
			var fpsDrop = VidConvert.Args(src, dst, "mp4", "x264", 30, true, 80, false, 64, 22050, true, true, 320, 240, null, false, 20, 30);
			if (!haspair(fpsDrop, "-vf", "scale=106:80,fps=20")) {
				Err("FAIL 降帧参数 " + string.Join(" ", fpsDrop));
				bad++;
			}
			else Out("降帧参数 scale=106:80,fps=20");
			var fpsOnly = VidConvert.Args(src, dst, "mp4", "x264", 30, false, 480, false, 64, 22050, true, true, 320, 240, null, false, 20, 0);
			if (!haspair(fpsOnly, "-vf", "fps=20")) {
				Err("FAIL 只降帧参数 " + string.Join(" ", fpsOnly));
				bad++;
			}
			else Out("只降帧参数 fps=20");
			var fpsKeep = VidConvert.Args(src, dst, "mp4", "x264", 30, true, 480, false, 64, 22050, true, true, 320, 240, null, false, 20, 15);
			if (fpsKeep.Contains("fps=")) {
				Err("FAIL 低帧率源不应提帧 " + string.Join(" ", fpsKeep));
				bad++;
			}
			else Out("低帧率源保持原样");
			var fpsOff = VidConvert.Args(src, dst, "mp4", "x264", 30, true, 480, false, 64, 22050, true, true, 320, 240, null, false, 0, 30);
			if (fpsOff.Contains("fps=")) {
				Err("FAIL 关闭帧率上限仍有 fps " + string.Join(" ", fpsOff));
				bad++;
			}
			else Out("帧率上限 0 = 不限制");
			var exe = VidConvert.FindExe();
			if (string.IsNullOrEmpty(exe))
				Out("SKIP 编码：没有 ffmpeg64");
			else {
				var raw = Path.Combine(dir, "src.mp4");
				var psi = new System.Diagnostics.ProcessStartInfo {
					FileName = exe,
					Arguments = "-y -hide_banner -loglevel error -f lavfi -i testsrc=size=320x240:rate=8:duration=1 -f lavfi -i sine=frequency=440:sample_rate=44100:duration=1 -shortest -c:v libx264 -pix_fmt yuv420p -c:a aac \"" + raw + "\"",
					UseShellExecute = false,
					CreateNoWindow = true,
					RedirectStandardError = true,
					RedirectStandardOutput = true,
				};
				using (var p = System.Diagnostics.Process.Start(psi)) {
					var err = p.StandardError.ReadToEnd();
					p.WaitForExit(20000);
					if (!p.HasExited || p.ExitCode != 0 || !File.Exists(raw)) {
						Err("FAIL 生成测试视频 " + err);
						bad++;
					}
					else {
						var outp = Path.Combine(dir, "out.mp4");
						VidConvert.ConvertOne(raw, outp, "mp4", "x265", 40, true, 80, true, 64, 22050, true, VidConvert.OUTOTHER, CancellationToken.None);
						if (!File.Exists(outp)) {
							Err("FAIL 未写出 " + outp);
							bad++;
						}
						else if (!VidConvert.Probe(exe, outp, out var pw, out var ph, out var pa, out var pd) || pw != 106 || ph != 80) {
							Err($"FAIL 输出尺寸 {pw}x{ph} audio={pa}");
							bad++;
						}
						else {
							Out($"编码 {pw}x{ph} audio={pa}");
							if (pd < 0.5 || pd > 3) {
								Err($"FAIL 时长 {pd:0.00}s");
								bad++;
							}
							else Out($"时长 {pd:0.00}s");
						}
						var outhw = Path.Combine(dir, "out_hw.mp4");
						var pcts = new List<int>();
						VidConvert.ConvertOne(raw, outhw, "mp4", "x264", 30, false, 480, true, 64, 22050, true,
							VidConvert.OUTOTHER, CancellationToken.None, true, n => { lock (pcts) pcts.Add(n); });
						if (!File.Exists(outhw)) {
							Err("FAIL 硬件加速未写出 " + outhw);
							bad++;
						}
						else Out($"硬件加速/回退 OK，进度回调 {pcts.Count} 次");

						// 30fps 源降到 20fps：输出帧率应接近 20
						var raw30 = Path.Combine(dir, "src30.mp4");
						var psi30 = new System.Diagnostics.ProcessStartInfo {
							FileName = exe,
							Arguments = "-y -hide_banner -loglevel error -f lavfi -i testsrc=size=160x120:rate=30:duration=2 -c:v libx264 -pix_fmt yuv420p \"" + raw30 + "\"",
							UseShellExecute = false,
							CreateNoWindow = true,
							RedirectStandardError = true,
							RedirectStandardOutput = true,
						};
						using (var p30 = System.Diagnostics.Process.Start(psi30)) {
							p30.StandardError.ReadToEnd();
							p30.WaitForExit(20000);
						}
						var outfps = Path.Combine(dir, "out_fps.mp4");
						if (!File.Exists(raw30)) {
							Err("FAIL 生成 30fps 测试视频");
							bad++;
						}
						else {
							VidConvert.ConvertOne(raw30, outfps, "mp4", "x264", 30, false, 480, false, 64, 22050,
								true, VidConvert.OUTOTHER, CancellationToken.None, false, null, 20);
							if (!VidConvert.Probe(exe, outfps, out _, out _, out _, out _, out var ofps)) {
								Err("FAIL 降帧输出无法探测");
								bad++;
							}
							else if (ofps < 18 || ofps > 21) {
								Err($"FAIL 降帧后帧率 {ofps:0.0} 期望约 20");
								bad++;
							}
							else Out($"降帧 30 -> {ofps:0.0} fps");
						}

						// CPU 与 GPU 占用读数（CPU 第一次只是基线）
						SysLoad.ResetCpu();
						SysLoad.Cpu();
						Thread.Sleep(300);
						var cpu = SysLoad.Cpu();
						var gpu = SysLoad.Gpu();
						if (cpu < 0 || cpu > 100) {
							Err($"FAIL CPU 读数 {cpu:0.0}");
							bad++;
						}
						else Out($"CPU {cpu:0}%");
						if (gpu < 0 || gpu > 100) {
							Err($"FAIL GPU 读数 {gpu:0.0}");
							bad++;
						}
						else Out($"GPU {gpu:0}%");
					}
				}
			}
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			bad++;
		}
		finally {
			try { Directory.Delete(dir, true); } catch { }
		}
		Out(bad == 0 ? "=== OK：视频批量转换 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int pngplte(byte[] png, out int colorType, out int bitDepth) {
		colorType = -1;
		bitDepth = -1;
		var plte = -1;
		if (png == null || png.Length < 8) return plte;
		var i = 8;
		while (i + 12 <= png.Length) {
			var len = (png[i] << 24) | (png[i + 1] << 16) | (png[i + 2] << 8) | png[i + 3];
			if (len < 0 || i + 12L + len > png.Length) break;
			var type = Encoding.ASCII.GetString(png, i + 4, 4);
			if (type == "IHDR" && len >= 13) {
				bitDepth = png[i + 16];
				colorType = png[i + 17];
			}
			else if (type == "PLTE") plte = len / 3;
			else if (type == "IEND") break;
			i += 12 + len;
		}
		return plte;
	}

	static bool pltnear(byte[] png, int r, int g, int b, int tol) {
		if (png == null || png.Length < 8) return false;
		var i = 8;
		while (i + 12 <= png.Length) {
			var len = (png[i] << 24) | (png[i + 1] << 16) | (png[i + 2] << 8) | png[i + 3];
			if (len < 0 || i + 12L + len > png.Length) break;
			var type = Encoding.ASCII.GetString(png, i + 4, 4);
			if (type == "PLTE") {
				for (var k = 0; k + 2 < len; k += 3) {
					var dr = png[i + 8 + k] - r;
					var dg = png[i + 9 + k] - g;
					var db = png[i + 10 + k] - b;
					if (dr < 0) dr = -dr;
					if (dg < 0) dg = -dg;
					if (db < 0) db = -db;
					if (dr <= tol && dg <= tol && db <= tol) return true;
				}
				return false;
			}
			if (type == "IEND") break;
			i += 12 + len;
		}
		return false;
	}

	static int testimgconvert() {
		Out("=== 图片格式转换 --test-img-convert ===");
		var bad = 0;
		var dir = Path.Combine(Path.GetTempPath(), "sk_imgconv_" + Guid.NewGuid().ToString("N")[..8]);
		Directory.CreateDirectory(dir);
		try {
			var src = Path.Combine(dir, "src.png");
			const int w = 200, h = 100;
			var pixels = new byte[w * h * 4];
			for (var i = 0; i < pixels.Length; i += 4) {
				var n = i / 4;
				var x = n % w;
				var y = n / w;
				pixels[i] = (byte)((x * 13 + y * 7) & 255);
				pixels[i + 1] = (byte)((x * 5 + y * 17) & 255);
				pixels[i + 2] = (byte)((x * 29 + y * 3) & 255);
				pixels[i + 3] = 255;
			}
			var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, w * 4);
			bmp.Freeze();
			ImageUtil.Savefile(bmp, src);
			if (!File.Exists(src)) {
				Err("FAIL: 源 png 未写出");
				return 1;
			}

			var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var dst = ImgConvert.MakeOutPath(src, "jpg", true, null, reserved);
			var expectDir = Path.Combine(dir, "output");
			if (!dst.StartsWith(expectDir, StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL: 输出不在 output/ got=" + dst);
				bad++;
			}
			ImgConvert.ConvertOne(src, dst, "jpg", 60, true, 100, 100, 90, false, CancellationToken.None);
			if (!File.Exists(dst)) {
				Err("FAIL: jpg 未写出 " + dst);
				bad++;
			}
			else {
				using var outImg = new System.Drawing.Bitmap(dst);
				if (outImg.Width != 50 || outImg.Height != 100) {
					Err($"FAIL: 尺寸 {outImg.Width}x{outImg.Height} 期望 50x100");
					bad++;
				}
				else Out($"jpg size OK {outImg.Width}x{outImg.Height}");
				var shortDst = Path.Combine(dir, "short.jpg");
				ImgConvert.ConvertOne(src, shortDst, "jpg", 60, true, 40, 0, 90, false, CancellationToken.None,
					keepOrigEn: false, keepOrigPct: 80, shortSide: true);
				using (var sh = new System.Drawing.Bitmap(shortDst)) {
					if (sh.Width != 40 || sh.Height != 80) {
						Err($"FAIL: 较短边 {sh.Width}x{sh.Height} 期望 40x80");
						bad++;
					}
					else Out("short side 40x80 OK");
				}
				var stay = ImgConvert.Encode(src, "png", 60, true, 150, 0, 0, false, CancellationToken.None, shortSide: true);
				using (var msStay = new MemoryStream(stay))
				using (var stayImg = new System.Drawing.Bitmap(msStay)) {
					if (stayImg.Width != 200 || stayImg.Height != 100) {
						Err($"FAIL: 较短边不放大 {stayImg.Width}x{stayImg.Height}");
						bad++;
					}
					else Out("short side no upscale OK");
				}
				var photo = Path.Combine(dir, "photo.png");
				File.Copy(src, photo, true);
				if (!ImgConvert.FitPhoto(photo, "png", 60, true, 80)) {
					Err("FAIL: 拍照较短边应缩小");
					bad++;
				}
				else {
					using var ph = new System.Drawing.Bitmap(photo);
					if (ph.Width != 160 || ph.Height != 80) {
						Err($"FAIL: 拍照较短边 {ph.Width}x{ph.Height} 期望 160x80");
						bad++;
					}
					else Out("photo short side 160x80 OK");
				}
				var photoStay = Path.Combine(dir, "photo_stay.png");
				File.Copy(src, photoStay, true);
				if (ImgConvert.FitPhoto(photoStay, "png", 60, true, 150)) {
					Err("FAIL: 拍照较短边已不超过时不应再压");
					bad++;
				}
				else Out("photo short side skip OK");
				var len = new FileInfo(dst).Length;
				if (len < 80) {
					Err("FAIL: jpg 过小 " + len);
					bad++;
				}
				else Out($"jpg {len} bytes");
			}

			reserved.Clear();
			var dst2 = ImgConvert.MakeOutPath(src, "png", false, dir, reserved);
			ImgConvert.ConvertOne(src, dst2, "png", 60, false, 1920, 1080, 0, true, CancellationToken.None);
			using (var out2 = new System.Drawing.Bitmap(dst2)) {
				if (out2.Width != 200 || out2.Height != 100) {
					Err($"FAIL: png 尺寸 {out2.Width}x{out2.Height}");
					bad++;
				}
				else Out("png size OK 200x100");
			}

			if (ImgConvert.NormFmt("png8") != "png8" || ImgConvert.NormFmt("palette") != "png8") {
				Err("FAIL: png8 格式名");
				bad++;
			}
			if (ImgConvert.ExtOf("png8") != ".png") {
				Err("FAIL: png8 扩展名 " + ImgConvert.ExtOf("png8"));
				bad++;
			}
			if (ImgConvert.NormPngColors(0) != 256 || ImgConvert.NormPngColors(3) != 4) {
				Err($"FAIL: 颜色数 {ImgConvert.NormPngColors(0)} {ImgConvert.NormPngColors(3)}");
				bad++;
			}
			var palDir = Path.Combine(dir, "palout");
			Directory.CreateDirectory(palDir);
			var palName = ImgConvert.MakeOutPath(src, "png8", false, palDir, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
			if (!palName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || palName.EndsWith(".png8", StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL: png8 输出路径 " + palName);
				bad++;
			}
			var pal = ImgConvert.Encode(src, "png8", 60, false, 1920, 1080, 0, false, CancellationToken.None, pngColors: 16);
			var plte = pngplte(pal, out var colorType, out var bitDepth);
			if (colorType != 3 || bitDepth != 8 || plte != 16) {
				Err($"FAIL: png8 IHDR type={colorType} depth={bitDepth} PLTE={plte} 期望 3/8/16");
				bad++;
			}
			else Out($"png8 PLTE {plte}");
			using (var msPal = new MemoryStream(pal))
			using (var palImg = new System.Drawing.Bitmap(msPal)) {
				if (palImg.Width != 200 || palImg.Height != 100) {
					Err($"FAIL: png8 尺寸 {palImg.Width}x{palImg.Height}");
					bad++;
				}
				var uniq = new HashSet<int>();
				for (var y = 0; y < palImg.Height; y += 2) {
					for (var x = 0; x < palImg.Width; x += 2) {
						var c = palImg.GetPixel(x, y);
						uniq.Add((c.R << 16) | (c.G << 8) | c.B);
					}
				}
				if (uniq.Count > 16 || uniq.Count < 2) {
					Err($"FAIL: png8 抽样颜色 {uniq.Count}");
					bad++;
				}
				else Out($"png8 colors {uniq.Count}");
			}
			var pal2 = ImgConvert.Encode(src, "png8", 60, false, 1920, 1080, 0, false, CancellationToken.None, pngColors: 2);
			var plte2 = pngplte(pal2, out _, out _);
			if (plte2 != 2) {
				Err("FAIL: png8 2 色 PLTE " + plte2);
				bad++;
			}
			else Out("png8 2 colors OK");

			var mix = Path.Combine(dir, "mix.bmp");
			using (var mb = new System.Drawing.Bitmap(10, 3, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) {
				for (var x = 0; x < 10; x++) {
					mb.SetPixel(x, 0, System.Drawing.Color.FromArgb(0, 0, 0));
					mb.SetPixel(x, 1, System.Drawing.Color.FromArgb(0, 0, 10));
					mb.SetPixel(x, 2, System.Drawing.Color.FromArgb(255, 0, 0));
				}
				mb.Save(mix, System.Drawing.Imaging.ImageFormat.Bmp);
			}
			var mixPal = ImgConvert.Encode(mix, "png8", 60, false, 1920, 1080, 0, false, CancellationToken.None, pngColors: 2);
			var mixN = pngplte(mixPal, out var mixType, out _);
			if (mixType != 3 || mixN != 2
				|| !pltnear(mixPal, 0, 0, 5, 1)
				|| !pltnear(mixPal, 255, 0, 0, 1)) {
				Err($"FAIL: 调色板应合成 (0,0,5) 与红色，PLTE={mixN}");
				bad++;
			}
			else Out("palette mean not from pixels OK");

			var jpgSrc = Path.Combine(dir, "cam.jpg");
			using (var jb = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) {
				for (var y = 0; y < h; y++) {
					for (var x = 0; x < w; x++)
						jb.SetPixel(x, y, System.Drawing.Color.FromArgb((x * 13) & 255, (y * 17) & 255, 80));
				}
				jb.Save(jpgSrc, System.Drawing.Imaging.ImageFormat.Jpeg);
			}
			var jpgGot = ImgConvert.CollectImages(new[] { jpgSrc });
			if (jpgGot.Count != 1) {
				Err("FAIL: jpg 未被收集");
				bad++;
			}
			else Out("jpg collect OK");
			var jpgPal = ImgConvert.Encode(jpgSrc, "png8", 60, false, 1920, 1080, 0, false, CancellationToken.None, pngColors: 16);
			var jpgPlte = pngplte(jpgPal, out var jct, out _);
			if (jct != 3 || jpgPlte < 2 || jpgPlte > 16) {
				Err($"FAIL: jpg→png8 type={jct} PLTE={jpgPlte}");
				bad++;
			}
			else Out("jpg to png8 OK");
			var jpgPng = ImgConvert.Encode(jpgSrc, "png", 60, false, 1920, 1080, 0, false, CancellationToken.None);
			if (jpgPng == null || jpgPng.Length < 32 || jpgPng[0] != 137) {
				Err("FAIL: jpg→png");
				bad++;
			}
			else Out($"jpg to png OK {jpgPng.Length}");

			var q20 = ImgConvert.Encode(src, "jpg", 20, false, 1920, 1080, 0, false, CancellationToken.None);
			var q90 = ImgConvert.Encode(src, "jpg", 90, false, 1920, 1080, 0, false, CancellationToken.None);
			if (q20.Length * 5 / 4 >= q90.Length) {
				Err($"FAIL: jpg 质量 20 ({q20.Length}) 应明显小于质量 90 ({q90.Length})");
				bad++;
			}
			else Out($"jpg quality size OK 20={q20.Length} < 90={q90.Length}");
			var keepDst = Path.Combine(dir, "outkeep", "keep.jpg");
			Directory.CreateDirectory(Path.GetDirectoryName(keepDst));
			var usedOrig = ImgConvert.ConvertOne(src, keepDst, "jpg", 100, false, 1920, 1080, 0, false,
				CancellationToken.None, keepOrigEn: true, keepOrigPct: 80);
			var enc100 = ImgConvert.Encode(src, "jpg", 100, false, 1920, 1080, 0, false, CancellationToken.None);
			var origLen = new FileInfo(src).Length;
			Out($"keep-orig: orig={origLen} jpg100={enc100.Length} usedOrig={usedOrig}");
			if (enc100.Length * 100L >= origLen * 80 && !usedOrig) {
				Err("FAIL: jpg 体积 ≥ 原图 80% 应使用原图");
				bad++;
			}
			if (usedOrig) {
				var keepPath = Path.Combine(Path.GetDirectoryName(keepDst), Path.GetFileName(src));
				if (!File.Exists(keepPath)) {
					Err("FAIL: 原图未复制到 " + keepPath);
					bad++;
				}
				else Out("keep-orig copied OK");
			}
			var rotKeep = ImgConvert.ConvertOne(src, Path.Combine(dir, "outkeep", "rot.jpg"), "jpg", 100, false, 1920, 1080, 90, false,
				CancellationToken.None, keepOrigEn: true, keepOrigPct: 80);
			if (rotKeep) {
				Err("FAIL: 旋转后仍应写出新图");
				bad++;
			}
			else Out("rotate still writes new file OK");

			var repDir = Path.Combine(dir, "rep");
			Directory.CreateDirectory(repDir);
			var repSrc = Path.Combine(repDir, "photo.png");
			File.Copy(src, repSrc);
			var reservedRep = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { repSrc };
			var repDst = ImgConvert.MakeOutPath(repSrc, "jpg", ImgConvert.OUTREPLACE, null, reservedRep);
			var expectJpg = Path.Combine(repDir, "photo.jpg");
			if (!string.Equals(repDst, expectJpg, StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL: replace dest " + repDst);
				bad++;
			}
			ImgConvert.ConvertOne(repSrc, repDst, "jpg", 60, false, 1920, 1080, 0, false,
				CancellationToken.None, keepOrigEn: false, keepOrigPct: 80, ImgConvert.OUTREPLACE);
			if (File.Exists(repSrc)) {
				Err("FAIL: replace 后源 png 应已删除");
				bad++;
			}
			else Out("replace deleted png OK");
			if (!File.Exists(repDst)) {
				Err("FAIL: replace jpg 未写出");
				bad++;
			}
			else Out("replace jpg OK");

			var sameSrc = Path.Combine(repDir, "same.jpg");
			File.Copy(repDst, sameSrc);
			var reservedSame = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { sameSrc };
			var sameDst = ImgConvert.MakeOutPath(sameSrc, "jpg", ImgConvert.OUTREPLACE, null, reservedSame);
			if (!string.Equals(sameDst, sameSrc, StringComparison.OrdinalIgnoreCase)) {
				Err("FAIL: 同后缀 replace dest 应为源路径 " + sameDst);
				bad++;
			}
			ImgConvert.ConvertOne(sameSrc, sameDst, "jpg", 20, false, 1920, 1080, 0, false,
				CancellationToken.None, keepOrigEn: false, keepOrigPct: 80, ImgConvert.OUTREPLACE);
			if (!File.Exists(sameSrc)) {
				Err("FAIL: 同后缀 replace 后文件应仍在");
				bad++;
			}
			else Out("same-ext replace OK");

			var keepRep = Path.Combine(repDir, "keep.png");
			File.Copy(src, keepRep);
			var keepEnc = ImgConvert.Encode(keepRep, "jpg", 100, false, 1920, 1080, 0, false, CancellationToken.None);
			var keepLen = new FileInfo(keepRep).Length;
			var keepDst2 = ImgConvert.MakeOutPath(keepRep, "jpg", ImgConvert.OUTREPLACE, null,
				new HashSet<string>(StringComparer.OrdinalIgnoreCase) { keepRep });
			var keepUsed2 = ImgConvert.ConvertOne(keepRep, keepDst2, "jpg", 100, false, 1920, 1080, 0, false,
				CancellationToken.None, keepOrigEn: true, keepOrigPct: 80, ImgConvert.OUTREPLACE);
			if (keepEnc.Length * 100L >= keepLen * 80) {
				if (!keepUsed2) {
					Err("FAIL: replace+keepOrig 应跳过");
					bad++;
				}
				if (!File.Exists(keepRep)) {
					Err("FAIL: replace+keepOrig 不应删除源文件");
					bad++;
				}
				if (File.Exists(keepDst2)) {
					Err("FAIL: replace+keepOrig 不应写出新图");
					bad++;
				}
				else Out("replace keepOrig skip OK");
			}

			var recFile = Path.Combine(dir, "recycle_me.bin");
			File.WriteAllText(recFile, "recycle-test");
			ImgConvert.RecycleFile(recFile);
			if (File.Exists(recFile)) {
				Err("FAIL: RecycleFile 后文件仍在");
				bad++;
			}
			else Out("RecycleFile OK");

			var rot = ImgConvert.Encode(src, "png", 60, true, 100, 100, 90, false, CancellationToken.None);
			using var ms = new MemoryStream(rot);
			using var rotImg = new System.Drawing.Bitmap(ms);
			if (rotImg.Width != 50 || rotImg.Height != 100) {
				Err($"FAIL: Encode 预览尺寸 {rotImg.Width}x{rotImg.Height} 期望 50x100");
				bad++;
			}
			else Out("Encode preview size OK 50x100");
			if (!ImgConvertWindow.FitPrev(400, 200, 200, 100, out var fs, out var fx, out var fy)
				|| Math.Abs(fs - 2) > 0.001 || Math.Abs(fx) > 0.001 || Math.Abs(fy) > 0.001) {
				Err($"FAIL: preview fit {fs} {fx},{fy}");
				bad++;
			}
			else Out("preview fit OK");
			ImgConvertWindow.ZoomPrev(2, 0, 0, 100, 50, 2, out var zs, out var zx, out var zy);
			if (Math.Abs(zs - 4) > 0.001 || Math.Abs(zx + 100) > 0.01 || Math.Abs(zy + 50) > 0.01) {
				Err($"FAIL: preview zoom {zs} {zx},{zy}");
				bad++;
			}
			else Out("preview zoom OK");
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			try { Directory.Delete(dir, true); } catch { }
		}
		Out(bad == 0 ? "=== OK：图片格式转换 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testqrmake() {
		Out("=== 二维码生成 --test-qr-make ===");
		var bad = 0;
		try {
			var utf = QrMake.Encode("你好 ScreenKit", "qr", "utf8", 6, true);
			var gbk = QrMake.Encode("你好 ScreenKit", "qr", "gbk", 6, true);
			Out($"utf8 {utf.PixelWidth}x{utf.PixelHeight} gbk {gbk.PixelWidth}x{gbk.PixelHeight}");
			var bare = QrMake.Encode("你好 ScreenKit", "qr", "utf8", 6, false);
			var zoom = bare.PixelWidth < 360 ? (int)Math.Ceiling(360.0 / bare.PixelWidth) : 1;
			var contentH = Math.Max(1, bare.PixelHeight - QrMake.QuietBottom(bare)) * zoom;
			if (utf.PixelHeight <= contentH) {
				Err("FAIL: 图下应有原文");
				bad++;
			}
			var gap = captiongap(bare, utf);
			Out($"caption gap {gap}px");
			if (gap < 6 || gap > 40) {
				Err($"FAIL: 图与文字间隔应约为半行，实测 {gap}");
				bad++;
			}
			var nocap = QrMake.Encode("hello", "qr", "utf8", 6, false);
			if (nocap.PixelHeight >= utf.PixelHeight) {
				Err("FAIL: 无标题图不应更高");
				bad++;
			}
			var c128 = QrMake.Encode("ABC-123", "code128", "utf8", 4, true);
			Out($"code128 {c128.PixelWidth}x{c128.PixelHeight}");
			var hexBytes = QrMake.ParseHex("68 65 6c 6c 6f");
			if (hexBytes.Length != 5 || hexBytes[0] != 0x68) {
				Err("FAIL: hex 解析");
				bad++;
			}
			var hx = QrMake.Encode("68656c6c6f", "qr", "hex", 6, false);
			var hello = QrMake.Encode("hello", "qr", "utf8", 6, false);
			Out($"hex {hx.PixelWidth}x{hx.PixelHeight} hello {hello.PixelWidth}x{hello.PixelHeight}");
			if (hx.PixelWidth != hello.PixelWidth) {
				Err("FAIL: hex 与 utf8 hello 模块尺寸应相同");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：二维码生成 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;

		static int captiongap(BitmapSource bare, BitmapSource cap) {
			if (bare == null || cap == null) return -1;
			var quiet = QrMake.QuietBottom(bare);
			var zoom = bare.PixelWidth < 360 ? (int)Math.Ceiling(360.0 / bare.PixelWidth) : 1;
			var drawH = Math.Max(1, bare.PixelHeight - quiet) * zoom;
			BitmapSource src = cap;
			if (cap.Format != PixelFormats.Bgra32)
				src = new FormatConvertedBitmap(cap, PixelFormats.Bgra32, null, 0);
			var w = src.PixelWidth;
			var h = src.PixelHeight;
			if (drawH >= h) return -1;
			var stride = w * 4;
			var buf = new byte[stride * h];
			src.CopyPixels(buf, stride, 0);
			var gap = 0;
			for (var y = drawH; y < h; y++) {
				var white = true;
				var row = y * stride;
				for (var x = 0; x < w; x++) {
					var i = row + x * 4;
					if (buf[i] < 250 || buf[i + 1] < 250 || buf[i + 2] < 250) {
						white = false;
						break;
					}
				}
				if (!white) break;
				gap++;
			}
			return gap;
		}
	}

	static int testrename() {
		Out("=== 批量重命名 --test-rename ===");
		var bad = 0;
		var dir = Path.Combine(Path.GetTempPath(), "sk_rename_" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(dir);
		try {
			var a = Path.Combine(dir, "img_001.jpg");
			var b = Path.Combine(dir, "img_002.jpg");
			File.WriteAllText(a, "a");
			File.WriteAllText(b, "b");
			var names = new[] { "img_001.jpg", "img_002.jpg" };
			var (oldp, newp) = BatchRename.CommonPattern(names, false);
			Out($"pattern old={oldp} new={newp}");
			if (oldp.IndexOf("%1", StringComparison.Ordinal) < 0) {
				Err("FAIL: 公共模式应含 %1");
				bad++;
			}
			var opt = new RenameOptions {
				OldPattern = "img_%1.jpg",
				NewPattern = "pic_###.jpg",
			};
			var plans = BatchRename.Plan(new[] { a, b }, names, opt);
			if (plans.Count != 2 || plans[0].To != "pic_001.jpg" || plans[1].To != "pic_002.jpg") {
				Err("FAIL: 编号展开 " + string.Join(",", plans.Select(p => p.To)));
				bad++;
			}
			foreach (var p in plans) {
				if (p.Kind == RenameKind.Ready) BatchRename.Apply(p);
			}
			if (!File.Exists(Path.Combine(dir, "pic_001.jpg")) || File.Exists(a)) {
				Err("FAIL: 未改名到 pic_001.jpg");
				bad++;
			}
			var opt2 = new RenameOptions {
				OldPattern = "2026-09%1 %2",
				NewPattern = "%2",
			};
			var longName = "2026-09-23 阴阳师直播（画饼续命）第一集（骨质发落 / 未知窥探 / 伪人 / 阴）.mp4";
			var p2 = BatchRename.Plan(new[] { Path.Combine(dir, "t.mp4") }, new[] { longName }, opt2);
			if (p2.Count != 1 || p2[0].To != "阴阳师直播（画饼续命）第一集（骨质发落 / 未知窥探 / 伪人 / 阴）.mp4") {
				Err("FAIL: %1 最短匹配 %2 应为标题全文，得到 " + (p2.Count == 0 ? "(空)" : p2[0].To));
				bad++;
			}
			else Out("%1 最短 / %2 标题 OK");
			var miss = BatchRename.Plan(
				new[] { Path.Combine(dir, "t2.mp4") },
				new[] { "2026-03-21 阴阳师直播.mp4" },
				opt2);
			if (miss.Count != 1 || miss[0].To != "2026-03-21 阴阳师直播.mp4") {
				Err("FAIL: 旧式不匹配时应保持原名 " + (miss.Count == 0 ? "(空)" : miss[0].To));
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			try { Directory.Delete(dir, true); } catch { }
		}
		Out(bad == 0 ? "=== OK：批量重命名 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testhash() {
		Out("=== 校验哈希 --test-hash ===");
		var bad = 0;
		var path = Path.Combine(Path.GetTempPath(), "sk_hash_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bin");
		try {
			File.WriteAllBytes(path, Encoding.UTF8.GetBytes("ScreenKit"));
			var row = HashTool.Compute(path, CancellationToken.None);
			Out($"md5={row.Md5} sha256={row.Sha256}");
			if (row.Sha256.Length != 64 || row.Md5.Length != 32) {
				Err("FAIL: 哈希长度");
				bad++;
			}
			if (HashTool.MatchKind(row, row.Sha256) != "SHA-256") {
				Err("FAIL: 比对 SHA-256");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			try { File.Delete(path); } catch { }
		}
		Out(bad == 0 ? "=== OK：校验哈希 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testcodestat() {
		Out("=== 代码统计 --test-codestat ===");
		var bad = 0;
		var root = Path.Combine(Path.GetTempPath(), "sk_cs_" + Guid.NewGuid().ToString("N").Substring(0, 8));
		try {
			Directory.CreateDirectory(Path.Combine(root, "sub"));
			Directory.CreateDirectory(Path.Combine(root, "skip"));
			File.WriteAllText(Path.Combine(root, ".gitignore"), "skip/\n*.log\n");
			File.WriteAllText(Path.Combine(root, "a.cs"), "using X;\r\n// c\r\n\r\nclass A { }\r\n");
			File.WriteAllText(Path.Combine(root, "sub", "b.py"), "# c\n\nprint(1)\n");
			File.WriteAllText(Path.Combine(root, "n.log"), "nope\n");
			File.WriteAllText(Path.Combine(root, "skip", "c.cs"), "class Z {}\n");
			File.WriteAllText(Path.Combine(root, "d.md"), "hi\n\n```cs\nint x;\n```\n");
			if (!CodeStat.matchrules("skip/c.cs", false, new[] { "skip/" })) {
				Err("FAIL: gitignore 目录");
				bad++;
			}
			if (CodeStat.matchrules("keep/a.cs", false, new[] { "*.log", "!keep/" })) {
				Err("FAIL: 取反");
				bad++;
			}
			var r = CodeStat.Run(new[] { root }, true, new[] { "b.py" }, CancellationToken.None);
			var cs = r.Langs.FirstOrDefault(x => x.Name == "C#" && !x.Child);
			var md = r.Langs.FirstOrDefault(x => x.Name == "Markdown");
			Out($"langs={r.Langs.Count} files={r.Files.Count} skip={r.Skipped}");
			if (cs == null || cs.Files != 1 || cs.Code < 2) {
				Err("FAIL: C# 行数");
				bad++;
			}
			if (r.Files.Any(f => f.Name == "b.py" || f.Name == "c.cs" || f.Name == "n.log")) {
				Err("FAIL: 忽略没生效");
				bad++;
			}
			if (md == null || !r.Langs.Any(x => x.Child && x.Name == "C#")) {
				Err("FAIL: Markdown 围栏");
				bad++;
			}
			var all = CodeStat.Sum(r.Langs, null);
			var off = CodeStat.Sum(r.Langs, new HashSet<string>(StringComparer.Ordinal) { "C#" });
			Out($"all={all.Files}/{all.Lines} off={off.Files}/{off.Lines}");
			if (all.Files != r.Files.Count || off.Files != all.Files - 1 || off.Lines >= all.Lines) {
				Err("FAIL: 禁用语言后合计");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex.Message);
			bad++;
		}
		finally {
			try { Directory.Delete(root, true); } catch { }
		}
		Out(bad == 0 ? "=== OK：代码统计 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testcodestatui() {
		Out("=== 代码统计窗口 --test-codestat-ui ===");
		var root = Path.Combine(Path.GetTempPath(), "sk_csui_" + Guid.NewGuid().ToString("N").Substring(0, 8));
		CodeStatWindow win = null;
		try {
			Directory.CreateDirectory(root);
			File.WriteAllText(Path.Combine(root, "a.cs"), "class A { }\n");
			File.WriteAllText(Path.Combine(root, "b.py"), "print(1)\n");
			File.WriteAllText(Path.Combine(root, "c.js"), "let a = 1;\n");
			if (Application.Current != null) Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
			win = new CodeStatWindow();
			win.Show();
			pump();
			var msg = win.SelfTest(root);
			Out(msg);
			if (!msg.StartsWith("OK", StringComparison.Ordinal)) {
				Err("FAIL: " + msg);
				return 1;
			}
			Out("=== OK：代码统计窗口 ===");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL: " + ex.Message);
			return 1;
		}
		finally {
			try { win?.Close(); } catch { }
			try { Directory.Delete(root, true); } catch { }
		}
	}

	static int testtexttool() {
		Out("=== 文本小工具 --test-texttool ===");
		var bad = 0;
		try {
			var s = "你好 ABC";
			var b64 = TextTools.Base64Enc(s);
			if (TextTools.Base64Dec(b64) != s) {
				Err("FAIL: base64 往返");
				bad++;
			}
			var hex = TextTools.GbkHex(s);
			if (TextTools.FromGbkHex(hex) != s) {
				Err("FAIL: gbk hex 往返 " + hex);
				bad++;
			}
			if (TextTools.UrlDec(TextTools.UrlEnc("a b")) != "a b") {
				Err("FAIL: url");
				bad++;
			}
			bad += checkcp(0x41, "41", "41", "41", "41", "41", "41");
			bad += checkcp(0x4E00, "d2 bb", "d2 bb", "a4 40", "88 ea", "ec e9", "");
			bad += checkcp(0x554A, "b0 a1", "b0 a1", "b0 da", "", "", "");
			bad += checkcp(0x570B, "87 f8", "87 f8", "b0 ea", "9a a0", "cf d0", "");
			bad += checkcp(0x3042, "a4 a2", "a4 a2", "", "82 a0", "aa a2", "");
			bad += checkcp(0xE9, "a8 a6", "a8 a6", "", "", "", "e9");
			bad += checkcp(0x20AC, "", "a2 e3", "a3 e1", "", "a2 e6", "");
			bad += checkcp(0xE5E5, "a3 a0", "a3 a0", null, null, null, null);
			bad += checkcp(0xE7C7, "a8 bc", "a8 bc", null, null, null, null);
			bad += checkcp(0x1F600, "", "94 39 fc 36", "", "", "", "");
			bad += checkcp(0xAC00, "", "82 37 cf 35", "", "", "b0 a1", "");
			bad += checkcp(0xA5, "", "81 30 84 36", "", "", "", "a5");
			bad += checkcp(0x100, "", "81 30 8b 38", "", "", "", "");
			if (TextTools.CodePages(0xD800) != null) {
				Err("FAIL: surrogate");
				bad++;
			}
			var st = TextTools.Stats("a\nb");
			if (st.Lines != 2 || st.Chars != 3) {
				Err($"FAIL: stats lines={st.Lines} chars={st.Chars}");
				bad++;
			}
			var pretty = TextTools.JsonPretty("{\"a\":1,\"v\":[[0,\"k\",true,null]]}");
			Out("json pretty:\n" + pretty);
			if (pretty.IndexOf("[0,\"k\",true,null]", StringComparison.Ordinal) < 0
				|| pretty.IndexOf("\n\t\"v\":[\n", StringComparison.Ordinal) < 0) {
				Err("FAIL: json 短数组应在一行，外层展开");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：文本小工具 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testfx() {
		Out("=== 货币换算 --test-fx ===");
		var bad = 0;
		try {
			var calls = 0;
			FxRate.Reset(() => {
				calls++;
				throw new InvalidOperationException("down");
			});
			var fail = FxRate.Quote(1m, "USD", "CNY");
			var fail2 = FxRate.Quote(1m, "EUR", "CNY");
			if (fail.Live || fail.Text.IndexOf("6.733人民币元", StringComparison.Ordinal) < 0
				|| fail.Text.IndexOf("查询失败", StringComparison.Ordinal) < 0) {
				Err("FAIL: 查询失败应回退默认 " + fail.Text);
				bad++;
			}
			if (calls != 1) {
				Err("FAIL: 失败应缓存 10 分钟 calls=" + calls);
				bad++;
			}
			if (fail2.Live || fail2.Text.IndexOf("7.5323人民币元", StringComparison.Ordinal) < 0
				|| fail2.Text.IndexOf("查询失败", StringComparison.Ordinal) < 0) {
				Err("FAIL: 第二次仍用默认 " + fail2.Text);
				bad++;
			}
			var cash = FxRate.Quote(1m, "CNY", "CNY");
			if (!cash.Live || cash.Text.IndexOf("1人民币元", StringComparison.Ordinal) < 0
				|| cash.Text.IndexOf("查询失败", StringComparison.Ordinal) >= 0) {
				Err("FAIL: 人民币对人民币 " + cash.Text);
				bad++;
			}
			if (calls != 1) {
				Err("FAIL: 人民币对人民币不应访问牌价 calls=" + calls);
				bad++;
			}
			try {
				FxRate.Quote(1m, "jiao", "CNY");
				Err("FAIL: 不应再有角");
				bad++;
			}
			catch (ArgumentException) { }
			try {
				FxRate.Parse("<table><tr><td>美元</td><td></td><td></td><td></td><td></td><td>673.3</td></tr></table>", out _);
				Err("FAIL: 牌价不全应失败");
				bad++;
			}
			catch (InvalidOperationException) { }
			var mode = 0;
			FxRate.Reset(() => {
				if (mode != 0) throw new InvalidOperationException("down");
				return fxpage();
			});
			var live = FxRate.Quote(1m, "USD", "CNY");
			mode = 1;
			var again = FxRate.Quote(2m, "USD", "JPY");
			if (!live.Live || live.Text.IndexOf("缓存 10 分钟", StringComparison.Ordinal) < 0
				|| live.Text.IndexOf("6.733人民币元", StringComparison.Ordinal) < 0
				|| live.Text.IndexOf("查询失败", StringComparison.Ordinal) >= 0) {
				Err("FAIL: 实时牌价 " + live.Text);
				bad++;
			}
			if (!again.Live || again.Text.IndexOf("查询失败", StringComparison.Ordinal) >= 0
				|| again.Text.IndexOf("缓存 10 分钟", StringComparison.Ordinal) < 0) {
				Err("FAIL: 缓存期内不应再查 " + again.Text);
				bad++;
			}
			FxRate.Reset(null);
			var real = FxRate.Quote(1m, "HKD", "CNY");
			Out(real.Live ? "中行页面：已取到" : "中行页面：查询失败，已回退默认");
			Out(real.Text);
			if (real.Text.IndexOf("人民币元", StringComparison.Ordinal) < 0) {
				Err("FAIL: 实际查询没有结果");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			FxRate.Reset(null);
		}
		Out(bad == 0 ? "=== OK：货币换算 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static string fxpage() {
		var rows = new[] {
			("美元", "673.3"), ("港币", "85.8"), ("澳门元", "83.26"), ("欧元", "753.23"), ("英镑", "888.72"),
			("日元", "4.2571"), ("韩国元", "0.4996"), ("澳大利亚元", "467.46"), ("加拿大元", "472.04"),
			("新加坡元", "524.6"), ("瑞士法郎", "808.21"), ("泰国铢", "19.94"), ("新台币", "20.99"),
		};
		var sb = new StringBuilder();
		sb.Append("<table>");
		foreach (var row in rows)
			sb.Append("<tr><td>").Append(row.Item1)
				.Append("</td><td></td><td></td><td></td><td></td><td>")
				.Append(row.Item2).Append("</td><td>2026-10-11</td><td>10:00:00</td></tr>");
		sb.Append("</table>");
		return sb.ToString();
	}

	static int checkcp(int cp, string gbk, string gb, string big5, string sjis, string kr, string latin1) {
		var row = TextTools.CodePages(cp);
		if (row == null) {
			Err($"FAIL: cp U+{cp:X}");
			return 1;
		}
		var bad = 0;
		bad += cpsame("gbk", cp, row.Gbk, gbk);
		bad += cpsame("gb18030", cp, row.Gb18030, gb);
		bad += cpsame("big5", cp, row.Big5, big5);
		bad += cpsame("shift_jis", cp, row.ShiftJis, sjis);
		bad += cpsame("euc_kr", cp, row.EucKr, kr);
		bad += cpsame("latin1", cp, row.Latin1, latin1);
		return bad;
	}

	static int cpsame(string name, int cp, string got, string want) {
		if (want == null) return 0;
		if (string.Equals(got ?? "", want ?? "", StringComparison.OrdinalIgnoreCase)) return 0;
		Err($"FAIL: U+{cp:X} {name} got '{got}' want '{want}'");
		return 1;
	}

	static int testfake() {
		Out("=== Bogus 测试数据 --test-fake ===");
		var had = NativeRuntime.HasBogus();
		Out(had ? "已安装" : "未安装，开始下载");
		if (!had) {
			var log = new Progress<string>(s => Out("  " + s));
			try {
				NativeRuntime.InstallBogus(log, null, CancellationToken.None).GetAwaiter().GetResult();
			}
			catch (Exception ex) {
				Err("FAIL install: " + ex.Message);
				return 1;
			}
		}
		if (!NativeRuntime.HasBogus()) {
			Err("FAIL: Bogus.dll 仍不存在");
			return 1;
		}
		var langs = BogusGen.Languages();
		if (langs.Length < 40) {
			Err("FAIL: 语言只有 " + langs.Length);
			return 1;
		}
		FakeLang zh = null;
		FakeLang en = null;
		foreach (var lang in langs) {
			if (lang.Id == "zh_CN") zh = lang;
			if (lang.Id == "en") en = lang;
		}
		if (zh == null || en == null) {
			Err("FAIL: 缺少 zh_CN 或 en");
			return 1;
		}
		if (zh.Kinds.Length >= en.Kinds.Length) {
			Err("FAIL: zh_CN 分类应少于 en（" + zh.Kinds.Length + " / " + en.Kinds.Length + "）");
			return 1;
		}
		Out("语言 " + langs.Length + "，zh_CN " + zh.Kinds.Length + " 类，en " + en.Kinds.Length + " 类");
		if (!fakeone(zh) || !fakeone(en)) return 1;
		foreach (var lang in langs) {
			if (lang.Id is "zh_CN" or "en") continue;
			var kind = lang.Kinds[0];
			string text;
			try { text = BogusGen.Lines(lang.Id, kind, 1); }
			catch (Exception ex) {
				Err("FAIL " + lang.Id + " " + kind + ": " + ex.Message);
				return 1;
			}
			if (string.IsNullOrWhiteSpace(text)) {
				Err("FAIL " + lang.Id + " " + kind + " empty");
				return 1;
			}
		}
		try {
			BogusGen.Lines("en", "nope", 1);
			Err("FAIL: bad kind accepted");
			return 1;
		}
		catch (ArgumentException) { }
		try {
			BogusGen.Lines("no-such", "name", 1);
			Err("FAIL: bad locale accepted");
			return 1;
		}
		catch (ArgumentException) { }
		if (!had) {
			NativeRuntime.UninstallBogus();
			if (NativeRuntime.HasBogus()) {
				Err("FAIL: 卸载后文件还在");
				return 1;
			}
			Out("已卸载（本次测试下载的）");
		}
		Out("OK");
		return 0;
	}

	static int test7za() {
		Out("=== 7za 解压 --test-7za ===");
		if (!NativeRuntime.Has7za()) {
			Err("FAIL: 缺少 7za.dll");
			return 1;
		}
		return SevenZipExtract.SelfTest(Out, Err);
	}

	static int testhangul() {
		Out("=== 韩语输入 --test-hangul ===");
		string one(string keys, string want) {
			string got = Hangul.Type(keys);
			if (got == want) return null;
			return keys + " -> " + got + " != " + want;
		}
		string err = one("gksrmf", "한글") ?? one("rksk", "가나") ?? one("r", "ㄱ") ?? one("R", "ㄲ")
			?? one("w", "ㅈ") ?? one("W", "ㅉ") ?? one("q", "ㅂ") ?? one("e", "ㄷ") ?? one("d", "ㅇ")
			?? one("qse", "ㅂㄴㄷ") ?? one("hk", "ㅘ") ?? one("rks\b", "가") ?? spancheck();
		if (err == null) err = testimeengine();
		if (err != null) {
			Err("FAIL " + err);
			return 1;
		}
		Out("한글 / 가나 / ㄱ / ㄲ / ㅈ / ㅂㄴㄷ / ㅘ / 가");
		Out("OK");
		return 0;
	}

	static string spancheck() {
		var h = new Hangul();
		foreach (var ch in "dkss") if (!h.Push(ch)) return "push";
		if (h.Text != "안ㄴ") return "partial " + h.Text;
		var lo = new List<string>();
		var hi = new List<string>();
		h.Spans(lo, hi);
		if (lo.Count != 1 || string.CompareOrdinal("안녕", lo[0]) < 0 || string.CompareOrdinal("안녕", hi[0]) >= 0)
			return "span 안녕";
		if (string.CompareOrdinal("안개", lo[0]) >= 0 && string.CompareOrdinal("안개", hi[0]) < 0)
			return "span 안개";
		if (!h.Push('u') || h.Text != "안녀") return "vowel " + h.Text;
		h.Spans(lo, hi);
		if (lo.Count != 1 || string.CompareOrdinal("안녕", lo[0]) < 0 || string.CompareOrdinal("안녕", hi[0]) >= 0)
			return "span 녀";
		if (!ImeCaret.GvimInsertMode("i") || ImeCaret.GvimInsertMode("n") || !ImeCaret.GvimInsertMode("R"))
			return "gvim-mode";
		return null;
	}

	static string testimeengine() {
		var e = new ImeEngine();
		e.LoadMeta(false, Lang.Ko, false, false);
		void tap(int vk) {
			e.Key(vk, true, false, false, false, false);
			e.Key(vk, false, false, false, false, false);
		}
		tap(Vk.A + ('g' - 'a'));
		tap(Vk.A + ('k' - 'a'));
		tap(Vk.A + ('s' - 'a'));
		if (e.Preedit.IndexOf('ㅎ') < 0) return "preedit " + e.Preedit;
		var sp = e.Key(Vk.Space, true, false, false, false, false);
		if (sp.Texts.Count < 1 || sp.Texts[0] != "한") return "commit " + string.Join(",", sp.Texts.ToArray());
		e.LoadMeta(false, Lang.Wubi, false, false);
		e.Next();
		if (e.Off || e.LangCode != "ja") return "cycle ja " + e.LangCode;
		e.Next();
		if (e.LangCode != "ko") return "cycle ko " + e.LangCode;
		e.Next();
		if (!e.Off) return "cycle off";
		e.Next();
		if (e.Off || e.LangCode != "wubi") return "cycle wubi";
		e.ApplyOpts(true, true, true,
			Hot.FromCombo("Ctrl+Alt+1"), Hot.FromCombo("Ctrl+Alt+2"),
			Hot.FromCombo("Ctrl+Alt+3"), Hot.FromCombo("Ctrl+Alt+4"),
			Hot.FromCombo("Ctrl+`"));
		e.SetOff(true);
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (e.Off || e.LangCode != "ja") return "hot ja " + e.LangCode + " off=" + e.Off;
		e.Key(Vk.D0 + 4, true, false, true, true, false);
		if (!e.Off) return "hot off";
		// 语言热键是切换：不是这门语言就切过去，已是这门语言就关闭，按键交给当前窗口
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (e.Off || e.LangCode != "ja") return "toggle ja on " + e.LangCode + " off=" + e.Off;
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (!e.Off) return "toggle ja off";
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (e.Off || e.LangCode != "ja") return "toggle ja reopen " + e.LangCode;
		e.ToggleEn();
		if (e.Now != View.En) return "toggle en " + e.Now;
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (!e.Off) return "toggle ja from en should off " + e.Now + " off=" + e.Off;
		e.Key(Vk.D0 + 1, true, false, true, true, false);
		if (e.Off || e.LangCode != "wubi") return "toggle wubi " + e.LangCode;
		e.Key(Vk.D0 + 1, true, false, true, true, false);
		if (!e.Off) return "toggle wubi off";
		e.LoadMeta(false, Lang.Ja, false, false);
		tap(Vk.A);
		var kn = e.Key(Vk.Space, true, false, false, false, false);
		if (kn.Texts.Count < 1 || kn.Texts[0] != "あ") return "kana " + string.Join(",", kn.Texts.ToArray());
		// 禁用的语言：快捷键不切过去，循环也跳过
		e.ApplyOpts(true, false, false,
			Hot.FromCombo("Ctrl+Alt+1"), Hot.FromCombo("Ctrl+Alt+2"),
			Hot.FromCombo("Ctrl+Alt+3"), Hot.FromCombo("Ctrl+Alt+4"),
			Hot.FromCombo("Ctrl+`"));
		e.SetOff(true);
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (!e.Off) return "disabled ja hot opened";
		e.Key(Vk.D0 + 3, true, false, true, true, false);
		if (!e.Off) return "disabled ko hot opened";
		e.Key(Vk.Oem3, true, false, true, false, false);
		if (e.Off || e.LangCode != "wubi") return "disabled cycle wubi";
		e.Key(Vk.D0 + 2, true, false, true, true, false);
		if (e.Off || e.LangCode != "wubi") return "disabled ja toggle " + e.LangCode + " off=" + e.Off;
		e.Key(Vk.D0 + 1, true, false, true, true, false);
		if (!e.Off) return "disabled wubi toggle off";
		e.Key(Vk.Oem3, true, false, true, false, false);
		if (e.Off || e.LangCode != "wubi") return "disabled cycle reopen wubi";
		e.Key(Vk.Oem3, true, false, true, false, false);
		if (!e.Off) return "disabled cycle off";
		e.ApplyOpts(false, true, false,
			Hot.FromCombo("Ctrl+Alt+1"), Hot.FromCombo("Ctrl+Alt+2"),
			Hot.FromCombo("Ctrl+Alt+3"), Hot.FromCombo("Ctrl+Alt+4"),
			Hot.FromCombo("Ctrl+`"));
		e.SetOff(true);
		e.Key(Vk.D0 + 1, true, false, true, true, false);
		if (!e.Off) return "disabled wubi hot opened";
		e.Key(Vk.Oem3, true, false, true, false, false);
		if (e.Off || e.LangCode != "ja") return "disabled cycle ja " + e.LangCode;
		e.ApplyOpts(false, true, true,
			Hot.FromCombo("Ctrl+Alt+1"), Hot.FromCombo("Ctrl+Alt+2"),
			Hot.FromCombo("Ctrl+Alt+3"), Hot.FromCombo("Ctrl+Alt+4"),
			Hot.FromCombo("Ctrl+`"));
		e.LoadMeta(false, Lang.Ko, false, true);
		e.Next();
		if (e.Off || e.LangCode != "ja") return "paused ja+ko " + e.LangCode;
		var opt = new OcrOptions { ImeWubiOn = false, ImeJaOn = true, ImeKoOn = true };
		var copy = opt.Clone();
		if (copy.ImeWubiOn || !copy.ImeJaOn || !copy.ImeKoOn) return "clone ime langs";
		return null;
	}

	static int testvimcaret() {
		Out("=== gVim 光标 --test-vim-caret ===");
		Out("请把 gVim 置于前台后再运行本测试。");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		var caret = new ImeCaret();
		ImeCaret.BindShared(caret);
		caret.AttachDispatcher(Dispatcher.CurrentDispatcher);
		caret.Start();
		for (int i = 0; i < 4; i++) {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}
		var note = caret.ProbeVim(out var px, out var py);
		Out(note);
		caret.Dispose();
		if (note.StartsWith("ok ", StringComparison.Ordinal)) {
			Out("OK");
			return 0;
		}
		Err("FAIL: " + note);
		return 1;
	}

	static int testime() {
		Out("=== 输入法词库 --test-ime ===");
		var path = Path.Combine(Path.GetTempPath(), "screenkit-ime-test.db");
		try { if (File.Exists(path)) File.Delete(path); } catch { }
		try {
			if (!NativeRuntime.HasSqlite()) {
				Err("FAIL: 缺少 e_sqlite3.dll");
				return 1;
			}
			SQLitePCL.Batteries_V2.Init();
			var csb = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path };
			using (var c = new Microsoft.Data.Sqlite.SqliteConnection(csb.ToString())) {
				c.Open();
				using var cmd = c.CreateCommand();
				cmd.CommandText = @"CREATE TABLE kr_word (text TEXT PRIMARY KEY, freq INTEGER NOT NULL);
CREATE TABLE kr_hanja (hangul TEXT NOT NULL, hanja TEXT NOT NULL, rank INTEGER NOT NULL, PRIMARY KEY (hangul, hanja));
INSERT INTO kr_word(text,freq) VALUES('한국',100),('한국어',80),('학교',90),('안녕',200),('안녕하세요',180),('안개',190),('너무',300);
INSERT INTO kr_hanja(hangul,hanja,rank) VALUES('한국','韓國',1),('학교에','學校에',1);";
				cmd.ExecuteNonQuery();
			}
			ImeLex.Use(path);
			var han = ImeLex.Hanja("한국");
			if (han != "韓國") {
				Err("FAIL hanja " + han);
				return 1;
			}
			var rows = ImeLex.Query("한");
			if (rows.Count < 2 || rows[0].Text != "한국" || rows[1].Text != "한국어") {
				Err("FAIL query " + string.Join(",", rows.ConvertAll(x => x.Text).ToArray()));
				return 1;
			}
			if (rows[0].Comment != "韓國") {
				Err("FAIL note " + rows[0].Comment);
				return 1;
			}
			var mixed = ImeLex.Hanja("학교에");
			if (mixed != "學校에") {
				Err("FAIL mixed " + mixed);
				return 1;
			}
			var eng = new ImeEngine();
			eng.LoadMeta(false, Lang.Ko, false, false);
			void tapk(char ch) {
				int vk = Vk.A + (ch - 'a');
				eng.Key(vk, true, false, false, false, false);
				eng.Key(vk, false, false, false, false, false);
			}
			foreach (var ch in "dkss") tapk(ch);
			bool hello = false, stray = false;
			foreach (var c in eng.PageItems) {
				if (c.Text == "안녕" || c.Text == "안녕하세요") hello = true;
				if (c.Text == "안개" || c.Text == "너무") stray = true;
			}
			if (!hello || stray) {
				Err("FAIL partial " + string.Join(",", eng.PageItems.Select(x => x.Text).ToArray()));
				return 1;
			}
			Out("한국 / 한국어 / 學校에 / 안ㄴ→안녕");
			Out("OK");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			return 1;
		}
		finally {
			try { ImeLex.Close(); } catch { }
			try { if (File.Exists(path)) File.Delete(path); } catch { }
		}
	}

	// ───────── 自定义词库（五笔 / 日语 / 韩语）─────────

	/// <summary>造一份临时 ime.db 和 dict/ 文本，走一遍同步、导入、导出、删除、清空。</summary>
	static int testimedic() {
		Out("=== 自定义词库 --test-ime-dict ===");
		var dir = Path.Combine(Path.GetTempPath(), "screenkit-imedict-test");
		var db = Path.Combine(dir, "ime.db");
		var dict = Path.Combine(dir, "dict");
		string fail = null;
		try {
			if (Directory.Exists(dir)) Directory.Delete(dir, true);
			Directory.CreateDirectory(dict);
			if (!NativeRuntime.HasSqlite()) {
				Err("FAIL: 缺少 e_sqlite3.dll");
				return 1;
			}
			SQLitePCL.Batteries_V2.Init();
			var csb = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = db };
			using (var c = new Microsoft.Data.Sqlite.SqliteConnection(csb.ToString())) {
				c.Open();
				using var cmd = c.CreateCommand();
				cmd.CommandText = @"CREATE TABLE wubi (code TEXT NOT NULL, text TEXT NOT NULL, rank INTEGER NOT NULL, PRIMARY KEY (code, text));
CREATE TABLE trad (simp TEXT NOT NULL, trad TEXT NOT NULL, rank INTEGER NOT NULL, PRIMARY KEY (simp, trad));
CREATE TABLE kr_word (text TEXT PRIMARY KEY, freq INTEGER NOT NULL);
CREATE TABLE kr_hanja (hangul TEXT NOT NULL, hanja TEXT NOT NULL, rank INTEGER NOT NULL, PRIMARY KEY (hangul, hanja));
CREATE TABLE ja_word (reading TEXT NOT NULL, text TEXT NOT NULL, rank INTEGER NOT NULL, PRIMARY KEY (reading, text));
INSERT INTO wubi(code,text,rank) VALUES('abqi','七联锁',1000),('abcd','内置',1000),('abcd','内建',1001),('abcd','鿍',1000000),('abce','鿎',0),('abcf','蘛',-30),('abcg','啰',-3080);
INSERT INTO kr_word(text,freq) VALUES('한국',100);
INSERT INTO kr_hanja(hangul,hanja,rank) VALUES('한국','韓國',1);
INSERT INTO ja_word(reading,text,rank) VALUES('きょう','今日',1);";
				cmd.ExecuteNonQuery();
			}
			ImeLex.Use(db);
			ImeDict.SetRootForTest(dict);
			File.WriteAllText(Path.Combine(dict, "wubi.txt"),
				"# 导出的小词库\r\nabqi 七联锁\r\nxyxy 神奇\r\n七联锁 abqi\r\n单字段\r\n",
				Encoding.Unicode);
			File.WriteAllText(Path.Combine(dict, "ja.txt"),
				"きょう\t今日\r\nkyou\t京\r\n日本語 にほんご\r\n", new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(dict, "kr.txt"),
				"한국어\r\n안녕하세요 200\r\n", new UTF8Encoding(false));

			int n = ImeDict.SyncAll();
			if (n != 7) fail = "sync " + n + " " + ImeLex.UserError;

			// 文件没变不再重导
			if (fail == null && ImeDict.SyncAll() != 0) fail = "sync again";

			// 五笔：用户词盖过同码内置词，倒序写的那条也认
			if (fail == null) {
				var rows = ImeLex.QueryWubi("abqi", false, true);
				if (rows.Count == 0 || rows[0].Raw != "七联锁" || rows[0].Picks <= 0) fail = "wubi rank";
			}
			if (fail == null) {
				var rows = ImeLex.QueryWubi("xyxy", false, true);
				if (rows.Count == 0 || rows[0].Raw != "神奇") fail = "wubi ordered pair";
			}
			if (fail == null) {
				var rows = ImeLex.QueryWubi("abcd", false, true);
				if (rows.Count == 0 || rows[0].Raw != "内置") fail = "wubi builtin";
			}
			// 生僻字开关：rank 0 和 1000000 的算生僻，默认不要
			if (fail == null) {
				bool hit = false;
				foreach (var r in ImeLex.QueryWubi("abcd", false, false)) if (r.Raw == "鿍") hit = true;
				if (hit) fail = "rare shown";
				hit = false;
				foreach (var r in ImeLex.QueryWubi("abcd", false, true)) if (r.Raw == "鿍") hit = true;
				if (!hit) fail = "rare hidden";
			}
			if (fail == null) {
				if (ImeLex.QueryWubi("abce", false, false).Count != 0) fail = "rare zero shown";
				if (ImeLex.QueryWubi("abce", false, true).Count == 0) fail = "rare zero hidden";
			}
			// 字表判定：GB2312 七千字表外又很少用的算生僻；表外但常用的（啰）不算
			if (fail == null) {
				if (ImeLex.QueryWubi("abcf", false, false).Count != 0) fail = "charset rare shown";
				if (ImeLex.QueryWubi("abcf", false, true).Count == 0) fail = "charset rare hidden";
				if (ImeLex.QueryWubi("abcg", false, false).Count == 0) fail = "busy char hidden";
			}
			// 引擎里打字：关掉生僻字只剩常用词，打开后生僻字进来
			if (fail == null) {
				var eng = new ImeEngine();
				eng.LoadMeta(false, Lang.Wubi, false, false, false);
				foreach (var ch in "abcd") {
					eng.Key(Vk.A + (ch - 'a'), true, false, false, false, false);
					eng.Key(Vk.A + (ch - 'a'), false, false, false, false, false);
				}
				bool hasrare = false, hasbuilt = false;
				foreach (var c in eng.PageItems) {
					if (c.Text == "鿍") hasrare = true;
					if (c.Text == "内置") hasbuilt = true;
				}
				if (hasrare || !hasbuilt) fail = "engine rare off " + hasrare + "/" + hasbuilt;
				eng.SetRare(true);
				hasrare = false;
				foreach (var c in eng.PageItems) if (c.Text == "鿍") hasrare = true;
				if (!hasrare) fail = "engine rare on";
			}
			// 日语：假名和罗马字读音都要落到同一读音上
			if (fail == null) {
				var rows = ImeLex.QueryJa("きょう");
				bool hit = false;
				foreach (var r in rows) if (r.Raw == "今日" || r.Text == "今日") hit = true;
				if (!hit) fail = "ja kana";
			}
			if (fail == null) {
				var rows = ImeLex.QueryJa("きょう");
				bool hit = false;
				foreach (var r in rows) if (r.Raw == "京" || r.Text == "京") hit = true;
				if (!hit) fail = "ja romaji";
			}
			// 韩语
			if (fail == null) {
				var rows = ImeDict.List("ko");
				bool hit = false;
				foreach (var e in rows) if (e.Text == "한국어") hit = true;
				if (!hit || rows.Count != 2) fail = "ko list " + rows.Count;
			}
			// 选用次数记在 pick 表，重导词库文本不会冲掉
			if (fail == null) {
				ImeLex.TouchWubi("abqi", "七联锁");
				ImeLex.TouchWubi("abqi", "七联锁");
				int picks = 0;
				foreach (var r in ImeLex.QueryWubi("abqi", false, true)) if (r.Raw == "七联锁") picks = r.Picks;
				if (picks != 2) fail = "touch picks " + picks;
				var path = ImeDict.FileOf("wubi");
				File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(2));
				ImeDict.Sync("wubi");
				picks = 0;
				foreach (var r in ImeLex.QueryWubi("abqi", false, true)) if (r.Raw == "七联锁") picks = r.Picks;
				if (picks != 2) fail = "picks after sync " + picks;
			}
			// 外部文件导入：并进词库文本，同时在库里
			if (fail == null) {
				var ext = Path.Combine(dir, "外部词库.txt");
				File.WriteAllText(ext, "yyih\t方波\r\nzzzz\t鿍\r\nbadline\r\n", new UTF8Encoding(false));
				int total, bad;
				int add = ImeDict.Import("wubi", ext, out total, out bad);
				if (add != 2 || bad != 1 || total != 4) fail = "import add=" + add + " bad=" + bad + " total=" + total;
			}
			if (fail == null) {
				bool hit = false;
				foreach (var e in ImeDict.List("wubi")) if (e.Text == "方波") hit = true;
				if (!hit) fail = "import db";
			}
			// 自定义词库里的词一直出（哪怕生僻）；平时选用过的生僻词跟着开关，置顶后又一直出
			if (fail == null) {
				bool hit = false;
				foreach (var r in ImeLex.QueryWubi("zzzz", false, false)) if (r.Raw == "鿍") hit = true;
				if (!hit) fail = "custom rare hidden";
				ImeLex.TouchWubi("zzzy", "鿍");
				hit = false;
				foreach (var r in ImeLex.QueryWubi("zzzy", false, false)) if (r.Raw == "鿍") hit = true;
				if (hit) fail = "picked rare shown";
				hit = false;
				foreach (var r in ImeLex.QueryWubi("zzzy", false, true)) if (r.Raw == "鿍") hit = true;
				if (!hit) fail = "picked rare hidden on";
				ImeLex.TogglePinWubi("zzzy", "鿍");
				hit = false;
				foreach (var r in ImeLex.QueryWubi("zzzy", false, false)) if (r.Raw == "鿍") hit = true;
				if (!hit) fail = "pinned rare hidden";
			}
			// 导出再解析，条数和内容对得上
			if (fail == null) {
				var outfile = Path.Combine(dir, "导出.txt");
				int cnt = ImeDict.Export("wubi", outfile);
				int bad;
				var back = ImeDict.Parse("wubi", ImeDict.ReadText(outfile), out bad);
				if (cnt != back.Count || bad != 0) fail = "export " + cnt + "/" + back.Count + " bad=" + bad;
			}
			// 删除：库和文本里都没有了
			if (fail == null) {
				ImeDictEntry one = null;
				foreach (var e in ImeDict.List("wubi")) if (e.Text == "方波") one = e;
				ImeDict.Remove("wubi", one);
				foreach (var e in ImeDict.List("wubi")) if (e.Text == "方波") fail = "remove db";
				int bad;
				foreach (var e in ImeDict.Read("wubi", out bad)) if (e.Text == "方波") fail = "remove file";
			}
			// 清空
			if (fail == null) {
				ImeDict.Clear("ko");
				if (ImeDict.List("ko").Count != 0) fail = "clear db";
				int bad;
				if (ImeDict.Read("ko", out bad).Count != 0) fail = "clear file";
			}
			if (fail != null) {
				Err("FAIL " + fail);
				return 1;
			}
			Out("同步 7 条 · 五笔同码用户词优先 · 日语假名/罗马字 · 韩语 · 导入导出 · 删除 · 清空");
			Out("OK");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			return 1;
		}
		finally {
			try { ImeDict.SetRootForTest(null); } catch { }
			try { ImeLex.Close(); } catch { }
			try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
		}
	}

	/// <summary>开一下词库窗口和输入法设置窗，确认 XAML 资源、加载、列数据都过得去。</summary>
	static int testimedictui() {
		Out("=== 词库窗口 --test-ime-dict-ui ===");
		if (!ImeLex.DbInstalled) {
			Err("FAIL: 程序旁没有 ime.db（帮助 → 安装功能 里装输入法词库）");
			return 1;
		}
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		ImeDictWindow dict = null;
		ImeSettingsWindow set = null;
		try {
			dict = new ImeDictWindow();
			dict.Show();
			pump();
			if (!dict.IsVisible) {
				Err("FAIL: 词库窗口没显示");
				return 1;
			}
			Out("词库窗口打开，五笔用户词 " + dict.RowCount + " 条");
			if (dict.RowCount <= 0) {
				Err("FAIL: 词库窗口没有用户词");
				return 1;
			}
			set = new ImeSettingsWindow(new OcrOptions());
			set.Show();
			pump();
			if (!set.IsVisible) {
				Err("FAIL: 输入法设置窗没显示");
				return 1;
			}
			Out("词库窗口 / 输入法设置窗都能打开");
			Out("OK");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			return 1;
		}
		finally {
			try { dict?.Close(); } catch { }
			try { set?.Close(); } catch { }
		}
	}

	static void pump() {
		for (int i = 0; i < 6; i++) {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
				new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}
	}

	/// <summary>量按键处理耗时：候选查询、候选条、托盘都在里面。
	/// 钩子回调超过系统 LowLevelHooksTimeout（默认 300ms）会被静默摘掉，之后按键就没反应。</summary>
	static int testimekey() {
		Out("=== 按键耗时 --test-ime-key ===");
		if (!ImeLex.DbInstalled) {
			Err("FAIL: 程序旁没有 ime.db（帮助 → 安装功能 里装输入法词库）");
			return 1;
		}
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		var ime = new HangulIme();
		var rows = new List<(string tag, double hook, double ui)>();
		try {
			void tap(string tag, int vk) {
				long t0 = Stopwatch.GetTimestamp();
				ime.TestKey(vk, true);
				ime.TestKey(vk, false);
				long t1 = Stopwatch.GetTimestamp();
				pump();     // 候选条的绘制排在钩子后面；这段占着 UI 线程，下一键也会被拖住
				long t2 = Stopwatch.GetTimestamp();
				rows.Add((tag,
					(t1 - t0) * 1000.0 / Stopwatch.Frequency,
					(t2 - t1) * 1000.0 / Stopwatch.Frequency));
			}
			void code(string lang, string s) {
				for (int i = 0; i < s.Length; i++) tap($"{lang}#{i + 1} {s[i]}", Vk.A + (s[i] - 'a'));
			}
			ime.Remember("wubi", false, false);
			long tw = Stopwatch.GetTimestamp();
			ime.TestBegin();
			pump();
			double warm = (Stopwatch.GetTimestamp() - tw) * 1000.0 / Stopwatch.Frequency;
			string fail = null;
			// 打字到一半候选条要出来，上屏后要收起来（绘制排在钩子后面，靠 pump 跑完）
			code("wubi", "wqvb");
			if (!ime.BarShown) fail = "打 wqvb 后候选条没出来";
			tap("wubi 空格", Vk.Space);
			if (ime.BarShown) fail = "上屏后候选条没收起";
			if (fail != null) {
				Err("FAIL: " + fail);
				return 1;
			}
			foreach (var s in new[] { "wqvb", "ypsu", "gip", "lwty", "abcd", "ggll" }) {
				code("wubi", s);
				tap("wubi 退格", Vk.Back);
				tap("wubi 补一码", Vk.A + (s[s.Length - 1] - 'a'));
				tap("wubi 空格", Vk.Space);
			}
			// 第一码候选最多的一档
			for (int i = 0; i < 12; i++) { tap("wubi 单码", Vk.A); tap("wubi 退格", Vk.Back); }
			int wubi = rows.Count;
			ime.Remember("ja", false, false);
			long tw2 = Stopwatch.GetTimestamp();
			ime.TestBegin();
			pump();
			double warm2 = (Stopwatch.GetTimestamp() - tw2) * 1000.0 / Stopwatch.Frequency;
			foreach (var s in new[] { "kyou", "nihongo", "kore", "sore" }) {
				code("ja", s);
				tap("ja 空格", Vk.Space);
				tap("ja 退格", Vk.Back);
			}
			ime.TestEnd();
			var hooks = new List<double>(rows.Count);
			var uis = new List<double>(rows.Count);
			foreach (var r in rows) { hooks.Add(r.hook); uis.Add(r.ui); }
			hooks.Sort();
			uis.Sort();
			double sumh = 0;
			foreach (var v in hooks) sumh += v;
			Out($"五笔 {wubi} 键，日语 {rows.Count - wubi} 键；启用准备 冷 {warm:0.0} ms / 热 {warm2:0.0} ms（启动时会后台预热，打字时算热）");
			Out($"钩子回调 最小 {hooks[0]:0.0} ms，中位 {hooks[hooks.Count / 2]:0.0} ms，平均 {sumh / hooks.Count:0.0} ms，最大 {hooks[hooks.Count - 1]:0.0} ms（超过 300ms 系统就摘钩子）");
			Out($"随后绘制 最小 {uis[0]:0.0} ms，中位 {uis[uis.Count / 2]:0.0} ms，最大 {uis[uis.Count - 1]:0.0} ms");
			var slow = new List<(string tag, double hook, double ui)>(rows);
			slow.Sort((a, b) => (b.hook + b.ui).CompareTo(a.hook + a.ui));
			foreach (var s in slow) {
				if (s.hook + s.ui < 40) break;
				Out($"  慢键 {s.hook:0.0}+{s.ui:0.0} ms  {s.tag}");
			}
			if (hooks[hooks.Count - 1] > 120 || uis[uis.Count - 1] > 280) {
				Err("FAIL: 有按键把钩子拖过 120 ms，钩子可能被系统摘掉");
				return 1;
			}
			Out("OK");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			return 1;
		}
		finally {
			try { ime.TestEnd(); } catch { }
			try { ime.Dispose(); } catch { }
		}
	}

	/// <summary>Chromium 这类自绘光标的程序没有系统插入符，验证 UIA 后台查询能拿到光标。</summary>
	static int testimecaret() {
		Out("=== 输入法光标 --test-ime-caret ===");
		var fg = GetForegroundWindow();
		Out("foreground=" + fg.ToInt64());
		ImeUiaCaret.Request();
		int x = 0, y = 0;
		bool got = false;
		for (int i = 0; i < 40; i++) {
			if (ImeUiaCaret.TryGet(fg, out x, out y)) { got = true; break; }
			System.Threading.Thread.Sleep(50);
		}
		if (got) Out($"uia={x},{y}");
		else Err("FAIL: UIA 没有取到光标（前台程序没有 TextPattern，或焦点不在文本上）");
		var pt = System.Windows.Forms.Cursor.Position;
		Out($"mouse={pt.X},{pt.Y}");
		Out(ScreenDpi.BuildReport());
		return got ? 0 : 1;
	}

	static int testimeja() {
		Out("=== 日语活用 --test-ime-ja ===");
		var err = ImeJaExpand.Check();
		if (err != null) {
			Err("FAIL " + err);
			return 1;
		}
		if (File.Exists(ImeLex.PathOf) && ImeJaExpand.IsCurrent(ImeLex.PathOf)) {
			var rows = ImeLex.QueryJa("よみがえる");
			var hit = false;
			foreach (var r in rows)
				if (r.Text == "蘇る" || r.Raw == "蘇る") hit = true;
			if (!hit) {
				Err("FAIL query " + string.Join(",", rows.ConvertAll(x => x.Text).ToArray()));
				return 1;
			}
			var part = ImeLex.QueryJa("よみが");
			hit = false;
			foreach (var r in part)
				if (r.Text == "蘇る" || r.Raw == "蘇る") hit = true;
			if (!hit) {
				Err("FAIL prefix " + string.Join(",", part.ConvertAll(x => x.Text).ToArray()));
				return 1;
			}
			Out("よみがえる " + string.Join(" ", rows.ConvertAll(x => x.Text).ToArray()));
			Out("よみが " + part.Count);
		}
		Out("OK");
		return 0;
	}

	static int imejaexpand() {
		Out("=== 日语活用写入词库 --ime-ja-expand ===");
		var ime = ImeLex.PathOf;
		var dict = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dict3.bin");
		if (!File.Exists(ime)) {
			Err("FAIL: 没有 ime.db");
			return 1;
		}
		if (!File.Exists(dict)) {
			Err("FAIL: 没有 dict3.bin");
			return 1;
		}
		try {
			var n = ImeJaExpand.Fill(ime, dict, Out);
			Out("写入 " + n);
			Out("OK");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			return 1;
		}
	}

	/// <summary>把一份 ime.db 清成能上传的样子：另存一份，删掉个人数据表（自定义词库、置顶、选用次数、
	/// 老版本混在库里的 user_* 表）再压紧。默认源是程序旁 ime.db，产物是旁边的 ime.clean.db。</summary>
	static int imedbclean(string src, string dst) {
		Out("=== 清理 ime.db --ime-db-clean ===");
		if (string.IsNullOrWhiteSpace(src)) src = ImeLex.PathOf;
		src = Path.GetFullPath(src);
		if (!File.Exists(src)) {
			Err($"FAIL: 没有 {src}");
			return 1;
		}
		if (string.IsNullOrWhiteSpace(dst)) dst = Path.Combine(Path.GetDirectoryName(src) ?? ".", "ime.clean.db");
		dst = Path.GetFullPath(dst);
		if (!NativeRuntime.HasSqlite()) {
			Err("FAIL: 缺少 e_sqlite3.dll");
			return 1;
		}
		SQLitePCL.Batteries_V2.Init();
		var personal = new[] { "user_wubi", "user_ja", "user_kr", "custom", "pin", "pick", "meta" };
		string connstr(string path, Microsoft.Data.Sqlite.SqliteOpenMode mode) =>
			new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder {
				DataSource = path, Mode = mode, Pooling = false
			}.ToString();
		try {
			try { if (File.Exists(dst)) File.Delete(dst); } catch { }
			using (var c = new Microsoft.Data.Sqlite.SqliteConnection(
				connstr(src, Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly))) {
				c.Open();
				using var v = c.CreateCommand();
				v.CommandText = "VACUUM INTO $p";
				v.Parameters.AddWithValue("$p", dst);
				v.ExecuteNonQuery();
			}
			int gone = 0;
			using (var c = new Microsoft.Data.Sqlite.SqliteConnection(
				connstr(dst, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite))) {
				c.Open();
				foreach (var t in personal) {
					long n;
					try {
						using var q = c.CreateCommand();
						q.CommandText = $"SELECT count(*) FROM {t}";
						n = Convert.ToInt64(q.ExecuteScalar());
					}
					catch { continue; }     // 本来就没这张表
					using (var d = c.CreateCommand()) {
						d.CommandText = $"DROP TABLE IF EXISTS {t}";
						d.ExecuteNonQuery();
					}
					Out($"   删掉 {t}（{n} 行）");
					gone++;
				}
				using (var z = c.CreateCommand()) {
					z.CommandText = "VACUUM";
					z.ExecuteNonQuery();
				}
				using (var l = c.CreateCommand()) {
					l.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
					using var r = l.ExecuteReader();
					while (r.Read()) Out($"   留下 {r.GetString(0)}");
				}
			}
			Out($"清掉 {gone} 张个人数据表，{new FileInfo(src).Length / 1048576.0:0.0} MB → {new FileInfo(dst).Length / 1048576.0:0.0} MB");
			Out($"产物：{dst}");
			Out("OK");
			return 0;
		}
		catch (Exception ex) {
			Err($"FAIL {ex.Message}");
			return 1;
		}
	}

	/// <summary>把一份文本词库并进程序旁 dict/&lt;kind&gt;.txt，并同步进 ime.db。</summary>
	static int imedictimport(string kind, string file) {
		Out("=== 导入自定义词库 " + kind + " ===");
		if (!ImeDict.Known(kind)) {
			Err("FAIL: 语言要 wubi / ja / ko");
			return 1;
		}
		if (string.IsNullOrWhiteSpace(file) || !File.Exists(file)) {
			Err("FAIL: 找不到词库文件 " + file);
			return 1;
		}
		if (!ImeLex.Ready) {
			Err("FAIL: 程序旁没有可用的 ime.db（帮助 → 安装功能 里装输入法词库）");
			return 1;
		}
		Out("词库文件 " + ImeDict.FileOf(kind));
		int total, bad;
		int add = ImeDict.Import(kind, file, out total, out bad);
		int have = ImeDict.List(kind).Count;
		Out($"新并入 {add} 条，词库文本共 {total} 条，跳过 {bad} 行，库里的用户词共 {have} 条");
		Out("OK");
		return 0;
	}

	static int testpinyin() {		Out("=== 中文转拼音 --test-pinyin ===");
		var had = NativeRuntime.HasNPinyin();
		Out(had ? "已安装" : "未安装，开始下载");
		if (!had) {
			var log = new Progress<string>(s => Out("  " + s));
			try {
				NativeRuntime.InstallNPinyin(log, null, CancellationToken.None).GetAwaiter().GetResult();
			}
			catch (Exception ex) {
				Err("FAIL install: " + ex.Message);
				return 1;
			}
		}
		if (!NativeRuntime.HasNPinyin()) {
			Err("FAIL: NPinyin.dll 仍不存在");
			return 1;
		}
		string py;
		string ini;
		try {
			py = PinyinConvert.Convert("中国人民银行", false);
			ini = PinyinConvert.Convert("中国人民银行", true);
		}
		catch (Exception ex) {
			Err("FAIL convert: " + ex.Message);
			return 1;
		}
		if (py != "zhong guo ren min yin hang") {
			Err("FAIL py: " + py);
			return 1;
		}
		if (ini != "zgrmyh") {
			Err("FAIL init: " + ini);
			return 1;
		}
		if (PinyinConvert.Convert("重庆", false) != "chong qing" || PinyinConvert.Convert("重庆", true) != "cq") {
			Err("FAIL 重庆: " + PinyinConvert.Convert("重庆", false));
			return 1;
		}
		if (PinyinConvert.Convert("这很重要", false) != "zhe hen zhong yao") {
			Err("FAIL 重要: " + PinyinConvert.Convert("这很重要", false));
			return 1;
		}
		if (PinyinConvert.Convert("长城", false) != "chang cheng" || PinyinConvert.Convert("长大", false) != "zhang da") {
			Err("FAIL 长: " + PinyinConvert.Convert("长城", false) + " / " + PinyinConvert.Convert("长大", false));
			return 1;
		}
		if (PinyinConvert.Convert("Hello 重庆 123", false) != "h e l l o   chong qing   1 2 3") {
			Err("FAIL mix: [" + PinyinConvert.Convert("Hello 重庆 123", false) + "]");
			return 1;
		}
		if (PinyinConvert.Convert("Hello 重庆 123", true) != "hello cq 123") {
			Err("FAIL mix init: [" + PinyinConvert.Convert("Hello 重庆 123", true) + "]");
			return 1;
		}
		if (PinyinConvert.Convert("", false) != "") {
			Err("FAIL empty");
			return 1;
		}
		if (testpinyinuser() != 0) return 1;
		if (testpinyinhttp() != 0) return 1;
		Out(py + " / " + ini);
		if (!had) {
			NativeRuntime.UninstallNPinyin();
			if (NativeRuntime.HasNPinyin()) {
				Err("FAIL: 卸载后文件还在");
				return 1;
			}
			try {
				PinyinConvert.Convert("中", false);
				Err("FAIL: 未安装仍转换");
				return 1;
			}
			catch (InvalidOperationException) { }
			Out("已卸载（本次测试下载的）");
		}
		Out("OK");
		return 0;
	}

	static int testhtmlui() {
		Out("=== HTML 工具 --test-htmlui ===");
		var jsPath = Path.Combine(NativeRuntime.BaseDir, "web", "tools", "u-html.js");
		var pagePath = Path.Combine(NativeRuntime.BaseDir, "web", "tools", "00-home.js");
		if (!File.Exists(jsPath) || !File.Exists(pagePath)) {
			Err("FAIL missing web");
			return 1;
		}
		var js = File.ReadAllText(jsPath);
		var page = File.ReadAllText(pagePath);
		if (page.IndexOf("\"data-tool\":\"u-html\"", StringComparison.Ordinal) < 0
			|| page.IndexOf("HTML界面设计", StringComparison.Ordinal) < 0) {
			Err("FAIL page");
			return 1;
		}
		string[] ids = {
			"buttons", "card", "media", "inputs", "choice", "form",
			"table", "nav", "alert", "tags", "list", "progress", "empty", "dialog", "pager", "steps",
		};
		foreach (var id in ids) {
			if (js.IndexOf("<!-- htmlui-" + id + " -->", StringComparison.Ordinal) < 0) {
				Err("FAIL js " + id);
				return 1;
			}
		}
		if (js.IndexOf("IE=edge", StringComparison.Ordinal) < 0
			|| js.IndexOf("<!DOCTYPE html>", StringComparison.Ordinal) < 0) {
			Err("FAIL wrap");
			return 1;
		}
		Out("templates " + ids.Length);
		Out("OK");
		return 0;
	}

	static int testpinyinuser() {
		var path = Path.Combine(NativeRuntime.BaseDir, "pinyin.user.toml");
		string bak = null;
		var had = File.Exists(path);
		var code = 0;
		try {
			if (had) bak = File.ReadAllText(path);
			var enc = new UTF8Encoding(false);
			File.WriteAllText(path, "重庆 = \"aaa bbb\"\n银行 =\n", enc);
			if (PinyinConvert.Convert("重庆", false) != "aaa bbb" || PinyinConvert.Convert("重庆", true) != "AB") {
				Err("FAIL user override: " + PinyinConvert.Convert("重庆", false));
				code = 1;
			}
			else if (PinyinConvert.Convert("银行", false) == "yin hang") {
				Err("FAIL user clear: " + PinyinConvert.Convert("银行", false));
				code = 1;
			}
			else if (PinyinConvert.Convert("长大", false) != "zhang da") {
				Err("FAIL user keep: " + PinyinConvert.Convert("长大", false));
				code = 1;
			}
			else {
				File.WriteAllText(path, "# 只有注释\n", enc);
				if (PinyinConvert.Convert("重庆", false) != "chong qing" || PinyinConvert.Convert("银行", false) != "yin hang") {
					Err("FAIL user off: " + PinyinConvert.Convert("重庆", false) + " / " + PinyinConvert.Convert("银行", false));
					code = 1;
				}
				else Out("user toml ok");
			}
		}
		catch (Exception ex) {
			Err("FAIL user toml: " + ex.Message);
			code = 1;
		}
		finally {
			try {
				if (bak != null) File.WriteAllText(path, bak, new UTF8Encoding(false));
				else if (File.Exists(path)) File.Delete(path);
			}
			catch (Exception ex) {
				Err("FAIL restore pinyin.user.toml: " + ex.Message);
				code = 1;
			}
		}
		return code;
	}

	static int testpinyinhttp() {
		HttpOcrServer srv = null;
		try {
			srv = new HttpOcrServer(() => new OcrOptions(), new OcrRunner());
			var port = 0;
			for (var p = 18780; p <= 18784; p++) {
				try {
					srv.Start("127.0.0.1", p);
					port = p;
					break;
				}
				catch (Exception ex) {
					Out("bind " + p + " fail: " + ex.Message);
				}
			}
			if (port == 0) {
				Err("FAIL: 无法绑定拼音 HTTP");
				return 1;
			}
			using var handler = new HttpClientHandler { UseProxy = false };
			using var http = new HttpClient(handler);
			var baseUrl = "http://127.0.0.1:" + port + "/api/pinyin";
			var pyUrl = baseUrl + "?text=" + Uri.EscapeDataString("重庆");
			var pyJson = Task.Run(() => http.GetStringAsync(pyUrl).GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("http " + pyJson);
			if (pyJson == null || pyJson.IndexOf("\"pinyin\"", StringComparison.Ordinal) < 0
				|| pyJson.IndexOf("chong qing", StringComparison.Ordinal) < 0
				|| pyJson.IndexOf("\"py\"", StringComparison.Ordinal) < 0
				|| pyJson.IndexOf("\"cq\"", StringComparison.Ordinal) < 0) {
				Err("FAIL: HTTP 拼音应同时返回 pinyin 和 py");
				return 1;
			}
			var body = new StringContent("{\"text\":\"重庆\"}", Encoding.UTF8, "application/json");
			var postJson = Task.Run(() => http.PostAsync(baseUrl, body).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("http post " + postJson);
			if (postJson == null || postJson.IndexOf("chong qing", StringComparison.Ordinal) < 0
				|| postJson.IndexOf("\"cq\"", StringComparison.Ordinal) < 0) {
				Err("FAIL: HTTP POST 拼音");
				return 1;
			}
			var empty = Task.Run(() => http.GetStringAsync(baseUrl).GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("http empty " + empty);
			if (empty == null || empty.IndexOf("installed", StringComparison.Ordinal) < 0
				|| empty.IndexOf("\"pinyin\"", StringComparison.Ordinal) >= 0) {
				Err("FAIL: 空 text 应只有 installed");
				return 1;
			}
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL http: " + ex.Message);
			return 1;
		}
		finally {
			try { srv?.Stop(); } catch { }
			try { srv?.Dispose(); } catch { }
		}
	}

	static bool fakeone(FakeLang lang) {
		var shown = 0;
		foreach (var kind in lang.Kinds) {
			string text;
			try { text = BogusGen.Lines(lang.Id, kind, 2); }
			catch (Exception ex) {
				Err("FAIL " + lang.Id + " " + kind + ": " + ex.Message);
				return false;
			}
			var lines = text.Replace("\r", "").Split('\n');
			if (lines.Length != 2 || string.IsNullOrWhiteSpace(lines[0]) || string.IsNullOrWhiteSpace(lines[1])) {
				Err("FAIL " + lang.Id + " " + kind + " empty");
				return false;
			}
			if (shown < 8) {
				Out(lang.Id + " " + kind + ": " + lines[0]);
				shown++;
			}
			if (kind == "user" && lang.Id == "zh_CN") {
				Out("zh_CN user: " + lines[0]);
				Out("zh_CN user: " + lines[1]);
				foreach (var line in lines) {
					var letter = false;
					foreach (var c in line)
						if (char.IsLetter(c)) { letter = true; break; }
					if (!letter) {
						Err("FAIL zh_CN user 没有汉字: " + line);
						return false;
					}
				}
			}
		}
		Out(lang.Id + " 共 " + lang.Kinds.Length + " 类");
		return true;
	}

	static int testpwgen() {
		Out("=== 密码生成器 --test-pwgen ===");
		var bad = 0;
		try {
			var o = new PasswordOpts { Length = 16, Count = 8, Lower = true, Upper = true, Digit = true, Symbol = true, EachClass = true };
			var list = PasswordGen.Generate(o);
			if (list.Length != 8) {
				Err("FAIL: count");
				bad++;
			}
			var set = new HashSet<string>();
			foreach (var p in list) {
				Out(p);
				if (p.Length != 16) {
					Err("FAIL: length " + p);
					bad++;
				}
				if (!p.Any(char.IsLower) || !p.Any(char.IsUpper) || !p.Any(char.IsDigit)) {
					Err("FAIL: missing class " + p);
					bad++;
				}
				if (!set.Add(p)) {
					Err("FAIL: duplicate " + p);
					bad++;
				}
			}
			o.NoAmbiguous = true;
			o.Count = 1;
			var one = PasswordGen.One(o);
			if (one.IndexOfAny("0OIl1o".ToCharArray()) >= 0) {
				Err("FAIL: ambiguous " + one);
				bad++;
			}
			else Out("no-amb OK " + one);
			try {
				PasswordGen.One(new PasswordOpts { Lower = false, Upper = false, Digit = false, Symbol = false });
				Err("FAIL: empty charset should throw");
				bad++;
			}
			catch (InvalidOperationException) { Out("empty charset OK"); }
			var custom = PasswordGen.Generate(new PasswordOpts {
				Length = 12, Count = 4, Custom = true, Charset = "abba",
			});
			if (custom.Length != 4) {
				Err("FAIL: custom count");
				bad++;
			}
			foreach (var p in custom) {
				if (p.Length != 12 || p.Any(ch => ch != 'a' && ch != 'b')) {
					Err("FAIL: custom " + p);
					bad++;
				}
			}
			if (bad == 0) Out("custom charset OK " + custom[0]);
			if (PasswordGen.Pool(new PasswordOpts { Custom = true, Charset = "aba" }) != "ab") {
				Err("FAIL: custom pool dedupe");
				bad++;
			}
			try {
				PasswordGen.One(new PasswordOpts { Custom = true, Charset = "" });
				Err("FAIL: empty custom charset should throw");
				bad++;
			}
			catch (InvalidOperationException) { Out("empty custom OK"); }
			var parsed = WordLex.Parse(
				"```json\n[{\"lang\":\"zh\",\"native\":\"密码\",\"latin\":\"mi ma\"}," +
				"{\"lang\":\"ja\",\"native\":\"パスワード\",\"latin\":\"pasuwaado\"}," +
				"{\"lang\":\"ko\",\"native\":\"비밀번호\",\"latin\":\"bimilbeonho\"}]\n```");
			if (parsed.Count != 3 || parsed[0].Code != "zh" || parsed[1].Latin != "pasuwaado"
				|| parsed[2].Native != "비밀번호") {
				Err("FAIL: WordLex.Parse " + string.Join(",", parsed.Select(r => r.Code + "=" + r.Latin)));
				bad++;
			}
			else Out("WordLex.Parse OK");
			var ancient = WordLex.Parse(
				"[{\"lang\":\"wenyan\",\"native\":\"密語\",\"latin\":\"mi yu\"}," +
				"{\"lang\":\"greek\",\"native\":\"κρυπτός\",\"latin\":\"kryptos\"}]");
			if (ancient.Count != 2 || ancient[0].Code != "lzh" || ancient[1].Code != "grc"
				|| ancient[0].Latin != "mi yu") {
				Err("FAIL: WordLex.ancient " + string.Join(",", ancient.Select(r => r.Code + "=" + r.Latin)));
				bad++;
			}
			else Out("WordLex.ancient OK");
			var vars = PasswordVariant.Parse(
				"```json\n[{\"pw\":\"Mima#2024\",\"note\":\"拼音加年份\"}," +
				"{\"password\":\"pasuwaado!\",\"note\":\"日语罗马字\"}," +
				"{\"pw\":\"BlueHorse#99\",\"note\":\"same as seed\"}]\n```",
				"BlueHorse#99");
			if (vars.Count != 2 || vars[0].Password != "Mima#2024" || vars[1].Password != "pasuwaado!"
				|| vars[0].Note != "拼音加年份") {
				Err("FAIL: PasswordVariant.Parse " +
					string.Join(",", vars.Select(r => r.Password)));
				bad++;
			}
			else Out("PasswordVariant.Parse OK");
			var wrap = PasswordVariant.Parse(
				"{\"variants\":[{\"pw\":\"a\",\"note\":\"x\"},{\"pw\":\"a\",\"note\":\"dup\"}," +
				"{\"pw\":\"\",\"note\":\"empty\"},{\"variant\":\"b_c\",\"how\":\"join\"}]}");
			if (wrap.Count != 2 || wrap[0].Password != "a" || wrap[1].Password != "b_c"
				|| wrap[1].Note != "join") {
				Err("FAIL: PasswordVariant.wrap " +
					string.Join(",", wrap.Select(r => r.Password + "=" + r.Note)));
				bad++;
			}
			else Out("PasswordVariant.wrap OK");
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：密码生成器 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testnettool() {
		Out("=== 网络工具 --test-nettool ===");
		var bad = 0;
		try {
			var dns = Task.Run(() => NetTools.Resolve("127.0.0.1", CancellationToken.None)).GetAwaiter().GetResult();
			Out(dns);
			if (dns.IndexOf("127.0.0.1", StringComparison.Ordinal) < 0) {
				Err("FAIL: 127.0.0.1 解析");
				bad++;
			}
			var lines = new List<string>();
			Task.Run(() => NetTools.Ping("127.0.0.1", 1, 2000, s => lines.Add(s), CancellationToken.None))
				.GetAwaiter().GetResult();
			Out(string.Join("\n", lines));
			if (!lines.Any(s => s.IndexOf("127.0.0.1", StringComparison.Ordinal) >= 0)) {
				Err("FAIL: ping 127.0.0.1");
				bad++;
			}
			if (!NetTools.TryParsePorts("80,443,20-22", out var ports, out var perr) || ports.Count != 5
				|| ports[0] != 20 || ports[4] != 443 || perr.Length != 0) {
				Err("FAIL: 端口范围");
				bad++;
			}
			else Out("ports " + string.Join(",", ports));
			if (NetTools.TryParsePorts("5-1", out _, out perr) || perr != "bad"
				|| NetTools.TryParsePorts("", out _, out perr) || perr != "empty") {
				Err("FAIL: 非法端口范围");
				bad++;
			}
			var lis = new TcpListener(IPAddress.Loopback, 0);
			lis.Start();
			try {
				var open = ((IPEndPoint)lis.LocalEndpoint).Port;
				var closed = open == 65535 ? open - 1 : open + 1;
				var plines = new List<string>();
				var hits = new List<string>();
				Task.Run(() => NetTools.PortScan("127.0.0.1", new List<int> { open, closed }, s => plines.Add(s), CancellationToken.None, null,
					(port, kind, _) => hits.Add(port + " " + kind), 200)).GetAwaiter().GetResult();
				Out(string.Join("\n", plines));
				Out(string.Join("\n", hits));
				if (!hits.Any(s => s == open + " TCP")) {
					Err("FAIL: 本机监听端口未扫到");
					bad++;
				}
				if (NetTools.PortKind(22) != "SSH" || NetTools.PortKind(80) != "HTTP" || NetTools.PortKind(443) != "HTTPS") {
					Err("FAIL: 端口类型");
					bad++;
				}
				if (NetTools.KindFromBanner("SSH-2.0-OpenSSH_8.9", 2222) != "SSH"
					|| NetTools.KindFromBanner("", 443) != "HTTPS"
					|| NetTools.CommonPortText().IndexOf("22", StringComparison.Ordinal) < 0) {
					Err("FAIL: 标识或常用端口");
					bad++;
				}
			}
			finally { try { lis.Stop(); } catch { } }
			var osm = NetTools.MapOsm(39.9087, 116.3975);
			var amap = NetTools.MapAmap(39.9087, 116.3975);
			var london = NetTools.MapAmap(51.5074, -0.1278);
			Out(osm);
			Out(amap);
			if (osm.IndexOf("openstreetmap.org", StringComparison.Ordinal) < 0
				|| osm.IndexOf("39.9087", StringComparison.Ordinal) < 0
				|| osm.IndexOf("116.3975", StringComparison.Ordinal) < 0) {
				Err("FAIL: OpenStreetMap 链接");
				bad++;
			}
			if (amap.IndexOf("uri.amap.com", StringComparison.Ordinal) < 0
				|| amap.IndexOf("116.3975", StringComparison.Ordinal) >= 0) {
				Err("FAIL: 高德国内坐标应偏离 WGS84");
				bad++;
			}
			if (london.IndexOf("51.5074", StringComparison.Ordinal) < 0
				|| london.IndexOf("-0.1278", StringComparison.Ordinal) < 0) {
				Err("FAIL: 境外高德应保持 WGS84");
				bad++;
			}
			var city = NetTools.ParseIpCity(
				"{\"status\":\"success\",\"country\":\"美国\",\"regionName\":\"加利福尼亚州\",\"city\":\"山景城\",\"isp\":\"Google LLC\",\"query\":\"8.8.8.8\",\"lat\":37.386,\"lon\":-122.0838}");
			Out(city.Text);
			if (!city.Ok || city.City != "山景城" || city.Ip != "8.8.8.8" || !city.HasPos
				|| city.Country != "美国") {
				Err("FAIL: ip-api 城市解析");
				bad++;
			}
			var infoip = NetTools.ParseIpCity(
				"{\"ip\":\"1.1.1.1\",\"city\":\"Los Angeles\",\"region\":\"California\",\"country\":\"US\",\"org\":\"AS13335\",\"loc\":\"34.0522,-118.2437\"}");
			if (!infoip.Ok || infoip.City != "Los Angeles" || infoip.Isp != "AS13335" || !infoip.HasPos) {
				Err("FAIL: ipinfo 城市解析");
				bad++;
			}
			var priv = NetTools.ParseIpCity("{\"status\":\"fail\",\"message\":\"private range\"}");
			if (priv.Ok || priv.Error != "private range") {
				Err("FAIL: 内网 IP 应失败");
				bad++;
			}
			try {
				NetTools.IpCity("bad host!", null, CancellationToken.None).GetAwaiter().GetResult();
				Err("FAIL: 非法主机应拒绝");
				bad++;
			}
			catch (ArgumentException) {
				Out("bad host rejected");
			}
			var mac = NetTools.ParseMacVendor(
				"[{\"company\":\"Ayecom Technology Co., Ltd.\",\"addressL1\":\"No. 25\",\"addressL2\":\"Hsinchu\",\"country\":\"TW\",\"type\":\"MA-L\"}]",
				"00:1A:2B:3C:4D:5E");
			Out(mac.Text);
			if (!mac.Ok || mac.Company != "Ayecom Technology Co., Ltd." || mac.Country != "TW" || mac.Block != "MA-L") {
				Err("FAIL: MAC 厂家 JSON");
				bad++;
			}
			var plain = NetTools.ParseMacVendor("Ayecom Technology Co., Ltd.", "00:1A:2B:3C:4D:5E");
			if (!plain.Ok || plain.Company != "Ayecom Technology Co., Ltd.") {
				Err("FAIL: MAC 厂家纯文本");
				bad++;
			}
			if (NetTools.MacHex("00-1a-2b-3c-4d-5e") != "001A2B3C4D5E"
				|| NetTools.MacHex("001A.2B3C.4D5E") != "001A2B3C4D5E") {
				Err("FAIL: MAC 格式");
				bad++;
			}
			var localMac = NetTools.MacVendor("02:00:00:00:00:01", null, CancellationToken.None).GetAwaiter().GetResult();
			if (localMac.Ok || !localMac.Local || localMac.Error.IndexOf("本地管理", StringComparison.Ordinal) < 0) {
				Err("FAIL: 本地管理 MAC");
				bad++;
			}
			try {
				NetTools.MacHex("not-a-mac");
				Err("FAIL: 非法 MAC 应拒绝");
				bad++;
			}
			catch (ArgumentException) {
				Out("bad mac rejected");
			}
			var usb = NetTools.ParseUsbIds(
				"046d  Logitech, Inc.\n\tc52b  Unifying Receiver\n\t\t00  Keyboard\n\t\t01  Mouse\n\tc52f  Other\n05ac  Apple, Inc.\n",
				"046d", "c52b");
			Out(usb.Text);
			if (!usb.Ok || usb.Vendor != "Logitech, Inc." || usb.Product != "Unifying Receiver"
				|| usb.Model != "Unifying Receiver" || usb.Interfaces.Count != 2
				|| usb.Interfaces[0].Id != "00" || usb.Interfaces[0].Name != "Keyboard"
				|| usb.Interfaces[1].Name != "Mouse") {
				Err("FAIL: USB ID 解析");
				bad++;
			}
			var apple = NetTools.ParseUsbIds("05ac  Apple, Inc.\n\t8290  iPhone\n", "05ac", "");
			if (!apple.Ok || apple.Vendor != "Apple, Inc." || apple.Product.Length != 0) {
				Err("FAIL: USB 只查 VID");
				bad++;
			}
			var miss = NetTools.ParseUsbIds("046d  Logitech, Inc.\n", "0000", "");
			if (miss.Ok) {
				Err("FAIL: 未登记 USB ID 应失败");
				bad++;
			}
			var hw = NetTools.UsbIds("VID_046D&PID_C52B");
			var hexid = NetTools.UsbIds("0x046d:0xc52b");
			if (hw.Vid != "046D" || hw.Pid != "C52B" || hexid.Vid != "046D" || hexid.Pid != "C52B") {
				Err("FAIL: USB ID 格式");
				bad++;
			}
			try {
				NetTools.UsbIds("not-a-usb");
				Err("FAIL: 非法 USB ID 应拒绝");
				bad++;
			}
			catch (ArgumentException) {
				Out("bad usb rejected");
			}
			var geo = new List<string>();
			using (var geoCts = new CancellationTokenSource(25000)) {
				Task.Run(() => NetTools.Geolocate(s => geo.Add(s), geoCts.Token)).GetAwaiter().GetResult();
			}
			Out(string.Join("\n", geo));
			if (!geo.Any(s => s.StartsWith("权限:", StringComparison.Ordinal))) {
				Err("FAIL: 系统定位无权限行");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：网络工具 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testzhconv() {
		Out("=== 简繁转换 --test-zhconv ===");
		var bad = 0;
		try {
			var trad = ZhConvert.ToTraditional("国发");
			var simp = ZhConvert.ToSimplified(trad);
			Out("trad=" + trad);
			Out("simp=" + simp);
			if (trad != "國發") {
				Err("FAIL: 国发 未转为 國發");
				bad++;
			}
			if (simp.IndexOf('国') < 0) {
				Err("FAIL: 繁体未转回 国");
				bad++;
			}
			var soft = ZhConvert.ToTraditional("软件");
			Out("软件=" + soft);
			if (soft != "軟件") {
				Err("FAIL: 软件 未转为 軟件");
				bad++;
			}
			bad += testzhconvhttp();
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：简繁转换 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testzhconvhttp() {
		HttpOcrServer srv = null;
		try {
			srv = new HttpOcrServer(() => new OcrOptions(), new OcrRunner());
			var port = 0;
			for (var p = 18770; p <= 18774; p++) {
				try {
					srv.Start("127.0.0.1", p);
					port = p;
					break;
				}
				catch (Exception ex) {
					Out($"bind {p} fail: {ex.Message}");
				}
			}
			if (port == 0) {
				Err("FAIL: 无法绑定简繁 HTTP");
				return 1;
			}
			var url = $"http://127.0.0.1:{port}/api/zhconv?text={Uri.EscapeDataString("软件")}&to=trad";
			var json = Task.Run(() => new HttpClient().GetStringAsync(url).GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("http " + json);
			if (json.IndexOf("軟件", StringComparison.Ordinal) < 0) {
				Err("FAIL: HTTP 查询串未按 UTF-8 解码");
				return 1;
			}
			var home = Task.Run(() => new HttpClient().GetStringAsync($"http://127.0.0.1:{port}/").GetAwaiter().GetResult()).GetAwaiter().GetResult();
			var homeJsPath = Path.Combine(NativeRuntime.BaseDir, "web", "tools", "00-home.js");
			var homeJs = File.Exists(homeJsPath) ? File.ReadAllText(homeJsPath) : "";
			if (home == null || home.IndexOf("/sk/tools.css", StringComparison.Ordinal) < 0
				|| home.IndexOf("/sk/tools.js", StringComparison.Ordinal) < 0
				|| home.IndexOf("web工具集", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("简繁转换", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("二维码", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("文字识别", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("语音合成", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("语音识别", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("input#tool-q", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("\"data-cat\":\"all\"", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("时间戳", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("温度换算", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("秒表", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("section#box", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("\"data-cat\":\"fav\"", StringComparison.Ordinal) < 0
				|| homeJs.IndexOf("button#tool-fav", StringComparison.Ordinal) < 0) {
				Err("FAIL: GET / 不是工具页");
				return 1;
			}
			var modelsUrl = $"http://127.0.0.1:{port}/api/ocr/models";
			var models = Task.Run(() => new HttpClient().GetStringAsync(modelsUrl).GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("ocr-models " + (models == null ? "" : models.Substring(0, Math.Min(180, models.Length))));
			if (models == null || models.IndexOf("winocr", StringComparison.Ordinal) < 0) {
				Err("FAIL: /api/ocr/models 未列出 Windows OCR");
				return 1;
			}
			var textUrl = $"http://127.0.0.1:{port}/api/text";
			var textBody = new StringContent("{\"text\":\"hi\",\"op\":\"b64enc\"}", Encoding.UTF8, "application/json");
			var textJson = Task.Run(() => new HttpClient().PostAsync(textUrl, textBody).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("text " + textJson);
			if (textJson == null || textJson.IndexOf("aGk=", StringComparison.Ordinal) < 0) {
				Err("FAIL: /api/text 未返回 Base64");
				return 1;
			}
			var qrUrl = $"http://127.0.0.1:{port}/api/qrmake";
			var qrBody = new StringContent("{\"text\":\"hello\",\"format\":\"qr\",\"encoding\":\"utf8\"}", Encoding.UTF8, "application/json");
			var qrJson = Task.Run(() => new HttpClient().PostAsync(qrUrl, qrBody).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()).GetAwaiter().GetResult();
			var pngAt = qrJson == null ? -1 : qrJson.IndexOf("iVBORw0KGgo", StringComparison.Ordinal);
			if (pngAt < 0) {
				Err("FAIL: /api/qrmake 未返回 PNG");
				return 1;
			}
			var pngEnd = qrJson.IndexOf('"', pngAt);
			var png = qrJson.Substring(pngAt, pngEnd - pngAt);
			var scanUrl = $"http://127.0.0.1:{port}/api/qrscan";
			var scanBody = new StringContent($"{{\"base64\":\"{png}\",\"format\":\"text\"}}", Encoding.UTF8, "application/json");
			var scanJson = Task.Run(() => new HttpClient().PostAsync(scanUrl, scanBody).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("qrscan " + scanJson);
			if (scanJson == null || scanJson.IndexOf("hello", StringComparison.Ordinal) < 0) {
				Err("FAIL: /api/qrscan 未读出 hello");
				return 1;
			}
			var codeUrl = $"http://127.0.0.1:{port}/api/qrcode";
			var codeBody = new StringContent($"{{\"base64\":\"{png}\"}}", Encoding.UTF8, "application/json");
			var codeJson = Task.Run(() => new HttpClient().PostAsync(codeUrl, codeBody).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()).GetAwaiter().GetResult();
			Out("qrcode " + codeJson);
			if (codeJson == null || codeJson.IndexOf("\"format\":\"QRCode\"", StringComparison.Ordinal) < 0
				|| codeJson.IndexOf("hello", StringComparison.Ordinal) < 0) {
				Err("FAIL: /api/qrcode 未返回 format=QRCode");
				return 1;
			}
			var stamp = SendFileWebPages.BootStamp;
			if (string.IsNullOrEmpty(stamp)
				|| home.IndexOf("/sk/tools.js?" + stamp, StringComparison.Ordinal) < 0
				|| home.IndexOf("/sk/tools.css?" + stamp, StringComparison.Ordinal) < 0
				|| home.IndexOf("/sk/L.js?" + stamp, StringComparison.Ordinal) < 0
				|| home.IndexOf("__SK_UI_LANG__", StringComparison.Ordinal) >= 0
				|| home.IndexOf("window.SKL=\"" + (Loc.Lang ?? "zh") + "\"", StringComparison.Ordinal) < 0) {
				Err("FAIL: 工具页样式或脚本没有本次启动版本");
				return 1;
			}
			using (var langjs = Task.Run(() => new HttpClient().GetAsync($"http://127.0.0.1:{port}/sk/L.js")).GetAwaiter().GetResult()) {
				var ccLang = langjs.Headers.CacheControl;
				var langBody = Task.Run(() => langjs.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
				if (ccLang == null || ccLang.MaxAge != TimeSpan.FromHours(1)
					|| langBody == null || !langBody.StartsWith("L=", StringComparison.Ordinal)
					|| langBody.IndexOf("\"_lang\"", StringComparison.Ordinal) < 0) {
					Err("FAIL: 语言包不是 1 小时缓存的 L=");
					return 1;
				}
			}
			using (var css = Task.Run(() => new HttpClient().GetAsync($"http://127.0.0.1:{port}/sk/tools.css")).GetAwaiter().GetResult()) {
				var cc = css.Headers.CacheControl;
				if (cc == null || cc.MaxAge != TimeSpan.FromHours(1)) {
					Err("FAIL: 工具页样式缓存不是 1 小时");
					return 1;
				}
			}
			if (home.IndexOf("/sk/fa.css?", StringComparison.Ordinal) < 0) {
				Err("FAIL: 工具页没有 Font Awesome");
				return 1;
			}
			using (var font = Task.Run(() => new HttpClient().GetAsync($"http://127.0.0.1:{port}/sk/fa-solid-900.woff2")).GetAwaiter().GetResult()) {
				if (!font.IsSuccessStatusCode || font.Content.Headers.ContentLength.GetValueOrDefault() < 1000) {
					Err("FAIL: Font Awesome 字体");
					return 1;
				}
			}
			using (var page = Task.Run(() => new HttpClient().GetAsync($"http://127.0.0.1:{port}/")).GetAwaiter().GetResult()) {
				var cc = page.Headers.CacheControl;
				if (cc == null || !cc.NoStore) {
					Err("FAIL: 工具页不应缓存");
					return 1;
				}
			}
			try { srv.Stop(); } catch { }
			try { srv.Start("+", 18775); }
			catch (Exception ex) {
				Err("FAIL: 局域网套接字监听失败: " + ex.Message);
				return 1;
			}
			var lan = Task.Run(() => new HttpClient().GetStringAsync("http://127.0.0.1:18775/api/status").GetAwaiter().GetResult()).GetAwaiter().GetResult();
			if (lan == null || lan.IndexOf("http_enabled", StringComparison.Ordinal) < 0) {
				Err("FAIL: 局域网套接字没有应答");
				return 1;
			}
			Out("lan socket ok");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL: HTTP 简繁 " + ex.Message);
			return 1;
		}
		finally {
			try { srv?.Stop(); } catch { }
			try { srv?.Dispose(); } catch { }
		}
	}

	static int testwincal() {
		Out("=== 历法 --test-wincal ===");
		var bad = 0;
		try {
			var cny = WinCal.Query(new DateTime(2024, 2, 10), Windows.Globalization.CalendarIdentifiers.ChineseLunar, "zh-CN");
			Out($"cny era={cny.Era} year={cny.Year} month={cny.Month} day={cny.Day} ganzhi={cny.Ganzhi} leap={cny.LeapMonth}");
			if (cny.Ganzhi != "甲辰") {
				Err("FAIL: 2024-02-10 干支不是甲辰");
				bad++;
			}
			if (cny.Month.IndexOf('正') < 0 || cny.Day != "初一" || cny.LeapMonth) {
				Err("FAIL: 2024-02-10 不是正月初一");
				bad++;
			}
			var leap = WinCal.Query(new DateTime(2023, 3, 22), Windows.Globalization.CalendarIdentifiers.ChineseLunar, "zh-CN");
			Out($"leap month={leap.Month} day={leap.Day} leap={leap.LeapMonth} months={leap.MonthCount}");
			if (!leap.LeapMonth || leap.Month != "闰二月" || leap.Day != "初一") {
				Err("FAIL: 2023-03-22 不是闰二月初一");
				bad++;
			}
			var greg = WinCal.Query(new DateTime(2024, 2, 10), Windows.Globalization.CalendarIdentifiers.Gregorian, "zh-CN");
			Out($"greg year={greg.YearNum} month={greg.MonthNum} day={greg.DayNum}");
			if (greg.YearNum != 2024 || greg.MonthNum != 2 || greg.DayNum != 10) {
				Err("FAIL: 公历日期不对");
				bad++;
			}
			bad += testwincalmta();
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：历法 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testwincalmta() {
		Exception err = null;
		string month = "";
		var t = new Thread(() => {
			try {
				var info = WinCal.Query(new DateTime(2024, 2, 10), Windows.Globalization.CalendarIdentifiers.ChineseLunar, "zh-CN");
				month = info.Month ?? "";
				if (info.Ganzhi != "甲辰") err = new InvalidOperationException("MTA 干支不是甲辰");
			}
			catch (Exception ex) { err = ex; }
		});
		t.IsBackground = true;
		t.SetApartmentState(ApartmentState.MTA);
		t.Start();
		t.Join();
		Out("mta month=" + month);
		if (err != null) {
			Err("FAIL: MTA 历法 " + err.Message);
			return 1;
		}
		return 0;
	}

	static int testjpyomi() {
		Out("=== 日文注音 --test-jpyomi ===");
		var bad = 0;
		try {
			var res = JpYomi.Convert("東京は晴れです", false);
			Out("ruby=" + res.Ruby);
			Out("yomi=" + res.Yomi);
			var all = (res.Ruby ?? "") + (res.Yomi ?? "");
			if (all.IndexOf("とうきょう", StringComparison.Ordinal) < 0
				&& all.IndexOf("トウキョウ", StringComparison.Ordinal) < 0) {
				Err("FAIL: 東京 没有读音");
				bad++;
			}
			Exception mtaErr = null;
			string mtaYomi = "";
			var t = new Thread(() => {
				try {
					var mta = JpYomi.Convert("東京は晴れです", false);
					mtaYomi = mta.Yomi ?? "";
				}
				catch (Exception ex) { mtaErr = ex; }
			});
			t.IsBackground = true;
			t.SetApartmentState(ApartmentState.MTA);
			t.Start();
			t.Join();
			Out("mta yomi=" + mtaYomi);
			if (mtaErr != null || mtaYomi.IndexOf("とうきょう", StringComparison.Ordinal) < 0) {
				Err("FAIL: MTA 日文注音 " + (mtaErr != null ? mtaErr.Message : mtaYomi));
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：日文注音 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testscrollstitch() {
		Out("=== 长截图拼接 --test-scroll-stitch ===");
		var code = ScrollCapture.SelfTest();
		Out("stitch=" + code);
		if (code != 0) Err("FAIL stitch=" + code);
		else Out("=== OK：Bitmap 重叠拼接 ===");
		return code;
	}

	static int testmem() {
		Out("=== 内存占用 --test-mem ===");
		var code = MemUsage.SelfTest();
		var use = ProcUse.SelfTest();
		var dict = DictDb.MemSelfTest();
		var p = MemUsage.Read();
		Out($"ws={p.WorkingSet} pws={p.PrivateWs} priv={p.PrivateBytes} gc={p.GcBytes} self={code} dict={dict}");
		Out($"commit={ProcUse.LastCommit} cpu={ProcUse.LastCpu:0.0} gpu={ProcUse.LastGpu:0.0} use={use}");
		if (code != 0) Err("FAIL self=" + code);
		if (use != 0) Err("FAIL use=" + use);
		if (dict != 0) Err("FAIL dict=" + dict);
		if (code != 0) return code;
		if (use != 0) return use;
		return dict;
	}

	static int testmemwin() {
		Out("=== 内存窗口全部卸载 --test-mem-win ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		var calls = new List<string>();
		var snap = new MemSnap {
			WorkingSet = 1,
			PrivateBytes = 1,
			PrivateWs = 0,
			GcBytes = 0,
			Items = new List<MemHold> {
				new MemHold { Id = "ocr", Engine = "ocr", Name = "test", Device = "cpu", Bytes = 1024 },
			},
		};
		MemWindow win = null;
		try {
			win = new MemWindow(() => snap, id => {
				lock (calls) calls.Add(id);
				return "";
			});
			win.Show();
			for (var i = 0; i < 6; i++) pump();
			var label = win.bunload.Content as string ?? "";
			if (label != Loc.T("mem.unload")) {
				Err("FAIL label=" + label);
				return 1;
			}
			if (!win.bunload.IsEnabled) {
				Err("FAIL: 有已加载项时按钮不可用");
				return 2;
			}
			win.bunload.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
			for (var i = 0; i < 20; i++) {
				pump();
				lock (calls) {
					if (calls.Count > 0) break;
				}
				Thread.Sleep(20);
			}
			for (var i = 0; i < 6; i++) pump();
			lock (calls) {
				if (calls.Count != 1 || calls[0] != "all") {
					Err("FAIL calls=" + string.Join(",", calls));
					return 3;
				}
			}
			Out($"label={label} calls=all enabled={win.bunload.IsEnabled}");
			var empty = new MemSnap {
				WorkingSet = 1,
				PrivateBytes = 1,
				PrivateWs = 0,
				GcBytes = 0,
				Items = new List<MemHold>(),
			};
			var win2 = new MemWindow(() => empty, _ => "");
			try {
				win2.Show();
				for (var i = 0; i < 4; i++) pump();
				if (win2.bunload.IsEnabled) {
					Err("FAIL: 没有已加载项时按钮仍可用");
					return 5;
				}
			}
			finally {
				try { win2.Close(); } catch { }
			}
			Out("=== OK：按钮一次只发 all，无项时不可用 ===");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex);
			return 4;
		}
		finally {
			try { win?.Close(); } catch { }
		}
	}

	static int testortlazy() {
		Out("=== ORT 按需加载 --test-ort-lazy ===");
		var code = CudaBootstrap.TestLazy(out var detail);
		Out(detail ?? "");
		if (code != 0) Err("FAIL code=" + code);
		else Out("=== OK：启动未加载，使用后可再建会话 ===");
		return code;
	}

	static int testortrelease() {
		Out("=== ORT 释放 --test-ort-release ===");
		var code = CudaBootstrap.TestRelease(out var detail);
		Out(detail ?? "");
		if (code != 0) Err("FAIL code=" + code);
		else Out("=== OK：CUDA 库已卸，会话仍可建 ===");
		return code;
	}

	static int testwintts() {
		Out("=== Windows 语音提权 --test-win-tts ===");
		var add = WinTtsPack.BuildElevateScript(true, new[] { "ja-JP" }, "C:\\tmp\\a.log");
		var remove = WinTtsPack.BuildElevateScript(false, new[] { "ko-KR" }, "C:\\tmp\\a.log");
		if (add.IndexOf("/Add-Capability", StringComparison.Ordinal) < 0
			|| add.IndexOf("Language.TextToSpeech~~~ja-JP~0.0.1.0", StringComparison.Ordinal) < 0
			|| add.IndexOf("BEGIN ja-JP", StringComparison.Ordinal) < 0) {
			Err("FAIL: 安装脚本缺少 ja-JP");
			Out(add);
			return 1;
		}
		if (remove.IndexOf("/Remove-Capability", StringComparison.Ordinal) < 0
			|| remove.IndexOf("Language.TextToSpeech~~~ko-KR~0.0.1.0", StringComparison.Ordinal) < 0
			|| remove.IndexOf("/Add-Capability", StringComparison.Ordinal) >= 0) {
			Err("FAIL: 卸载脚本不是 Remove");
			Out(remove);
			return 1;
		}
		var outer = WinTtsPack.OuterScript("C:\\tmp\\wintts.ps1", "C:\\tmp\\wintts.code");
		if (outer.IndexOf("Start-Process", StringComparison.Ordinal) < 0
			|| outer.IndexOf("-Verb RunAs", StringComparison.Ordinal) < 0
			|| outer.IndexOf("-File", StringComparison.Ordinal) < 0) {
			Err("FAIL: 外层脚本没有 RunAs");
			Out(outer);
			return 1;
		}
		var launch = WinTtsPack.LaunchArgs(outer);
		const string head = "/c start \"ScreenKit\" /min /wait powershell.exe ";
		if (!launch.StartsWith(head, StringComparison.Ordinal)
			|| launch.IndexOf("-EncodedCommand ", StringComparison.Ordinal) < 0) {
			Err("FAIL: 启动参数不是 start /wait");
			Out(launch);
			return 1;
		}
		var enc = launch.Substring(launch.IndexOf("-EncodedCommand ", StringComparison.Ordinal) + "-EncodedCommand ".Length);
		string decoded;
		try { decoded = Encoding.Unicode.GetString(Convert.FromBase64String(enc.Trim())); }
		catch (Exception ex) {
			Err("FAIL: EncodedCommand " + ex.Message);
			return 1;
		}
		if (decoded != outer) {
			Err("FAIL: 编码后的脚本对不上");
			return 1;
		}
		var query = WinTtsPack.BuildQueryScript("C:\\tmp\\a.log");
		if (query.IndexOf("Get-WindowsCapability", StringComparison.Ordinal) < 0
			|| query.IndexOf("Language.TextToSpeech", StringComparison.Ordinal) < 0
			|| query.IndexOf("AllVoices", StringComparison.Ordinal) < 0
			|| query.IndexOf("VOICE|", StringComparison.Ordinal) < 0) {
			Err("FAIL: 查询脚本缺少语音包或发音人");
			Out(query);
			return 1;
		}
		var asrAdd = WinTtsPack.BuildElevateScript(
			true, new[] { "en-US" }, "C:\\tmp\\a.log", WinSpeechPackKind.Asr);
		var asrQuery = WinTtsPack.BuildQueryScript("C:\\tmp\\a.log", WinSpeechPackKind.Asr);
		if (asrAdd.IndexOf("Language.Speech~~~en-US~0.0.1.0", StringComparison.Ordinal) < 0
			|| asrAdd.IndexOf("ScreenKit Windows ASR", StringComparison.Ordinal) < 0
			|| asrQuery.IndexOf("Language.Speech*", StringComparison.Ordinal) < 0
			|| asrQuery.IndexOf("AllVoices", StringComparison.Ordinal) >= 0) {
			Err("FAIL: Windows ASR 安装或查询脚本不正确");
			Out(asrAdd);
			Out(asrQuery);
			return 1;
		}
		var ocrAdd = WinTtsPack.BuildElevateScript(
			true, new[] { "ja-JP" }, "C:\\tmp\\a.log", WinSpeechPackKind.Ocr);
		var ocrQuery = WinTtsPack.BuildQueryScript("C:\\tmp\\a.log", WinSpeechPackKind.Ocr);
		if (ocrAdd.IndexOf("Language.OCR~~~ja-JP~0.0.1.0", StringComparison.Ordinal) < 0
			|| ocrAdd.IndexOf("ScreenKit Windows OCR", StringComparison.Ordinal) < 0
			|| ocrQuery.IndexOf("Language.OCR*", StringComparison.Ordinal) < 0
			|| ocrQuery.IndexOf("AllVoices", StringComparison.Ordinal) >= 0) {
			Err("FAIL: Windows OCR 安装或查询脚本不正确");
			Out(ocrAdd);
			Out(ocrQuery);
			return 1;
		}
		var allQuery = WinTtsPack.BuildAllQueryScript("C:\\tmp\\a.log");
		if (allQuery.IndexOf("Language.OCR*", StringComparison.Ordinal) < 0
			|| allQuery.IndexOf("Language.TextToSpeech*", StringComparison.Ordinal) < 0
			|| allQuery.IndexOf("Language.Speech*", StringComparison.Ordinal) < 0
			|| allQuery.IndexOf("AllVoices", StringComparison.Ordinal) < 0) {
			Err("FAIL: 合并查询脚本没有同时查询 OCR/TTS/ASR");
			Out(allQuery);
			return 1;
		}
		var mixed = WinTtsPack.BuildElevateScript(true, new[] {
			new WinPackRequest { Kind = WinSpeechPackKind.Ocr, Culture = "ja-JP" },
			new WinPackRequest { Kind = WinSpeechPackKind.Tts, Culture = "ko-KR" },
			new WinPackRequest { Kind = WinSpeechPackKind.Asr, Culture = "en-US" },
		}, "C:\\tmp\\a.log");
		if (mixed.IndexOf("Language.OCR~~~ja-JP~0.0.1.0", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("Language.TextToSpeech~~~ko-KR~0.0.1.0", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("Language.Speech~~~en-US~0.0.1.0", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("BEGIN Ocr|ja-JP", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("BEGIN Tts|ko-KR", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("BEGIN Asr|en-US", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("Get-WindowsCapability -Online -Name 'Language.OCR~~~ja-JP~0.0.1.0'", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("Get-WindowsCapability -Online -Name 'Language.TextToSpeech~~~ko-KR~0.0.1.0'", StringComparison.Ordinal) < 0
			|| mixed.IndexOf("Get-WindowsCapability -Online -Name 'Language.Speech~~~en-US~0.0.1.0'", StringComparison.Ordinal) < 0) {
			Err("FAIL: 混合安装脚本没有在一次提权中包含 OCR/TTS/ASR，或没有复查这些功能");
			Out(mixed);
			return 1;
		}
		var named = WinTtsPack.BuildNamedQueryBody(new[] {
			new WinPackRequest { Kind = WinSpeechPackKind.Ocr, Culture = "ja-JP" },
		});
		if (named.IndexOf("Get-WindowsCapability -Online -Name 'Language.OCR~~~ja-JP~0.0.1.0'", StringComparison.Ordinal) < 0
			|| named.IndexOf("Language.OCR*", StringComparison.Ordinal) >= 0
			|| named.IndexOf("Language.Speech*", StringComparison.Ordinal) >= 0
			|| named.IndexOf("Language.TextToSpeech*", StringComparison.Ordinal) >= 0) {
			Err("FAIL: 单项复查脚本不是精确功能名");
			Out(named);
			return 1;
		}
		var parsed = WinTtsPack.ParseAllQuery("STATE Language.OCR~~~ja-JP~0.0.1.0|Installed\r\nEXIT Ocr|ja-JP 0\r\n");
		if (!parsed.States.TryGetValue(WinSpeechPackKind.Ocr, out var ocrStates)
			|| !ocrStates.TryGetValue("ja-JP", out var ocrState)
			|| !string.Equals(ocrState, "Installed", StringComparison.OrdinalIgnoreCase)) {
			Err("FAIL: 复查结果没有解析到 ja-JP OCR");
			return 1;
		}
		if (InstallFeaturesWindow.WinLanguageRank("zh-CN") != 0
			|| InstallFeaturesWindow.WinLanguageRank("en-US") != 1
			|| InstallFeaturesWindow.WinLanguageRank("ja-JP") != 2
			|| InstallFeaturesWindow.WinLanguageRank("ko-KR") != 3
			|| InstallFeaturesWindow.WinLanguageRank("fr-FR") != 4) {
			Err("FAIL: Windows 语言排序不是中、英、日、韩、其它");
			return 1;
		}
		Out("admin=" + WinTtsPack.IsAdmin());
		Out("=== OK：TTS/ASR/OCR 合并查询与混合操作只需一次 RunAs ===");
		return 0;
	}

	static int testautokey() {
		Out("=== 自动按键 --test-autokey ===");
		var bad = AutoKey.SelfTest(Out, Err);
		if (bad > 0) return 1;
		Out("=== OK ===");
		return 0;
	}

	static int testusb() {
		Out("=== USB 设备 --test-usb ===");
		List<UsbDev> list;
		try { list = UsbList.Scan(); }
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		Out("count=" + list.Count);
		if (list.Count == 0) {
			Err("没有枚举到 USB 设备");
			return 1;
		}
		var n = Math.Min(3, list.Count);
		for (var i = 0; i < n; i++) {
			var d = list[i];
			Out($"{d.Name} | {d.VidPid} | {d.ClassName} | {d.Status}");
			Out(d.InstanceId ?? "");
			Out("props=" + (d.Props == null ? 0 : d.Props.Count));
			if (string.IsNullOrEmpty(d.InstanceId) || d.Props == null || d.Props.Count < 8) {
				Err("设备缺少实例或参数");
				return 1;
			}
		}
		var names = string.Join(" | ", list[0].Props.Select(p => p.Name));
		Out(names);
		if (names.IndexOf("VID", StringComparison.Ordinal) < 0 && list[0].VidPid.Length == 0) {
			var anyVid = false;
			foreach (var d in list) {
				if (d.VidPid.Length > 0) { anyVid = true; break; }
			}
			if (!anyVid) {
				Err("没有任何设备带 VID:PID");
				return 1;
			}
		}
		Out("=== OK：USB 设备 ===");
		return 0;
	}

	static int testsysinfo() {
		Out("=== 系统信息 --test-sysinfo ===");
		List<UsbPair> rows;
		try { rows = SysInfo.Scan(); }
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		Out("sys=" + rows.Count);
		if (rows.Count < 8) {
			Err("系统信息太少");
			return 1;
		}
		var hasGb = false;
		var hasCpu = false;
		foreach (var p in rows) {
			var v = p.Value ?? "";
			if (v.IndexOf(" GB", StringComparison.Ordinal) >= 0) hasGb = true;
			if (v.IndexOf("GHz", StringComparison.OrdinalIgnoreCase) >= 0
				|| v.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0
				|| v.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0
				|| v.IndexOf("Processor", StringComparison.OrdinalIgnoreCase) >= 0
				|| v.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) >= 0)
				hasCpu = true;
		}
		if (!hasGb) {
			Err("没有读到容量");
			return 1;
		}
		if (!hasCpu) {
			Err("没有读到处理器名称");
			return 1;
		}
		var board = Loc.T("sys.sec.board");
		var stick = Loc.T("sys.sec.stick");
		var hasHw = false;
		foreach (var p in rows) {
			var name = p.Name ?? "";
			if (name.StartsWith(board) || name.StartsWith(stick)) hasHw = true;
		}
		if (!hasHw) {
			Err("没有主板或内存条");
			return 1;
		}
		foreach (var key in new[] { "sys.sec.bios", "sys.sec.chassis", "sys.sec.gpudrv" }) {
			var title = Loc.T(key);
			if (!rows.Any(p => (p.Name ?? "").StartsWith(title))) {
				Err("缺少 " + title);
				return 1;
			}
		}
		if (!rows.Any(p => (p.Name ?? "").Contains(Loc.T("sys.p.install")))) {
			Err("缺少安装日期");
			return 1;
		}
		foreach (var key in new[] { "sys.sec.shares", "sys.sec.users", "sys.sec.sessions", "sys.sec.wifi" }) {
			var title = Loc.T(key);
			Out("section " + title + "=" + rows.Count(p => (p.Name ?? "").StartsWith(title)));
		}
		try {
			var ctls = SysDevices.ScanUsbControllers();
			Out("usbctl=" + ctls.Count);
			if (ctls.Count == 0) {
				Err("没有 USB 控制器");
				return 1;
			}
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		try {
			var dlist = SysDevices.ScanDisks();
			var withparts = dlist.Count(d => d.Props.Any(x => x.Name == Loc.T("dev.p.partition")));
			Out("diskparts=" + withparts + "/" + dlist.Count);
			var nlist = SysDevices.ScanNetwork();
			var withdhcp = nlist.Count(n => n.Props.Any(x => x.Name == Loc.T("sys.p.dhcp")));
			Out("netdhcp=" + withdhcp + "/" + nlist.Count);
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		List<UsbDev> ports;
		try { ports = UsbList.ScanPorts(); }
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		Out("com=" + ports.Count);
		foreach (var d in ports) {
			if (string.IsNullOrEmpty(d.Com) || d.Props == null || d.Props.Count == 0) {
				Err("串口缺少端口或参数");
				return 1;
			}
		}
		if (!checkdev("prn", SysDev.ScanPrinters, false)) return 1;
		if (!checkdev("aud", SysDev.ScanAudio, true)) return 1;
		if (!checkdev("display", SysDevices.ScanDisplays, false)) return 1;
		if (!checkdev("camera", SysDevices.ScanCameras, false)) return 1;
		if (!checkdev("bluetooth", SysDevices.ScanBluetooth, false)) return 1;
		if (!checkdev("network", SysDevices.ScanNetwork, false)) return 1;
		if (!checkdev("input", SysDevices.ScanInput, false)) return 1;
		if (!checkdev("disk", SysDevices.ScanDisks, false)) return 1;
		if (!checkdev("battery", SysDevices.ScanBatteries, false)) return 1;
		if (!checkdev("pci", SysDevices.ScanSystemDevices, false)) return 1;
		if (!checkdev("problem", SysDevices.ScanProblems, false)) return 1;
		if (testusb() != 0) return 1;
		Out("=== OK：系统信息 ===");
		return 0;
	}

	static int testtls(string[] args) {
		Out("=== TLS 证书检查 --test-tls ===");
		var bad = 0;
		void ok(string s) => Out(s);
		void err(string s) { Err(s); bad++; }
		// 可选：test-tls <host:port> 直接查一个真实站点
		for (var i = 0; i < args.Length - 1; i++) {
			if (!string.Equals(args[i], "--test-tls", StringComparison.OrdinalIgnoreCase)) continue;
			var target = args[i + 1];
			if (target.StartsWith("--", StringComparison.Ordinal)) break;
			var tp = new List<TlsPair>();
			var tc = new List<TlsCertRow>();
			var tn = new List<string>();
			using (var cts = new CancellationTokenSource(TlsCheck.TIMEOUT_MS * 3))
				TlsCheck.Run(target, cts.Token, tp, tc, tn);
			foreach (var one in tp) Out($"  {one.Name}: {one.Value}");
			foreach (var one in tc) Out($"  证书[{one.Index}] {one.Subject} | {one.State} | {one.Fingerprint}");
			foreach (var one in tn) Out("  " + one);
			Out("=== " + (tc.Count > 0 ? "OK" : "FAIL") + "：目标 " + target + " ===");
			return tc.Count > 0 ? 0 : 1;
		}
		var code = TlsCheck.Test(ok, err);
		return code == 0 && bad == 0 ? 0 : 1;
	}

	static int testusbdesc() {
		Out("=== USB 描述符 --test-usbdesc ===");
		List<UsbDescDev> list;
		try { list = UsbDesc.Scan(); }
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
		Out("count=" + list.Count);
		if (list.Count == 0) {
			Err("没有枚举到带描述符的设备");
			return 1;
		}
		var withdev = 0;
		var withstr = 0;
		var withpipe = 0;
		foreach (var d in list) {
			if (string.IsNullOrEmpty(d.Text) || string.IsNullOrEmpty(d.Node)) {
				Err("设备缺少描述符文本或节点");
				return 1;
			}
			if (d.Text.IndexOf("Device Descriptor:", StringComparison.Ordinal) >= 0) withdev++;
			if (d.Text.IndexOf("Product String [", StringComparison.Ordinal) >= 0
				|| d.Text.IndexOf("Manufacturer String [", StringComparison.Ordinal) >= 0) withstr++;
			if (d.Text.IndexOf("PIPE0 Description:", StringComparison.Ordinal) >= 0) withpipe++;
		}
		Out($"devdesc={withdev} strdesc={withstr} pipes={withpipe}");
		if (withdev == 0) {
			Err("没有任何设备读到设备描述符");
			return 1;
		}
		if (withpipe == 0) {
			Err("没有任何设备读到管道");
			return 1;
		}
		if (withstr == 0) {
			Err("没有任何设备读到字符串描述符");
			return 1;
		}
		var sample = list[0];
		Out("--- " + sample.Name + " | " + sample.VidPid + " | " + sample.Node + " ---");
		Out(sample.Text);
		foreach (var d in list) {
			if (ReferenceEquals(d, sample) || d.Node.StartsWith("Hub", StringComparison.Ordinal)) continue;
			Out("--- " + d.Name + " | " + d.VidPid + " | " + d.Node + " ---");
			Out(d.Text);
			break;
		}

		// 界面「读取描述符」走这条：按选中的设备只读它所在的端口
		var devs = UsbList.Scan();
		Out("usbdev=" + devs.Count);
		var readok = 0;
		var miss = 0;
		foreach (var dev in devs) {
			UsbDescDev one;
			try { one = UsbDesc.Read(dev); }
			catch (Exception ex) {
				Err("按设备读取失败：" + dev.Name + " · " + ex.Message);
				return 1;
			}
			if (one == null) { miss++; Out("miss: " + dev.Name + " | " + dev.InstanceId + " | parent " + dev.Parent); continue; }
			if (string.IsNullOrEmpty(one.Text) || one.Text.IndexOf("Device Descriptor:", StringComparison.Ordinal) < 0) {
				Err("按设备读取没有拿到设备描述符：" + dev.Name);
				return 1;
			}
			readok++;
			if (readok == 1) Out("--- Read(" + dev.Name + " | " + dev.InstanceId + ") ---\n" + one.Text);
		}
		Out($"read={readok} miss={miss}");
		if (readok == 0) {
			Err("按设备读取一台也没成功");
			return 1;
		}
		Out("=== OK：USB 描述符 ===");
		return 0;
	}

	static bool checkdev(string tag, Func<List<UsbDev>> scan, bool needOne) {		List<UsbDev> list;
		try { list = scan(); }
		catch (Exception ex) {
			Err(tag + " " + ex.Message);
			return false;
		}
		Out(tag + "=" + list.Count);
		if (needOne && list.Count == 0) {
			Err(tag + " 没有枚举到设备");
			return false;
		}
		foreach (var d in list) {
			if (string.IsNullOrEmpty(d.Name) || d.Props == null || d.Props.Count == 0) {
				Err(tag + " 缺少名称或参数");
				return false;
			}
		}
		return true;
	}

	static int testhttpdbg() {
		Out("=== HTTP 请求调试 --test-httpdbg ===");
		var bad = HttpDebug.SelfTest(Out, Err);
		Out(bad == 0 ? "=== OK：HTTP 请求调试 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testfastcopy() {
		Out("=== 快速复制 --test-fastcopy ===");
		return FastCopy.SelfTest(Out);
	}

	static int testglyphmod() {
		Out("=== 字符点阵提取 --test-glyphmod ===");
		return GlyphMod.SelfTest(Out);
	}

	static int testmdread(string pdfpath = null) {
		Out("=== MD阅读器 --test-mdread ===");
		var bad = MdRead.SelfTest(Out);
		if (bad != 0) return bad;
		// 网页阅读器仍走 DocViewHtml；桌面阅读器改由 DocView 自测
		bad = DocView.DocViewSelfTest.Run(Out, pdfpath);
		if (bad != 0) return bad;
		return DocViewHtml.SelfTest(Out, pdfpath);
	}

	/// <summary>
	/// 文档阅读器窗口 --test-docview file1 file2 …：真开窗、逐个标签加载，
	/// 核对每个标签都建出阅读器并给出状态文字。不给文件时用自测里造的样例。
	/// </summary>
	static int testdocview(string[] args, int start) {
		Out("=== 文档阅读器窗口 --test-docview ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		var files = new List<string>();
		for (var k = start + 1; k < args.Length; k++) {
			var a = args[k];
			if (a == null || a.StartsWith("-", StringComparison.Ordinal)) break;
			if (File.Exists(a)) files.Add(Path.GetFullPath(a));
		}		if (files.Count == 0) {
			Err("FAIL: 没有给出存在的文件");
			return 1;
		}
		var cfg = new OcrOptions();
		try { AppConfig.LoadInto(cfg); } catch { }
		var hold = Array.IndexOf(args, "--hold") >= 0;
		var win = new MdReadWindow(cfg);
		try { win.Show(); }
		catch (Exception ex) {
			Err("FAIL: 窗口打不开 " + ex.Message);
			return 1;
		}
		win.OpenFiles(files);
		var t0 = Environment.TickCount;
		while (Environment.TickCount - t0 < 15000) {
			pump();
			if (win.CurrentReady && win.TabCount == files.Count) break;
		}
		var bad = 0;
		var shotdir = Path.Combine(Path.GetTempPath(), "ScreenKit_docview_shot");
		try { Directory.CreateDirectory(shotdir); } catch { }
		// 逐个标签切过去，确认每个都能加载并截一张图
		for (var k = 0; k < win.TabCount; k++) {
			win.SelectTab(k);
			var tick = Environment.TickCount;
			while (Environment.TickCount - tick < 8000) {
				pump();
				if (win.CurrentReady) break;
			}
			var st = win.CurrentStatus ?? "";
			Out($"tab{k} ready={win.CurrentReady} status={st}");
			if (!win.CurrentReady || string.IsNullOrWhiteSpace(st)) {
				Err($"FAIL: 第 {k + 1} 个标签没加载出来");
				bad++;
				continue;
			}
			// Markdown 分段渲染：等全部块排完，确认没有只排开头就停
			if (files[k].EndsWith(".md", StringComparison.OrdinalIgnoreCase)) {
				var tick2 = Environment.TickCount;
				while (Environment.TickCount - tick2 < 30000) {
					pump();
					if (win.CurrentAllRendered) break;
				}
				Out($"  mdrender: {win.CurrentDebug} ms={Environment.TickCount - tick2}");
				if (!win.CurrentAllRendered) {
					Err($"FAIL: 第 {k + 1} 个 Markdown 没排完：" + win.CurrentDebug);
					bad++;
				}
			}
			var shot = Path.Combine(shotdir, $"tab{k}.png");
			if (!win.ShotTo(shot)) {
				Err($"FAIL: 第 {k + 1} 个标签截图失败");
				bad++;
			}
			else Out("  shot " + shot);
			// Markdown 再滚到底截一张：结尾得真的有内容，不能停在开头几块
			if (files[k].EndsWith(".md", StringComparison.OrdinalIgnoreCase)) {
				var endv = win.ScrollToEnd();
				pump();
				Out($"  scrollend v={endv:0.#}");
				if (endv <= 0) {
					Err($"FAIL: 第 {k + 1} 个 Markdown 滚不到底");
					bad++;
				}
				var tail = Path.Combine(shotdir, $"tab{k}_end.png");
				if (win.ShotTo(tail)) Out("  shot " + tail);
				// 缩放后要停在原来那段：记下视口顶部块，放大再比对
				win.ScrollTo(endv / 2);
				pump();
				var top0 = win.CurrentTopBlock;
				win.ZoomBy(1.15);
				pump();
				var top1 = win.CurrentTopBlock;
				Out($"  zoomanchor top0={top0} top1={top1}");
				if (top0 < 0 || top1 < 0) Out("  zoomanchor skip: 量不到视口块");
				else if (Math.Abs(top1 - top0) > 3) {
					Err($"FAIL: 放大后视口跳到了别处 {top0} -> {top1}");
					bad++;
				}
				win.ZoomBy(1 / 1.15);
				win.ScrollTo(0);
				pump();
			}
			// PDF：逐页找第一张图，走一遍双击预览与右键菜单预览
			if (files[k].EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) {
				string got = null;
				for (var round = 0; round < 20 && got == null; round++) {
					pump();
					got = win.TestPdfImagePreview();
				}
				if (string.IsNullOrEmpty(got)) Out("  pdfimage skip: 文档里没找到图片");
				else {
					Out("  pdfimage: " + got);
					if (got.IndexOf("open=True", StringComparison.Ordinal) < 0) {
						Err("FAIL: PDF 双击图片没开出预览");
						bad++;
					}
					// 留着弹层截一张，确认预览真的画出来了（不是空窗）
					if (win.OpenPdfPreviewForShot()) {
						pump();
						var over = Path.Combine(shotdir, "pdf_overlay.png");
						if (win.ShotOverlay(over)) Out("  shot " + over);
						DocView.ImageOverlay.CloseIfOpen();
						pump();
					}
					var got2 = win.TestPdfImageMenu();
					Out("  pdfmenu: " + (string.IsNullOrEmpty(got2) ? "skip" : got2));
					if (!string.IsNullOrEmpty(got2)
						&& got2.IndexOf("open=True", StringComparison.Ordinal) < 0) {
						Err("FAIL: PDF 右键「预览图片」没开出预览");
						bad++;
					}
					// 真鼠标双击：前面的自测是直接调入口，这里走一遍输入栈
					var real = win.TestPdfRealDoubleClick();
					Out("  pdfdbl: " + (string.IsNullOrEmpty(real) ? "skip" : real));
					if (!string.IsNullOrEmpty(real)
						&& real.IndexOf("open=True", StringComparison.Ordinal) < 0) {
						Err("FAIL: 真双击图片没开出预览：" + real);
						bad++;
					}
					var blank = win.TestPdfBlankDoubleClick();
					Out("  pdfblank: " + (string.IsNullOrEmpty(blank) ? "skip" : blank));
					// 适宽恰好等于 100% 时本来就切不动缩放，这里只确认没误弹图片预览
					if (!string.IsNullOrEmpty(blank)
						&& blank.IndexOf("overlay=False", StringComparison.Ordinal) < 0) {
						Err("FAIL: 双击空白误开了图片预览：" + blank);
						bad++;
					}
				}
				pump();
			}
			// 第一个标签是 Markdown 且带图时，顺带确认点击放大能开出弹层
			if (k == 0 && files[0].EndsWith(".md", StringComparison.OrdinalIgnoreCase)) {
				if (!win.HasImage) Out("  overlay skip: 文档里没有图片");
				else {
					if (!win.TestImageOverlay()) {
						Err("FAIL: Markdown 图片放大弹层没开");
						bad++;
					}
					else Out("  overlay ok");
					DocView.ImageOverlay.CloseIfOpen();
					pump();
				}
			}
		}
		// —— 关标签之后标签栏要还在、还能再操作 ——
		if (bad == 0 && win.TabCount >= 2) {
			Out("  before: " + win.DebugTabs());
			var r1 = win.HotkeyClose();
			Out("  hotkey: " + r1);
			// 芯片数要跟标签数对上：对不上就是标签栏空掉了
			if (!chipcountok(r1, win.TabCount)) {
				Err("FAIL: Ctrl+W 后芯片数不等于标签数");
				bad++;
			}
			var r2 = win.DragProbe();
			Out("  drag: " + r2);
			if (!chipcountok(r2, win.TabCount)) {
				Err("FAIL: 拖拽探测后芯片数不等于标签数");
				bad++;
			}
			if (r2.Contains("capture=null") == false) {
				Err("FAIL: 拖拽结束后还留着鼠标捕获：" + r2);
				bad++;
			}
		}
		// --hold：把窗口留在那儿给外部脚本点关标签用，别自动收尾
		if (hold) {
			Out("holding window for external check");
			var t1 = Environment.TickCount;
			var lastdump = 0;
			while (Environment.TickCount - t1 < 60000) {
				pump();
				var el = Environment.TickCount - t1;
				if (el - lastdump >= 2000) {
					lastdump = el;
					Out("  " + win.DebugTabs());
					Out("    " + win.DebugChips());
				}
			}
			try { win.Close(); } catch { }
			return 0;
		}
		try { win.Close(); } catch { }
		pump();
		if (bad == 0) bad += testmdtabs(cfg);
		Out(bad == 0 ? "=== OK：文档阅读器 ===" : "=== FAIL：文档阅读器 ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>从 DebugTabs 的字符串里读 chips=N，和标签数比对。</summary>
	static bool chipcountok(string dump, int want) {
		if (string.IsNullOrEmpty(dump)) return false;
		var m = System.Text.RegularExpressions.Regex.Match(dump, @"chips=(-?\d+)");
		if (!m.Success) return false;
		return int.TryParse(m.Groups[1].Value, out var n) && n == want;
	}

	/// <summary>
	/// 标签状态自测：历史文件菜单、重启后空窗口、跨窗拆分与合并。
	/// 只用临时文件，不动 exe 旁的 data.json。
	/// </summary>
	static int testmdtabs(OcrOptions cfg) {
		var dir = Path.Combine(Path.GetTempPath(), "ScreenKit_mdtabs");
		try { Directory.CreateDirectory(dir); } catch { }
		var bad = 0;
		bad += testdatastore(dir);
		var a = Path.Combine(dir, "a.md");
		var b = Path.Combine(dir, "b.txt");
		var c = Path.Combine(dir, "c.md");
		File.WriteAllText(a, "# A\n\n正文 A\n");
		File.WriteAllText(b, "正文 B\n");
		File.WriteAllText(c, "# C\n\n正文 C\n");

		// —— 历史：最多 10 条，最近的在前，重复只留一条 ——
		var st = new MdReadState();
		for (var i = 0; i < 12; i++) st.Touch(a);
		st.Touch(b);
		st.Touch(c);
		st.Touch(a);
		if (st.History.Count != 3) { Err($"FAIL: 历史条数 {st.History.Count} ≠ 3"); bad++; }
		if (st.History[0] != a) { Err("FAIL: 历史首项不是最近打开的"); bad++; }
		var st2 = new MdReadState();
		for (var i = 0; i < 20; i++) {
			var p = Path.Combine(dir, $"h{i}.md");
			File.WriteAllText(p, "x");
			st2.Touch(p);
		}
		if (st2.History.Count != MdReadState.HISTORY_MAX) {
			Err($"FAIL: 历史上限 {st2.History.Count} ≠ {MdReadState.HISTORY_MAX}");
			bad++;
		}
		Out($"history: count={st.History.Count} cap={st2.History.Count}/{MdReadState.HISTORY_MAX}");

		// —— 存读：历史要能原样回来。走 data.json 的 mdread 段，指到临时文件 ——
		var file = Path.Combine(dir, "data.json");
		DataStore.UsePath(file);
		st.Touch(a);
		st.Save();
		DataStore.Reset();
		var back = MdReadState.Load();
		if (back.History.Count != 3 || back.History[0] != a) {
			Err($"FAIL: 存读不一致 history={back.History.Count}");
			bad++;
		}
		Out($"state: history={string.Join(",", back.History.Select(Path.GetFileName))}");

		// —— 重启后打开阅读器：不恢复上次文档，只有空窗口和历史菜单 ——
		DataStore.Reset();
		var w = new MdReadWindow(cfg);
		w.Show();
		var tick = Environment.TickCount;
		while (Environment.TickCount - tick < 2000) {
			pump();
			if (w.IsLoaded) break;
		}
		if (w.TabCount != 0) { Err($"FAIL: 新窗口不该自动打开文档 tabs={w.TabCount}"); bad++; }
		else Out("restore: empty window");
		// 历史菜单里要真有东西
		var hist = w.HistoryPaths;
		Out($"history menu: {hist.Count} 项 {string.Join(",", hist.Select(Path.GetFileName))}");
		if (hist.Count < 3) { Err($"FAIL: 历史菜单只有 {hist.Count} 项"); bad++; }
		w.OpenFiles(new[] { a, b, c });
		var otick = Environment.TickCount;
		while (Environment.TickCount - otick < 8000) {
			pump();
			if (w.CurrentReady && w.TabCount == 3) break;
		}
		if (w.TabCount != 3) { Err($"FAIL: 打开后标签数 {w.TabCount} ≠ 3"); bad++; }
		else Out($"open: tabs={w.TabCount} status={w.CurrentStatus}");

		// —— 条内排序 ——
		var before = string.Join(",", w.TabPaths.Select(Path.GetFileName));
		w.MoveTab(0, 3);
		var after = string.Join(",", w.TabPaths.Select(Path.GetFileName));
		if (before == after) { Err("FAIL: 条内排序没生效"); bad++; }
		else Out($"reorder: {before} -> {after}");

		// —— 拆窗：标签搬到新窗口并保持已建好的阅读器 ——
		var nw = w.DetachTabToWindow(0);
		pump();
		if (nw == null || nw.TabCount != 1) { Err("FAIL: 拆窗失败"); bad++; }
		else {
			var nt = Environment.TickCount;
			while (Environment.TickCount - nt < 6000) {
				pump();
				if (nw.CurrentReady) break;
			}
			Out($"float: src={w.TabCount} dest={nw.TabCount} status={nw.CurrentStatus}");
			if (!nw.CurrentReady || string.IsNullOrWhiteSpace(nw.CurrentStatus)) {
				Err("FAIL: 拆出去的标签没加载");
				bad++;
			}
			// —— 合并：从新窗口搬回来 ——
			if (!w.PullTabFrom(nw, 0)) { Err("FAIL: 合并标签失败"); bad++; }
			else Out($"merge: back to {w.TabCount} tabs");
			try { nw.Close(); } catch { }
			pump();
		}
		try { w.Close(); } catch { }
		pump();
		DataStore.UsePath(null);

		try { Directory.Delete(dir, true); } catch { }
		return bad;
	}

	/// <summary>
	/// data.json 自测：五个模块的数据都落在同一个文件的不同段里，
	/// 写了一段不该影响别的段，读回来内容一致。
	/// </summary>
	static int testdatastore(string dir) {
		var bad = 0;
		var file = Path.Combine(dir, "data-store.json");
		try { if (File.Exists(file)) File.Delete(file); } catch { }
		DataStore.UsePath(file);

		// 便笺 + 性能小窗 + 连接 + http 请求 + 阅读器状态，五段一起写
		new DeskNote { Text = "便笺正文", Todo = true, Topmost = true }.Save();
		var perf = new PerfOpt { IntervalMs = 2500, Topmost = false };
		perf.Set("gpu", false);
		perf.Save();
		DbConnStore.Save(new List<DbConnItem> {
			new() { Name = "本地", Kind = SqlTool.Sqlite, File = "x.db" },
		});
		HttpDebug.Save(null, new HttpDbgBook { Seeded = true });
		var st = new MdReadState();
		st.History.Add("a.md");
		st.Save();

		// 只有一个文件：不该再冒出 note.json / perf.json 之类
		var files = Directory.GetFiles(dir).Select(Path.GetFileName).ToList();
		var stray = files.Where(n => n != "data-store.json" && n != "data-store.json.tmp"
			&& n.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).ToList();
		if (stray.Count > 0) {
			Err("FAIL: 还写出了分散文件 " + string.Join(",", stray));
			bad++;
		}

		// 每段都要能原样读回
		if (DeskNote.Load().Text != "便笺正文") { Err("FAIL: note 段读回不对"); bad++; }
		var pb = PerfOpt.Load();
		if (pb.IntervalMs != 2500 || pb.Topmost || pb.On("gpu") || !pb.On("cpu")) {
			Err("FAIL: perf 段读回不对");
			bad++;
		}
		var conns = DbConnStore.Load();
		if (conns.Count != 1 || conns[0].Name != "本地") { Err("FAIL: sqlconns 段读回不对"); bad++; }
		var book = HttpDebug.Load(null, "未分组", out _);
		if (!book.Seeded) { Err("FAIL: httpdbg 段读回不对"); bad++; }
		if (MdReadState.Load().History.Count == 0) { Err("FAIL: mdread 段读回不对"); bad++; }

		// 整本文件里应有全部五段的键
		DataStore.Reset();
		var text = File.ReadAllText(file);
		foreach (var key in new[] { "note", "perf", "sqlconns", "mdread" }) {
			if (text.IndexOf("\"" + key + "\"", StringComparison.Ordinal) < 0) {
				Err("FAIL: data.json 里没有 " + key + " 段");
				bad++;
			}
		}
		Out($"datastore: {files.Count} 个文件，五段共用 data.json");
		DataStore.UsePath(null);
		return bad;
	}

	/// <summary>
	/// 文档解析库 --test-doclib [install|uninstall]：看 Office 解析库装没装；
	/// 给 install / uninstall 时真的走一遍安装和卸载（下载走 NuGet）。
	/// </summary>
	static int testdoclib(string[] args, int start) {
		Out("=== 文档解析库 --test-doclib ===");
		var action = start + 1 < args.Length ? (args[start + 1] ?? "").ToLowerInvariant() : "";
		var kinds = new[] { FeatureKind.DocOfficeOoxml, FeatureKind.DocOfficeLegacy };
		void probe() {
			Out($"OpenXml={NativeRuntime.HasOfficeOoxml()} NPOI={NativeRuntime.HasOfficeLegacy()}"
				+ $" 全套={NativeRuntime.HasOfficeSuite()}");
			foreach (var k in kinds)
				Out($"  {k}: {FeatureInstaller.Probe(k)}");
		}
		if (action != "install" && action != "uninstall") {
			probe();
			return NativeRuntime.HasOfficeSuite() ? 0 : 1;
		}
		var log = new Progress<string>(Out);
		var pr = new Progress<InstallProgress>(p => { });
		Mouse.OverrideCursor = Cursors.Wait;
		try {
			foreach (var k in kinds) {
				if (action == "install") {
					Out("安装 " + k);
					FeatureInstaller.InstallAsync(k, log, pr, CancellationToken.None)
						.GetAwaiter().GetResult();
				}
				else {
					Out("卸载 " + k);
					FeatureInstaller.Uninstall(k, log);
				}
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex.Message);
			return 1;
		}
		finally { Mouse.OverrideCursor = null; }
		probe();
		var ok = action == "install" ? NativeRuntime.HasOfficeSuite() : !NativeRuntime.HasOfficeSuite();
		Out(ok ? "=== OK ===" : "=== FAIL ===");
		return ok ? 0 : 1;
	}

	static int testportuse() {		Out("=== 网络端口占用 --test-portuse ===");
		return PortUse.SelfTest(Out);
	}

	static int testmidisynth() {
		Out("=== MIDI 合成器 --test-midisynth ===");
		return MidiSynth.SelfTest(Out);
	}

	static int testvoicerec() {
		Out("=== 录音机 --test-voicerec ===");
		int bad = VoiceRec.SelfTest(Out);
		Out(bad == 0 ? "=== OK：录音机 ===" : "=== FAIL：录音机 ===");
		return bad;
	}

	static int testvmeter() {
		Out("=== 实时电平 --test-vmeter ===");
		int bad = VoiceRec.MeterTest(Out);
		Out(bad == 0 ? "=== OK：实时电平 ===" : "=== FAIL：实时电平 ===");
		return bad;
	}

	static int testcam() {
		Out("=== 相机 --test-cam ===");
		int bad = CamCap.SelfTest(Out);
		Out(bad == 0 ? "=== OK：相机 ===" : "=== FAIL：相机 ===");
		return bad;
	}

	static int testwintop() {
		Out("=== 窗口管理 --test-wintop ===");
		var bad = 0;
		var h = IntPtr.Zero;
		try {
			if (!WinTop.TryParse("0x10", out var parsed) || parsed.ToInt64() != 0x10) {
				Err("FAIL: parse 0x10");
				bad++;
			}
			if (!WinTop.TryParse("16", out var dec) || dec.ToInt64() != 16) {
				Err("FAIL: parse decimal");
				bad++;
			}
			if (WinTop.SetTop(IntPtr.Zero, true, out _)) {
				Err("FAIL: zero hwnd");
				bad++;
			}
			h = WinTop.CreateProbe();
			if (h == IntPtr.Zero) {
				Err("FAIL: CreateProbe " + Marshal.GetLastWin32Error());
				bad++;
			}
			else {
				Out("probe " + h.ToInt64().ToString("X"));
				if (WinTop.IsTop(h)) {
					Err("FAIL: probe starts topmost");
					bad++;
				}
				if (!WinTop.SetTop(h, true, out var e1) || !WinTop.IsTop(h)) {
					Err("FAIL: set top err=" + e1);
					bad++;
				}
				if (!WinTop.SetTop(h, false, out var e2) || WinTop.IsTop(h)) {
					Err("FAIL: clear top err=" + e2);
					bad++;
				}
				if (!WinTop.SetTitle(h, "wintop-test") || WinTop.Describe(h).Title != "wintop-test") {
					Err("FAIL: set title");
					bad++;
				}
				if (!WinTop.MoveResize(h, 40, 60, 200, 120)) {
					Err("FAIL: move resize");
					bad++;
				}
				var info = WinTop.Describe(h);
				if (info.X != 40 || info.Y != 60 || info.W != 200 || info.H != 120) {
					Err($"FAIL: rect {info.RectText}");
					bad++;
				}
				if (!WinTop.ClientCenter(h, out var cx, out var cy) || cx != 100 || cy != 60) {
					Err($"FAIL: client center {cx},{cy}");
					bad++;
				}
				if (!WinTop.SetStyleBits(h, false, WinTop.WS_BORDER, true)
					|| (WinTop.Describe(h).Style & WinTop.WS_BORDER) == 0) {
					Err("FAIL: add WS_BORDER");
					bad++;
				}
				if (!WinTop.SetStyleBits(h, false, WinTop.WS_BORDER, false)
					|| (WinTop.Describe(h).Style & WinTop.WS_BORDER) != 0) {
					Err("FAIL: remove WS_BORDER");
					bad++;
				}
				if (!WinTop.SetEnabled(h, false) || WinTop.Describe(h).Enabled) {
					Err("FAIL: disable");
					bad++;
				}
				if (!WinTop.SetEnabled(h, true) || !WinTop.Describe(h).Enabled) {
					Err("FAIL: enable");
					bad++;
				}
				if (!WinTop.SetVisible(h, true) || !WinTop.Describe(h).Visible) {
					Err("FAIL: show");
					bad++;
				}
				if (!WinTop.SetVisible(h, false) || WinTop.Describe(h).Visible) {
					Err("FAIL: hide");
					bad++;
				}
				if (!WinTop.PostClick(h, 10, 10, "left", "click")) {
					Err("FAIL: post click");
					bad++;
				}
				if (!WinTop.Post(h, 0, IntPtr.Zero, IntPtr.Zero)) {
					Err("FAIL: post message");
					bad++;
				}
				WinTop.MoveResize(h, -4000, -4000, 200, 120);
				if (!WinTop.MoveToScreen(h)) {
					Err("FAIL: move to screen");
					bad++;
				}
				else {
					var back = WinTop.Describe(h);
					if (back.X == -4000 && back.Y == -4000) {
						Err($"FAIL: still offscreen {back.RectText}");
						bad++;
					}
				}
				var tree = WinTop.BuildTree(h);
				if (tree?.Info == null || tree.Info.Hwnd != h) {
					Err("FAIL: build tree");
					bad++;
				}
				if (!WinTop.CloseWin(h)) {
					Err("FAIL: close");
					bad++;
				}
				// 命令行模式没有消息泵，WM_CLOSE 不会被处理，窗口由 finally 里的 DestroyProbe 收掉
			}
			Window tw = null;
			try {
				var box = new System.Windows.Controls.TextBox { AcceptsReturn = true, FontSize = 13 };
				var sb0 = new StringBuilder();
				for (var i = 0; i < 60; i++) sb0.AppendLine($"probe-line-{i}");
				box.Text = sb0.ToString();
				tw = new Window {
					Title = "wintop-text-probe",
					Width = 420,
					Height = 200,
					WindowStartupLocation = WindowStartupLocation.CenterScreen,
					Content = box,
				};
				tw.Show();
				tw.Activate();
				pump();
				var twh = new System.Windows.Interop.WindowInteropHelper(tw).Handle;
				WinTextResult tr = null;
				var th = new Thread(() => { try { tr = WinText.Extract(twh, null); } catch { } });
				th.IsBackground = true;
				th.Start();
				var t0 = Environment.TickCount;
				while (th.IsAlive && Environment.TickCount - t0 < 6000) {
					pump();
					Thread.Sleep(10);
				}
				var joined = tr == null ? "" : string.Join("\n", tr.Lines.Select(x => x.Text));
				var hid = tr == null ? 0 : tr.Lines.Count(x => x.Hidden);
				Out($"text lines={(tr == null ? 0 : tr.Lines.Count)} hidden={hid} elements={(tr == null ? 0 : tr.Elements)} fm={tr?.Framework}");
				if (tr == null || tr.Lines.Count == 0) {
					Err("FAIL: 文本提取为空");
					bad++;
				}
				else {
					if (joined.IndexOf("probe-line-1", StringComparison.Ordinal) < 0) {
						Err("FAIL: 读不到可见文本");
						bad++;
					}
					if (joined.IndexOf("probe-line-58", StringComparison.Ordinal) < 0) {
						Err("FAIL: 读不到滚动区外文本");
						bad++;
					}
					if (hid == 0) {
						Err("FAIL: 没有不可见条目");
						bad++;
					}
				}
			}
			catch (Exception ex) {
				Err("FAIL: 文本提取异常 " + ex.Message);
				bad++;
			}
			finally { try { tw?.Close(); } catch { } }
			var list = WinTop.List();
			Out("windows " + list.Count);
			if (list.Count == 0) {
				Err("FAIL: empty list");
				bad++;
			}
			var wide = WinTop.List(true);
			Out("windows+hidden " + wide.Count);
			if (wide.Count < list.Count) {
				Err("FAIL: hidden list smaller");
				bad++;
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			WinTop.DestroyProbe(h);
		}
		Out(bad == 0 ? "=== OK：窗口管理 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>
	/// --test-sqlexport：拿真实库跑一遍导出再导回新库，核对行数。
	/// 参数：--test-sqlexport &lt;kind&gt; &lt;源库&gt; &lt;目标库&gt; [dialect] [version]
	/// kind = mysql | mssql | sqlite；连接参数从环境变量取，见下。
	/// sqlite 的源/目标是文件路径，没有“库”的概念；目标用另一引擎时靠 SK_DST_KIND / SK_DST_HOST 指定。
	/// </summary>
	static int testsqlexport(string[] args, int i) {
		Out("=== 导出导入 --test-sqlexport ===");
		var bad = 0;
		var kind = args[i + 1];
		var src = args[i + 2];
		var dst = args[i + 3];
		var dialect = i + 4 < args.Length ? args[i + 4] : kind;
		var vertxt = i + 5 < args.Length ? args[i + 5] : "";
		var ver = int.TryParse(vertxt, out var vm) ? new Version(vm, 0) : (Version)null;
		// 目标库可以落在另一台服务器上（如 MySQL 导进 MariaDB）：SK_DST_KIND / SK_DST_HOST / ...
		// dst 带 .db/.sqlite/.sqlite3 后缀时，目标就是 sqlite 文件，不用再设 SK_DST_KIND
		var dstkind = Environment.GetEnvironmentVariable("SK_DST_KIND") ?? kind;
		var dsext = Path.GetExtension(dst).ToLowerInvariant();
		if (dsext is ".db" or ".sqlite" or ".sqlite3") dstkind = SqlTool.Sqlite;
		var dsthost = Environment.GetEnvironmentVariable("SK_DST_HOST");
		var dstuser = Environment.GetEnvironmentVariable("SK_DST_USER");
		var dstpw = Environment.GetEnvironmentVariable("SK_DST_PW");
		var dir = Path.Combine(Path.GetTempPath(), "sk-sqlexport-live-" + Environment.TickCount.ToString("x"));
		Directory.CreateDirectory(dir);
		try {
			System.Data.Common.DbConnection connof(string k, string host, string user, string pw) {
				var cs = k == SqlTool.Sqlite ? SqlTool.SqliteConn(host)
					: k == SqlTool.Mysql ? SqlTool.MysqlConn(host, user, pw)
					: SqlTool.MssqlConn(host, user, pw);
				return SqlTool.Connect(k, cs, out _);
			}
			// sqlite 没有库：src/dst 就是文件路径，连接串直接用它
			var cn = connof(kind,
				kind == SqlTool.Sqlite ? src : Environment.GetEnvironmentVariable("SK_SQL_HOST") ?? "127.0.0.1:3306",
				Environment.GetEnvironmentVariable("SK_SQL_USER") ?? "sa",
				Environment.GetEnvironmentVariable("SK_SQL_PW") ?? "");
			if (cn == null) {
				Err("FAIL: 连不上源库");
				return 1;
			}
			System.Data.Common.DbConnection dcn = cn;
			if (dsthost != null || dstkind == SqlTool.Sqlite) {
				dcn = connof(dstkind, dsthost ?? dst, dstuser ?? "root", dstpw ?? "");
				if (dcn == null) {
					Err("FAIL: 连不上目标库服务器");
					return 1;
				}
				Out($"目标 {dstkind} @ {dsthost ?? dst}");
			}
			try {
				// 源库的表与行数基线
				if (!SqlTool.UseDb(cn, kind, src, out var uerr)) {
					Err("FAIL: 切到源库 " + uerr);
					return 1;
				}
				var srcTables = new List<(string Name, long Rows)>();
				var terr = "";
				foreach (var t in SqlExport.Tables(cn, kind, out terr)) {
					var c = SqlTool.Run(cn, "SELECT COUNT(*) FROM " + SqlTool.Quote(kind, t), 1);
					if (c.Error.Length > 0 || c.Rows.Count == 0) {
						Err($"FAIL: 数不到 {t} 的行数 {c.Error}");
						bad++;
						continue;
					}
					srcTables.Add((t, long.Parse(c.Rows[0][0])));
				}
				if (terr.Length > 0) {
					Err("FAIL: 列表 " + terr);
					bad++;
				}
				Out($"源库 {src}：{srcTables.Count} 张表，共 {srcTables.Sum(x => x.Rows)} 行");

				// 建一个空的目标库；sqlite 的目标就是文件，删掉重建即可
				if (dstkind == SqlTool.Sqlite) {
					if (!ReferenceEquals(dcn, cn)) {
						try { dcn.Dispose(); } catch { }
					}
					try { File.Delete(dst); } catch { }
					dcn = connof(SqlTool.Sqlite, dst, "", "");
					if (dcn == null) {
						Err("FAIL: 建 sqlite 目标库 " + dst);
						return 1;
					}
				}
				else {
					var mysqldst = dstkind == SqlTool.Mysql;
					// SQL Server 的 DROP 要分步执行：一条带 BEGIN...END 的语句走 ExecuteReader 会解析失败
					if (mysqldst) {
						var drop = SqlTool.Run(dcn, $"DROP DATABASE IF EXISTS {SqlTool.Quote(dstkind, dst)}", 0);
						if (drop.Error.Length > 0) {
							Err("FAIL: 删旧目标库 " + drop.Error);
							bad++;
						}
					}
					else {
						var has = SqlTool.Run(dcn, $"SELECT DB_ID('{dst}')", 1);
						// DB_ID 查不到时返回 NULL，取出来是空串
						var exists = has.Error.Length == 0 && has.Rows.Count > 0
							&& has.Rows[0].Length > 0 && !string.IsNullOrWhiteSpace(has.Rows[0][0]);
						if (exists) {
							SqlTool.Run(dcn, $"ALTER DATABASE [{dst}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE", 0);
							var drop = SqlTool.Run(dcn, $"DROP DATABASE [{dst}]", 0);
							if (drop.Error.Length > 0) {
								Err("FAIL: 删旧目标库 " + drop.Error);
								bad++;
							}
						}
					}
					var mk = SqlTool.Run(dcn, mysqldst
						? $"CREATE DATABASE {SqlTool.Quote(dstkind, dst)}"
						: $"CREATE DATABASE [{dst}]", 0);
					if (mk.Error.Length > 0) {
						Err("FAIL: 建目标库 " + mk.Error);
						return 1;
					}
				}

				// 导出：整库、目标方言
				var d = dialect switch {
					"mysql" => SqlDialect.Mysql,
					"mssql" => SqlDialect.Mssql,
					_ => SqlDialect.Sqlite,
				};
				var label = Path.GetFileNameWithoutExtension(src);
				var sqlfile = Path.Combine(dir, $"{label}-{dialect}.sql");
				var tick = Environment.TickCount;
				var rep = new SyncProgress(p => { });
				var r = SqlExport.Run(cn, new SqlExportOptions {
					Format = SqlExportFormat.Sql, Scope = SqlExportScope.Database,
					Dialect = d, Version = ver, Kind = kind, Path = sqlfile,
				}, rep);
				if (r.Error.Length > 0) {
					Err("FAIL: 导出 " + r.Error);
					return 1;
				}
				var size = new FileInfo(sqlfile).Length;
				Out($"导出 {r.Rows} 行 / {r.Files} 个文件 / {size / 1024} KB / {r.Ms} ms");
				if (r.Rows != srcTables.Sum(x => x.Rows)) {
					Err($"FAIL: 导出行数 {r.Rows} != 源库 {srcTables.Sum(x => x.Rows)}");
					bad++;
				}

				// 导入目标库
				if (!SqlTool.UseDb(dcn, dstkind, dst, out var uerr2)) {
					Err("FAIL: 切到目标库 " + uerr2);
					return 1;
				}
				var t0 = Environment.TickCount;
				var n = SqlExport.Import(dcn, sqlfile, out var ierr);
				if (ierr.Length > 0) {
					Err("FAIL: 导入 " + ierr);
					bad++;
				}
				else Out($"导入 {n} 句 / {Environment.TickCount - t0} ms");

				// 逐表核对行数
				var diffs = 0;
				foreach (var (t, want) in srcTables) {
					var c = SqlTool.Run(dcn, "SELECT COUNT(*) FROM " + SqlTool.Quote(dstkind, t), 1);
					if (c.Error.Length > 0 || c.Rows.Count == 0) {
						Err($"FAIL: 目标库数不到 {t} {c.Error}");
						bad++;
						diffs++;
						continue;
					}
					var got = long.Parse(c.Rows[0][0]);
					if (got != want) {
						Err($"FAIL: {t} 行数 {got} != {want}");
						bad++;
						diffs++;
					}
				}
				Out(diffs == 0 ? $"核对 {srcTables.Count} 张表行数一致" : $"有 {diffs} 张表行数不一致");

				// 抽查：第一张表前几行
				var spot = srcTables.Count > 0 ? srcTables[0].Name : "";
				if (spot.Length > 0) {
					var s1 = SqlTool.Run(dcn, SqlTool.TableSql(dstkind, spot, 3), 0);
					Out($"{spot} 前 3 行：" + (s1.Error.Length > 0 ? s1.Error
						: string.Join(" | ", s1.Rows.ConvertAll(row => string.Join(",", row)).ToArray())));
				}
			}
			finally {
				try { SqlTool.UseDb(cn, kind, kind == SqlTool.Mysql ? "mysql" : "master", out _); } catch { }
				try { cn.Dispose(); } catch { }
				if (!ReferenceEquals(dcn, cn)) {
					try { dcn.Dispose(); } catch { }
				}
			}
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			Out($"SQL 脚本留在 {dir}");
		}
		Out(bad == 0 ? "=== OK：导出导入 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testmqtt() {
		Out("=== MQTT --test-mqtt ===");
		return MqttBroker.Test(Out, Err);
	}

	static int testwsdbg() {
		Out("=== WebSocket --test-wsdbg ===");
		return WsServer.Test(Out, Err);
	}

	static int testsql() {
		Out("=== 数据库查询 --test-sql ===");
		var bad = 0;
		// 日期时间显示：时间部分是 0 就只给日期
		var fmt = typeof(SqlTool).GetMethod("text", BindingFlags.NonPublic | BindingFlags.Static);
		var dates = new (object Value, string Want)[] {
			(new DateTime(2024, 1, 2), "2024-01-02"),
			(new DateTime(2024, 1, 2, 3, 4, 5), "2024-01-02 03:04:05"),
			(new DateTimeOffset(2024, 1, 2, 0, 0, 0, TimeSpan.FromHours(8)), "2024-01-02"),
			(new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8)), "2024-01-02 03:04:05+08:00"),
		};
		foreach (var c in dates) {
			var got = fmt?.Invoke(null, new[] { c.Value }) as string;
			if (got != c.Want) {
				Err($"FAIL: datetime {c.Value} => {got}");
				bad++;
			}
		}
		var db = Path.Combine(Path.GetTempPath(), "sk-sql-test-" + Environment.TickCount + ".db");
		System.Data.Common.DbConnection cn = null;
		try {
			cn = SqlTool.Connect(SqlTool.Sqlite, SqlTool.SqliteConn(db), out var err);
			if (cn == null) {
				Err("FAIL: open " + err);
				bad++;
			}
			else {
				var rc = SqlTool.Run(cn, "CREATE TABLE t (id INTEGER PRIMARY KEY, name TEXT NOT NULL, note TEXT)", 0);
				if (rc.Error.Length > 0) {
					Err("FAIL: create " + rc.Error);
					bad++;
				}
				var ri = SqlTool.Run(cn, "INSERT INTO t (name, note) VALUES ('a', NULL), ('b', 'x')", 0);
				if (ri.Error.Length > 0) {
					Err("FAIL: insert " + ri.Error);
					bad++;
				}
				var rs = SqlTool.Run(cn, "SELECT id, name, note FROM t ORDER BY id", 100);
				if (rs.Error.Length > 0 || rs.Columns.Count != 3 || rs.Rows.Count != 2) {
					Err($"FAIL: select {rs.Columns.Count}/{rs.Rows.Count} {rs.Error}");
					bad++;
				}
				else if (rs.Rows[0][1] != "a" || rs.Rows[1][2] != "x" || rs.Rows[0][2] != "NULL") {
					Err("FAIL: select values " + string.Join("|", rs.Rows[0]));
					bad++;
				}
				var rt = SqlTool.Run(cn, "SELECT * FROM t", 1);
				if (rt.Rows.Count != 1 || rt.Note.Length == 0) {
					Err("FAIL: truncate rows=" + rt.Rows.Count);
					bad++;
				}
				var tables = SqlTool.Tables(cn, SqlTool.Sqlite, out var terr);
				if (terr.Length > 0 || !tables.Contains("t")) {
					Err("FAIL: tables " + terr);
					bad++;
				}
				var sc = SqlTool.Schema(cn, SqlTool.Sqlite, "t");
				if (sc.Error.Length > 0 || sc.Rows.Count != 3) {
					Err($"FAIL: schema rows={sc.Rows.Count} {sc.Error}");
					bad++;
				}
				else if (sc.Rows[0][1] != "id" || sc.Rows[0][5] == "" || !sc.Note.Contains("CREATE TABLE")) {
					Err("FAIL: schema content");
					bad++;
				}
				var ts = SqlTool.TableSql(SqlTool.Sqlite, "t", 5);
				if (ts != "SELECT * FROM \"t\" LIMIT 5") {
					Err("FAIL: tablesql " + ts);
					bad++;
				}
				var miss = SqlTool.Connect(SqlTool.Sqlite,
					SqlTool.SqliteConn(Path.Combine(Path.GetTempPath(), "sk-no-such-dir-" + Environment.TickCount, "x.db")),
					out var e2);
				if (miss != null) {
					Err("FAIL: opened missing file");
					bad++;
					miss.Dispose();
				}
				else if (e2.Length == 0) {
					Err("FAIL: missing file without error");
					bad++;
				}
			}
			// 数据库驱动：SQLite 随编译/安装存在，Oracle 按需下载安装
			Out("sqlite driver: " + (DbDriver.Installed(DbKind.Sqlite) ? "OK" : "缺失"));
			var hadOracle = DbDriver.Installed(DbKind.Oracle);
			if (!hadOracle) {
				try {
					FeatureInstaller.InstallAsync(FeatureKind.DbOracle, null, null, CancellationToken.None)
						.GetAwaiter().GetResult();
				}
				catch (Exception ex) {
					Err("FAIL: 安装 Oracle 驱动 " + ex.Message);
					bad++;
				}
			}
			Out("oracle driver: " + (DbDriver.Installed(DbKind.Oracle) ? "OK" : "缺失"));
			if (DbDriver.Installed(DbKind.Oracle)) {
				var o1 = SqlTool.OracleConn("h:1521", "svc", "u", "p");
				if (!o1.Contains("Data Source=h:1521/svc") || !o1.Contains("User Id=u") || !o1.Contains("Password=p")) {
					Err("FAIL: oracle conn " + o1);
					bad++;
				}
				var o2 = SqlTool.OracleConn("h", "", "u", "p");
				if (!o2.Contains("Data Source=h")) {
					Err("FAIL: oracle conn no service " + o2);
					bad++;
				}
				var ot = SqlTool.TableSql(SqlTool.Oracle, "t", 5);
				if (ot != "SELECT * FROM \"t\" WHERE ROWNUM <= 5") {
					Err("FAIL: oracle tablesql " + ot);
					bad++;
				}
				var oc = SqlTool.Connect(SqlTool.Oracle, o1, out var oerr);
				if (oc != null) {
					try { oc.Dispose(); } catch { }
					Out("oracle connect: 意外连上 h:1521");
				}
				else {
					Out("oracle connect 预期失败: " + oerr);
					if (oerr.IndexOf("Could not load file or assembly", StringComparison.OrdinalIgnoreCase) >= 0
						|| oerr.IndexOf("FileNotFound", StringComparison.OrdinalIgnoreCase) >= 0
						|| oerr.IndexOf("TypeLoad", StringComparison.OrdinalIgnoreCase) >= 0
						|| oerr.IndexOf("无法加载文件或程序集", StringComparison.OrdinalIgnoreCase) >= 0) {
						Err("FAIL: Oracle 驱动加载 " + oerr);
						bad++;
					}
				}
			}
			if (!hadOracle && DbDriver.Installed(DbKind.Oracle)) {
				DbDriver.Reset();
				var removed = DbDriver.Uninstall(DbKind.Oracle, null);
				Out("oracle uninstall: " + (removed && !DbDriver.Installed(DbKind.Oracle) ? "OK" : "残留"));
			}
			// MySQL：连接串、表 SQL、引号；驱动按需装一次再卸掉
			var hadMysql = DbDriver.Installed(DbKind.Mysql);
			if (!hadMysql) {
				try {
					FeatureInstaller.InstallAsync(FeatureKind.DbMysql, null, null, CancellationToken.None)
						.GetAwaiter().GetResult();
				}
				catch (Exception ex) {
					Err("FAIL: 安装 MySQL 驱动 " + ex.Message);
					bad++;
				}
			}
			Out("mysql driver: " + (DbDriver.Installed(DbKind.Mysql) ? "OK" : "缺失"));
			// MySqlConnector 不认 Server=h:port，端口要单独给 Port，否则连不上
			var my1 = SqlTool.MysqlConn("h:3306", "u", "p");
			if (!my1.Contains("Server=h") || !my1.Contains("Port=3306")
				|| my1.Contains("Database=") || !my1.Contains("User ID=u")) {
				Err("FAIL: mysql conn " + my1);
				bad++;
			}
			var mt = SqlTool.TableSql(SqlTool.Mysql, "t", 5);
			if (mt != "SELECT * FROM `t` LIMIT 5") {
				Err("FAIL: mysql tablesql " + mt);
				bad++;
			}
			if (DbDriver.Installed(DbKind.Mysql)) {
				var mc = SqlTool.Connect(SqlTool.Mysql, my1, out var merr);
				if (mc != null) {
					try { mc.Dispose(); } catch { }
					Out("mysql connect: 意外连上 h:3306");
				}
				else {
					Out("mysql connect 预期失败: " + merr);
					if (merr.IndexOf("Could not load file or assembly", StringComparison.OrdinalIgnoreCase) >= 0
						|| merr.IndexOf("FileNotFound", StringComparison.OrdinalIgnoreCase) >= 0
						|| merr.IndexOf("TypeLoad", StringComparison.OrdinalIgnoreCase) >= 0
						|| merr.IndexOf("无法加载文件或程序集", StringComparison.OrdinalIgnoreCase) >= 0) {
						Err("FAIL: MySQL 驱动加载 " + merr);
						bad++;
					}
				}
			}
			if (!hadMysql && DbDriver.Installed(DbKind.Mysql)) {
				DbDriver.Reset();
				var removed = DbDriver.Uninstall(DbKind.Mysql, null);
				Out("mysql uninstall: " + (removed && !DbDriver.Installed(DbKind.Mysql) ? "OK" : "残留"));
			}
			// 连接管理：存到临时文件再读回，密码要能还原
			var storefile = Path.Combine(Path.GetTempPath(), "sk-sql-conns-" + Environment.TickCount + ".json");
			var items = new List<DbConnItem> {
				new() { Name = "本地", Kind = SqlTool.Sqlite, File = db },
				new() {
					Name = "远端", Kind = SqlTool.Mysql, Host = "h:3306", User = "u",
					Secret = DbConnStore.Protect("p@ss"),
				},
			};
			DbConnStore.Save(items, storefile);
			var back = DbConnStore.Load(storefile);
			if (back.Count != 2 || back[1].Name != "远端" || back[1].Kind != SqlTool.Mysql
				|| DbConnStore.Unprotect(back[1].Secret) != "p@ss" || back[0].File != db) {
				Err("FAIL: conn store " + back.Count + " " + JSONF.FromObject(back).ToJSONString(-1));
				bad++;
			}
			else Out("conn store: OK");
			try { File.Delete(storefile); } catch { }
			var m1 = SqlTool.MssqlConn("h", "", "");
			if (!m1.Contains("Integrated Security=True") || m1.Contains("Initial Catalog")) {
				Err("FAIL: integrated security " + m1);
				bad++;
			}
			var m2 = SqlTool.MssqlConn("h", "u", "p");
			if (!m2.Contains("User ID=u") || !m2.Contains("Password=p")) {
				Err("FAIL: user password " + m2);
				bad++;
			}
			var ms = SqlTool.TableSql(SqlTool.Mssql, "a]b", 10);
			if (!ms.Contains("[a]]b]") || !ms.Contains("TOP (10)")) {
				Err("FAIL: mssql sql " + ms);
				bad++;
			}
			bad += testexport(cn, db);
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		finally {
			try { cn?.Dispose(); } catch { }
			try { File.Delete(db); } catch { }
		}
		Out(bad == 0 ? "=== OK：数据库查询 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>--sqlconv &lt;源.sql&gt; &lt;目标引擎&gt; [输出.sql] [目标版本]：按文件跑一次方言转换，便于核对真实脚本。</summary>
	static int sqlconvfile(string[] args, int i) {
		if (i + 2 >= args.Length) {
			Err("用法：--sqlconv <源.sql> <sqlite|mysql|mssql|oracle|postgres> [输出.sql] [版本如 16.0]");
			return 2;
		}
		var src = args[i + 1];
		var eng = args[i + 2].ToLowerInvariant();
		var dst = eng switch {
			"mysql" => SqlEngine.Mysql,
			"mssql" => SqlEngine.Mssql,
			"oracle" => SqlEngine.Oracle,
			"postgres" or "pg" => SqlEngine.Postgres,
			_ => SqlEngine.Sqlite,
		};
		var outp = i + 3 < args.Length && !args[i + 3].StartsWith("-", StringComparison.Ordinal) ? args[i + 3] : null;
		Version ver = null;
		if (i + 4 < args.Length && Version.TryParse(args[i + 4], out var v)) ver = v;
		if (!File.Exists(src)) {
			Err("找不到文件 " + src);
			return 1;
		}
		var text = SqlScript.ReadText(src);
		var det = SqlScript.Detect(text);
		Out($"识别：{det.Summary}");
		foreach (var r in det.Reasons) Out("  - " + r);
		var res = SqlScript.Convert(text, new SqlConvertOptions {
			Source = det.Engine, SourceVersion = det.Version,
			Target = dst, TargetVersion = ver ?? SqlEngines.Default(dst),
		});
		if (res.Error.Length > 0) {
			Err("FAIL: " + res.Error);
			return 1;
		}
		Out($"目标：{SqlEngines.Label(dst, ver ?? SqlEngines.Default(dst))}  表 {res.Tables}  行 {res.Rows}  索引 {res.Indexes}  保留 {res.Kept}  函数 {res.Funcs}");
		foreach (var w in res.Warnings) Out("  ! " + w);
		if (res.Skipped.Count > 0) Out("  ? 认不出写法的函数：" + string.Join("、", res.Skipped.ToArray()));
		if (outp != null) {
			SqlScript.WriteText(outp, res.Text);
			Out("已写 " + outp);
		}
		else Out(res.Text);
		return 0;
	}

	/// <summary>方言转换：识别、重新建表、改写字面量，再核对目标脚本里的关键行。</summary>
	static int testsqlconv() {
		Out("=== SQL 方言转换 --test-sqlconv ===");
		var bad = 0;
		const string my = "CREATE TABLE `users` (\n" +
			"  `id` int NOT NULL AUTO_INCREMENT,\n" +
			"  `name` varchar(50) NOT NULL COMMENT 'name',\n" +
			"  `created` datetime DEFAULT CURRENT_TIMESTAMP,\n" +
			"  `note` text,\n" +
			"  PRIMARY KEY (`id`),\n" +
			"  UNIQUE KEY `uk_name` (`name`)\n" +
			") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;\n" +
			"INSERT INTO `users` (`id`, `name`, `note`) VALUES (1, 'a\\'b', NULL),(2, '中文', 'x');\n";
		var det = SqlScript.Detect(my);
		if (det.Engine != SqlEngine.Mysql) {
			Err("FAIL: 识别 MySQL 失败 -> " + det.Engine);
			bad++;
		}
		var toPg = SqlScript.Convert(my, new SqlConvertOptions {
			Source = det.Engine, SourceVersion = det.Version,
			Target = SqlEngine.Postgres, TargetVersion = new Version(16, 0),
		});
		if (toPg.Error.Length > 0) {
			Err("FAIL: 转 PostgreSQL " + toPg.Error);
			bad++;
		}
		else {
			var t = toPg.Text;
			// 普通名字默认裸写，不加引号
			if (t.IndexOf("CREATE TABLE users", StringComparison.Ordinal) < 0) {
				Err("FAIL: PostgreSQL 普通表名应当裸写");
				bad++;
			}
			if (t.IndexOf("integer", StringComparison.Ordinal) < 0 || t.IndexOf("GENERATED BY DEFAULT AS IDENTITY", StringComparison.Ordinal) < 0) {
				Err("FAIL: PostgreSQL 自增列改写");
				bad++;
			}
			// MySQL 反斜杠转义要还原成一个单引号
			if (t.IndexOf("'a''b'", StringComparison.Ordinal) < 0) {
				Err("FAIL: 字符串转义未还原");
				bad++;
			}
			if (t.IndexOf("INSERT INTO users (id, name, note)", StringComparison.Ordinal) < 0) {
				Err("FAIL: INSERT 未改写");
				bad++;
			}
			if (toPg.Tables != 1 || toPg.Rows != 2 || toPg.Indexes != 1) {
				Err($"FAIL: 统计 tables={toPg.Tables} rows={toPg.Rows} idx={toPg.Indexes}");
				bad++;
			}
		}

		const string ms = "SET NOCOUNT ON;\nCREATE TABLE [dbo].[Item] (\n" +
			"  [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,\n" +
			"  [Title] NVARCHAR(80) NULL,\n" +
			"  [Price] DECIMAL(18,2) NULL,\n" +
			"  [Created] DATETIME2(3) NULL,\n" +
			");\n" +
			"INSERT INTO [dbo].[Item] ([Id],[Title],[Price]) VALUES (1,N'商品A',12.50),(2,N'B',NULL);\n";
		var d2 = SqlScript.Detect(ms);
		if (d2.Engine != SqlEngine.Mssql) {
			Err("FAIL: 识别 SQL Server 失败 -> " + d2.Engine);
			bad++;
		}
		var toSQLite = SqlScript.Convert(ms, new SqlConvertOptions {
			Source = d2.Engine, SourceVersion = d2.Version,
			Target = SqlEngine.Sqlite, TargetVersion = new Version(3, 45),
		});
		if (toSQLite.Error.Length > 0) {
			Err("FAIL: 转 SQLite " + toSQLite.Error);
			bad++;
		}
		else {
			var t = toSQLite.Text;
			if (t.IndexOf("AUTOINCREMENT", StringComparison.Ordinal) < 0) {
				Err("FAIL: SQLite 自增");
				bad++;
			}
			// 表名带 schema 前缀要拆掉，否则 SQLite 里建到了不存在的库
			if (t.IndexOf("[dbo]", StringComparison.Ordinal) >= 0 || t.IndexOf("CREATE TABLE Item", StringComparison.Ordinal) < 0) {
				Err("FAIL: schema 前缀未去掉");
				bad++;
			}
			// 源里的 N'' 前缀要去掉，输出统一是普通单引号字面量
			if (t.IndexOf("'商品A'", StringComparison.Ordinal) < 0 || t.IndexOf("N'商品A'", StringComparison.Ordinal) >= 0) {
				Err("FAIL: N'' 前缀未处理");
				bad++;
			}
			if (t.IndexOf("N'B'", StringComparison.Ordinal) >= 0 || t.IndexOf("'B'", StringComparison.Ordinal) < 0) {
				Err("FAIL: 仍输出 N 前缀");
				bad++;
			}
		}

		// 落到真实 SQLite 库再读回来，确认脚本本身能执行
		var db = Path.Combine(Path.GetTempPath(), "sk-sqlconv-" + Environment.TickCount + ".db");
		try {
			using (var cn = SqlTool.Connect(SqlTool.Sqlite, SqlTool.SqliteConn(db), out var err)) {
				if (cn == null) {
					Err("FAIL: 打不开临时库 " + err);
					bad++;
				}
				else {
					var sw = toSQLite.Text;
					// PRAGMA 与多条 INSERT 都是合法的 SQLite 语句，这里只跑建表与数据部分
					var run = SqlTool.Run(cn, sw, 10);
					if (run.Error.Length > 0) {
						Err("FAIL: 执行转换后的脚本 " + run.Error);
						bad++;
					}
					else {
						var cnt = SqlTool.Run(cn, "SELECT COUNT(*) FROM \"Item\"", 1);
						if (cnt.Error.Length > 0 || cnt.Rows.Count == 0 || cnt.Rows[0][0] != "2") {
							Err($"FAIL: 导入行数 {cnt.Error} {(cnt.Rows.Count > 0 ? cnt.Rows[0][0] : "-")}");
							bad++;
						}
					}
				}
			}
		}
		finally {
			try { File.Delete(db); } catch { }
		}

		// Oracle 目标：DATE 字面量要走 TO_DATE，标识符按大写
		var toOra = SqlScript.Convert(ms, new SqlConvertOptions {
			Source = SqlEngine.Mssql, SourceVersion = new Version(13, 0),
			Target = SqlEngine.Oracle, TargetVersion = new Version(19, 0),
		});
		if (toOra.Error.Length == 0) {
			if (toOra.Text.IndexOf("VARCHAR2(80)", StringComparison.Ordinal) < 0) {
				Err("FAIL: Oracle 文本类型");
				bad++;
			}
			if (toOra.Text.IndexOf("NUMBER(18,2)", StringComparison.Ordinal) < 0) {
				Err("FAIL: Oracle 数值类型");
				bad++;
			}
			if (toOra.Text.IndexOf("GENERATED BY DEFAULT AS IDENTITY", StringComparison.Ordinal) < 0) {
				Err("FAIL: Oracle 12c 自增");
				bad++;
			}
		}
		else {
			Err("FAIL: 转 Oracle " + toOra.Error);
			bad++;
		}

		// 目标 SQL Server 时也不写 N 前缀：中文照原样用普通单引号
		var toMs = SqlScript.Convert(my, new SqlConvertOptions {
			Source = SqlEngine.Mysql, SourceVersion = new Version(8, 0),
			Target = SqlEngine.Mssql, TargetVersion = new Version(16, 0),
		});
		if (toMs.Error.Length > 0) {
			Err("FAIL: 转 SQL Server " + toMs.Error);
			bad++;
		}
		else if (toMs.Text.IndexOf("N'", StringComparison.Ordinal) >= 0) {
			Err("FAIL: SQL Server 输出仍带 N 前缀");
			bad++;
		}
		else if (toMs.Text.IndexOf("'中文'", StringComparison.Ordinal) < 0) {
			Err("FAIL: SQL Server 中文未按普通单引号输出");
			bad++;
		}

		// 函数改写：日期时间函数按目标方言换写法
		var fn = SqlScript.Convert(
			"CREATE TABLE `t` (`id` int NOT NULL AUTO_INCREMENT, `at` datetime DEFAULT CURRENT_TIMESTAMP, `u` char(36) DEFAULT (UUID()));\n" +
			"SELECT DATE_FORMAT(NOW(), '%Y-%m-%d') d, DATEDIFF(NOW(), '2024-01-01') a, " +
			"DATEDIFF(HOUR, '2024-01-01', '2024-01-02') b, DATE_ADD(NOW(), INTERVAL 30 DAY) c, " +
			"TIMESTAMPDIFF(MINUTE, '2024-01-01', NOW()) e FROM `t`;\n",
			new SqlConvertOptions {
				Source = SqlEngine.Mysql, SourceVersion = new Version(8, 0),
				Target = SqlEngine.Mssql, TargetVersion = new Version(16, 0),
			});
		// 目标 SQL Server 时 NOW() 落到 GETDATE()，格式串换成样式号；结果里的写法保留源大小写
		string has(string text) => text.Replace("\r\n", " ");
		bool inside(string text, string want) => has(text).IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0;
		if (!inside(fn.Text, "CONVERT(varchar, GETDATE(), 23)")) {
			Err("FAIL: DATE_FORMAT 没换成 CONVERT 样式号");
			bad++;
		}
		if (!inside(fn.Text, "DATEDIFF(day, '2024-01-01', GETDATE())")) {
			Err("FAIL: DATEDIFF 两参数没有按天数换算");
			bad++;
		}
		if (!inside(fn.Text, "DATEDIFF(hour, '2024-01-01', '2024-01-02')")) {
			Err("FAIL: DATEDIFF 三参数的单位丢失");
			bad++;
		}
		if (!inside(fn.Text, "DATEADD(day, 30, GETDATE())")) {
			Err("FAIL: DATE_ADD + INTERVAL 没换成 DATEADD");
			bad++;
		}
		if (!inside(fn.Text, "DATEDIFF(minute, '2024-01-01', GETDATE())")) {
			Err("FAIL: TIMESTAMPDIFF 没有换成 DATEDIFF");
			bad++;
		}
		if (fn.Funcs < 5) {
			Err($"FAIL: 函数改写计数 {fn.Funcs}");
			bad++;
		}
		// 同一个脚本转 PostgreSQL，日期函数方向也要跟着目标方言换
		var fnpg = SqlScript.Convert(
			"SELECT DATEDIFF(DAY, '2024-01-01', '2024-02-01') d, YEAR(CURRENT_TIMESTAMP) y;\n",
			new SqlConvertOptions {
				Source = SqlEngine.Mysql, SourceVersion = new Version(8, 0),
				Target = SqlEngine.Postgres, TargetVersion = new Version(16, 0),
			});
		if (!inside(fnpg.Text, "CAST(('2024-02-01' AS date) - ('2024-01-01' AS date)")) {
			Err("FAIL: PostgreSQL 的 DATEDIFF 方向不对");
			bad++;
		}
		if (!inside(fnpg.Text, "EXTRACT(year FROM CURRENT_TIMESTAMP)")) {
			Err("FAIL: PostgreSQL 的 YEAR 没换成 EXTRACT");
			bad++;
		}

		Out(bad == 0 ? "=== OK：SQL 方言转换 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	/// <summary>同步收集进度，替掉会排队的 Progress&lt;T&gt;。</summary>
	sealed class SyncProgress : IProgress<SqlExportProgress> {
		readonly Action<SqlExportProgress> sink;

		public SyncProgress(Action<SqlExportProgress> sink) => this.sink = sink;

		public void Report(SqlExportProgress value) => sink(value);
	}

	/// <summary>导出：三种方言的脚本、xlsx / csv / html 各写一份再检查内容。</summary>
	static int testexport(System.Data.Common.DbConnection cn, string dbpath) {
		var bad = 0;
		var dir = Path.Combine(Path.GetTempPath(), "sk-sqlexport-" + Environment.TickCount.ToString("x"));
		Directory.CreateDirectory(dir);
		try {
			var t = SqlExport.Tables(cn, SqlTool.Sqlite, out var terr);
			if (terr.Length > 0 || !t.Contains("t")) {
				Err("FAIL: export tables " + terr);
				bad++;
			}
			var schema = new SqlExportTable { Name = "t" };
			SqlExport.ReadSchema(cn, SqlTool.Sqlite, schema);
			if (schema.Columns.Count != 3 || schema.Columns[0].Name != "id" || !schema.Columns[0].PrimaryKey) {
				Err($"FAIL: export schema cols={schema.Columns.Count}");
				bad++;
			}
			// 低版本降级：datetime2/date/time 回退 datetime
			var dtcol = new SqlExportColumn { Name = "d", Kind = SqlTypeKind.DateTime };
			if (SqlExport.typetext(dtcol, SqlDialect.Mssql, new Version(16, 0)) != "datetime2(3)"
				|| SqlExport.typetext(dtcol, SqlDialect.Mssql, new Version(9, 0)) != "datetime") {
				Err("FAIL: mssql 日期类型降级");
				bad++;
			}
			var dcol = new SqlExportColumn { Name = "dt", Kind = SqlTypeKind.Date };
			if (SqlExport.typetext(dcol, SqlDialect.Mssql, new Version(16, 0)) != "date"
				|| SqlExport.typetext(dcol, SqlDialect.Mssql, new Version(9, 0)) != "datetime") {
				Err("FAIL: mssql date 降级");
				bad++;
			}

			foreach (var d in new[] { SqlDialect.Sqlite, SqlDialect.Mysql, SqlDialect.Mssql }) {
				foreach (var ver in new[] { new Version(9, 0), new Version(16, 0) }) {
					var path = Path.Combine(dir, $"t-{d}-{ver.Major}.sql");
					var r = SqlExport.Run(cn, new SqlExportOptions {
						Format = SqlExportFormat.Sql, Scope = SqlExportScope.Database,
						Dialect = d, Version = ver, Kind = SqlTool.Sqlite, Path = path,
					});
					if (r.Error.Length > 0 || r.Rows < 2) {
						Err($"FAIL: export sql {d} {ver} {r.Error} rows={r.Rows}");
						bad++;
						continue;
					}
					var text = File.ReadAllText(path);
					if (!text.Contains("CREATE TABLE") || !text.Contains("INSERT INTO")) {
						Err($"FAIL: export sql body {d} {ver}");
						bad++;
					}
					if (d == SqlDialect.Mssql) {
						var modern = ver.Major >= 10;
						if (!modern && text.Contains("DROP TABLE IF EXISTS")) {
							Err("FAIL: mssql 2005 不该用 DROP TABLE IF EXISTS");
							bad++;
						}
						if (!modern && text.Contains("\r\n,(")) {
							Err("FAIL: mssql 2005 出现了多行 VALUES");
							bad++;
						}
						if (modern && !text.Contains("DROP TABLE IF EXISTS")) {
							Err("FAIL: mssql 2022 应用 DROP TABLE IF EXISTS");
							bad++;
						}
					}
				}
			}

			// 查询结果导出：列类型从结果集推断
			// 自增、默认值、时间列：三种方言的写法与低版本降级
			var cr = SqlTool.Run(cn, "CREATE TABLE r (id INTEGER PRIMARY KEY AUTOINCREMENT, "
				+ "name VARCHAR(50) NOT NULL DEFAULT 'x', created DATETIME DEFAULT CURRENT_TIMESTAMP, ok INTEGER DEFAULT 1)", 0);
			if (cr.Error.Length > 0) {
				Err("FAIL: export rich create " + cr.Error);
				bad++;
			}
			SqlTool.Run(cn, "INSERT INTO r (name) VALUES ('n')", 0);
			string richof(SqlDialect d, Version v) {
				var p = Path.Combine(dir, $"r-{d}-{v.Major}.sql");
				var rr = SqlExport.Run(cn, new SqlExportOptions {
					Format = SqlExportFormat.Sql, Scope = SqlExportScope.Table,
					Dialect = d, Version = v, Kind = SqlTool.Sqlite, Table = "r", Path = p,
				});
				if (rr.Error.Length > 0) {
					Err($"FAIL: export rich {d} {v.Major} {rr.Error}");
					bad++;
					return "";
				}
				return File.ReadAllText(p);
			}
			var rms = richof(SqlDialect.Mssql, new Version(16, 0));
			var rold = richof(SqlDialect.Mssql, new Version(9, 0));
			var rmy = richof(SqlDialect.Mysql, new Version(8, 0));
			var rsl = richof(SqlDialect.Sqlite, new Version(3, 0));
			if (!rms.Contains("IDENTITY(1,1)") || !rms.Contains("datetime2")) {
				Err("FAIL: mssql 自增/时间列");
				bad++;
			}
			if (!rold.Contains("IDENTITY(1,1)") || !rold.Contains("datetime") || rold.Contains("datetime2")) {
				Err("FAIL: mssql 2005 时间列应为 datetime");
				bad++;
			}
			if (!rmy.Contains("AUTO_INCREMENT") || !rmy.Contains("CURRENT_TIMESTAMP") || !rmy.Contains("ENGINE=InnoDB")) {
				Err("FAIL: mysql 自增/默认值");
				bad++;
			}
			if (!rsl.Contains("PRIMARY KEY AUTOINCREMENT")) {
				Err("FAIL: sqlite 自增");
				bad++;
			}
			if (!rms.Contains("DEFAULT GETDATE()") || !rms.Contains("DEFAULT 1")) {
				Err("FAIL: mssql 默认值 " + (rms.Contains("DEFAULT GETDATE()") ? "" : "TIME"));
				bad++;
			}

			var rres = SqlExport.Run(cn, new SqlExportOptions {				Format = SqlExportFormat.Sql, Scope = SqlExportScope.Result, Dialect = SqlDialect.Mssql,
				Version = new Version(16, 0), Kind = SqlTool.Sqlite,
				ResultSql = "SELECT id, name FROM t ORDER BY id", Table = "q",
				Path = Path.Combine(dir, "res.sql"),
			});
			if (rres.Error.Length > 0 || rres.Rows != 2) {
				Err("FAIL: export result " + rres.Error + " rows=" + rres.Rows);
				bad++;
			}

			// xlsx：至少是个能解开的 zip，含工作表
			var xlsx = Path.Combine(dir, "t.xlsx");
			var rx = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Xlsx, Scope = SqlExportScope.Table,
				Kind = SqlTool.Sqlite, Table = "t", Path = xlsx,
			});
			if (rx.Error.Length > 0 || rx.Rows != 2 || !File.Exists(xlsx)) {
				Err("FAIL: export xlsx " + rx.Error + " rows=" + rx.Rows);
				bad++;
			}
			else {
				using var zip = new System.IO.Compression.ZipArchive(File.OpenRead(xlsx));
				if (zip.GetEntry("xl/worksheets/sheet1.xml") == null) {
					Err("FAIL: xlsx 缺工作表");
					bad++;
				}
			}

			var csvp = Path.Combine(dir, "t.csv");
			var rc = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Csv, Scope = SqlExportScope.Table,
				Kind = SqlTool.Sqlite, Table = "t", Path = csvp,
			});
			var csvlines = rc.Error.Length == 0 && File.Exists(csvp)
				? File.ReadAllLines(csvp, Encoding.UTF8) : new string[0];
			if (rc.Error.Length > 0 || csvlines.Length != 3 || !csvlines[0].StartsWith("id,name,note")) {
				Err($"FAIL: export csv {rc.Error} lines={csvlines.Length}");
				bad++;
			}

			// 整库导 csv 到目录，按表分文件
			var outdir = Path.Combine(dir, "all");
			var rm = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Csv, Scope = SqlExportScope.Database,
				Kind = SqlTool.Sqlite, Path = outdir,
			});
			if (rm.Error.Length > 0 || rm.Files < 1 || !File.Exists(Path.Combine(outdir, "t.csv"))) {
				Err($"FAIL: export csv dir {rm.Error} files={rm.Files}");
				bad++;
			}

			var htmlp = Path.Combine(dir, "t.html");
			var rh = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Html, Scope = SqlExportScope.Table,
				Kind = SqlTool.Sqlite, Table = "t", Path = htmlp,
			});
			var html = rh.Error.Length == 0 && File.Exists(htmlp) ? File.ReadAllText(htmlp) : "";
			if (rh.Error.Length > 0 || rh.Rows != 2 || !html.Contains("<table>") || !html.Contains("<th>name</th>")) {
				Err("FAIL: export html " + rh.Error);
				bad++;
			}

			// 进度：多行表导出要收到多次上报，且行数是递增的
			var big = "CREATE TABLE big (id INTEGER PRIMARY KEY, v VARCHAR(64))";
			SqlTool.Run(cn, big, 0);
			var ins = new StringBuilder("INSERT INTO big (id, v) VALUES ");
			for (var i = 1; i <= 600; i++) {
				if (i > 1) ins.Append(',');
				ins.Append($"({i}, 'v{i}')");
			}
			SqlTool.Run(cn, ins.ToString(), 0);
			var seen = new List<SqlExportProgress>();
			var got = new SyncProgress(p => seen.Add(p));
			var rb = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Sql, Scope = SqlExportScope.Table,
				Dialect = SqlDialect.Sqlite, Kind = SqlTool.Sqlite, Table = "big",
				Path = Path.Combine(dir, "big.sql"),
			}, got);
			if (rb.Error.Length > 0 || rb.Rows != 600) {
				Err($"FAIL: export progress rows={rb.Rows} {rb.Error}");
				bad++;
			}
			// 每张表至少报一次阶段、结束时再报一次收尾；节流会把同一时刻的合并掉
			if (seen.Count < 2) {
				Err($"FAIL: export progress 只上报 {seen.Count} 次");
				bad++;
			}
			else {
				var maxrows = seen.Max(p => p.Rows);
				if (maxrows != 600) {
					Err($"FAIL: export progress 最终行数 {maxrows}");
					bad++;
				}
			}

			// 取消：一开始就取消，不该写出任何东西
			var cancelpath = Path.Combine(dir, "cancel.sql");
			var cts = new CancellationTokenSource();
			cts.Cancel();
			var rc2 = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Sql, Scope = SqlExportScope.Table,
				Dialect = SqlDialect.Sqlite, Kind = SqlTool.Sqlite, Table = "big", Path = cancelpath,
			}, null, cts.Token);
			if (!rc2.Cancelled || rc2.Error.Length > 0) {
				Err($"FAIL: export cancel cancelled={rc2.Cancelled} err={rc2.Error}");
				bad++;
			}

			// 标识符与字符串写法：普通名字不加引号、不出现 N'...'、不加方括号
			var qq = Path.Combine(dir, "q.sql");
			var rq = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Sql, Scope = SqlExportScope.Table,
				Dialect = SqlDialect.Mssql, Version = new Version(9, 0),
				Kind = SqlTool.Sqlite, Table = "t", Path = qq,
			});
			if (rq.Error.Length > 0) {
				Err("FAIL: export quoting " + rq.Error);
				bad++;
			}
			else {
				var qt = File.ReadAllText(qq);
				if (qt.Contains("N'")) {
					Err("FAIL: 不该出现 N'...' 字面量");
					bad++;
				}
				if (qt.Contains('[') || qt.Contains(']')) {
					Err("FAIL: 不该用方括号包标识符");
					bad++;
				}
				if (!qt.Contains("CREATE TABLE t (") || !qt.Contains("INSERT INTO t (id, name, note)")) {
					Err("FAIL: 普通标识符应裸写");
					bad++;
				}
				if (!qt.Contains("OBJECT_ID('t', 'U')")) {
					Err("FAIL: OBJECT_ID 参数写法 " + qt);
					bad++;
				}
			}
			// 中文 / 带空格 / 撞关键字的标识符要加引号，否则脚本跑不起来
			SqlTool.Run(cn, "CREATE TABLE \"中文 表\" (\"select\" INTEGER, \"普通\" VARCHAR(10))", 0);
			var qq2 = Path.Combine(dir, "q2.sql");
			var rq2 = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Sql, Scope = SqlExportScope.Table,
				Dialect = SqlDialect.Mssql, Version = new Version(16, 0),
				Kind = SqlTool.Sqlite, Table = "中文 表", Path = qq2,
			});
			if (rq2.Error.Length > 0) {
				Err("FAIL: export quote special " + rq2.Error);
				bad++;
			}
			else {
				var qt2 = File.ReadAllText(qq2);
				if (!qt2.Contains("CREATE TABLE \"中文 表\"") || !qt2.Contains("\"select\"")
					|| !qt2.Contains("\"普通\"")) {
					Err("FAIL: 特殊标识符应加引号 " + qt2);
					bad++;
				}
			}

			// 自增列：SQL Server 显式插入必须包 IDENTITY_INSERT，否则脚本跑不起来
			SqlTool.Run(cn, "CREATE TABLE idt (id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT)", 0);
			SqlTool.Run(cn, "INSERT INTO idt (name) VALUES ('a'), ('b')", 0);
			var idp = Path.Combine(dir, "idt.sql");
			var rid = SqlExport.Run(cn, new SqlExportOptions {
				Format = SqlExportFormat.Sql, Scope = SqlExportScope.Table,
				Dialect = SqlDialect.Mssql, Version = new Version(16, 0),
				Kind = SqlTool.Sqlite, Table = "idt", Path = idp,
			});
			if (rid.Error.Length > 0) {
				Err("FAIL: export identity " + rid.Error);
				bad++;
			}
			else {
				var it = File.ReadAllText(idp);
				if (!it.Contains("SET IDENTITY_INSERT idt ON;") || !it.Contains("SET IDENTITY_INSERT idt OFF;")) {
					Err("FAIL: 自增列应包 IDENTITY_INSERT");
					bad++;
				}
			}

			// 小数精度：decimal(p,s) 同引擎导出要原样保留，不能被统一成 (18,6)
			var col = new SqlExportColumn {
				Name = "amt", Kind = SqlTypeKind.Decimal, SourceType = "decimal", Precision = 18, Scale = 2,
			};
			var dt = SqlExport.typetext(col, SqlDialect.Mssql, new Version(16, 0), true);
			if (dt != "decimal(18,2)") {
				Err("FAIL: decimal 精度应保留，实际 " + dt);
				bad++;
			}
			// 时间精度：MySQL 侧必须带毫秒，否则 SQL Server 的 datetime 会被截到整秒
			var mxcol = new SqlExportColumn { Name = "t", Kind = SqlTypeKind.DateTime };
			var dtn = SqlExport.typetext(mxcol, SqlDialect.Mysql, new Version(8, 0));
			if (dtn != "datetime(3)") {
				Err("FAIL: MySQL datetime 应带毫秒，实际 " + dtn);
				bad++;
			}
			// MySQL 行宽：列多且 varchar 宽时要自动降成 longtext，否则建表报 Row size too large
			var fat = new SqlExportTable { Name = "fat" };
			for (var i = 0; i < 60; i++)
				fat.Columns.Add(new SqlExportColumn { Name = "c" + i, Kind = SqlTypeKind.Text, Size = 1000 });
			var fw = typeof(SqlExport).GetMethod("MysqlRowBudget", BindingFlags.NonPublic | BindingFlags.Static);
			var over = fw?.Invoke(null, new object[] { fat, false }) as HashSet<string>;
			if (over == null || over.Count == 0) {
				Err("FAIL: 超宽表应有列降成 longtext");
				bad++;
			}
			// 主键/索引列不能是无长度上限的 text：SQL Server 索引键最多 900 字节，MySQL 也不能给 longtext 建索引
			var kt = new SqlExportTable { Name = "kt" };
			var kcol = new SqlExportColumn { Name = "k", Kind = SqlTypeKind.Text, PrimaryKey = true };
			kt.Columns.Add(kcol);
			var km = SqlExport.typetext(kcol, SqlDialect.Mssql, new Version(16, 0), false, null, true);
			if (km != "nvarchar(450)") {
				Err("FAIL: 主键文本列应有长度上限，实际 " + km);
				bad++;
			}
			var ky = SqlExport.typetext(kcol, SqlDialect.Mysql, new Version(8, 0), false, null, true);
			if (ky != "varchar(255)") {
				Err("FAIL: MySQL 主键文本列应为 varchar，实际 " + ky);
				bad++;
			}
			// 非键列不受影响，仍是 max/longtext
			if (SqlExport.typetext(kcol, SqlDialect.Mssql, new Version(16, 0)) != "nvarchar(max)") {
				Err("FAIL: 非键文本列应保持 nvarchar(max)");
				bad++;
			}

			if (bad == 0) Out($"export: OK ({dir})");
		}
		catch (Exception ex) {
			Err("FAIL: export " + ex);
			bad++;
		}
		finally {
			try { Directory.Delete(dir, true); } catch { }
		}
		return bad;
	}

	static int testcast() {
		Out("=== 投屏 --test-cast ===");
		var bad = 0;
		try {
			var hello = CastProto.PackJson(new { cmd = "hello", name = "t", w = 1280, h = 720 });
			if (hello == null || hello.Length < 9) {
				Err("FAIL: PackJson");
				bad++;
			}
			using (var ms = new MemoryStream(hello)) {
				if (!CastProto.TryRead(ms, out var type, out var payload) || type != CastProto.T_JSON) {
					Err("FAIL: TryRead json");
					bad++;
				}
				else {
					var o = CastProto.ParseJson(payload);
					if (CastProto.Jstr(o, "cmd") != "hello" || CastProto.Jint(o, "w") != 1280) {
						Err("FAIL: ParseJson hello");
						bad++;
					}
					else Out("pack/unpack hello ok");
				}
			}
			var nal = new byte[] { 0, 0, 0, 1, 0x65 };
			var vp = CastProto.Pack(CastProto.T_VIDEO, nal);
			using (var ms = new MemoryStream(vp)) {
				if (!CastProto.TryRead(ms, out var type, out var payload) || type != CastProto.T_VIDEO
					|| payload == null || payload.Length != nal.Length) {
					Err("FAIL: TryRead video");
					bad++;
				}
				else Out("pack/unpack video ok");
			}
			var q = CastQuality.ByName("均衡 720p");
			q.Fit(1080, 2400, out var ow, out var oh);
			Out($"Fit 1080x2400 → {ow}x{oh}");
			if (ow % 16 != 0 || oh % 16 != 0 || Math.Min(ow, oh) != 720) {
				Err("FAIL: Fit 窄边 720");
				bad++;
			}
			q.Fit(1920, 1080, out ow, out oh);
			Out($"Fit 1920x1080 → {ow}x{oh}");
			if (ow > 1920 || oh > 1080) {
				Err("FAIL: Fit 不放大");
				bad++;
			}
			if (FfmpegLoader.TryInit(out var ferr)) {
				var enc = new CastVideoEncoder(64, 64, CastQuality.Presets[0]);
				try {
					var bgra = new byte[64 * 64 * 4];
					for (int i = 0; i < bgra.Length; i += 4) { bgra[i] = 80; bgra[i + 1] = 40; bgra[i + 2] = 200; bgra[i + 3] = 255; }
					var packed = enc.EncodeBgra(bgra, 64 * 4);
					Out(packed != null && packed.Length > 0
						? $"x264 encode {packed.Length} bytes ok"
						: "x264 encode returned empty (may need more frames)");
				}
				finally { enc.Dispose(); }
			}
			else Out("skip encode: " + (ferr ?? "no ffmpeg64"));
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			bad++;
		}
		Out(bad == 0 ? "=== OK：投屏 ===" : $"=== FAIL bad={bad} ===");
		return bad == 0 ? 0 : 1;
	}

	static int testcastrecv() {
		Out("=== 投屏 --test-cast-recv ===");
		var hello = 0;
		var srv = new CastRecvSrv();
		srv.Log = Out;
		srv.OnHello = (_, _) => Interlocked.Increment(ref hello);
		HttpListener http = null;
		ClientWebSocket cws = null;
		try {
			srv.Start();
			if (!srv.Running) {
				Err("FAIL: 接收未启动");
				return 1;
			}
			Out(srv.BindText);
			var port = 18765;
			http = new HttpListener();
			http.Prefixes.Add($"http://127.0.0.1:{port}/");
			http.Start();
			_ = Task.Run(() => {
				var ctx = http.GetContext();
				if (!ctx.Request.IsWebSocketRequest) {
					Err("FAIL: 非 WebSocket 请求");
					return;
				}
				var wsctx = ctx.AcceptWebSocketAsync(null).GetAwaiter().GetResult();
				srv.AttachStream(new CastWsStream(wsctx.WebSocket), "test");
			});
			cws = new ClientWebSocket();
			var uri = new Uri($"ws://127.0.0.1:{port}{CastProto.WS_PATH}");
			if (!cws.ConnectAsync(uri, CancellationToken.None).Wait(4000)
				|| cws.State != WebSocketState.Open) {
				Err("FAIL: WebSocket 连不上 " + uri);
				return 1;
			}
			var buf = CastProto.PackJson(new { cmd = "hello", name = "t", w = 64, h = 64, via = "wifi" });
			cws.SendAsync(new ArraySegment<byte>(buf), WebSocketMessageType.Binary, true,
				CancellationToken.None).Wait(2000);
			var rbuf = new byte[65536];
			var rec = cws.ReceiveAsync(new ArraySegment<byte>(rbuf), CancellationToken.None);
			if (!rec.Wait(4000)) {
				Err("FAIL: 未收到 hello 应答");
				return 1;
			}
			var got = rec.Result;
			if (got.MessageType != WebSocketMessageType.Binary || got.Count < 9) {
				Err("FAIL: hello 应答无效");
				return 1;
			}
			using (var ms = new MemoryStream(rbuf, 0, got.Count)) {
				if (!CastProto.TryRead(ms, out var type, out var payload) || type != CastProto.T_JSON) {
					Err("FAIL: hello 应答不是 JSON 包");
					return 1;
				}
				if (CastProto.Jstr(CastProto.ParseJson(payload), "cmd") != "hello") {
					Err("FAIL: 应答 cmd 不是 hello");
					return 1;
				}
			}
			Out("hello 往返 ok");
			var t0 = Environment.TickCount;
			while (hello == 0 && unchecked(Environment.TickCount - t0) < 4000)
				Thread.Sleep(50);
			if (hello == 0) {
				Err("FAIL: 本机 /cast hello 未触发开窗路径");
				return 1;
			}
			Out("本机 hello 开窗路径 ok");
			if (testsockcast() != 0) return 1;
			Out("=== OK：投屏接收 ===");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL: " + ex);
			return 1;
		}
		finally {
			try { cws?.Abort(); } catch { }
			try { http?.Abort(); } catch { }
			try { srv.Dispose(); } catch { }
		}
	}

	static int testsockcast() {
		var port = 18766;
		var http = new SockHttpServer();
		try {
			http.Start("+", port, ctx => {
				if (!ctx.TryUpgrade()) {
					ctx.Response.StatusCode = 400;
					return;
				}
				using var st = new CastRawWsStream(ctx.Net, ctx.Prefetch);
				var buf = new byte[64];
				var n = st.Read(buf, 0, buf.Length);
				if (n > 0) st.Write(buf, 0, n);
			});
			using var cws = new ClientWebSocket();
			var uri = new Uri("ws://127.0.0.1:" + port + "/cast");
			if (!cws.ConnectAsync(uri, CancellationToken.None).Wait(4000)
				|| cws.State != WebSocketState.Open) {
				Err("FAIL: 套接字 WebSocket 连不上");
				return 1;
			}
			var ping = Encoding.ASCII.GetBytes("ping");
			cws.SendAsync(new ArraySegment<byte>(ping), WebSocketMessageType.Binary, true,
				CancellationToken.None).Wait(2000);
			var rbuf = new byte[64];
			var rec = cws.ReceiveAsync(new ArraySegment<byte>(rbuf), CancellationToken.None);
			if (!rec.Wait(4000) || rec.Result.Count != 4
				|| Encoding.ASCII.GetString(rbuf, 0, 4) != "ping") {
				Err("FAIL: 套接字 WebSocket 回包");
				return 1;
			}
			Out("套接字 /cast 升级 ok");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL: 套接字 WebSocket " + ex.Message);
			return 1;
		}
		finally {
			try { http.Stop(); } catch { }
		}
	}

	static int testaoa() {
		Out("=== 投屏 --test-aoa ===");
		CastUsbHost.Dump(Out);
		Out("=== OK：USB 枚举 ===");
		return 0;
	}

	static int testdictweb() {
		Out("=== 网页词典 --test-dict-web ===");
		var hits = DictWeb.Hits(null, "hello", "en", 5);
		if (hits == null) {
			Out(DictDb.Error == "missing" ? "dict3.bin not found beside exe" : "dict open fail: " + DictDb.Error);
			return 2;
		}
		if (hits.Count == 0) {
			Out("no hits");
			return 3;
		}
		var e = DictDb.Get(hits[0].Id);
		var node = DictWeb.EntryNode(e);
		var word = "";
		try { word = node.Str("word", ""); }
		catch { word = ""; }
		if (word.Length == 0) {
			Out("entry json empty");
			return 4;
		}
		var plain = DictWindow.ExportPlain(e);
		if (plain.Length == 0) {
			Out("export plain empty");
			return 5;
		}
		using (var ms = new MemoryStream()) {
			var n = DictWeb.Export(ms, "txt", "hello", "en");
			if (n < 1 || ms.Length < 1) {
				Out("export n=" + n);
				return 6;
			}
		}
		Out("ok " + word + " hits=" + hits.Count);
		return 0;
	}

	/// <summary>两个词库对同一批词的全部命中数。不受界面 4000 条限制。默认词都是三字以上、命中很多的片段。</summary>
	static int testdictcount(string[] args, int at) {
		if (at + 2 >= args.Length) {
			Out("用法: --test-dict-count <甲.bin> <乙.bin> [词...]");
			return 2;
		}
		var pathA = args[at + 1];
		var pathB = args[at + 2];
		var qs = new List<string>();
		for (var j = at + 3; j < args.Length; j++) {
			if (args[j].Length > 0 && args[j][0] != '-') qs.Add(args[j]);
		}
		if (qs.Count == 0)
			qs.AddRange(new[] { "ing", "tion", "ter", "ent", "ate", "con", "the", "inter", "ment", "ness" });
		var diff = 0;
		foreach (var q in qs) {
			var a = dictids(pathA, q);
			if (a == null) {
				Out("open fail A: " + DictDb.Error);
				return 2;
			}
			var b = dictids(pathB, q);
			if (b == null) {
				Out("open fail B: " + DictDb.Error);
				return 2;
			}
			var set = new HashSet<long>(a);
			var onlyB = 0;
			foreach (var id in b) {
				if (!set.Remove(id)) onlyB++;
			}
			var onlyA = set.Count;
			var mark = onlyA == 0 && onlyB == 0 ? "相同" : "不同";
			if (onlyA != 0 || onlyB != 0) diff++;
			Out($"q={q} A={a.Count} B={b.Count} {mark} onlyA={onlyA} onlyB={onlyB}");
		}
		DictDb.Close();
		Out(diff == 0 ? "count ok" : "count diff " + diff);
		return diff == 0 ? 0 : 1;
	}

	static int testdictinstall() {
		// 安装里的 await 不能占着界面线程，否则进度回调排不进来，下载也会卡住。
		return Task.Run(testdictinstallwork).GetAwaiter().GetResult();
	}

	/// <summary>按「安装功能」装 emoji 字体，确认落盘到 web/emoji.woff2 与面板字体。</summary>
	static int testemojifont() => Task.Run(() => {
		Out("=== Emoji 字体安装 --test-emoji-font ===");
		var log = new Progress<string>(s => Out(s));
		var lastPct = -1;
		var prog = new Progress<InstallProgress>(p => {
			if (p == null) return;
			var pct = (int)(p.Overall * 100);
			if (pct == lastPct) return;
			lastPct = pct;
			Out("progress " + pct + "% " + (p.Note ?? "") + " " + (p.FileName ?? ""));
		});
		try {
			FeatureInstaller.InstallAsync(FeatureKind.EmojiFont, log, prog, CancellationToken.None)
				.GetAwaiter().GetResult();
		}
		catch (Exception ex) {
			Out("install fail: " + ex.Message);
			return 1;
		}
		var path = Path.Combine(FeatureInstaller.BaseDir, "web", "emoji.woff2");
		if (!File.Exists(path)) {
			Out("missing web/emoji.woff2");
			return 1;
		}
		var n = new FileInfo(path).Length;
		Out("emoji.woff2 " + n);
		if (n < 1024 * 1024) {
			Out("emoji.woff2 too small");
			return 1;
		}
		// 面板字体：精简包按需下到 web，完整包用随包 Assets
		var webTtf = Path.Combine(FeatureInstaller.BaseDir, "web", "emoji.ttf");
		var assetTtf = Path.Combine(FeatureInstaller.BaseDir, "Assets", "emoji.ttf");
		var ttf = File.Exists(webTtf) ? webTtf : (File.Exists(assetTtf) ? assetTtf : "");
		if (ttf.Length == 0 || new FileInfo(ttf).Length < 1024 * 1024) {
			Out("missing emoji.ttf");
			return 1;
		}
		Out("emoji.ttf " + new FileInfo(ttf).Length + " (" + (ttf == webTtf ? "web" : "Assets") + ")");
		Out("font=" + EmojiFont.Source);
		Out("probe=" + FeatureInstaller.Probe(FeatureKind.EmojiFont));
		Out("install ok");
		return 0;
	}).GetAwaiter().GetResult();

	/// <summary>自绘 emoji 冒烟：渲染 cat=e 全部条目成对照图，检查彩色图层和整形是否正常。</summary>
	static int testemojidraw(string outDir, int size) {
		int code = 1;
		Exception threadEx = null;
		var t = new Thread(() => {
			try {
				code = emojidrawwork(outDir, size);
			}
			catch (Exception ex) {
				threadEx = ex;
				code = 1;
			}
		});
		t.SetApartmentState(ApartmentState.STA);
		t.IsBackground = false;
		t.Start();
		t.Join();
		if (threadEx != null) {
			Err(threadEx.ToString());
			return 1;
		}
		return code;
	}

	/// <summary>符号面板冒烟：把面板切到 emoji 分类渲染成 png，看真实列表里的自绘 emoji。</summary>
	static int testsymbolpanel(string png) {
		Out("=== 符号面板 --test-symbol-panel ===");
		Out("font=" + EmojiFont.Source);
		Out($"items={SymbolCatalog.Items.Count} hidden={SymbolCatalog.HiddenCount} cover={GlyphCoverage.Count}");
		Out($"groups={SymbolCatalog.Groups.Count} children={SymbolCatalog.Groups.Sum(g => g.Children.Length)}");
		if (string.IsNullOrEmpty(png)) png = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "symbol-panel.png");
		var w = new SymbolWindow { Width = 620, Height = 490, ShowInTaskbar = false };
		try {
			w.ShowPanel();
			w.SelectGroup("emoji", 0);
			w.UpdateLayout();
			w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
			w.UpdateLayout();
			var wd = (int)Math.Ceiling(w.ActualWidth);
			var ht = (int)Math.Ceiling(w.ActualHeight);
			if (wd < 50 || ht < 50) {
				Err($"panel size {wd}x{ht}");
				return 1;
			}
			var rtb = new RenderTargetBitmap(wd, ht, 96, 96, PixelFormats.Pbgra32);
			rtb.Render(w);
			savepng(rtb, png);
			Out($"panel {wd}x{ht} -> {png}");
			var hoverpng = png.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
				? png.Substring(0, png.Length - 4) + "-hover.png"
				: png + "-hover.png";
			var lst = typeof(SymbolWindow).GetField("lst", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(w) as SymbolGrid;
			var first = SymbolCatalog.Filter("", SymbolCatalog.Emoji).FirstOrDefault();
			var hovev = typeof(SymbolGrid).GetField("HoverChanged", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(lst) as Action<SymEntry, Point>;
			if (hovev != null && first != null) {
				hovev(first, new Point(16, 34));
				w.UpdateLayout();
				w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
				w.UpdateLayout();
				var hr = new RenderTargetBitmap(wd, ht, 96, 96, PixelFormats.Pbgra32);
				hr.Render(w);
				savepng(hr, hoverpng);
				Out($"hover {first.Tip} -> {hoverpng}");
			}
			var emjfonts = HttpOcrServer.emojifonts();
			Out("emoji fonts=" + emjfonts.Length + " " + string.Join(", ", emjfonts));
			var combo = typeof(SymbolWindow).GetField("efont", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(w) as System.Windows.Controls.ComboBox;
			if (emjfonts.Length == 0 || combo == null || combo.Items.Count != emjfonts.Length + 1) {
				Err("emoji font list mismatch");
				return 1;
			}
			var fname = emjfonts[0];
			var fg = new FontGlyphs(fname);
			var zwj = "\U0001F636\u200D\U0001F32B\uFE0F";
			var flag = "\U0001F1E6\U0001F1E8";
			var vs = "\u263A\uFE0F";
			var keycap = "1\uFE0F\u20E3";
			Out($"two-glyph test {fname}: iː={fg.Covers("iː")} zwj={fg.Covers(zwj)} flag={fg.Covers(flag)} vs={fg.Covers(vs)} vs0={fg.Covers("\u263A")} keycap={fg.Covers(keycap)} smile={fg.Covers("\U0001F600")}");
			if (fg.Covers("iː") || fg.Covers(zwj) || fg.Covers(flag) || !fg.Covers(vs) || !fg.Covers(keycap) || !fg.Covers("\U0001F600")) {
				Err("font shaping mismatch");
				return 1;
			}
			var cf = new EmojiFace(fg.FaceGlyph);
			var color_ok = fg.TryGlyph("\U0001F600", out var egid) && cf.GetGid(egid, 18) != null
				&& fg.TryGlyph(keycap, out var kgid) && cf.GetGid(kgid, 18) != null;
			Out($"color {fname}: ready={cf.Ready} smile/keycap={color_ok}");
			if (fname == "Segoe UI Emoji" && (!cf.Ready || !color_ok)) {
				Err("color emoji mismatch");
				return 1;
			}
			var sy = emjfonts.FirstOrDefault(n => n == "Segoe UI Symbol");
			if (sy != null) {
				var sg = new FontGlyphs(sy);
				Out($"two-glyph test {sy}: zwj={sg.Covers(zwj)} flag={sg.Covers(flag)} vs={sg.Covers(vs)} vs0={sg.Covers("\u263A")} keycap={sg.Covers(keycap)} smile={sg.Covers("\U0001F600")}");
				if (sg.Covers(zwj) || sg.Covers(flag) || !sg.Covers(vs) || !sg.Covers(keycap) || !sg.Covers("\U0001F600")) {
					Err("segui symbol shaping mismatch");
					return 1;
				}
				var scf = new EmojiFace(sg.FaceGlyph);
				Out($"color {sy}: ready={scf.Ready}");
				if (scf.Ready) {
					Err("symbol font should be monochrome");
					return 1;
				}
			}
			SymSel fsel = null;
			var fgi = -1;
			var fci = -1;
			var before = 0;
			for (var g = 0; g < SymbolCatalog.Groups.Count && fsel == null; g++) {
				var grp = SymbolCatalog.Groups[g];
				for (var c = 0; c < grp.Children.Length; c++) {
					var cs = grp.Children[c].Sel;
					var n0 = SymbolCatalog.Count(cs);
					var n1 = SymbolCatalog.Count(cs, fg);
					if (n1 > 0 && n1 < n0) {
						fsel = cs;
						fgi = g;
						fci = c;
						before = n0;
						break;
					}
				}
			}
			if (fsel == null) {
				Err("no partially supported category for " + fname);
				return 1;
			}
			var want = SymbolCatalog.Count(fsel, fg);
			w.SelectFont(fname);
			w.SelectGroup(SymbolCatalog.Groups[fgi].Id, fci);
			w.UpdateLayout();
			w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
			w.UpdateLayout();
			var view = typeof(SymbolWindow).GetField("view", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(w) as List<SymEntry>;
			Out($"font={fname} cps={fg.Count} group={SymbolCatalog.Groups[fgi].Id}/{fci} items={view?.Count ?? -1} want={want} before={before}");
			if (fg.Count == 0 || want <= 0 || want >= before || (view?.Count ?? -1) != want) {
				Err("font filter mismatch");
				return 1;
			}
			var fontpng = png.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
				? png.Substring(0, png.Length - 4) + "-font.png"
				: png + "-font.png";
			var fr = new RenderTargetBitmap(wd, ht, 96, 96, PixelFormats.Pbgra32);
			fr.Render(w);
			savepng(fr, fontpng);
			Out($"font panel -> {fontpng}");
			return 0;
		}
		catch (Exception ex) {
			Err("panel: " + ex.Message);
			return 1;
		}
		finally {
			try { w.HidePanel(); w.Close(); } catch { }
		}
	}

	static int emojidrawwork(string outDir, int size) {
		Out("=== emoji 自绘 --test-emoji-draw ===");
		if (!EmojiFont.Ready) {
			Err("没有可用的 emoji 字体（Assets/emoji.ttf 或系统 Segoe UI Emoji）");
			return 1;
		}
		Out("font=" + EmojiFont.Source);
		if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "emoji-test");
		Directory.CreateDirectory(outDir);
		var items = SymbolCatalog.Filter("", SymbolCatalog.Emoji);
		Out($"items={items.Count} size={size}");
		var sw = System.Diagnostics.Stopwatch.StartNew();
		var nogid = new List<string>();
		foreach (var it in items) {
			EmojiFont.Probe(it.Text, out var gid);
			if (gid == 0) nogid.Add(it.Text + " " + it.Zh);
		}
		Out($"shape miss={nogid.Count}");
		Out("probe glyph 6811 " + EmojiFont.ProbeGlyph(6811));
		foreach (var s in nogid.Take(20)) Out("  miss " + s);

		// 全量对照图：每格 size px
		var cols = 24;
		var rows = (items.Count + cols - 1) / cols;
		var dv = new DrawingVisual();
		var fail = 0;
		using (var dc = dv.RenderOpen()) {
			dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, cols * size, rows * size));
			for (var i = 0; i < items.Count; i++) {
				var img = EmojiFont.Get(items[i].Text, size - 8);
				if (img == null) {
					fail++;
					if (fail <= 10) Out("  fail " + items[i].Text + " " + items[i].Zh);
					continue;
				}
				var x = i % cols * size + 4;
				var y = i / cols * size + 4;
				dc.DrawImage(img, new Rect(x, y, size - 8, size - 8));
			}
		}
		var full = new RenderTargetBitmap(cols * size, rows * size, 96, 96, PixelFormats.Pbgra32);
		full.Render(dv);
		var sheet = Path.Combine(outDir, "sheet.png");
		savepng(full, sheet);
		Out($"draw fail={fail} elapsed={sw.ElapsedMilliseconds}ms");
		Out("unsupported paint formats: " + string.Join(",", EmojiFont.Unsupported.OrderBy(x => x)));

		// 大图：看渐变/细节
		var samples = new[] { "\U0001F600", "\U0001F680", "\U0001F34E", "\U0001F469\u200D\U0001F469\u200D\U0001F467", "\U0001F3F3\uFE0F\u200D\U0001F308", "\U0001F44D\U0001F3FD" };
		var big = 160;
		var dv2 = new DrawingVisual();
		using (var dc = dv2.RenderOpen()) {
			dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, big * samples.Length, big));
			for (var i = 0; i < samples.Length; i++) {
				EmojiFont.Probe(samples[i], out var gid);
				var img = EmojiFont.Get(samples[i], big - 10);
				Out($"sample gid={gid} img={(img == null ? "null" : "ok")} {samples[i]}");
				if (img != null) dc.DrawImage(img, new Rect(i * big + 5, 5, big - 10, big - 10));
			}
		}
		var rtb2 = new RenderTargetBitmap(big * samples.Length, big, 96, 96, PixelFormats.Pbgra32);
		rtb2.Render(dv2);
		savepng(rtb2, Path.Combine(outDir, "samples.png"));
		Out("-> " + outDir);
		Out("=== OK ===");
		return fail == 0 ? 0 : 1;
	}

	static void savepng(BitmapSource bmp, string path) {
		var enc = new PngBitmapEncoder();
		enc.Frames.Add(BitmapFrame.Create(bmp));
		using var fs = File.Create(path);
		enc.Save(fs);
	}

	static int testdictinstallwork() {
		Out("=== 词典安装 --test-dict-install ===");
		var log = new Progress<string>(s => Out(s));
		var lastPct = -1;
		var prog = new Progress<InstallProgress>(p => {
			if (p == null) return;
			var pct = (int)(p.Overall * 100);
			if (pct == lastPct) return;
			lastPct = pct;
			Out("progress " + pct + "% " + (p.Note ?? "") + " " + (p.FileName ?? ""));
		});
		try {
			FeatureInstaller.InstallAsync(FeatureKind.DictDb, log, prog, CancellationToken.None)
				.GetAwaiter().GetResult();
		}
		catch (Exception ex) {
			Out("install fail: " + ex.Message);
			return 1;
		}
		var path = Path.Combine(FeatureInstaller.BaseDir, "dict3.bin");
		if (!File.Exists(path)) {
			Out("missing dict3.bin");
			return 1;
		}
		var n = new FileInfo(path).Length;
		Out("dict3.bin " + n);
		if (n < 100L * 1024 * 1024) {
			Out("dict3.bin too small");
			return 1;
		}
		if (!DictDb.Init(path)) {
			Out("dict open fail: " + DictDb.Error);
			return 1;
		}
		var hits = DictDb.Search("hello", "", 5);
		Out("q=hello n=" + hits.Count);
		DictDb.Close();
		if (hits.Count == 0) {
			Out("hello 没有命中");
			return 1;
		}
		Out("install ok");
		return 0;
	}

	/// <summary>打印一张变形表的全部分组、标签和结果，核对覆盖面用。</summary>
	static int testdictconj(string word, string kind, string read = null) {
		if (string.IsNullOrWhiteSpace(word)) word = "食べる";
		// 强调形要查词典取假名读法（高い→たかい），先把库打开；打不开也不影响其它行。
		DictDb.Init(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dict3.bin"));
		var k = string.IsNullOrWhiteSpace(kind)
			? JpConj.Guess(word)
			: new JpConjKind { Kind = kind };
		if (k == null || string.IsNullOrEmpty(k.Kind)) {
			Out("cannot guess kind: " + word);
			return 2;
		}
		var r = JpConj.Build(word, k.Kind, k.Flag, k.Sub, "zh", read);
		if (r == null || !r.Ok) {
			Out("build fail: " + (r?.Err ?? ""));
			return 1;
		}
		Out($"=== {word} ({r.Name}) rows={r.Rows.Count} ===");
		string last = null;
		foreach (var row in r.Rows) {
			if (row.G != last) {
				last = row.G;
				Out("[" + (string.IsNullOrEmpty(row.G) ? "基础" : row.G) + "]");
			}
			Out("  " + row.L + " = " + row.V);
		}
		return 0;
	}

	static int testconjparse(string word, string lang, string ui = "zh") {
		if (string.IsNullOrWhiteSpace(word)) word = "먹으세요";
		DictDb.Init(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dict3.bin"));
		var r = ConjParse.Parse(lang, word, ui);
		if (!r.Ok) {
			Out($"[conj-parse] {r.Q} lang={r.Lang} err={r.Err}");
			return 1;
		}
		Out($"[conj-parse] {r.Q} lang={r.Lang} alts={r.Alts.Count} dict={r.MsDict}ms calc={r.MsCalc}ms");
		foreach (var a in r.Alts) {
			Out($"  {a.Lemma}　{a.Mean}  kind={a.Kind} irr={a.Irr} v={a.Verified} tags={string.Join("/", a.Tags)}");
			foreach (var l in a.Layers) Out($"    {l.Gram}\t{l.Cum}\t{l.Rule}\t{l.Con}");
		}
		return 0;
	}

	static List<long> dictids(string path, string q) {		DictDb.Close();
		if (!DictDb.Init(path)) return null;
		return DictDb.SearchIds(q, "");
	}

	static int testdictbench(string q, int limit, string dict) {
		if (limit < 1) limit = 1;
		if (limit > DictDb.SEARCH_MAX) limit = DictDb.SEARCH_MAX;
		var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dict3.bin");
		if (!DictDb.Init(path)) {
			Out("dict open fail: " + DictDb.Error);
			return 2;
		}
		// 列表先要命中、再按行取标题，所以分开计时；第二轮看缓存热起来的样子。
		for (var round = 0; round < 2; round++) {
			var t0 = Stopwatch.GetTimestamp();
			var brief = DictDb.SearchBrief(q, dict ?? "", limit);
			var t1 = Stopwatch.GetTimestamp();
			var hits = DictDb.Search(q, dict ?? "", limit);
			var t2 = Stopwatch.GetTimestamp();
			var ms1 = (t1 - t0) * 1000.0 / Stopwatch.Frequency;
			var ms2 = (t2 - t1) * 1000.0 / Stopwatch.Frequency;
			Out($"bench q={q} limit={limit} round={round} brief={brief.Count} {ms1:0.0}ms meta={hits.Count} {ms2:0.0}ms");
		}
		return 0;
	}

	static int testdict(string one) {
		if (!DictRomanize.SelfTest()) {
			Out("dict romanize selftest fail");
			return 7;
		}
		var forms = DictDb.JaForms("其奴", "そいつ, そやつ, すやつ'out-dated or obsolete kana usage'", false);
		if (forms != "其奴, そいつ, そやつ") {
			Out("ja forms " + forms);
			return 6;
		}
		var path = Environment.GetEnvironmentVariable("SCREENKIT_DICT_DB");
		if (string.IsNullOrWhiteSpace(path))
			path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dict3.bin");
		if (!DictDb.Init(path)) {
			if (DictDb.Error == "missing")
				Out("dict3.bin not found beside exe");
			else
				Out("dict open fail: " + DictDb.Error);
			return 2;
		}
		long len;
		using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			len = fs.Length;
		var ticks = File.GetLastWriteTimeUtc(path).Ticks;
		string[] qs = string.IsNullOrWhiteSpace(one) ? new[] { "学生", "hello" } : new[] { one };
		foreach (var q in qs) {
			var hits = DictDb.Search(q, "", 12);
			if (q == "saseko") {
				var koOk = false;
				foreach (var h in hits) {
					if (h.Dict != "ko") continue;
					var w = h.Headword.Length > 0 ? h.Headword : h.Matched;
					if (w.StartsWith("사세고", StringComparison.Ordinal)) koOk = true;
					else if (w.StartsWith("사세", StringComparison.Ordinal) && !w.StartsWith("사세고", StringComparison.Ordinal)) {
						Out("saseko loose ko hit: " + w);
						return 8;
					}
				}
				if (!koOk) {
					Out("saseko missing ko 사세고*");
					return 9;
				}
			}
			Out("q=" + q + " n=" + hits.Count);
			var shown = 0;
			foreach (var h in hits) {
				var label = h.Dict == "ja" ? DictDb.JaForms(h.Headword, h.Kanji, h.Uk) : h.Headword;
				var key = h.Matched.Length > 0 && h.Matched != h.Headword ? " <" + h.Matched + ">" : "";
				Out("  " + h.Dict + " " + label + key + " | " + h.Preview);
				if (++shown >= 5) break;
			}
			if (hits.Count == 0) {
				Out("no hits");
				return 3;
			}
			var top = hits[0];
			var entry = DictDb.Get(top.Id);
			if (entry == null) {
				Out("get miss id=" + top.Id);
				return 4;
			}
			Out("  detail " + entry.Word + " zh=" + (entry.ZhSpeak().Length > 0 ? "yes" : "no"));
		}
		var phraseEntry = kophrases();
		if (phraseEntry == null) {
			Out("ko phrase miss");
			return 7;
		}
		var page = new DictWindow();
		typeof(DictWindow).GetMethod("filldetail", BindingFlags.Instance | BindingFlags.NonPublic)
			.Invoke(page, new object[] { phraseEntry });
		var phrases = 0;
		var spoken = 0;
		var zhSpoken = 0;
		var examples = 0;
		var exSpoken = 0;
		var lab = Loc.T("dict.lab.phrase") + " ";
		var zh = Loc.T("dict.lab.zh") + " ";
		foreach (var b in page.edetail.Document.Blocks) {
			if (b is not System.Windows.Documents.Paragraph p) continue;
			var text = new System.Windows.Documents.TextRange(p.ContentStart, p.ContentEnd).Text ?? "";
			var spk = hasspeak(p);
			if (text.StartsWith(lab, StringComparison.Ordinal)) {
				phrases++;
				if (spk) spoken++;
			}
			else if (text.StartsWith("· ", StringComparison.Ordinal)) {
				examples++;
				if (spk) exSpoken++;
			}
			else if (text.StartsWith(zh, StringComparison.Ordinal) && spk)
				zhSpoken++;
		}
		Out($"ko {phraseEntry.Word} phrases={phrases} speak={spoken} examples={examples} exSpeak={exSpoken} zhSpeak={zhSpoken}");
		if (phrases == 0 || spoken != phrases || zhSpoken != 0 || (examples > 0 && exSpoken != examples)) {
			Out("phrase speak mismatch");
			return 7;
		}
		DictEntry run = null;
		foreach (var h in DictDb.Search("run", "en", 8)) {
			if (h.Dict == "en" && h.Headword == "run") { run = DictDb.Get(h.Id); break; }
		}
		if (run == null) {
			Out("run miss");
			return 8;
		}
		var idioms = 0;
		var subs = 0;
		var sents = 0;
		var maxsent = 0;
		var come = false;
		foreach (var s in run.Senses) {
			if (s.Idiom.Length > 0) idioms++;
			if (s.Idiom == "come running") come = true;
			if (s.Sub) subs++;
			sents += s.Sentences.Count;
			if (s.Sentences.Count > maxsent) maxsent = s.Sentences.Count;
		}
		Out($"run senses={run.Senses.Count} idioms={idioms} subs={subs} sents={sents} maxsent={maxsent}");
		if (!come || idioms < 60 || run.Senses.Count < 170 || subs < 100 || sents < 100 || maxsent < 7) {
			Out("run truncated");
			return 8;
		}
		long len2;
		using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			len2 = fs.Length;
		if (len2 != len || File.GetLastWriteTimeUtc(path).Ticks != ticks) {
			Out("dict3.bin changed");
			return 5;
		}
		Out("dict ok readonly bytes=" + len);
		return 0;

		static DictEntry kophrases() {
			var hits = DictDb.Search("one", "ko", 80);
			foreach (var h in hits) {
				var e = DictDb.Get(h.Id);
				if (e == null) continue;
				foreach (var s in e.Senses) {
					if (s.Phrases.Count > 0) return e;
				}
			}
			return null;
		}

		static bool hasspeak(System.Windows.Documents.Paragraph p) {
			foreach (var inline in p.Inlines) {
				if (inline is not System.Windows.Documents.Hyperlink link) continue;
				var t = new System.Windows.Documents.TextRange(link.ContentStart, link.ContentEnd).Text ?? "";
				if (t.IndexOf('\uE767') >= 0) return true;
			}
			return false;
		}
	}

	static int testdicthost() {
		Out("=== 词典新窗口 --test-dict-host ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		DictHostWindow win = null;
		try {
			win = new DictHostWindow("hello", () => new OcrOptions(), _ => { });
			win.Show();
		}
		catch (Exception ex) {
			Out("show " + ex);
			return 1;
		}
		var n = waithits(win, 8000);
		var title = win.Title ?? "";
		Out($"title={title} hits={n}");
		if (n <= 0 || title.IndexOf("hello", StringComparison.OrdinalIgnoreCase) < 0) {
			try { win.Close(); } catch { }
			Err("FAIL: 新词典窗口没有查出 hello");
			return 1;
		}
		var laid = false;
		var t0 = Environment.TickCount;
		while (Environment.TickCount - t0 < 8000) {
			pump();
			if (win.host.edetail.Document != null && win.host.edetail.Document.Blocks.Count > 0) {
				laid = true;
				break;
			}
		}
		if (!laid) {
			try { win.Close(); } catch { }
			Err("FAIL: 词典详情没有排版");
			return 3;
		}
		var startp = win.host.edetail.Document.ContentStart;
		var endp = startp;
		for (var i = 0; i < 240; i++) {
			var npos = endp.GetNextInsertionPosition(System.Windows.Documents.LogicalDirection.Forward);
			if (npos == null) break;
			endp = npos;
		}
		win.host.edetail.Selection.Select(startp, endp);
		typeof(DictWindow).GetMethod("openselpop", BindingFlags.Instance | BindingFlags.NonPublic)
			.Invoke(win.host, null);
		for (var i = 0; i < 6; i++) pump();
		var popOpen = win.host.SelShown;
		var overlap = win.host.PopOverlapsSel();
		var sel = win.host.SelScreenPx();
		var pop = win.host.PopupScreenPx();
		var dx = Math.Abs(pop.Left - sel.Left);
		var below = pop.Top - sel.Bottom;
		var above = sel.Top - pop.Bottom;
		var nearY = (below >= -2 && below <= 80) || (above >= -2 && above <= 80);
		Out($"selpop open={popOpen} overlap={overlap} sel={sel} pop={pop} dx={dx:0} below={below:0}");
		if (!popOpen || overlap || dx > 24 || !nearY) {
			try { win.Close(); } catch { }
			Err("FAIL: 划词浮窗挡住选中文字或离得太远");
			return 4;
		}
		win.host.CloseSel();
		var dev = System.Windows.Input.Mouse.PrimaryDevice;
		if (dev == null) {
			try { win.Close(); } catch { }
			Err("FAIL: 没有鼠标设备，无法模拟双击选词");
			return 6;
		}
		var dbl = new System.Windows.Input.MouseButtonEventArgs(dev, Environment.TickCount, System.Windows.Input.MouseButton.Left) {
			RoutedEvent = System.Windows.Controls.Control.MouseDoubleClickEvent,
		};
		win.host.edetail.RaiseEvent(dbl);
		for (var i = 0; i < 6; i++) pump();
		var dblOpen = win.host.SelShown;
		Out($"dblclick open={dblOpen}");
		if (!dblOpen) {
			try { win.Close(); } catch { }
			Err("FAIL: 双击选词没有弹出划词浮窗");
			return 6;
		}
		var probe = new Window {
			Width = 240,
			Height = 140,
			Title = "dict-pop-off",
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
		};
		probe.Show();
		probe.Activate();
		for (var i = 0; i < 8; i++) pump();
		var hidden = !win.host.SelShown;
		Out($"away active={win.IsActive} hidden={hidden}");
		try { probe.Close(); } catch { }
		if (!hidden) {
			try { win.Close(); } catch { }
			Err("FAIL: 窗口失活后划词浮窗还在");
			return 5;
		}
		var box = win.host.esearch.Text ?? "";
		DictHostWindow other = null;
		try {
			typeof(DictWindow).GetMethod("openhit", BindingFlags.Instance | BindingFlags.NonPublic)
				.Invoke(win.host, new object[] { new DictSelRow { Word = "world", Id = 0 } });
			other = otherdict(win);
		}
		catch (Exception ex) {
			Out("openhit " + ex.Message);
		}
		var n2 = other == null ? 0 : waithits(other, 8000);
		var title2 = other == null ? "" : (other.Title ?? "");
		var stayed = (win.host.esearch.Text ?? "") == box && box.IndexOf("hello", StringComparison.OrdinalIgnoreCase) >= 0;
		Out($"sel=world title2={title2} hits2={n2} stayed={stayed}");
		try { if (other != null) other.Close(); } catch { }
		try { win.Close(); } catch { }
		if (other == null || n2 <= 0 || !stayed || title2.IndexOf("world", StringComparison.OrdinalIgnoreCase) < 0) {
			Err("FAIL: 划词词条没有在新窗口查询");
			return 2;
		}
		Out("=== OK：选词搜索与划词词条都打开词典窗口 ===");
		return 0;

		static void pump() {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}

		static int waithits(DictHostWindow d, int ms) {
			var start = Environment.TickCount;
			var hits = 0;
			while (Environment.TickCount - start < ms) {
				pump();
				hits = d.HitCount;
				if (hits > 0) break;
			}
			return hits;
		}

		static DictHostWindow otherdict(params DictHostWindow[] skip) {
			foreach (Window w in Application.Current.Windows) {
				if (w is not DictHostWindow d) continue;
				var known = false;
				if (skip != null) {
					foreach (var s in skip) {
						if (ReferenceEquals(s, d)) known = true;
					}
				}
				if (!known) return d;
			}
			return null;
		}
	}

	static int testdictscroll(string word) {
		if (string.IsNullOrWhiteSpace(word)) word = "一";
		Out($"=== 换词典语言 --test-dict-scroll {word} ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		DictHostWindow win = null;
		try {
			win = new DictHostWindow(word, () => new OcrOptions(), _ => { });
			win.Show();
		}
		catch (Exception ex) {
			Out("show " + ex);
			return 1;
		}
		var bad = 0;
		try {
			var n = waithits(win, 8000);
			Out("hits=" + n + " status=" + win.host.Status);
			if (n <= 0) {
				Err("FAIL: 没有查出结果");
				return 1;
			}
			var pick = Math.Min(300, win.host.lhits.Items.Count - 1);
			var own = (win.host.lhits.Items[pick] as DictRow)?.Dict ?? "zh";
			win.host.lhits.SelectedIndex = pick;
			win.host.lhits.UpdateLayout();
			var sv = svin(win.host.lhits);
			if (sv == null) {
				Err("FAIL: 找不到单词列表的滚动条");
				return 1;
			}
			sv.ScrollToVerticalOffset(pick);
			win.host.lhits.ScrollIntoView(win.host.lhits.Items[pick]);
			for (var i = 0; i < 8; i++) pump();
			var lazy = (win.host.lhits.Items[pick] as DictRow)?.Meta == true;
			Out("lazy=" + lazy);
			if (!lazy) bad = 7;
			var off1 = offsetof(win.host.lhits);
			var id1 = (win.host.lhits.SelectedItem as DictRow)?.Id ?? 0;
			Out($"all pick={pick} own={own} off={off1:0} id={id1} ext={sv.ExtentHeight:0} view={sv.ViewportHeight:0} scrollable={sv.ScrollableHeight:0}");
			if (off1 <= 0) {
				Err("FAIL: 列表没有滚到选中的词条");
				return 2;
			}
			// 切到词条自己的词典：同一条词条还在，应仍选中它
			filt(win.host, own).IsChecked = true;
			waitsearch(win, 8000);
			var off2 = offsetof(win.host.lhits);
			var id2 = (win.host.lhits.SelectedItem as DictRow)?.Id ?? 0;
			var sc2 = svin(win.host.lhits)?.ScrollableHeight ?? 0;
			Out($"{own} off={off2:0} id={id2} idx={indexof(win.host.lhits, id2)} rows={win.host.lhits.Items.Count} scrollable={sc2:0}");
			if (id2 != id1) bad = 3;
			else if (off2 <= 0) bad = 4;
			// 切到没有这条词条的词典：列表回到顶部
			var other = own == "ko" ? "zh" : "ko";
			filt(win.host, other).IsChecked = true;
			waitsearch(win, 8000);
			var off3 = offsetof(win.host.lhits);
			var sc3 = svin(win.host.lhits)?.ScrollableHeight ?? 0;
			Out($"{other} off={off3:0} rows={win.host.lhits.Items.Count} scrollable={sc3:0} idx={indexof(win.host.lhits, id1)}");
			if (bad == 0 && off3 > 0) bad = 5;
			// 划词浮窗：英语切全部
			win.host.ShowOutside(word, new Rect(300, 300, 40, 16));
			var outwin = typeof(DictWindow)
				.GetField("outwin", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(win.host) as SelBarWindow;
			if (outwin == null) {
				Err("FAIL: 划词浮窗没有打开");
				return 6;
			}
			waitfloat(outwin, 8000);
			outwin.bselfen.IsChecked = true;
			waitfloat(outwin, 8000);
			var fsv = svin(outwin.lsel);
			if (fsv == null) {
				Err("FAIL: 浮窗列表没有滚动条");
				return 6;
			}
			fsv.ScrollToVerticalOffset(120);
			for (var i = 0; i < 8; i++) pump();
			var foff1 = fsv.VerticalOffset;
			var frow1 = firstsel(outwin.lsel);
			var fids1 = idsel(outwin.lsel);
			outwin.bselfall.IsChecked = true;
			waitfloat(outwin, 8000);
			var foff2 = svin(outwin.lsel)?.VerticalOffset ?? 0;
			var fids2 = idsel(outwin.lsel);
			var fdiff = 0;
			for (var i = 0; i < Math.Max(fids1.Count, fids2.Count); i++) {
				if (i >= fids1.Count || i >= fids2.Count || fids1[i] != fids2[i]) fdiff++;
			}
			Out($"selbar en rows={outwin.lsel.Items.Count} off={foff1:0}->{foff2:0} first={frow1}->{firstsel(outwin.lsel)} diff={fdiff} n1={fids1.Count} n2={fids2.Count}");
			if (bad == 0 && foff1 > 0 && foff2 != 0) bad = 6;
		}
		finally {
			try { win.Close(); } catch { }
		}
		if (bad != 0) {
			Err($"FAIL: 换词典语言后单词列表跳回顶部（{bad}）");
			return bad;
		}
		Out("=== OK：换语言后原词条仍选中；词条不在新词典就回顶部 ===");
		return 0;

		static void pump() {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}

		static int waithits(DictHostWindow d, int ms) {
			var start = Environment.TickCount;
			var hits = 0;
			while (Environment.TickCount - start < ms) {
				pump();
				hits = d.HitCount;
				if (hits > 0) break;
				System.Threading.Thread.Sleep(5);
			}
			return hits;
		}

		// 这次搜索查完的标记：状态先变成「正在查询」，再变回结果条数
		static void waitsearch(DictHostWindow d, int ms) {
			var searching = Loc.T("dict.searching");
			var start = Environment.TickCount;
			var saw = false;
			while (Environment.TickCount - start < ms) {
				pump();
				var s = d.host.Status ?? "";
				if (!saw) saw = s == searching;
				else if (s.Length > 0 && s != searching) {
					for (var i = 0; i < 8; i++) pump();
					return;
				}
				System.Threading.Thread.Sleep(5);
			}
		}

		// 浮窗这次搜索查完的标记：等「搜索中…」先出现再消失
		static void waitfloat(SelBarWindow w, int ms) {
			var start = Environment.TickCount;
			var saw = false;
			while (Environment.TickCount - start < ms) {
				pump();
				if (w.lbselwait.Visibility == System.Windows.Visibility.Visible) saw = true;
				else if (saw || Environment.TickCount - start > 300) {
					for (var i = 0; i < 8; i++) pump();
					return;
				}
				System.Threading.Thread.Sleep(5);
			}
		}

		static List<long> idsel(System.Windows.Controls.ListBox box) {
			var list = new List<long>();
			foreach (var it in box.Items) {
				var id = it is DictRow r ? r.Id : (it as DictSelRow)?.Id ?? 0;
				list.Add(id);
			}
			return list;
		}

		static long firstsel(System.Windows.Controls.ListBox box) {
			if (box.Items.Count == 0) return 0;
			if (box.Items[0] is DictRow r) return r.Id;
			return (box.Items[0] as DictSelRow)?.Id ?? 0;
		}

		static System.Windows.Controls.Primitives.ToggleButton filt(DictWindow w, string dict) {
			if (dict == "zh") return w.bfiltzh;
			if (dict == "ja") return w.bfiltja;
			if (dict == "ko") return w.bfiltko;
			return w.bfilten;
		}

		static double offsetof(System.Windows.Controls.ListBox box) {
			var sv = svin(box);
			return sv == null ? 0 : sv.VerticalOffset;
		}

		static int indexof(System.Windows.Controls.ListBox box, long id) {
			for (var i = 0; i < box.Items.Count; i++)
				if ((box.Items[i] as DictRow)?.Id == id) return i;
			return -1;
		}

		static System.Windows.Controls.ScrollViewer svin(DependencyObject d) {
			if (d == null) return null;
			for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++) {
				var c = System.Windows.Media.VisualTreeHelper.GetChild(d, i);
				if (c is System.Windows.Controls.ScrollViewer sv) return sv;
				var inner = svin(c);
				if (inner != null) return inner;
			}
			return null;
		}
	}

	/// <summary>变形表是只读 RichTextBox：整表能选中、能复制，内容还是按栏排的表格。</summary>
	static int testdictselect(string word) {
		if (string.IsNullOrWhiteSpace(word)) word = "食べる";
		Out($"=== 变形表文字可选中 --test-dict-select {word} ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		DictHostWindow win = null;
		try {
			win = new DictHostWindow(word, () => new OcrOptions(), _ => { });
			win.Show();
			var start = Environment.TickCount;
			while (Environment.TickCount - start < 8000 && win.host.lhits.Items.Count == 0) {
				pump();
				System.Threading.Thread.Sleep(5);
			}
			if (win.host.lhits.Items.Count == 0) {
				Err("FAIL: 没有查出结果");
				return 1;
			}
			win.host.lhits.SelectedIndex = 0;
			var tabs = win.host.dtabc;
			start = Environment.TickCount;
			while (Environment.TickCount - start < 8000 && tabs.Items.Count < 2) {
				pump();
				System.Threading.Thread.Sleep(5);
			}
			Out("tabs=" + tabs.Items.Count);
			if (tabs.Items.Count < 2) {
				Err("FAIL: 这个词没有变形标签页");
				return 2;
			}
			tabs.SelectedIndex = 1;
			RichTextBox box = null;
			start = Environment.TickCount;
			while (Environment.TickCount - start < 8000) {
				pump();
				box = conjbox(win.host, 0);
				if (box != null && doclen(box) > 20) break;
				System.Threading.Thread.Sleep(5);
			}
			if (box == null) {
				Err("FAIL: 找不到变形表");
				return 3;
			}
			var rows = conjrows(box);
			Out($"readonly={box.IsReadOnly} chars={doclen(box)} rows={rows}");
			if (!box.IsReadOnly || doclen(box) < 20 || rows < 1) {
				Err("FAIL: 变形表不是只读全文或没有表格");
				return 4;
			}
			box.SelectAll();
			var sel = box.Selection.Text ?? "";
			Out("selected=" + sel.Length);
			if (sel.Length < 20) {
				Err("FAIL: 整表选不中");
				return 5;
			}
			var clip = "";
			try {
				ApplicationCommands.Copy.Execute(null, box);
				clip = Clipboard.GetText() ?? "";
			}
			catch (Exception ex) { Out("clip " + ex.Message); }
			Out($"clip={clip.Length} icon={clip.IndexOf('\uE767') >= 0}");
			if (clip.Length > 0 && (clip.IndexOf('\uE767') >= 0 || clip.IndexOf(word, StringComparison.Ordinal) < 0)) {
				Err("FAIL: 复制出来的文字带朗读图标或缺内容");
				return 6;
			}
			var from = box.Document.ContentStart;
			var to = from.GetPositionAtOffset(20, System.Windows.Documents.LogicalDirection.Forward) ?? box.Document.ContentEnd;
			box.Selection.Select(from, to);
			var part = (box.Selection.Text ?? "").Replace("\r", "").Replace("\n", " / ");
			Out("part=" + part);
			if (part.Trim().Length == 0) {
				Err("FAIL: 选中一段读不到文字");
				return 7;
			}
			Out("=== OK：变形表文字可以选中复制 ===");
			return 0;
		}
		catch (Exception ex) {
			Err("FAIL " + ex.Message);
			return 8;
		}
		finally {
			try { win?.Close(); } catch { }
		}

		static void pump() {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}

		static RichTextBox conjbox(DictWindow w, int i) {
			var f = typeof(DictWindow).GetField("conjpanes", BindingFlags.Instance | BindingFlags.NonPublic);
			if (f?.GetValue(w) is not System.Collections.IList list || list.Count <= i) return null;
			return list[i]?.GetType().GetField("Box")?.GetValue(list[i]) as RichTextBox;
		}

		static int doclen(RichTextBox box) =>
			(new System.Windows.Documents.TextRange(box.Document.ContentStart, box.Document.ContentEnd)).Text?.Length ?? 0;

		static int conjrows(RichTextBox box) {
			var n = 0;
			foreach (var b in box.Document.Blocks)
				if (b is System.Windows.Documents.Table t)
					foreach (var rg in t.RowGroups) n += rg.Rows.Count;
			return n;
		}
	}

	/// <summary>勾「仅释义」后详情不再显示例句；子义项合并成一行；义项块多行时之间空一行。</summary>
	static int testdictsenseonly(string[] args, int at) {
		var word = at + 1 < args.Length && args[at + 1].Length > 0 && args[at + 1][0] != '-' ? args[at + 1] : "hello";
		var dict = at + 2 < args.Length && args[at + 2].Length > 0 && args[at + 2][0] != '-' ? args[at + 2] : "en";
		var wantgap = at + 3 < args.Length && int.TryParse(args[at + 3], out var g) ? g : -1;
		Out($"=== 仅释义 --test-dict-senseonly {word} {dict} ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		DictHostWindow win = null;
		try {
			win = new DictHostWindow(word, () => new OcrOptions(), _ => { });
			win.Show();
			filt(win.host, dict).IsChecked = true;
			var start = Environment.TickCount;
			while (Environment.TickCount - start < 8000 && win.host.lhits.Items.Count == 0) {
				pump();
				System.Threading.Thread.Sleep(5);
			}
			if (win.host.lhits.Items.Count == 0) {
				Err("FAIL: 没有查出结果");
				return 1;
			}
			win.host.lhits.SelectedIndex = 0;
			var before = "";
			start = Environment.TickCount;
			while (Environment.TickCount - start < 8000) {
				pump();
				before = detailtext(win.host);
				if (before.Length > 0) break;
				System.Threading.Thread.Sleep(5);
			}
			var label = Loc.T("dict.lab.example");
			var zhl = Loc.T("dict.lab.zh") + " ";
			var enl = Loc.T("dict.lab.en") + " ";
			var hasExample = before.IndexOf(label, StringComparison.Ordinal) >= 0;
			var multi = before.IndexOf(zhl, StringComparison.Ordinal) >= 0
				|| before.IndexOf(enl, StringComparison.Ordinal) >= 0;
			Out($"before={before.Length} example={hasExample} multi={multi}");
			win.host.cbsenseonly.IsChecked = true;
			for (var i = 0; i < 10; i++) pump();
			var after = detailtext(win.host);
			Out($"after={after.Length} label={after.Contains(label)}");
			Out("after head=" + oneclean(after.Substring(0, Math.Min(200, after.Length))));
			if (hasExample && after.IndexOf(label, StringComparison.Ordinal) >= 0) {
				Err("FAIL: 勾选后例句标签还在");
				return 4;
			}
			if (after.Length >= before.Length) {
				Err("FAIL: 勾选后详情没有变短");
				return 5;
			}
			// 词组的中文翻译本来就有「中」标签，只看「英」标签是否还在，判断义项是否还在出多种语言。
			if (multi && after.IndexOf(enl, StringComparison.Ordinal) >= 0) {
				Err("FAIL: 勾选后还在显示多个语言的释义标签");
				return 6;
			}
			// 词条有子义项时才要求用「; 」合并，没有子义项的词条自然没有分号。
			var subs = 0;
			if (win.host.lhits.Items.Count > 0 && win.host.lhits.Items[0] is DictRow row0) {
				if (DictDb.Get(row0.Id) is DictEntry entry0) {
					var hasmain = false;
					foreach (var sn in entry0.Senses) {
						if (!sn.Sub) { hasmain = true; continue; }
						if (hasmain) subs++;
					}
				}
			}
			var semi = after.IndexOf("; ", StringComparison.Ordinal) >= 0;
			Out($"subs={subs} semi={semi}");
			if (subs > 0 && !semi) {
				Err("FAIL: 同一义项下的子义项没有合并成一行");
				return 7;
			}
			var gap = after.IndexOf("\r\n\r\n2. ", StringComparison.Ordinal) >= 0
				|| after.IndexOf("\r\n\r\n▶ ", StringComparison.Ordinal) >= 0;
			var posgap = after.IndexOf("\r\n\r\n▶ ", StringComparison.Ordinal) >= 0;
			Out($"gap={gap} posgap={posgap}");
			if (wantgap == 1 && !gap) {
				Err("FAIL: 义项或不同词性之间没有空行");
				return 8;
			}
			if (wantgap == 0 && gap) {
				Err("FAIL: 单行义项之间不该有空行");
				return 9;
			}
			Out("=== OK：仅释义只显示一种语言的释义，例句不显示，空行符合预期 ===");
			return 0;
		}
		finally {
			try { win?.Close(); } catch { }
		}

		static System.Windows.Controls.Primitives.ToggleButton filt(DictWindow w, string dict) {
			if (dict == "zh") return w.bfiltzh;
			if (dict == "ja") return w.bfiltja;
			if (dict == "ko") return w.bfiltko;
			return w.bfilten;
		}

		static string oneclean(string s) =>
			s.Replace("\r", " ").Replace("\n", " ").Replace("\u00a0", " ");

		static void pump() {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}

		static string detailtext(DictWindow d) {
			var doc = d.edetail.Document;
			if (doc == null) return "";
			return new System.Windows.Documents.TextRange(doc.ContentStart, doc.ContentEnd).Text ?? "";
		}
	}

	static int testdicttr() {
		Out("=== 划词翻译立即开始 --test-dict-tr ===");
		if (Application.Current != null)
			Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		TranslatePopupWindow win = null;
		try {
			win = new TranslatePopupWindow(() => new OcrOptions(), null);
			win.ShowText("hello");
		}
		catch (Exception ex) {
			Out("show " + ex);
			return 1;
		}
		var hint = Loc.T("tr.popup.hint");
		var start = Environment.TickCount;
		var status = "";
		while (Environment.TickCount - start < 2500) {
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
			status = win.lbstatus.Text ?? "";
			if (status.Length > 0 && status != hint) break;
		}
		var src = win.esrc.Text ?? "";
		Out("src=[" + src + "] status=[" + status + "]");
		try { win.ForceClose(); } catch { }
		if (src != "hello") return 2;
		if (status.Length == 0 || status == hint) return 3;
		return 0;
	}

	static int testdictword() {
		string[][] rows = {
			new[] { "字", "字" },
			new[] { "中国", "中国" },
			new[] { "中华人民", "中华人民" },
			new[] { "中华人民共", "" },
			new[] { "a", "a" },
			new[] { "hello", "hello" },
			new[] { "don't", "don't" },
			new[] { "well-known", "well-known" },
			new[] { new string('b', 20), new string('b', 20) },
			new[] { new string('b', 21), "" },
			new[] { " hello ", "hello" },
			new[] { "「中国」", "中国" },
			new[] { "hello.", "hello" },
			new[] { "你好。", "你好" },
			new[] { "hello world", "" },
			new[] { "你好，世界", "" },
			new[] { "你好hello", "" },
			new[] { "123", "" },
			new[] { "こんにちは", "こんにちは" },
			new[] { "食べる", "食べる" },
			new[] { "안녕하세요", "안녕하세요" },
			new[] { new string('あ', 12), new string('あ', 12) },
			new[] { new string('あ', 13), "" },
			new[] { new string('한', 8), new string('한', 8) },
			new[] { new string('한', 9), "" },
			new[] { "", "" },
			new[] { "Ｈｅｌｌｏ", "Hello" },
		};
		var bad = 0;
		foreach (var row in rows) {
			var got = DictClip.Word(row[0]);
			if (got == row[1]) continue;
			Out("fail in=[" + row[0] + "] got=[" + got + "] want=[" + row[1] + "]");
			bad++;
		}
		string[][] heads = {
			new[] { "당번, 당番", "ko", "당번" },
			new[] { "食べる，たべる", "ja", "食べる" },
			new[] { "하나", "ko", "하나" },
			new[] { ",앞", "ko", ",앞" },
			new[] { "hello, world", "en", "hello, world" },
			new[] { "一，二", "zh", "一，二" },
		};
		foreach (var row in heads) {
			var got = DictWindow.SpeakHead(row[0], row[1]);
			if (got == row[2]) continue;
			Out("fail head in=[" + row[0] + "] got=[" + got + "] want=[" + row[2] + "]");
			bad++;
		}
		string[][] kana = {
			new[] { "破瓜", "はか", "", "はか" },
			new[] { "食べる", "喰べる, たべる", "", "たべる" },
			new[] { "テレビ", "", "", "テレビ" },
			new[] { "其奴", "そいつ, そやつ, すやつ'out-dated or obsolete kana usage'", "", "そいつ" },
			new[] { "々", "のま, ノマ", "", "のま" },
			new[] { "日本", "にほん, にっぽん", "", "にほん" },
			new[] { "こんにちは", "今日は", "", "こんにちは" },
		};
		foreach (var row in kana) {
			var got = DictDb.JaSpeak(row[0], row[1], row[2]);
			if (got == row[3]) continue;
			Out("fail ja in=[" + row[0] + "] got=[" + got + "] want=[" + row[3] + "]");
			bad++;
		}
		string[][] langs = {
			new[] { "女孩十六岁，青春期", "ja", "zh" },
			new[] { "to eat", "ja", "en" },
			new[] { "age 16 (of a girl), pubescence", "ja", "en" },
			new[] { "はか", "ja", "ja" },
			new[] { "食べる", "ja", "ja" },
			new[] { "破瓜", "ja", "zh" },
			new[] { "안녕하세요", "en", "ko" },
			new[] { "", "ja", "ja" },
			new[] { "123", "ko", "ko" },
			new[] { "はか", "zh", "zh" },
			new[] { "食べる", "ko", "zh" },
			new[] { "テレビ", "en", "en" },
			new[] { "hello はか", "zh", "en" },
		};
		foreach (var row in langs) {
			var got = DictWindow.TextLang(row[0], row[1]);
			if (got == row[2]) continue;
			Out("fail lang in=[" + row[0] + "] got=[" + got + "] want=[" + row[2] + "]");
			bad++;
		}
		if (bad != 0) return 1;
		Out("dict word ok n=" + rows.Length);
		return 0;
	}

	static int testselcopy() {
		System.Windows.Forms.Form form = null;
		System.Windows.Forms.TextBox box = null;
		var ready = new ManualResetEvent(false);
		Exception fail = null;
		var t = new Thread(() => {
			try {
				form = new System.Windows.Forms.Form {
					Text = "dictsel",
					Width = 320,
					Height = 80,
					StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen,
				};
				box = new System.Windows.Forms.TextBox { Dock = System.Windows.Forms.DockStyle.Fill, Text = "hello" };
				form.Controls.Add(box);
				form.Shown += (_, _) => {
					try {
						var fg = GetForegroundWindow();
						var cur = GetCurrentThreadId();
						var fgThread = GetWindowThreadProcessId(fg, out _);
						var attached = fgThread != 0 && fgThread != cur && AttachThreadInput(cur, fgThread, true);
						form.Activate();
						SetForegroundWindow(form.Handle);
						box.Focus();
						box.Select(0, 5);
						if (attached) AttachThreadInput(cur, fgThread, false);
					}
					catch (Exception ex) { fail = ex; }
					ready.Set();
				};
				System.Windows.Forms.Application.Run(form);
			}
			catch (Exception ex) { fail = ex; ready.Set(); }
		});
		t.SetApartmentState(ApartmentState.STA);
		t.Start();
		if (!ready.WaitOne(4000) || fail != null || form == null || box == null) {
			try { form?.BeginInvoke(new Action(() => form.Close())); } catch { }
			Out(fail != null ? fail.Message : "sel timeout");
			return 1;
		}
		var got = TextInjector.CopySelection();
		form.Invoke(new Action(() => box.Select(0, 0)));
		var none = TextInjector.CopySelection();
		try { form.Invoke(new Action(() => form.Close())); } catch { }
		t.Join(2000);
		Out("got=[" + got + "] none=[" + none + "]");
		if (got != "hello") return 2;
		if (none.Length != 0) return 3;
		return 0;
	}

	static int runtoast(string[] args, int at) {
		string text = null;
		var ms = 1900;
		for (var j = at + 1; j < args.Length; j++) {
			var a = args[j] ?? "";
			if (a is "--ms" or "--duration") {
				if (j + 1 >= args.Length || !int.TryParse(args[++j], out ms)) {
					Err("缺少显示毫秒数");
					return 2;
				}
				continue;
			}
			if (a.StartsWith("-")) {
				Err("未知参数 " + a);
				return 2;
			}
			text = text == null ? a : text + " " + a;
		}
		if (string.IsNullOrWhiteSpace(text)) {
			Err("用法: ScreenKit --toast <文字> [--ms 1900]");
			return 2;
		}
		if (ms < 800) ms = 800;
		if (ms > 8000) ms = 8000;
		var disp = System.Windows.Application.Current?.Dispatcher;
		if (disp == null) {
			Err("无法显示 Toast");
			return 1;
		}
		disp.Invoke(() => UiToast.Show(null, text, ms));
		var frame = new DispatcherFrame();
		var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms + 150) };
		timer.Tick += (_, _) => {
			timer.Stop();
			frame.Continue = false;
		};
		timer.Start();
		Dispatcher.PushFrame(frame);
		Out("toast " + ms + "ms");
		return 0;
	}

	static int runzhconv(string[] args, int at) {
		string text = null;
		var trad = true;
		for (var j = at + 1; j < args.Length; j++) {
			var a = args[j] ?? "";
			if (a is "--trad" or "--traditional") { trad = true; continue; }
			if (a is "--simp" or "--simplified") { trad = false; continue; }
			if (a.StartsWith("-")) {
				Err("未知参数 " + a);
				return 2;
			}
			text = text == null ? a : text + " " + a;
		}
		if (string.IsNullOrEmpty(text)) {
			Err("用法: ScreenKit --zhconv <文字> [--trad|--simp]");
			return 2;
		}
		try {
			Out(trad ? ZhConvert.ToTraditional(text) : ZhConvert.ToSimplified(text));
			return 0;
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
	}

	static int runpinyin(string[] args, int at) {
		string text = null;
		var initials = false;
		for (var j = at + 1; j < args.Length; j++) {
			var a = args[j] ?? "";
			if (a is "--init" or "--initial" or "--first") { initials = true; continue; }
			if (a is "--py" or "--pinyin") { initials = false; continue; }
			if (a.StartsWith("-")) {
				Err("未知参数 " + a);
				return 2;
			}
			text = text == null ? a : text + " " + a;
		}
		if (string.IsNullOrEmpty(text)) {
			Err("用法: ScreenKit --pinyin <文字> [--init]");
			return 2;
		}
		if (!PinyinConvert.Installed) {
			Err("NPinyin 未安装。帮助 → 安装功能 → 工具集");
			return 1;
		}
		try {
			Out(PinyinConvert.Convert(text, initials));
			return 0;
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
	}

	static int runcalendar(string[] args, int at) {
		string dateText = null;
		string cal = null;
		for (var j = at + 1; j < args.Length; j++) {
			var a = args[j] ?? "";
			if (a is "--cal" or "--calendar-id") {
				if (j + 1 >= args.Length) {
					Err("缺少历法名");
					return 2;
				}
				cal = args[++j];
				continue;
			}
			if (a.StartsWith("-")) {
				Err("未知参数 " + a);
				return 2;
			}
			dateText = a;
		}
		if (!WinCal.TryDate(dateText, out var date)) {
			Err("日期应为 yyyy-MM-dd");
			return 2;
		}
		var id = WinCal.FindId(cal);
		if (id == null) {
			Err("未知历法");
			return 2;
		}
		try {
			var info = WinCal.Query(date, id, "zh-CN");
			Out("cal=" + WinCal.Alias(id));
			Out("gregorian=" + info.Gregorian);
			if (!string.IsNullOrEmpty(info.Ganzhi)) Out("ganzhi=" + info.Ganzhi);
			Out("year=" + (string.IsNullOrEmpty(info.Year) ? info.YearNum.ToString() : info.Year));
			Out("month=" + info.Month);
			Out("day=" + info.Day);
			Out("week=" + info.Week);
			Out("leap=" + (info.LeapMonth ? "true" : "false"));
			return 0;
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
	}

	static int runjpyomi(string[] args, int at) {
		string text = null;
		var mono = false;
		for (var j = at + 1; j < args.Length; j++) {
			var a = args[j] ?? "";
			if (a is "--mono") { mono = true; continue; }
			if (a.StartsWith("-")) {
				Err("未知参数 " + a);
				return 2;
			}
			text = text == null ? a : text + " " + a;
		}
		if (string.IsNullOrWhiteSpace(text)) {
			Err("用法: ScreenKit --jpyomi <日文> [--mono]");
			return 2;
		}
		try {
			var res = JpYomi.Convert(text, mono);
			Out(res.Ruby ?? "");
			Out(res.Yomi ?? "");
			return 0;
		}
		catch (Exception ex) {
			Err(ex.Message);
			return 1;
		}
	}

	static void printhelp() {
		Out("""
ScreenKit CLI — Umi-OCR / Rapid PP-OCR + onnxgpu64（exe: ScreenKit.exe）

用法:
  ScreenKit --toast <文字> [--ms 1900]
  ScreenKit --zhconv <文字> [--trad|--simp]
  ScreenKit --pinyin <文字> [--init]
  ScreenKit --calendar [yyyy-MM-dd] [--cal lunar]
  ScreenKit --jpyomi <日文> [--mono]
  ScreenKit --image <路径> [选项]
  ScreenKit --charart <图片>
  ScreenKit --test-charart
  ScreenKit --snap [--out <目录>]
  ScreenKit --record-snap [--region L,T,W,H] [--wait-ms 800] [--out <目录>]
  ScreenKit --test-capture-during-record [--region L,T,W,H] [--out <目录>]
  ScreenKit --test-overlay-during-record [--region L,T,W,H]
  ScreenKit --test-overlay-layout
  ScreenKit --test-overlay-span-adj
  ScreenKit --test-ocr-overlay-fit
  ScreenKit --test-record-avsync [--seconds 10] [--region L,T,W,H] [--out <目录>]
  ScreenKit --test-gif-record [--seconds 2] [--region L,T,W,H] [--out <目录>]
  ScreenKit --test-record-codec [av1|x264|x265|mf] [--seconds 2] [--repeat 2] [--region L,T,W,H] [--out <目录>]
  ScreenKit --test-record-cursor [--out <目录>]
  ScreenKit --test-clipboard-path
  ScreenKit --test-img-convert
  ScreenKit --test-vid-convert
  ScreenKit --test-vid-gif
  ScreenKit --test-screenshot-dir
  ScreenKit --test-qr-make
  ScreenKit --test-rename
  ScreenKit --test-hash
  ScreenKit --test-codestat
  ScreenKit --test-texttool
  ScreenKit --test-fx
  ScreenKit --test-pwgen
  ScreenKit --test-fake
  ScreenKit --test-pinyin
  ScreenKit --test-7za
  ScreenKit --test-htmlui
  ScreenKit --test-nettool
  ScreenKit --test-usb
  ScreenKit --test-sysinfo
  ScreenKit --test-systool
  ScreenKit --test-fileprobe
  ScreenKit --test-perfmon
  ScreenKit --test-httpdbg
  ScreenKit --test-update-notes
  ScreenKit --test-update-url <地址>
  ScreenKit --test-zhconv
  ScreenKit --test-wincal
  ScreenKit --test-jpyomi
  ScreenKit --test-wintop
  ScreenKit --test-autokey
  ScreenKit --test-fastcopy
  ScreenKit --test-glyphmod
  ScreenKit --test-mdread
  ScreenKit --test-portuse
  ScreenKit --test-midisynth
  ScreenKit --test-voicerec
  ScreenKit --test-vmeter
  ScreenKit --test-cam
  ScreenKit --test-scicalc
  ScreenKit --test-note
  ScreenKit --fc-register
  ScreenKit --fc-unregister
  ScreenKit --test-win-tts
  ScreenKit --test-mem
  ScreenKit --test-mem-win
  ScreenKit --test-mem-load [base|ocr|winocr|tr|asr|asrstream|tts|dict|face] [cpu|cuda|dml]
  ScreenKit --test-dict-search
  ScreenKit --test-dict-count <甲.bin> <乙.bin> [词...]
  ScreenKit --test-dict-conj [词] [词性]
  ScreenKit --conj-json [ja|ko|en] [out.json] [kind:词 ...]
  ScreenKit --test-dict-install
  ScreenKit --test-dict-sel
  ScreenKit --test-dict-word
  ScreenKit --test-dict-tts
  ScreenKit --test-dict-web
  ScreenKit --test-cast
  ScreenKit --test-cast-recv
  ScreenKit --test-llm-continue
  ScreenKit --test-llm-chat
  ScreenKit --test-llm-agent
  ScreenKit --test-llm-log
  ScreenKit --test-http-tts
  ScreenKit --test-http-chat
  ScreenKit --test-chat
  ScreenKit --test-rtsp
  ScreenKit --test-rtspsrv
  ScreenKit --test-face-overlay
  ScreenKit --test-tts-sherpa <模型名> [--tts-text "文本"]
  ScreenKit --test-edge-tts [发音人] [--tts-text "文本"]
  ScreenKit --list-edge-tts
  ScreenKit --list-models
  ScreenKit --list-tts
  ScreenKit --list-sapi
  ScreenKit --list-asr
  ScreenKit --list-face
  ScreenKit --list-install
  ScreenKit --list-tts-install
  ScreenKit --asr <音频> [--asr-model 名] [--asr-lang auto|zh|en|ja|ko|yue] [--asr-device auto|gpu|cpu|igpu] [--asr-no-itn]
  ScreenKit --probe-tts-gender [-d auto|gpu|cpu] [--only-model 名] [--no-write-config]
  ScreenKit --probe-cuda
  ScreenKit --list-translate
  ScreenKit --translate "文本" [--tr-dir auto|zh-en|en-zh] [--tr-native zh] [--tr-learn en] [-d auto|gpu|cpu|igpu]
  ScreenKit --translate-file <utf8文本文件> [--tr-dir auto|zh-en|en-zh] [--tr-native zh] [--tr-learn en] [-d auto|gpu|cpu|igpu]
  ScreenKit --apply-update <压缩包> --target <安装目录> [--wait-pid PID] [--restart]
  ScreenKit --list-sapi           本进程 SAPI +（x64 时）x86host Web 发音人
  x86host.exe                  独立 32 位 SAPI Web（空闲 60s；主程序按需拉起）
  ScreenKit --help

参数:
  -i, --image     待识别图片路径
  -d, --device    auto(默认) | gpu | cpu | igpu
  -p, --pack      模型包 Id（winocr / umi / rapid-ch，默认 winocr）
  -v, --variant   语言/变体标题（configs.txt 中的名称）
  -m, --models    直接指定模型目录（覆盖 --pack）
      --no-cls    跳过方向分类
      --tray      启动后不显示主窗口，直接收进托盘（同 --hidden）
      --hidden    启动后隐藏主窗口，只在托盘运行，热键照常可用
      --det-limit  检测边长上限（默认 1024）
      --det-pad    检测前 padding（默认 50）
      --det-thresh 二值化阈值（默认 0.3）
      --box-thresh 框置信阈值（默认 0.5）
      --snap       截各显示器全屏到 log/snap/（诊断多屏/DPI）
      --record-snap  开录→CaptureStill→存盘（诊断抓图）
      --test-capture-during-record  开录中走 CaptureOverlay 同款多屏冻结
      --test-overlay-during-record  开录+HUD 挂起后弹出截图遮罩（自动 ESC）
      --test-overlay-layout  弹出截屏遮罩并记录各屏 HWND/DPI（自动关闭）
      --test-overlay-span-adj  跨屏选区进入标注，检查副屏手柄（自动关闭）
      --test-ocr-overlay-fit  叠字短行不拉满、长行占满、行高与字宽成比例
      --test-record-avsync  有声0.1s/静音0.1s循环→录N秒→分析音画同步
      --test-gif-record  录制低帧率无声 GIF 数秒并校验文件头
      --test-record-codec  用 ScreenRecorder 短录并探测视频 codec（av1|x264|x265|mf，默认 av1；mjpeg 读入后按 mf）
      --test-record-cursor  画点击高亮圈并叠加当前光标，写出 PNG
      --test-clipboard-path  先放位图再复制为路径；含 4K 延迟图后改路径计时
      --test-sendfile  sendfile 路径沙箱与列出/上传/删除；网页登录与公开下载
      --test-lang      读取 lang/*.toml，语言列表按中、英、日、韩、西、法、葡、俄、德、其它排序
      --test-apk-qr  生成本机 APK 下载二维码并回读；HTTP GET /apk
      --test-img-convert  写测试 png，转 jpg（旋转90 + 框 100×100、较短边 40）、替换源文件、回收站
      --test-vid-convert  视频较短边取偶数、输出路径和编码参数；有 ffmpeg64 时转一段 320×240
      --test-vid-gif      视频转 GIF 的调色板档、起止时间和较短边
      --test-screenshot-dir  截图目录：空为 D:/s/（无 D 盘则 screenshots/），文件名 dd_##，显示用 /
      --test-qr-make  生成 UTF-8/GBK 二维码（图下原文）与 Code128
      --test-rename  Everything 风格 %1 / ### 批量改名
      --test-hash  计算并比对 SHA-256
      --test-codestat  按语言统计行数，含 .gitignore 和手写忽略
      --test-texttool  Base64 / URL / GBK 十六进制往返
      --test-fx  货币换算：查询失败回退默认并缓存 10 分钟，成功也缓存 10 分钟
      --test-pwgen  生成密码（长度、每类字符、排除易混）；单词译音 / 变体 JSON 解析
      --test-fake  安装 Bogus 后生成各类测试数据；原来没有则测完删掉
      --pinyin    中文转拼音（需已安装 NPinyin）。--init 输出首字母
      --test-pinyin  安装 NPinyin 后把「中国人民银行」转成拼音和首字母，测 pinyin.user.toml 盖住系统词表，并测本机 /api/pinyin；原来没有则测完删掉
      --test-hangul  两套式组字：한글、가나、退格拆音节
      --test-ime     输入法词库：词前缀和汉字注释
      --test-vim-caret  前台 gVim 时探测光标格子（诊断候选条/划词位置）
      --test-ime-caret  前台窗口的系统插入符或 UIA 光标（诊断 Chromium 候选条位置）
      --test-7za  用 7za.dll 解压内置小 7z（含中文文件名）
      --test-htmlui  检查工具页 HTML工具的模板和卡片
      --test-nettool  localhost 解析、ping 127.0.0.1、IP 城市 JSON、MAC 厂家、USB ID、系统定位权限
      --test-usb  只读列出当前 USB 设备，并检查前几项有实例和参数
      --test-sysinfo  只读检查系统信息及各类设备扫描
      --test-usbdesc  经集线器只读读取设备/配置/字符串描述符与管道，并打印一台设备
      --test-tls  目标地址解析 8 项，并对本机自签名证书做一次完整握手
--test-wsdbg  WebSocket：Accept 计算、帧编解码（5/300/70000 B），本机起服务端后握手、文本、二进制、ping/pong、推送、回显与关闭
      --test-systool  只读检查进程、环境变量、已安装程序、服务、商店应用和 txt 关联，并查一个被本进程占用的临时文件
      --test-fileprobe  用临时文件检查魔数、UTF-8、GBK，以及 exe/dll 的节、导入导出和签名
      --test-perfmon  采样 CPU、内存、网络和磁盘速率，并检查小窗开关能保存
      --test-httpdbg  参数拼进地址、地址与参数互转、请求头解析与 Content-Type 覆盖、默认 UA、分组导出导入往返、表单编码、JSON 检查、XML 与自定义 MIME、保存往返，并向本机临时端口发 GET 和 POST
      --test-update-notes  更新说明的中英文拆分、版本列表和简单 Markdown
      --test-update-url  向自建更新地址取 9.9.9 测试包、中文说明并下载 zip
      --test-zhconv  LCMapStringEx 简繁（国发 / 软件）
      --test-wincal  农历甲辰正月与 2023 闰二月
      --test-jpyomi  東京 的系统读音
      --test-wintop  枚举顶层窗口，并对探测窗改标题/位置/样式位、显隐和发送消息
      --test-sql     SQLite 建表/查询/结构，SQL Server / MySQL / Oracle 连接串与引号，MySQL / Oracle 驱动装卸，连接保存与读取
      --test-autokey  解析按键与间隔，并向探测窗发送一次 F13 和一次左键点击
      --test-fastcopy  复制、跳过、重命名、同分区剪切、硬链接、统计大小，以及多选合并
      --test-glyphmod  点阵按行按列打包，并给 Segoe UI 的 A 和空格生成 C 数组
      --test-mdread  文档阅读器：Markdown 解析与排版、txt/csv/图片/docx/xlsx/pdf 各阅读器加载；给了 PDF 路径时连带核对
      --test-portuse  列出 TCP/UDP 占用，并确认本进程监听的端口在表里
      --test-midisynth  弹琴键位、通用乐器表，以及 MIDI 文件的打开、改音符和保存
      --test-voicerec  录音时长、电平、WAV 往返，并列出麦克风
      --test-vmeter  实时电平：系统环回和麦克风的开流、峰值，以及开着电平时录音
      --test-cam  摄像头枚举、RGB32 行距，有摄像头时取一帧；并检查工具页相机
      --test-scicalc  科学计算：三角函数、乘方、阶乘、百分数、按键，并检查工具页卡片
      --test-note  便笺文字与待办的保存、读回，坏文件按空便笺处理
      --fc-register / --fc-unregister  注册或去掉当前用户的资源管理器「快速复制」菜单
      --fc-copy / --fc-cut / --fc-delete / --fc-symlink / --fc-hardlink / --fc-size / --fc-paths / --fc-settings / --fc-paste / --fc-clear  资源管理器菜单调用
      --test-win-tts  非管理员时 start /wait 再 RunAs 安装、卸载或查看 Windows 语音（不弹 UAC）
      --test-mem  进程内存读取，以及模型文件大小统计
      --test-mem-win  内存窗口的「全部卸载」：有已加载项时可用，点击只发一次 all
      --test-mem-load  每个功能单独进程冷启动后的提交、专用工作集、工作集。默认 cpu。语音和识别取最小的一份模型。winocr 只走 Windows 自带识别
      --test-ort-lazy  启动不加载 ONNX；第一次 Ensure 才映射，释放后仍可建会话
      --test-ort-release  加载 CUDA 库后释放，大库应卸掉且仍可建会话
      --test-dict-search  只读查询 exe 旁 dict3.bin（默认 学生 与 hello）；韩语词组行有发音按钮
      --test-dict-bench  只读查询并计时：--test-dict-bench <词> [条数] [语言]，默认 1000 条、全部语言
      --test-dict-count <甲.bin> <乙.bin> [词...]  比较两个词库的全部命中数（不受 4000 条限制）。不给词时用 ing、tion 等命中很多的片段
      --test-dict-install  按安装功能下载 dict3.7z，解压出 exe 旁的 dict3.bin，再查 hello
      --test-emoji-font  按安装功能下载 emoji.7z / emoji.ttf，确认 web/emoji.woff2 与面板字体
      --test-emoji-draw [目录] [像素=64]  自绘 emoji.ttf 的 COLR 图层，全部 cat=e 渲染成对照图
      --test-symbol-panel [png]  符号面板切到 emoji 分类渲染成 png（看真实列表显示）
      --test-dict-conj [词] [词性]  打印变形表全部分组与结果，词性 1/2/3/ai/an/n 可指定
      --conj-json [ja|ko|en] [out.json] [kind:词 ...]  导出变形表 JSON；不给词时每个类型取几个代表词
      --test-dict-sel  前台文本框选中 hello，Ctrl+C 读回
      --test-dict-word  剪贴板单词判定（汉字 1–4 / 英文 1–20 字母 / 日语 / 韩语）
      --test-dict-host  选词搜索打开独立词典窗口并查出 hello；双击选词弹出浮窗；划词词条再开窗口；浮窗不挡选区，失活即关
      --test-dict-scroll [词]  换词典语言后原词条仍选中并滚到它；词条不在新词典就回到顶部；划词浮窗切语言回顶部
      --test-dict-select [词]  变形表是只读 RichTextBox：表格排好、整表和一段都能选中复制，词默认 食べる
      --test-dict-senseonly [词] [词典] [空行]  勾「仅释义」后每义项只显示一种语言、子义项合并成一行；词典默认 en，空行 1 要求义项之间有空行、0 要求没有
      --test-selbar  读本进程文本框的选中文字，并检查划词查词浮窗的位置和不抢焦点
      --test-dict-tr  词典划词翻译打开小窗后立即开始翻译
      --test-dict-tts  词典发音缓存保留 1 天，语速换算；自动优先 Windows 语音否则 Edge
      --test-dict-web  网页词典查询 hello，并导出一条纯文本
      --test-cast  投屏协议打包/拆包与画质 Fit（有 ffmpeg64 时编一帧）
      --test-cast-recv  HTTP /cast hello 往返必须进本进程（WiFi/ADB 弹窗路径）
      --test-aoa  列出 LibUsb 可见的 WinUSB 设备并探测 AOA GET_PROTOCOL
      --test-llm-continue  截断 finish_reason 与续写拼接（不去网）
      --test-llm-chat  对话历史裁剪与续写数组形状（不去网）
      --test-llm-log  最近 1000 条 LLM 请求：用量、地址去查询串、落盘顺序（不去网）
      --test-llm-agent  Agent 沙箱路径、tool_call 解析、读写/脚本（不去网）
      --test-http-tts  HTTP /api/tts 走 SAPI 与 Windows 语音，校验 WAV，并试播放设备与直接发音
      --test-http-chat  HTTP /api/chat（无 LLM 时期望 960/961；有配置可测 TTS）
      --test-chat  两个 WebSocket 进 /chat，互发一条文字，重复昵称会被拒绝
      --test-rtsp  本机假 RTSP 打一帧 H.264，经 WebSocket /rtsp 转发关键帧
      --test-rtspsrv  本机起 RTSP 测试服务，OPTIONS 应回 200
      --test-face-overlay  用 GDI+ 在 Bitmap 上写「女 22岁」，不加载 OpenCV
      --test-tts-sherpa  用 CPU 加载指定 Sherpa 模型并完成一次合成
      --test-edge-tts  联网调用 Edge 自然语音并校验返回音频
      --tts-text   TTS 测试文本（默认韩语测试句）
      --repeat    --test-record-codec 连续次数（默认 1）
      --seconds   --test-record-avsync / --test-gif-record / --test-record-codec 录制秒数
      --region    物理像素区域 L,T,W,H（默认主屏中心）
      --wait-ms   开录后等待毫秒再截（默认 800）
  -o, --out       --snap / --record-snap / --test-*-record / --test-gif-record 输出目录
      --list-models 列出可用 OCR 模型包与变体
      --list-tts    列出 TTS（Sherpa）模型
      --list-sapi   列出 SAPI（x64 会按需启动 x86host.exe Web 合并 32 位音）
      --list-edge-tts  联网列出 Edge 自然语音
      --list-asr    列出 ASR（Sherpa）语音识别模型
      --list-face   列出人脸 ONNX（程序旁 facemodels）
      --asr         识别音频文件（wav/mp3/flac 等），输出文本
      --asr-model   指定 ASR 模型名（模糊匹配，默认第一个）
      --asr-lang    识别语言（auto/zh/en/ja/ko/yue，默认 auto）
      --asr-device  ASR 计算设备（auto/gpu/cpu/igpu，默认 auto）
      --asr-no-itn  禁用逆文本归一化
      --probe-tts-gender  为全部发音人合成短句，按 F0 判定男女并写 tts_config
      --only-model  仅探测指定模型目录名（配合 --probe-tts-gender）
      --no-write-config  只打印结果，不写 tts_config.json
      --probe-cuda  仅探测 GPU 会话是否可用
      --list-translate  列出 Opus-MT ONNX 翻译模型
      --translate   进程内 ONNX 翻译（无需 Python）
      --tr-dir      翻译方向 auto / zh-en / en-zh（默认 zh-en）
      --tr-native   自动互译的母语（默认取配置，缺省 zh）
      --tr-learn    自动互译的学习语言（默认取配置，缺省 en）
      --apply-update  解压更新包并覆盖 --target 目录（自更新用）
      --target      安装目录（配合 --apply-update）
      --wait-pid    等待指定进程退出后再覆盖
      --restart     覆盖后启动 ScreenKit.exe

示例:
  ScreenKit -i test.png -d gpu
  ScreenKit -i a.jpg -p rapid-ch -d cpu
  ScreenKit --snap
  ScreenKit --snap -o D:\tmp\shots
  ScreenKit --record-snap
  ScreenKit --test-capture-during-record
  ScreenKit --test-record-avsync
  ScreenKit --test-record-avsync --seconds 10 -o log\record_avsync
  ScreenKit --test-gif-record --seconds 2 -o log\gif_record
  ScreenKit --test-record-codec av1 --repeat 2 --seconds 2 -o log\record_codec
  ScreenKit --test-record-codec mf --seconds 2
  ScreenKit --test-record-cursor -o log\record_cursor
  ScreenKit --test-clipboard-path
  ScreenKit --test-img-convert
  ScreenKit --test-vid-convert
  ScreenKit --test-vid-gif
  ScreenKit --test-screenshot-dir
  ScreenKit --test-qr-make
  ScreenKit --test-rename
  ScreenKit --test-hash
  ScreenKit --test-codestat
  ScreenKit --test-texttool
  ScreenKit --test-fx
  ScreenKit --test-pwgen
  ScreenKit --test-fake
  ScreenKit --pinyin "重庆"
  ScreenKit --pinyin "重庆" --init
  ScreenKit --test-pinyin
  ScreenKit --test-7za
  ScreenKit --test-htmlui
  ScreenKit --test-nettool
  ScreenKit --test-usb
  ScreenKit --test-sysinfo
  ScreenKit --test-systool
  ScreenKit --test-fileprobe
  ScreenKit --test-perfmon
  ScreenKit --test-httpdbg
  ScreenKit --test-update-notes
  ScreenKit --test-update-url <地址>
  ScreenKit --test-zhconv
  ScreenKit --test-wincal
  ScreenKit --test-jpyomi
  ScreenKit --test-wintop
  ScreenKit --test-autokey
  ScreenKit --test-fastcopy
  ScreenKit --test-glyphmod
  ScreenKit --test-mdread
  ScreenKit --test-portuse
  ScreenKit --test-midisynth
  ScreenKit --test-voicerec
  ScreenKit --test-vmeter
  ScreenKit --test-cam
  ScreenKit --test-scicalc
  ScreenKit --test-note
  ScreenKit --fc-register
  ScreenKit --fc-unregister
  ScreenKit --test-win-tts
  ScreenKit --test-mem
  ScreenKit --test-mem-win
  ScreenKit --test-mem-load [base|ocr|winocr|tr|asr|asrstream|tts|dict|face] [cpu|cuda|dml]
  ScreenKit --test-dict-search
  ScreenKit --test-dict-count <甲.bin> <乙.bin> [词...]
  ScreenKit --test-dict-conj [词] [词性]
  ScreenKit --conj-json [ja|ko|en] [out.json] [kind:词 ...]
  ScreenKit --test-dict-install
  ScreenKit --test-dict-sel
  ScreenKit --test-dict-word
  ScreenKit --test-dict-tts
  ScreenKit --test-dict-web
  ScreenKit --test-cast
  ScreenKit --test-cast-recv
  ScreenKit --test-llm-continue
  ScreenKit --test-llm-chat
  ScreenKit --test-llm-agent
  ScreenKit --test-llm-log
  ScreenKit --test-http-tts
  ScreenKit --test-http-chat
  ScreenKit --test-chat
  ScreenKit --test-rtsp
  ScreenKit --test-rtspsrv
  ScreenKit --test-face-overlay
  ScreenKit --test-tts-sherpa vits-mimic3-ko_KO-kss_low
  ScreenKit --test-edge-tts ko-KR-SunHiNeural
  ScreenKit --record-snap --region 100,100,800,600 -o log\record_snap
  ScreenKit --list-models
  ScreenKit --list-tts
  ScreenKit --list-asr
  ScreenKit --list-face
  ScreenKit --asr test.wav
  ScreenKit --asr test.wav --asr-model sense-voice --asr-lang zh --asr-device cpu
  ScreenKit --probe-tts-gender -d gpu
  ScreenKit --probe-tts-gender --only-model vits-zh-aishell3 -d cpu
""");
	}

	static void ensureconsole() {
		if (!AttachConsole(ATTACH_PARENT_PROCESS))
			AllocConsole();
		// 重新绑定 stdout/stderr：用 GetStdHandle 获取控制台句柄，避免 .NET 缓存旧流
		try {
			var hOut = GetStdHandle(STD_OUTPUT_HANDLE);
			var fsOut = new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(hOut, false), FileAccess.Write);
			Console.SetOut(new StreamWriter(fsOut, new UTF8Encoding(false)) { AutoFlush = true });
			var hErr = GetStdHandle(STD_ERROR_HANDLE);
			var fsErr = new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(hErr, false), FileAccess.Write);
			Console.SetError(new StreamWriter(fsErr, new UTF8Encoding(false)) { AutoFlush = true });
		}
		catch { }
	}

	static int testapkqr() {
		const string sample = "http://192.168.1.8:1224/apk";
		BitmapSource bmp;
		try {
			bmp = QrMake.Encode(sample, 6);
		}
		catch (Exception ex) {
			Err("apk-qr encode: " + ex.Message);
			return 1;
		}
		if (bmp == null || bmp.PixelWidth < 21 || bmp.PixelHeight < 21) {
			Err("apk-qr encode: 图像过小");
			return 1;
		}
		Out($"apk-qr encode {bmp.PixelWidth}x{bmp.PixelHeight}");
		var ips = ApkHost.LanIPv4s();
		Out("apk-qr ips " + (ips.Count == 0 ? "(none)" : string.Join(" ", ips)));
		var pngPath = Path.Combine(TmpStore.Root, "apk_qr_test.png");
		try {
			using var fs = File.Create(pngPath);
			var enc = new PngBitmapEncoder();
			enc.Frames.Add(BitmapFrame.Create(bmp));
			enc.Save(fs);
			Out("apk-qr png=" + pngPath);
		}
		catch (Exception ex) {
			Err("apk-qr save: " + ex.Message);
			return 1;
		}
		if (NativeRuntime.HasOpenCv()) {
			try {
				var bytes = File.ReadAllBytes(pngPath);
				var r = QrScan.Run(bytes);
				var text = r?.Codes?.FirstOrDefault()?.Text ?? "";
				if (!string.Equals(text, sample, StringComparison.Ordinal)) {
					Err("apk-qr decode mismatch: " + text);
					return 1;
				}
				Out("apk-qr decode ok");
			}
			catch (Exception ex) {
				Err("apk-qr decode: " + ex.Message);
				return 1;
			}
		}
		else
			Out("apk-qr decode skipped (no OpenCV)");

		var dummy = Path.Combine(TmpStore.Root, "apk", "screenkit1.0.0.apk");
		Directory.CreateDirectory(Path.GetDirectoryName(dummy));
		var payload = Encoding.UTF8.GetBytes("PK\x03\x04screenkit-apk-test");
		File.WriteAllBytes(dummy, payload);
		ApkHost.SetFileForTest(dummy);
		var port = 27532;
		var o = new OcrOptions { SendFileEnabled = true, SendFilePort = port, SendFileUdpPort = 27531 };
		SendFileServer sv = null;
		try {
			sv = new SendFileServer(() => o, () => { });
			sv.Start();
			if (!sv.IsRunning) {
				Err("apk-qr http: server not running");
				return 1;
			}
			var url = "http://127.0.0.1:" + port + "/apk";
			Out("apk-qr GET " + url);
			byte[] got;
			using (var http = new HttpClient(HttpProxy.CreateHandler()) { Timeout = TimeSpan.FromSeconds(8) })
				got = Task.Run(() => http.GetByteArrayAsync(url)).GetAwaiter().GetResult();
			if (got == null || got.Length != payload.Length || !got.SequenceEqual(payload)) {
				Err("apk-qr http mismatch len=" + (got == null ? -1 : got.Length));
				return 1;
			}
			Out("apk-qr http ok");
		}
		catch (Exception ex) {
			Err("apk-qr http: " + ex.Message);
			return 1;
		}
		finally {
			try { sv?.Dispose(); } catch { }
			ApkHost.SetFileForTest(null);
		}
		Out("apk-qr ok");
		return 0;
	}

	static int testupdateurl(string[] args) {
		string url = null;
		for (var i = 0; i < args.Length; i++) {
			if (args[i] != "--test-update-url") continue;
			if (i + 1 >= args.Length) break;
			url = args[++i];
		}
		if (string.IsNullOrWhiteSpace(url)) {
			Err("用法: ScreenKit --test-update-url <http://主机>");
			return 2;
		}
		Out("=== 自建更新 --test-update-url ===");
		if (!AppUpdater.IsUpdateBase(url)) {
			Err("FAIL: 地址无效");
			return 1;
		}
		UpdateInfo info;
		try {
			info = AppUpdater.CheckLatestAsync(url).GetAwaiter().GetResult();
		}
		catch (Exception ex) {
			Err("FAIL check: " + ex.Message);
			return 1;
		}
		Out("remote " + info.Version + " has=" + info.HasUpdate);
		if (!info.HasUpdate || info.Version != "9.9.9") {
			Err("FAIL: 期望 9.9.9 且比当前新");
			return 1;
		}
		var notes = AppUpdater.ListNewerNotesAsync(AppUpdater.CurrentVersion(), url).GetAwaiter().GetResult();
		var hit = false;
		foreach (var n in notes) {
			if (n.Version == "1.0.0") {
				Err("FAIL: 旧版本不应列出");
				return 1;
			}
			if (n.Version == "9.9.9" && (n.Chinese ?? "").IndexOf("私有测试", StringComparison.Ordinal) >= 0)
				hit = true;
		}
		if (!hit) {
			Err("FAIL: 说明里没有 9.9.9");
			return 1;
		}
		string path;
		try {
			path = AppUpdater.DownloadAsync(info, null, null).GetAwaiter().GetResult();
		}
		catch (Exception ex) {
			Err("FAIL download: " + ex.Message);
			return 1;
		}
		long len = 0;
		try { len = new FileInfo(path).Length; } catch { }
		try { if (!string.IsNullOrEmpty(path)) File.Delete(path); } catch { }
		Out("download " + len);
		if (len < 64) {
			Err("FAIL: 包太小");
			return 1;
		}
		Out("OK");
		return 0;
	}

	static int testupdatenotes() {
		var old = Loc.Lang;
		try {
			AppUpdater.SplitNotes("plain line\nsecond", out var en, out var zh);
			if (en != zh || en.IndexOf("second", StringComparison.Ordinal) < 0) {
				Err("update-notes: 无语言标题时应两边相同");
				return 1;
			}
			AppUpdater.SplitNotes("### English\n\n- Hello\n\n#### Changed\n\n- x\n\n### 中文\n\n- 你好\n", out en, out zh);
			if (en.IndexOf("Hello", StringComparison.Ordinal) < 0 || en.IndexOf("Changed", StringComparison.Ordinal) < 0
				|| en.IndexOf("你好", StringComparison.Ordinal) >= 0) {
				Err("update-notes: 英文段不符");
				return 1;
			}
			if (zh.IndexOf("你好", StringComparison.Ordinal) < 0 || zh.IndexOf("Hello", StringComparison.Ordinal) >= 0) {
				Err("update-notes: 中文段不符");
				return 1;
			}
			if (AppUpdater.CompareVersion("1.0.2", "1.0.10") >= 0) {
				Err("update-notes: 1.0.2 应旧于 1.0.10");
				return 1;
			}
			var json = """
[
  {"tag_name":"v1.0.5","draft":false,"prerelease":false,"published_at":"2026-09-01T00:00:00Z","body":"### 中文\n\n- 仅中文\n"},
  {"tag_name":"v1.0.3","draft":false,"prerelease":false,"published_at":"2026-08-30T00:00:00Z","body":"### English\n\n- Fixed the **tray**.\n\n#### Changed\n\n- One more.\n\nSee [notes](https://example.com/rel).\n\n```\ncode line\n```\n\n### 中文\n\n- 修复托盘。\n"},
  {"tag_name":"v1.0.2","published_at":"2026-08-26T00:00:00Z","body":"### English\n\n- older en\n\n### 中文\n\n- 旧版中文\n"},
  {"tag_name":"v1.0.1","published_at":"2026-08-07T00:00:00Z","body":"### English\n\n- current\n\n### 中文\n\n- 当前\n"},
  {"tag_name":"v9.9.9","draft":true,"body":"### English\n\n- draft\n"},
  {"tag_name":"v1.0.4","prerelease":true,"body":"### English\n\n- pre\n"}
]
""";
			var list = AppUpdater.ParseReleaseList(json, "1.0.1");
			if (list.Count != 3 || list[0].Version != "1.0.2" || list[1].Version != "1.0.3" || list[2].Version != "1.0.5") {
				Err("update-notes: 列表 " + string.Join(",", list.Select(n => n.Version)));
				return 1;
			}
			if (list[1].English.IndexOf("One more", StringComparison.Ordinal) < 0
				|| list[1].Chinese.IndexOf("修复托盘", StringComparison.Ordinal) < 0
				|| list[1].English.IndexOf("修复托盘", StringComparison.Ordinal) >= 0) {
				Err("update-notes: 1.0.3 正文拆分不符");
				return 1;
			}
			if (list[0].Published != "2026-08-26") {
				Err("update-notes: 日期 " + list[0].Published);
				return 1;
			}
			var vlog = AppUpdater.ParseVersionLog("""
{"versions":[
  {"version":"1.0.0","date":"2026-08-01","english":"- old en","chinese":"- 旧版"},
  {"version":"9.9.9","date":"2026-10-14","english":"- Private test","chinese":"- 私有测试"}
]}
""");
			if (vlog == null || vlog.Count != 2
				|| vlog[0].Version != "1.0.0" || vlog[0].Chinese.IndexOf("旧版", StringComparison.Ordinal) < 0
				|| vlog[1].Version != "9.9.9" || vlog[1].Chinese.IndexOf("私有测试", StringComparison.Ordinal) < 0
				|| vlog[1].Published != "2026-10-14") {
				Err("update-notes: 版本日志 JSON 不符");
				return 1;
			}
			if (AppUpdater.ParseVersionLog("[]") != null) {
				Err("update-notes: 数组不应当作版本日志");
				return 1;
			}
			var span = AppUpdater.BetweenVersions(vlog, "1.0.0", "9.9.9");
			if (span.Count != 1 || span[0].Version != "9.9.9") {
				Err("update-notes: 区间应只要 9.9.9");
				return 1;
			}
			var both = AppUpdater.BetweenVersions(vlog, "0.1.0", "9.9.9");
			if (both.Count != 2 || both[0].Version != "1.0.0" || both[1].Version != "9.9.9") {
				Err("update-notes: 区间应含两版");
				return 1;
			}
			Loc.Lang = "zh";
			var info = new UpdateInfo {
				Version = "1.0.5",
				CurrentVersion = "1.0.1",
				AssetName = "screenkit_1.0.5.7z",
				SizeBytes = 2048,
				HasUpdate = true,
			};
			var w = new UpdateNotesWindow(info, list);
			w.Show();
			try {
				if (w.elist.Items.Count != 4 || w.elist.SelectedIndex != 0) {
					Err("update-notes: 窗口列表选中不符");
					return 1;
				}
				if (w.lbhead.Text.IndexOf("1.0.1", StringComparison.Ordinal) < 0
					|| w.lbhead.Text.IndexOf("1.0.5", StringComparison.Ordinal) < 0) {
					Err("update-notes: 标题 " + w.lbhead.Text);
					return 1;
				}
				if (w.lbfile.Text.IndexOf("screenkit_1.0.5.7z", StringComparison.Ordinal) < 0) {
					Err("update-notes: 文件名 " + w.lbfile.Text);
					return 1;
				}
				var text = notestext(w);
				if (text.IndexOf("仅中文", StringComparison.Ordinal) < 0
					|| text.IndexOf("修复托盘", StringComparison.Ordinal) < 0
					|| text.IndexOf("旧版中文", StringComparison.Ordinal) < 0
					|| text.IndexOf("1.0.2", StringComparison.Ordinal) < 0) {
					Err("update-notes: 全部中文 " + text);
					return 1;
				}
				w.elist.SelectedIndex = 2;
				text = notestext(w);
				if (text.IndexOf("修复托盘", StringComparison.Ordinal) < 0 || text.IndexOf("Fixed", StringComparison.Ordinal) >= 0) {
					Err("update-notes: 选中中文 " + text);
					return 1;
				}
				w.ben.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
				text = notestext(w);
				if (text.IndexOf("Fixed the tray", StringComparison.Ordinal) < 0
					|| text.IndexOf("One more", StringComparison.Ordinal) < 0
					|| text.IndexOf("code line", StringComparison.Ordinal) < 0
					|| text.IndexOf("修复托盘", StringComparison.Ordinal) >= 0) {
					Err("update-notes: 英文渲染 " + text);
					return 1;
				}
				if (!noteshaslink(w.docview.Document) || !noteshasbold(w.docview.Document)) {
					Err("update-notes: 链接或加粗未渲染");
					return 1;
				}
				w.elist.SelectedIndex = 1;
				text = notestext(w);
				if (text.IndexOf("older en", StringComparison.Ordinal) < 0) {
					Err("update-notes: 旧版英文 " + text);
					return 1;
				}
				w.bzh.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
				text = notestext(w);
				if (text.IndexOf("旧版中文", StringComparison.Ordinal) < 0) {
					Err("update-notes: 切回中文 " + text);
					return 1;
				}
				w.elist.SelectedIndex = 3;
				w.ben.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
				text = notestext(w);
				if (text.IndexOf("这个版本没有这段说明", StringComparison.Ordinal) < 0) {
					Err("update-notes: 缺英文 " + text);
					return 1;
				}
				if (!w.bgo.IsEnabled || !w.bignore.IsEnabled) {
					Err("update-notes: 按钮不可用");
					return 1;
				}
			}
			finally {
				try { w.Close(); } catch { }
			}
			Out("update-notes ok");
			return 0;
		}
		catch (Exception ex) {
			Err("update-notes: " + ex);
			return 1;
		}
		finally {
			try { Loc.Lang = old; } catch { }
		}

		static string notestext(UpdateNotesWindow w) {
			var d = w.docview.Document;
			if (d == null) return "";
			return new System.Windows.Documents.TextRange(d.ContentStart, d.ContentEnd).Text ?? "";
		}

		static bool noteshaslink(System.Windows.Documents.FlowDocument d) {
			if (d == null) return false;
			foreach (var b in d.Blocks)
				if (notewalk(b, false)) return true;
			return false;
		}

		static bool noteshasbold(System.Windows.Documents.FlowDocument d) {
			if (d == null) return false;
			foreach (var b in d.Blocks)
				if (notewalk(b, true)) return true;
			return false;
		}

		static bool notewalk(System.Windows.Documents.Block b, bool bold) {
			if (b is System.Windows.Documents.Paragraph p) {
				foreach (var inline in p.Inlines) {
					if (!bold && inline is System.Windows.Documents.Hyperlink) return true;
					if (bold && inline is System.Windows.Documents.Run run
						&& run.FontWeight == FontWeights.SemiBold
						&& (run.Text ?? "").IndexOf("tray", StringComparison.Ordinal) >= 0)
						return true;
				}
			}
			if (b is System.Windows.Documents.List list) {
				foreach (var item in list.ListItems)
					foreach (var bb in item.Blocks)
						if (notewalk(bb, bold)) return true;
			}
			if (b is System.Windows.Documents.Section sec) {
				foreach (var bb in sec.Blocks)
					if (notewalk(bb, bold)) return true;
			}
			return false;
		}
	}

	static int testlang() {
		Loc.SetRootForTest(null);
		Loc.Reload();
		var live = Loc.Languages;
		if (live.Count < 4 || live[0].Code != "zh" || live[1].Code != "en" || live[2].Code != "ja" || live[3].Code != "ko") {
			Err("lang: 程序目录应先列出 zh、en、ja、ko，实际 " + string.Join(",", live.Select(x => x.Code)));
			return 1;
		}
		if (live[0].Name != "中文" || live[1].Name != "English" || live[2].Name != "日本語" || live[3].Name != "한국어") {
			Err("lang: 显示名不符 " + live[0].Name + " / " + live[1].Name + " / " + live[2].Name + " / " + live[3].Name);
			return 1;
		}
		Loc.Lang = "zh";
		if (Loc.T("app.title") != "屏幕截图工具") {
			Err("lang: 中文 app.title 不符");
			return 1;
		}
		var body = Loc.T("feat.prompt.tts.body");
		if (body.IndexOf('\n') < 0) {
			Err("lang: 多行文案未还原换行");
			return 1;
		}
		Loc.Lang = "en";
		if (Loc.T("app.title") != "ScreenKit" || !Loc.IsEn) {
			Err("lang: 英文 app.title 不符");
			return 1;
		}
		Loc.Lang = "ja";
		if (Loc.T("app.title") != "ScreenKit" || Loc.T("feat.prompt.tts.body").IndexOf('\n') < 0 || Loc.T("stbar.none") != "モデル未読み込み") {
			Err("lang: 日文文案不符");
			return 1;
		}
		Loc.Lang = "ko";
		if (Loc.T("app.title") != "ScreenKit" || Loc.T("stbar.none") != "불러온 모델 없음" || Loc.T("menu.file") != "파일(_F)") {
			Err("lang: 韩文文案不符");
			return 1;
		}
		Loc.Lang = "zh";
		var dir = Path.Combine(Path.GetTempPath(), "sk_lang_" + Guid.NewGuid().ToString("N"));
		try {
			Directory.CreateDirectory(dir);
			File.WriteAllText(Path.Combine(dir, "fr.toml"), "name = \"Français\"\n[text]\napp.title = \"Bonjour\"\n", new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(dir, "ko.toml"), "name = \"한국어\"\n[text]\napp.title = \"안녕\"\n", new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(dir, "ja.toml"), "name = \"日本語\"\n[text]\nonly.ja = \"こんにちは\"\n", new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(dir, "zh.toml"), "name = \"中文\"\n[text]\napp.title = \"中\"\n", new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(dir, "en.toml"), "name = \"English\"\n[text]\napp.title = \"En\"\n", new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(dir, "de.toml"), "name = \"Deutsch\"\n[text]\napp.title = \"De\"\n", new UTF8Encoding(false));
			Loc.SetRootForTest(dir);
			Loc.Reload();
			var codes = string.Join(",", Loc.Languages.Select(x => x.Code));
			if (codes != "zh,en,ja,ko,fr,de") {
				Err("lang: 排序不符 " + codes);
				return 1;
			}
			Loc.Lang = "ja";
			if (Loc.T("only.ja") != "こんにちは" || Loc.T("app.title") != "En") {
				Err("lang: 日文缺键未回退英文");
				return 1;
			}
			if (Loc.Normalize("english") != "en" || Loc.Normalize("korean") != "ko") {
				Err("lang: 别名未映射");
				return 1;
			}
			var js1 = Loc.WebFile();
			var js2 = Loc.WebFile();
			if (!ReferenceEquals(js1, js2)) {
				Err("lang: toml 未改时重复合成 L.js");
				return 1;
			}
			var text1 = Encoding.UTF8.GetString(js1);
			if (!text1.StartsWith("L=", StringComparison.Ordinal) || text1.IndexOf("Bonjour", StringComparison.Ordinal) < 0) {
				Err("lang: L.js 内容不符");
				return 1;
			}
			var zhPath = Path.Combine(dir, "zh.toml");
			File.WriteAllText(zhPath, "name = \"中文\"\n[text]\napp.title = \"中\"\nextra.mark = \"新句子\"\n", new UTF8Encoding(false));
			File.SetLastWriteTimeUtc(zhPath, DateTime.UtcNow.AddSeconds(2));
			var js3 = Loc.WebFile();
			if (ReferenceEquals(js1, js3) || Encoding.UTF8.GetString(js3).IndexOf("新句子", StringComparison.Ordinal) < 0) {
				Err("lang: toml 更新后没有重新合成 L.js");
				return 1;
			}
			Out("lang ok " + codes);
			return 0;
		}
		catch (Exception ex) {
			Err("lang: " + ex.Message);
			return 1;
		}
		finally {
			Loc.SetRootForTest(null);
			Loc.Reload();
			try { Directory.Delete(dir, true); } catch { }
		}
	}

	static int testsendfile() {
		var dir = Path.Combine(Path.GetTempPath(), "sk_sf_" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		try {
			SendFilePaths.SetRootForTest(dir);
			SendFilePaths.EnsureRoot();
			if (SendFilePaths.TryResolve("..\\..\\Windows", out _, out _)) {
				Err("sendfile: 目录穿越应失败");
				return 1;
			}
			if (SendFilePaths.TryResolve("C:\\Windows\\notepad.exe", out _, out _)) {
				Err("sendfile: 绝对路径应失败");
				return 1;
			}
			if (!SendFilePaths.TryResolve("a/b.txt", out var full, out var err)) {
				Err("sendfile: 相对路径失败 " + err);
				return 1;
			}
			using (var ms = new MemoryStream(Encoding.UTF8.GetBytes("hello")))
				SendFileOps.SaveStream("a/b.txt", ms);
			if (!File.Exists(full)) {
				Err("sendfile: 上传后文件不存在");
				return 1;
			}
			SendFileOps.Mkdir("sub");
			var items = SendFileOps.List("", false);
			if (items == null || items.Count < 1) {
				Err("sendfile: list 为空");
				return 1;
			}
			var deep = SendFileOps.List("", true);
			if (deep == null) {
				Err("sendfile: deep list 失败");
				return 1;
			}
			SendFileOps.Rename("a/b.txt", "a/c.txt");
			if (!SendFilePaths.TryResolve("a/c.txt", out var renamed, out _) || !File.Exists(renamed)) {
				Err("sendfile: 改名失败");
				return 1;
			}
			SendFileOps.Delete("a/c.txt");
			if (File.Exists(renamed)) {
				Err("sendfile: 删除失败");
				return 1;
			}
			Out("sendfile path/ops ok");
			if (testsendfileweb() != 0) return 1;
			return 0;
		}
		finally {
			SendFilePaths.SetRootForTest(null);
			try { Directory.Delete(dir, true); } catch { }
		}
	}

	static int testsendfileweb() {
		var dir = Path.Combine(Path.GetTempPath(), "sk_sfw_" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		SendFileServer sv = null;
		var port = 27533;
		try {
			SendFilePaths.SetRootForTest(dir);
			SendFilePaths.EnsureRoot();
			var o = new OcrOptions {
				SendFileEnabled = true,
				SendFilePort = port,
				SendFileUdpPort = 27534,
				SendFileWebPass = "webtest",
			};
			sv = new SendFileServer(() => o, () => { });
			sv.Auth.AutoAccept = true;
			sv.Start();
			if (!sv.IsRunning) {
				Err("sendfile-web: server not running");
				return 1;
			}
			var baseUrl = "http://127.0.0.1:" + port;
			var cookies = new System.Net.CookieContainer();
			using var handler = new HttpClientHandler {
				UseProxy = false,
				UseCookies = true,
				CookieContainer = cookies,
			};
			using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(12) };
			using (var pageRes = Task.Run(() => http.GetAsync(baseUrl + "/files?pc=1")).GetAwaiter().GetResult()) {
				var cc = pageRes.Headers.CacheControl;
				if (cc == null || !cc.NoStore) {
					Err("sendfile-web: /files 页面不应缓存");
					return 1;
				}
			}
			using (var cssRes = Task.Run(() => http.GetAsync(baseUrl + "/web/d.css")).GetAwaiter().GetResult()) {
				var cc = cssRes.Headers.CacheControl;
				if (cc == null || cc.MaxAge != TimeSpan.FromHours(1)) {
					Err("sendfile-web: /web/d.css 缓存不是 1 小时");
					return 1;
				}
			}
			var page = Task.Run(() => http.GetStringAsync(baseUrl + "/files?pc=1")).GetAwaiter().GetResult();
			if (page == null || page.IndexOf("sfweb", StringComparison.Ordinal) < 0
				|| page.IndexOf("id=\"btext\"", StringComparison.Ordinal) < 0
				|| page.IndexOf("id=\"textdlg\"", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: /files 未返回页面");
				return 1;
			}
			var mpage = Task.Run(() => http.GetStringAsync(baseUrl + "/m")).GetAwaiter().GetResult();
			if (mpage == null || mpage.IndexOf("sfweb", StringComparison.Ordinal) < 0
				|| mpage.IndexOf("id=\"btext\"", StringComparison.Ordinal) < 0
				|| mpage.IndexOf("id=\"textdlg\"", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: /m 未返回页面");
				return 1;
			}
			var apkUp = Task.Run(() => http.GetStringAsync(baseUrl + "/api/web/apk-update")).GetAwaiter().GetResult();
			if (apkUp == null || apkUp.IndexOf("\"code\":100", StringComparison.Ordinal) < 0
				|| apkUp.IndexOf("\"ok\":", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: apk-update 失败: " + apkUp);
				return 1;
			}
			var listNaked = getbody(http, baseUrl + "/api/web/list");
			if (listNaked == null || listNaked.IndexOf("\"code\":401", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 未登录 list 应 401: " + listNaked);
				return 1;
			}
			var textNaked = getbody(http, baseUrl + "/api/web/text");
			if (textNaked == null || textNaked.IndexOf("\"code\":401", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 未登录 text 应 401: " + textNaked);
				return 1;
			}
			var bad = postjson(http, baseUrl + "/api/web/login", "{\"password\":\"nope\"}");
			if (bad == null || bad.IndexOf("\"code\":401", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 错密码应 401: " + bad);
				return 1;
			}
			var okLogin = postjson(http, baseUrl + "/api/web/login", "{\"password\":\"webtest\"}");
			if (okLogin == null || okLogin.IndexOf("\"code\":100", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 登录失败: " + okLogin);
				return 1;
			}
			var listed = Task.Run(() => http.GetStringAsync(baseUrl + "/api/web/list")).GetAwaiter().GetResult();
			if (listed == null || listed.IndexOf("\"code\":100", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 登录后 list 失败: " + listed);
				return 1;
			}
			var pushed = postjson(http, baseUrl + "/api/web/text", "{\"text\":\"hello-web-text\"}");
			if (pushed == null || pushed.IndexOf("hello-web-text", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 推送文本失败: " + pushed);
				return 1;
			}
			var gotText = getbody(http, baseUrl + "/api/web/text");
			if (gotText == null || gotText.IndexOf("hello-web-text", StringComparison.Ordinal) < 0
				|| sv.Text.Draft != "hello-web-text") {
				Err("sendfile-web: 读取文本不符: " + gotText);
				return 1;
			}
			var cleared = postjson(http, baseUrl + "/api/web/text", "{\"text\":\"\"}");
			if (cleared == null || cleared.IndexOf("\"text\":\"\"", StringComparison.Ordinal) < 0
				|| sv.Text.Draft != "") {
				Err("sendfile-web: 清空文本失败: " + cleared);
				return 1;
			}
			using (var up = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/api/web/upload?path=web.txt")) {
				up.Content = new ByteArrayContent(Encoding.UTF8.GetBytes("hello-web"));
				var upResp = Task.Run(() => http.SendAsync(up)).GetAwaiter().GetResult();
				var upBody = Task.Run(() => upResp.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
				if (upBody == null || upBody.IndexOf("\"code\":100", StringComparison.Ordinal) < 0) {
					Err("sendfile-web: 上传失败: " + upBody);
					return 1;
				}
			}
			// 文件上传按流写盘，不该套 64MB 的内存上限；这里走正式 SockHttpServer 传 80MB 验证不被 413 挡住
			var strip = new SockHttpServer();
			var port2 = 27536;
			strip.Start("127.0.0.1", port2, ctx => { sv.TryHandle(ctx); });
			try {
				var bigLen = 80L * 1024 * 1024;
				using (var bigHttp = new HttpClient(new HttpClientHandler {
					UseProxy = false, UseCookies = true, CookieContainer = cookies,
				}) {
					Timeout = TimeSpan.FromMinutes(3),
				}) {
					using (var up = new HttpRequestMessage(HttpMethod.Post,
						"http://127.0.0.1:" + port2 + "/api/web/upload?path=big.bin")) {
						up.Content = new StreamContent(new CliZeroStream(bigLen));
						up.Content.Headers.ContentLength = bigLen;
						var upResp = Task.Run(() => bigHttp.SendAsync(up)).GetAwaiter().GetResult();
						var upBody = Task.Run(() => upResp.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
						if (!upResp.IsSuccessStatusCode || upBody == null
							|| upBody.IndexOf("\"code\":100", StringComparison.Ordinal) < 0) {
							Err("sendfile-web: 大文件上传失败: " + (upBody ?? upResp.StatusCode.ToString()));
							return 1;
						}
					}
					var bigFile = new FileInfo(Path.Combine(dir, "big.bin"));
					if (!bigFile.Exists || bigFile.Length != bigLen) {
						Err("sendfile-web: 大文件落盘大小不符: " + (bigFile.Exists ? bigFile.Length : -1));
						return 1;
					}
					bigFile.Delete();
				}
			}
			finally {
				try { strip.Stop(); } catch { }
			}
			using (var naked = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(8) }) {
				var got = Task.Run(() => naked.GetByteArrayAsync(baseUrl + "/f/web.txt")).GetAwaiter().GetResult();
				var text = Encoding.UTF8.GetString(got ?? Array.Empty<byte>());
				if (text != "hello-web") {
					Err("sendfile-web: 公开下载不符: " + text);
					return 1;
				}
			}
			SendFileOps.Mkdir("sub");
			using (var ms = new MemoryStream(Encoding.UTF8.GetBytes("in-sub")))
				SendFileOps.SaveStream("sub/a.txt", ms);
			var zipBytes = Task.Run(() => http.GetByteArrayAsync(baseUrl + "/api/web/zip?path=sub")).GetAwaiter().GetResult();
			if (zipBytes == null || zipBytes.Length < 4 || zipBytes[0] != (byte)'P' || zipBytes[1] != (byte)'K') {
				Err("sendfile-web: zip 不是 PK");
				return 1;
			}
			var keepLogin = postjson(http, baseUrl + "/api/web/login", "{\"password\":\"webtest\",\"keep\":true}");
			if (keepLogin == null || keepLogin.IndexOf("\"keep\":true", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: keep 登录失败: " + keepLogin);
				return 1;
			}
			var cookie = SendFileWeb.SetCookie("abc", true);
			if (cookie.IndexOf("Max-Age=", StringComparison.Ordinal) < 0
				|| cookie.IndexOf("Expires=", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: keep Cookie 缺少过期时间");
				return 1;
			}
			if (!File.Exists(Path.Combine(dir, ".web_sess"))) {
				Err("sendfile-web: keep 未落盘");
				return 1;
			}
			try { sv.Dispose(); } catch { }
			sv = null;
			sv = new SendFileServer(() => o, () => { });
			sv.Auth.AutoAccept = true;
			sv.Start();
			if (!sv.IsRunning) {
				Err("sendfile-web: 重启后未监听");
				return 1;
			}
			var meKeep = getbody(http, baseUrl + "/api/web/me");
			if (meKeep == null || meKeep.IndexOf("\"code\":100", StringComparison.Ordinal) < 0) {
				Err("sendfile-web: 重启后保持登录失败: " + meKeep);
				return 1;
			}
			using (var stale = new HttpRequestMessage(HttpMethod.Get, baseUrl + "/api/web/me")) {
				stale.Headers.TryAddWithoutValidation("X-Web-Token", "0123456789abcdef0123456789abcdef");
				var staleResp = Task.Run(() => http.SendAsync(stale)).GetAwaiter().GetResult();
				var staleBody = Task.Run(() => staleResp.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
				if (staleBody == null || staleBody.IndexOf("\"code\":100", StringComparison.Ordinal) < 0) {
					Err("sendfile-web: 过期 token 挡住了保持登录: " + staleBody);
					return 1;
				}
			}
			if (testsfquery(sv) != 0) return 1;
			Out("sendfile-web ok");
			return 0;
		}
		catch (Exception ex) {
			Err("sendfile-web: " + ex.Message);
			return 1;
		}
		finally {
			try { sv?.Dispose(); } catch { }
			SendFilePaths.SetRootForTest(null);
			try { Directory.Delete(dir, true); } catch { }
		}
	}

	/// <summary>走正式套接字 HTTP，查询串里的中文必须按 UTF-8 解开。</summary>
	static int testsfquery(SendFileServer sv) {
		var names = new[] {
			".to_phone/XPlayer v2.9.0.0 高级版.apk",
			".to_phone/[Android] XPlayer播放器v2.9.0.0 高级版 [Hybase.com]黑域基地.apk",
		};
		var payload = Encoding.UTF8.GetBytes("apk-ok");
		foreach (var name in names) {
			using var ms = new MemoryStream(payload);
			SendFileOps.SaveStream(name, ms);
		}
		var port = 27535;
		var listener = new SockHttpServer();
		try { listener.Start("127.0.0.1", port, ctx => { sv.TryHandle(ctx); }); }
		catch (Exception ex) {
			Err("sendfile-query: listener " + ex.Message);
			return 1;
		}
		try {
			foreach (var name in names) {
				var q = Uri.EscapeDataString(name).Replace("%20", "+");
				var raw = sfqueryget(port, "/d?path=" + q);
				if (raw == null) return 1;
				var text = Encoding.UTF8.GetString(raw);
				var sep = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
				var body = sep >= 0 ? text.Substring(sep + 4) : text;
				if (body.IndexOf("apk-ok", StringComparison.Ordinal) < 0) {
					Err("sendfile-query: " + name + " => " + body);
					return 1;
				}
			}
			Out("sendfile-query utf8 ok");
			return 0;
		}
		finally {
			try { listener.Stop(); } catch { }
		}
	}

	static byte[] sfqueryget(int port, string pathAndQuery) {
		try {
			using var tcp = new TcpClient("127.0.0.1", port);
			var req = "GET " + pathAndQuery + " HTTP/1.1\r\nHost: 127.0.0.1:" + port + "\r\nConnection: close\r\n\r\n";
			var buf = Encoding.ASCII.GetBytes(req);
			tcp.GetStream().Write(buf, 0, buf.Length);
			using var ms = new MemoryStream();
			tcp.GetStream().CopyTo(ms);
			return ms.ToArray();
		}
		catch (Exception ex) {
			Err("sendfile-query: " + ex.Message + " " + pathAndQuery);
			return null;
		}
	}

	static string getbody(HttpClient http, string url) {
		var resp = Task.Run(() => http.GetAsync(url)).GetAwaiter().GetResult();
		return Task.Run(() => resp.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
	}

	static string postjson(HttpClient http, string url, string json) {
		using var req = new HttpRequestMessage(HttpMethod.Post, url);
		req.Content = new StringContent(json ?? "{}", Encoding.UTF8, "application/json");
		var resp = Task.Run(() => http.SendAsync(req)).GetAwaiter().GetResult();
		return Task.Run(() => resp.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
	}

	static void Out(string s) {
		try { Console.WriteLine(s); } catch { }
		try { log?.WriteLine(s); } catch { }
	}

	static void Err(string s) {
		try { Console.Error.WriteLine(s); } catch { }
		try { log?.WriteLine("[ERR] " + s); } catch { }
	}
}

/// <summary>测试用的定长全零流：不占内存也能给 HttpClient 传出大文件。</summary>
sealed class CliZeroStream : Stream {
	readonly long len;
	long pos;

	public CliZeroStream(long len) {
		this.len = len < 0 ? 0 : len;
	}

	public override bool CanRead => true;
	public override bool CanSeek => false;
	public override bool CanWrite => false;
	public override long Length => len;
	public override long Position {
		get => pos;
		set => throw new NotSupportedException();
	}

	public override int Read(byte[] buffer, int offset, int count) {
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		var left = len - pos;
		if (left <= 0 || count <= 0) return 0;
		if (count > left) count = (int)left;
		Array.Clear(buffer, offset, count);
		pos += count;
		return count;
	}

	public override void Flush() { }
	public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
	public override void SetLength(long value) => throw new NotSupportedException();
	public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
