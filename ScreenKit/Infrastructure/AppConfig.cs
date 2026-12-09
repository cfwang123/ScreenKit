using System.Globalization;
using System.IO;
using System.Text;

namespace ScreenKit;

/// <summary>
/// 应用配置：读写 exe 旁 config.toml。
/// </summary>
static class AppConfig {
	public static string ConfigPath =>
		Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.toml");

	/// <summary>
	/// 启动早期（配置尚未 LoadInto 时）同步诊断日志开关。
	/// 正常启动由 LoadInto 设置；这里只读 config.toml 的 capture_log，缺省关闭。
	/// </summary>
	public static void initlogswitch() {
		var on = false;
		try {
			var path = ConfigPath;
			if (File.Exists(path)) {
				var map = parsetoml(File.ReadAllText(path, Encoding.UTF8));
				if (map.TryGetValue("capture_log", out var cl))
					on = parsebool(cl, false);
			}
		}
		catch {
			// 配置读不了就按关闭处理
		}
		applylogswitch(on);
	}

	public static void LoadInto(OcrOptions o) {
		if (o == null) return;
		var path = ConfigPath;
		if (!File.Exists(path)) {
			// 首次启动：尚未提示安装向导
			o.InstallPromptDone = false;
			try { Save(o); } catch { }
			return;
		}
		try {
			var text = File.ReadAllText(path, Encoding.UTF8);
			var map = parsetoml(text);
			if (map.TryGetValue("model_pack", out var mp) && !string.IsNullOrWhiteSpace(mp))
				o.ModelPackId = mp.Trim();
			if (map.TryGetValue("model_variant", out var mv))
				o.ModelVariant = mv?.Trim() ?? "";
			if (map.TryGetValue("win_ocr_langs", out var wol))
				o.WinOcrLangs = (wol ?? "").Trim();
			if (map.TryGetValue("device", out var dev) && tryparsedevice(dev, out var device))
				o.Device = device;
			if (map.TryGetValue("det_limit", out var dl) && int.TryParse(dl, out var detLen))
				o.DetLimitSideLen = Compat.Clamp(detLen, 320, 4096);
			if (map.TryGetValue("det_thresh", out var dt) && float.TryParse(dt, NumberStyles.Float, CultureInfo.InvariantCulture, out var detTh))
				o.DetThresh = Compat.Clamp(detTh, 0.05f, 0.95f);
			if (map.TryGetValue("det_box_thresh", out var dbt) && float.TryParse(dbt, NumberStyles.Float, CultureInfo.InvariantCulture, out var boxTh))
				o.DetBoxThresh = Compat.Clamp(boxTh, 0.05f, 0.95f);
			if (map.TryGetValue("use_cls", out var uc))
				o.UseCls = parsebool(uc, true);
			// 热键允许空字符串 = 禁用（键存在即写入，勿因空白回退默认）
			if (map.TryGetValue("hotkey", out var hk))
				o.Hotkey = (hk ?? "").Trim();
			if (map.TryGetValue("hotkey_snap", out var hks))
				o.HotkeySnap = (hks ?? "").Trim();
			if (map.TryGetValue("hotkey_screen_snap", out var hkss))
				o.HotkeyScreenSnap = (hkss ?? "").Trim();
			if (map.TryGetValue("snap_last_left", out var sll) && int.TryParse(sll, out var sllN))
				o.SnapLastLeft = sllN;
			if (map.TryGetValue("snap_last_top", out var slt) && int.TryParse(slt, out var sltN))
				o.SnapLastTop = sltN;
			if (map.TryGetValue("snap_last_width", out var slw) && int.TryParse(slw, out var slwN))
				o.SnapLastWidth = slwN;
			if (map.TryGetValue("snap_last_height", out var slh) && int.TryParse(slh, out var slhN))
				o.SnapLastHeight = slhN;
			if (map.TryGetValue("hotkey_snap_ocr", out var hkso))
				o.HotkeySnapOcr = (hkso ?? "").Trim();
			if (map.TryGetValue("hotkey_board", out var hkb))
				o.HotkeyBoard = (hkb ?? "").Trim();
			if (map.TryGetValue("hotkey_voice_input", out var hkvi))
				o.HotkeyVoiceInput = (hkvi ?? "").Trim();
			if (map.TryGetValue("hotkey_live_caption", out var hklc))
				o.HotkeyLiveCaption = (hklc ?? "").Trim();
			if (map.TryGetValue("hotkey_translate", out var hktr))
				o.HotkeyTranslate = (hktr ?? "").Trim();
			if (map.TryGetValue("hotkey_snap_copy", out var hksc))
				o.HotkeySnapCopy = (hksc ?? "").Trim();
			if (map.TryGetValue("hotkey_dict", out var hkdict))
				o.HotkeyDict = (hkdict ?? "").Trim();
			if (map.TryGetValue("hotkey_dict_sel", out var hkdsel))
				o.HotkeyDictSel = (hkdsel ?? "").Trim();
			if (map.TryGetValue("hotkey_web_home", out var hkweb))
				o.HotkeyWebHome = (hkweb ?? "").Trim();
			if (map.TryGetValue("hotkey_mdread", out var hkmd))
				o.HotkeyMdRead = (hkmd ?? "").Trim();
			if (map.TryGetValue("hotkey_symbol", out var hksym))
				o.HotkeySymbol = (hksym ?? "").Trim();
			if (map.TryGetValue("hotkey_ime_cycle", out var hkic))
				o.HotkeyImeCycle = (hkic ?? "").Trim();
			if (map.TryGetValue("hotkey_ime_wubi", out var hkiw))
				o.HotkeyImeWubi = (hkiw ?? "").Trim();
			if (map.TryGetValue("hotkey_ime_ja", out var hkij))
				o.HotkeyImeJa = (hkij ?? "").Trim();
			if (map.TryGetValue("hotkey_ime_ko", out var hkik))
				o.HotkeyImeKo = (hkik ?? "").Trim();
			if (map.TryGetValue("hotkey_ime_off", out var hkio))
				o.HotkeyImeOff = (hkio ?? "").Trim();
			if (map.TryGetValue("ime_lang", out var imelang))
				o.ImeLang = (imelang ?? "").Trim();
			if (map.TryGetValue("ime_wubi_on", out var imewon))
				o.ImeWubiOn = parsebool(imewon, true);
			if (map.TryGetValue("ime_ja_on", out var imejon))
				o.ImeJaOn = parsebool(imejon, true);
			if (map.TryGetValue("ime_ko_on", out var imekon))
				o.ImeKoOn = parsebool(imekon, true);
			// 三种全关则输入法无从启用，按默认全开处理（也防手改配置把自己锁死）
			if (!o.ImeWubiOn && !o.ImeJaOn && !o.ImeKoOn)
				o.ImeWubiOn = o.ImeJaOn = o.ImeKoOn = true;
			if (map.TryGetValue("ime_trad", out var imetrad))
				o.ImeTrad = parsebool(imetrad, false);
			if (map.TryGetValue("ime_rare", out var imerare))
				o.ImeRare = parsebool(imerare, false);
			if (map.TryGetValue("ime_gvim_mode", out var imegvim))
				o.ImeGvimMode = parsebool(imegvim, true);
			if (map.TryGetValue("autokey_hotkey", out var akhk))
				o.AutoKeyHotkey = (akhk ?? "").Trim();
			if (map.TryGetValue("autokey_mode", out var akmode))
				o.AutoKeyMode = (akmode ?? "").Trim();
			if (map.TryGetValue("autokey_key", out var akkey))
				o.AutoKeyKey = (akkey ?? "").Trim();
			if (map.TryGetValue("autokey_interval", out var akms) && int.TryParse(akms, out var akmsN))
				o.AutoKeyIntervalMs = AutoKey.ClampInterval(akmsN);
			if (map.TryGetValue("dict_limit", out var dlim) && int.TryParse(dlim, out var dlimN))
				o.DictLimit = Compat.Clamp(dlimN, 1, DictDb.SEARCH_MAX);
			if (map.TryGetValue("dict_db_hold", out var dhold) && int.TryParse(dhold, out var dholdN))
				o.DictDbHoldMin = OnnxIdle.ClampMin(dholdN);
			if (map.TryGetValue("dict_selbar", out var dsel))
				o.DictSelBar = parsebool(dsel, false);
			if (map.TryGetValue("selbar_w", out var sbw) && int.TryParse(sbw, out var sbwN))
				o.SelBarW = sbwN >= 296 && sbwN <= 2400 ? sbwN : 0;
			if (map.TryGetValue("selbar_h", out var sbh) && int.TryParse(sbh, out var sbhN))
				o.SelBarH = sbhN >= 168 && sbhN <= 1800 ? sbhN : 0;
			readdictttsmap(map, o);
			if (map.TryGetValue("capture_log", out var cl))
				o.CaptureLog = parsebool(cl, false);
			if (map.TryGetValue("llm_log", out var ll))
				o.LlmLog = parsebool(ll, false);
			// 截图历史保留天数：缺省 3；0 / unlimited / 不限 = 不自动删
			if (map.TryGetValue("screenshot_keep_days", out var skd)) {
				var s = (skd ?? "").Trim().Trim('"');
				if (s.Equals("unlimited", StringComparison.OrdinalIgnoreCase)
					|| s == "不限" || s == "-1")
					o.ScreenshotKeepDays = 0;
				else if (int.TryParse(s, out var days))
					o.ScreenshotKeepDays = days < 0 ? 0 : Compat.Clamp(days, 0, 3650);
			}
			if (map.TryGetValue("snap_copy_as_image", out var scai))
				o.SnapCopyAsImage = parsebool(scai, true);
			if (map.TryGetValue("snap_copy_as_file", out var scaf))
				o.SnapCopyAsFile = parsebool(scaf, false);
			if (map.TryGetValue("snap_copy_as_path", out var scap))
				o.SnapCopyAsPath = parsebool(scap, false);
			if (map.TryGetValue("snap_ann_tool", out var sat))
				o.SnapAnnTool = ImageUtil.NormSnapAnnTool(sat);
			if (map.TryGetValue("snap_ann_color", out var sac))
				o.SnapAnnColor = ImageUtil.NormSnapAnnColor(sac);
			if (map.TryGetValue("snap_ann_thick", out var sath)
				&& double.TryParse(sath.Trim().Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var sathV))
				o.SnapAnnThick = ImageUtil.NormSnapAnnThick(sathV);
			if (map.TryGetValue("snap_ann_font", out var saf)
				&& double.TryParse(saf.Trim().Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var safV))
				o.SnapAnnFont = ImageUtil.NormSnapAnnFont(safV);
			// 三选一：路径 > 文件 > 图片
			if (o.SnapCopyAsPath) {
				o.SnapCopyAsImage = false;
				o.SnapCopyAsFile = false;
				o.SnapCopyAsPath = true;
			}
			else if (o.SnapCopyAsFile && !o.SnapCopyAsImage) {
				o.SnapCopyAsImage = false;
				o.SnapCopyAsFile = true;
				o.SnapCopyAsPath = false;
			}
			else {
				o.SnapCopyAsImage = true;
				o.SnapCopyAsFile = false;
				o.SnapCopyAsPath = false;
			}
			// 截图保存：格式 / jpg 质量 / 较短边
			if (map.TryGetValue("screenshot_format", out var sfmt) && !string.IsNullOrWhiteSpace(sfmt)) {
				var f = sfmt.Trim().Trim('"').ToLowerInvariant();
				o.ScreenshotFormat = f is "jpg" or "jpeg" ? "jpg" : "png";
			}
			if (map.TryGetValue("screenshot_jpg_quality", out var sjq) && int.TryParse(sjq, out var jpgQ))
				o.ScreenshotJpgQuality = Compat.Clamp(jpgQ, 1, 100);
			if (map.TryGetValue("screenshot_short", out var ssh))
				o.ScreenshotShortEnabled = parsebool(ssh, false);
			if (map.TryGetValue("screenshot_short_px", out var ssp) && int.TryParse(ssp, out var sShort))
				o.ScreenshotShortPx = Compat.Clamp(sShort, 16, 16384);
			if (map.TryGetValue("screenshot_dir", out var sdir)) {
				try { o.ScreenshotDir = ImageUtil.NormScreenshotDir(sdir); }
				catch { o.ScreenshotDir = ""; }
			}
			if (map.TryGetValue("screenshot_name", out var sname)) {
				try { o.ScreenshotName = ImageUtil.NormScreenshotName(sname); }
				catch { o.ScreenshotName = ImageUtil.ScreenshotNameDefault; }
			}
			if (map.TryGetValue("imgconv_format", out var icfmt) && !string.IsNullOrWhiteSpace(icfmt))
				o.ImgConvFormat = ImgConvert.NormFmt(icfmt.Trim().Trim('"'));
			if (map.TryGetValue("imgconv_png_colors", out var icpc) && int.TryParse(icpc, out var icPal))
				o.ImgConvPngColors = ImgConvert.NormPngColors(icPal);
			if (map.TryGetValue("imgconv_jpg_quality", out var icq) && int.TryParse(icq, out var icQ))
				o.ImgConvJpgQuality = Compat.Clamp(icQ, 1, 100);
			if (map.TryGetValue("imgconv_short", out var icss))
				o.ImgConvShortEnabled = parsebool(icss, false);
			if (map.TryGetValue("imgconv_short_px", out var icsp) && int.TryParse(icsp, out var icShort))
				o.ImgConvShortPx = Compat.Clamp(icShort, 16, 16384);
			if (map.TryGetValue("imgconv_out_mode", out var icom) && !string.IsNullOrWhiteSpace(icom))
				o.ImgConvOutMode = ImgConvert.NormOutMode(icom.Trim().Trim('"'));
			o.ImgConvOutBeside = ImgConvert.NormOutMode(o.ImgConvOutMode) == ImgConvert.OUTBESIDE;
			if (map.TryGetValue("imgconv_out_dir", out var icod))
				o.ImgConvOutDir = (icod ?? "").Trim().Trim('"');
			if (map.TryGetValue("imgconv_thumb_view", out var ictv))
				o.ImgConvThumbView = parsebool(ictv, true);
			if (map.TryGetValue("sf_browse_thumb_view", out var sftv))
				o.SfBrowseThumbView = parsebool(sftv, false);
			if (map.TryGetValue("mdread_theme", out var mdth) && !string.IsNullOrWhiteSpace(mdth))
				o.MdReadTheme = MdRead.ThemeOf(mdth.Trim().Trim('"')).Id;
			if (map.TryGetValue("imgconv_keep_orig", out var icko))
				o.ImgConvKeepOrigEnabled = parsebool(icko, true);
			if (map.TryGetValue("imgconv_keep_orig_pct", out var ickp) && int.TryParse(ickp, out var ickPct))
				o.ImgConvKeepOrigPct = Compat.Clamp(ickPct, 1, 100);
			if (map.TryGetValue("vidconv_format", out var vcfmt) && !string.IsNullOrWhiteSpace(vcfmt))
				o.VidConvFormat = VidConvert.NormFmt(vcfmt.Trim().Trim('"'));
			if (map.TryGetValue("vidconv_codec", out var vccodec) && !string.IsNullOrWhiteSpace(vccodec))
				o.VidConvCodec = VidConvert.NormCodec(vccodec.Trim().Trim('"'));
			if (map.TryGetValue("vidconv_crf", out var vcc) && int.TryParse(vcc, out var vcCrf))
				o.VidConvCrf = VidConvert.NormCrf(o.VidConvFormat, vcCrf);
			if (map.TryGetValue("vidconv_short", out var vcss))
				o.VidConvShortEnabled = parsebool(vcss, true);
			if (map.TryGetValue("vidconv_short_px", out var vcsp) && int.TryParse(vcsp, out var vcShort))
				o.VidConvShortPx = Compat.Clamp(vcShort, 16, 7680);
			if (map.TryGetValue("vidconv_fps", out var vcfps) && int.TryParse(vcfps, out var vcFps))
				o.VidConvFps = VidConvert.NormFps(vcFps);
			if (map.TryGetValue("vidconv_hw", out var vchw))
				o.VidConvHw = parsebool(vchw, false);
			if (map.TryGetValue("vidconv_audio", out var vca))
				o.VidConvAudio = parsebool(vca, true);
			if (map.TryGetValue("vidconv_audio_kbps", out var vck) && int.TryParse(vck, out var vcKbps))
				o.VidConvAudioKbps = VidConvert.NormKbps(vcKbps);
			if (map.TryGetValue("vidconv_audio_hz", out var vch) && int.TryParse(vch, out var vcHz))
				o.VidConvAudioHz = VidConvert.NormHz(vcHz);
			LoadPlayer(map, o);
			if (map.TryGetValue("vidconv_audio_mono", out var vcm))
				o.VidConvAudioMono = parsebool(vcm, false);
			if (map.TryGetValue("vidconv_out_mode", out var vcom) && !string.IsNullOrWhiteSpace(vcom))
				o.VidConvOutMode = VidConvert.NormOutMode(vcom.Trim().Trim('"'));
			if (map.TryGetValue("vidconv_out_dir", out var vcod))
				o.VidConvOutDir = (vcod ?? "").Trim().Trim('"');
			if (map.TryGetValue("vidgif_fps", out var vgf) && int.TryParse(vgf, out var vgFps))
				o.VidGifFps = VidGif.NormFps(vgFps);
			if (map.TryGetValue("vidgif_colors", out var vgc) && int.TryParse(vgc, out var vgColors))
				o.VidGifColors = VidGif.NormColors(vgColors);
			if (map.TryGetValue("vidgif_short", out var vgs))
				o.VidGifShortEnabled = parsebool(vgs, true);
			if (map.TryGetValue("vidgif_short_px", out var vgsp) && int.TryParse(vgsp, out var vgShort))
				o.VidGifShortPx = Compat.Clamp(vgShort, 16, 7680);
			if (map.TryGetValue("fc_workers", out var fcw) && int.TryParse(fcw, out var fcWorkers))
				o.FastCopyWorkers = FastCopy.NormWorkers(fcWorkers);
			if (map.TryGetValue("fc_conflict", out var fcc) && !string.IsNullOrWhiteSpace(fcc))
				o.FastCopyConflict = FastCopy.NormConflict(fcc.Trim().Trim('"'));
			if (map.TryGetValue("fc_mode", out var fcm) && !string.IsNullOrWhiteSpace(fcm))
				o.FastCopyMode = FastCopy.NormMode(fcm.Trim().Trim('"'));
			if (map.TryGetValue("pwgen_len", out var pwl) && int.TryParse(pwl, out var pwLen))
				o.PwLen = Compat.Clamp(pwLen, 4, 128);
			if (map.TryGetValue("pwgen_count", out var pwc) && int.TryParse(pwc, out var pwCnt))
				o.PwCount = Compat.Clamp(pwCnt, 1, 50);
			if (map.TryGetValue("pwgen_lower", out var pwlo))
				o.PwLower = parsebool(pwlo, true);
			if (map.TryGetValue("pwgen_upper", out var pwup))
				o.PwUpper = parsebool(pwup, false);
			if (map.TryGetValue("pwgen_digit", out var pwdi))
				o.PwDigit = parsebool(pwdi, true);
			if (map.TryGetValue("pwgen_symbol", out var pwsy))
				o.PwSymbol = parsebool(pwsy, false);
			if (map.TryGetValue("pwgen_noamb", out var pwna))
				o.PwNoAmbiguous = parsebool(pwna, false);
			if (map.TryGetValue("pwgen_each", out var pwea))
				o.PwEachClass = parsebool(pwea, false);
			if (map.TryGetValue("pwgen_custom", out var pwcu))
				o.PwCustom = parsebool(pwcu, false);
			if (map.TryGetValue("pwgen_charset", out var pwcs))
				o.PwCharset = pwcs ?? "";
			if (map.TryGetValue("pwgen_llm", out var pwllm))
				o.PwLexLlm = (pwllm ?? "").Trim().Trim('"');
			if (map.TryGetValue("ui_lang", out var ul) && !string.IsNullOrWhiteSpace(ul))
				o.UiLang = Loc.Normalize(ul.Trim().Trim('"'));
			if (map.TryGetValue("start_hidden", out var shid))
				o.StartHidden = parsebool(shid, false);
			if (map.TryGetValue("dev", out var devFlag))
				o.Dev = parsebool(devFlag, false);
			if (map.TryGetValue("mod_ocr", out var moc))
				o.ModOcr = parsebool(moc, true);
			if (map.TryGetValue("mod_tts", out var mtts))
				o.ModTts = parsebool(mtts, true);
			if (map.TryGetValue("mod_asr", out var mas))
				o.ModAsr = parsebool(mas, true);
			if (map.TryGetValue("mod_translate", out var mtr))
				o.ModTranslate = parsebool(mtr, true);
			if (map.TryGetValue("mod_chat", out var mch))
				o.ModChat = parsebool(mch, false);
			if (map.TryGetValue("mod_face", out var mfa))
				o.ModFace = parsebool(mfa, true);
			if (map.TryGetValue("mod_dict", out var mdi))
				o.ModDict = parsebool(mdi, true);
			if (map.TryGetValue("tab_ocr_visible", out var tov))
				o.TabOcrVisible = parsebool(tov, true);
			if (map.TryGetValue("tab_tts_visible", out var ttv))
				o.TabTtsVisible = parsebool(ttv, true);
			if (map.TryGetValue("tab_asr_visible", out var tav))
				o.TabAsrVisible = parsebool(tav, true);
			if (map.TryGetValue("tab_chat_visible", out var tcv))
				o.TabChatVisible = parsebool(tcv, false);
			if (map.TryGetValue("tab_llmlog_visible", out var tllv))
				o.TabLlmLogVisible = parsebool(tllv, false);
			if (map.TryGetValue("tab_translate_visible", out var trv))
				o.TabTranslateVisible = parsebool(trv, true);
			if (map.TryGetValue("tab_face_visible", out var tfv))
				o.TabFaceVisible = parsebool(tfv, true);
			if (map.TryGetValue("tab_http_visible", out var thv))
				o.TabHttpVisible = parsebool(thv, true);
			if (map.TryGetValue("tab_sendfile_visible", out var tsfv))
				o.TabSendFileVisible = parsebool(tsfv, true);
			if (map.TryGetValue("tab_cast_visible", out var tcastv))
				o.TabCastVisible = parsebool(tcastv, true);
			if (map.TryGetValue("tab_dict_visible", out var tdictv))
				o.TabDictVisible = parsebool(tdictv, true);
			if (map.TryGetValue("tab_ftpsrv_visible", out var tfsv2))
				o.TabFtpSrvVisible = parsebool(tfsv2, false);
			if (map.TryGetValue("tab_tools_visible", out var ttoolv))
				o.TabToolsVisible = parsebool(ttoolv, true);
			if (map.TryGetValue("tool_fav", out var tfav))
				o.ToolFav = (tfav ?? "").Trim().Trim('"');
			if (map.TryGetValue("update_check_days", out var ucd) && int.TryParse(ucd, out var ucDays))
				o.UpdateCheckDays = Compat.Clamp(ucDays, 0, 3650);
			if (map.TryGetValue("update_url", out var uurl))
				o.UpdateUrl = (uurl ?? "").Trim().Trim('"');
			if (map.TryGetValue("update_last_check", out var ulc) && long.TryParse(ulc, out var ulcUnix))
				o.LastUpdateCheckUnix = ulcUnix < 0 ? 0 : ulcUnix;
			if (map.TryGetValue("http_proxy", out var hpx))
				o.HttpProxyEnabled = parsebool(hpx, false);
			if (map.TryGetValue("http_proxy_addr", out var hpa) && !string.IsNullOrWhiteSpace(hpa))
				o.HttpProxyAddr = hpa.Trim().Trim('"');
			if (map.TryGetValue("http_proxy_mode", out var hpm) && !string.IsNullOrWhiteSpace(hpm))
				o.HttpProxyMode = HttpProxy.NormalizeMode(hpm);
			if (map.TryGetValue("ocr_translate_lang", out var otl)) {
				var t = TrLang.Normalize((otl ?? "").Trim().Trim('"'));
				o.OcrTranslateLang = TrLang.IsLlm(t) ? t : "";
			}
			if (map.TryGetValue("install_prompt_done", out var ipd))
				o.InstallPromptDone = parsebool(ipd, false);
			if (map.TryGetValue("win_w", out var ww) && double.TryParse(ww, NumberStyles.Float, CultureInfo.InvariantCulture, out var winW))
				o.WinW = winW;
			if (map.TryGetValue("win_h", out var wh) && double.TryParse(wh, NumberStyles.Float, CultureInfo.InvariantCulture, out var winH))
				o.WinH = winH;
			if (map.TryGetValue("win_l", out var wl) && double.TryParse(wl, NumberStyles.Float, CultureInfo.InvariantCulture, out var winL))
				o.WinL = winL;
			if (map.TryGetValue("win_t", out var wt) && double.TryParse(wt, NumberStyles.Float, CultureInfo.InvariantCulture, out var winT))
				o.WinT = winT;
			if (map.TryGetValue("win_max", out var wmax))
				o.WinMax = parsebool(wmax, false);
			if (map.TryGetValue("http_enabled", out var he))
				o.HttpEnabled = parsebool(he, true);
			if (map.TryGetValue("http_ocr", out var hoc))
				o.HttpOcr = parsebool(hoc, true);
			if (map.TryGetValue("http_tts", out var htt))
				o.HttpTts = parsebool(htt, true);
			if (map.TryGetValue("http_asr", out var hasr))
				o.HttpAsr = parsebool(hasr, true);
			if (map.TryGetValue("http_translate", out var htr))
				o.HttpTranslate = parsebool(htr, true);
			if (map.TryGetValue("http_chat", out var hch))
				o.HttpChat = parsebool(hch, true);
			if (map.TryGetValue("http_face", out var hfa))
				o.HttpFace = parsebool(hfa, true);
			if (map.TryGetValue("http_rtsp", out var hrt))
				o.HttpRtsp = parsebool(hrt, true);
			if (map.TryGetValue("http_lan", out var hl))
				o.HttpLan = parsebool(hl, true);
			if (map.TryGetValue("http_port", out var hp) && int.TryParse(hp, out var port))
				o.HttpPort = Compat.Clamp(port, 1, 65535);
			if (map.TryGetValue("http_keepalive", out var hka) && int.TryParse(hka, out var keepalive))
				o.HttpKeepAlive = Compat.Clamp(keepalive, 0, 300);
			if (map.TryGetValue("ftpsrv_enabled", out var fte))
				o.FtpSrvEnabled = parsebool(fte, false);
			if (map.TryGetValue("ftpsrv_port", out var ftp) && int.TryParse(ftp, out var ftpPort))
				o.FtpSrvPort = Compat.Clamp(ftpPort, 1, 65535);
			if (map.TryGetValue("ftpsrv_root", out var ftr))
				o.FtpSrvRoot = (ftr ?? "").Trim().Trim('"');
			if (map.TryGetValue("ftpsrv_user", out var ftu))
				o.FtpSrvUser = (ftu ?? "").Trim().Trim('"');
			if (map.TryGetValue("ftpsrv_pass", out var ftp_))
				o.FtpSrvPass = (ftp_ ?? "").Trim().Trim('"');
			if (map.TryGetValue("tftp_enabled", out var tfe))
				o.TftpEnabled = parsebool(tfe, false);
			if (map.TryGetValue("tftp_port", out var tfp) && int.TryParse(tfp, out var tftpPort))
				o.TftpPort = Compat.Clamp(tftpPort, 1, 65535);
			if (map.TryGetValue("sendfile_enabled", out var sfe))
				o.SendFileEnabled = parsebool(sfe, true);
			if (map.TryGetValue("sendfile_udp_port", out var sfup) && int.TryParse(sfup, out var sfUdp))
				o.SendFileUdpPort = Compat.Clamp(sfUdp, 1, 65535);
			if (map.TryGetValue("sendfile_name", out var sfn))
				o.SendFileName = (sfn ?? "").Trim().Trim('"');
			if (map.TryGetValue("sendfile_pc_id", out var sfid) && !string.IsNullOrWhiteSpace(sfid))
				o.SendFilePcId = sfid.Trim().Trim('"');
			if (map.TryGetValue("sendfile_web_pass", out var sfwp))
				o.SendFileWebPass = (sfwp ?? "").Trim().Trim('"');
			if (map.TryGetValue("photo_fmt", out var phf) && !string.IsNullOrWhiteSpace(phf)) {
				var fmt = phf.Trim().Trim('"').ToLowerInvariant();
				o.PhotoFmt = fmt == "png" ? "png" : "jpg";
			}
			if (map.TryGetValue("photo_jpg_quality", out var phq) && int.TryParse(phq, out var phQ))
				o.PhotoJpgQuality = Compat.Clamp(phQ, 1, 100);
			if (map.TryGetValue("photo_limit", out var phl))
				o.PhotoLimitSize = parsebool(phl, true);
			if (map.TryGetValue("photo_max_px", out var phm) && int.TryParse(phm, out var phM))
				o.PhotoMaxPx = Compat.Clamp(phM, 64, 16000);
			o.SendFileDevices = parsesendfiledevices(text);
			if (map.TryGetValue("cast_recv_enabled", out var cre))
				o.CastRecvEnabled = parsebool(cre, true);
			o.ApplyFeatureOff();
			if (map.TryGetValue("cast_usb_accessory", out var cua))
				o.CastUsbAccessory = parsebool(cua, false);
			if (map.TryGetValue("cast_quality", out var cq) && !string.IsNullOrWhiteSpace(cq))
				o.CastQuality = cq.Trim().Trim('"');
			if (map.TryGetValue("cast_recent", out var crecent))
				o.CastRecent = (crecent ?? "").Trim().Trim('"');
			if (map.TryGetValue("cast_max_w", out var cmaxw) && int.TryParse(cmaxw, out var cmaxwN))
				o.CastMaxW = Compat.Clamp(cmaxwN, 160, 8192);
			if (map.TryGetValue("cast_max_h", out var cmaxh) && int.TryParse(cmaxh, out var cmaxhN))
				o.CastMaxH = Compat.Clamp(cmaxhN, 160, 8192);
			if (map.TryGetValue("cast_audio", out var ca))
				o.CastAudio = parsebool(ca, true);
			if (map.TryGetValue("cast_audio_src", out var casrc) && !string.IsNullOrWhiteSpace(casrc))
				o.CastAudioSrc = casrc.Trim().Trim('"');
			if (map.TryGetValue("cast_view_fill", out var cvf))
				o.CastViewFill = parsebool(cvf, false);
			if (map.TryGetValue("service_mode", out var sm))
				o.ServiceMode = parsebool(sm, false);
			if (map.TryGetValue("onnx_unload_min", out var oum) && int.TryParse(oum, out var oumN))
				o.OnnxUnloadMin = OnnxIdle.ClampMin(oumN);
			if (map.TryGetValue("pdf_invisible_text", out var pit))
				o.PdfInvisibleText = parsebool(pit, true);
			if (map.TryGetValue("pdf_dpi", out var pd) && int.TryParse(pd, out var pdfDpi))
				o.PdfDpi = Compat.Clamp(pdfDpi, 72, 400);
			// 录屏
			o.Record ??= new RecordOptions();
			if (map.TryGetValue("record_codec", out var rc) && !string.IsNullOrWhiteSpace(rc))
				o.Record.Codec = rc.Trim();
			if (map.TryGetValue("record_fps", out var rf) && int.TryParse(rf, out var rFps))
				o.Record.Fps = rFps;
			if (map.TryGetValue("record_crf", out var rcrf) && int.TryParse(rcrf, out var rCrf))
				o.Record.Crf = rCrf;
			if (map.TryGetValue("record_av1_crf", out var rac) && int.TryParse(rac, out var rAv1Crf))
				o.Record.Av1Crf = rAv1Crf;
			if (map.TryGetValue("record_audio", out var ra))
				o.Record.AudioEnabled = parsebool(ra, true);
			if (map.TryGetValue("record_audio_src", out var ras) && !string.IsNullOrWhiteSpace(ras))
				o.Record.AudioSource = ras.Trim();
			if (map.TryGetValue("record_mic_dev", out var rmd) && !string.IsNullOrWhiteSpace(rmd))
				o.Record.MicDevice = rmd.Trim().Trim('"');
			if (map.TryGetValue("record_audio_kbps", out var rak) && int.TryParse(rak, out var rAkbps))
				o.Record.AudioKbps = rAkbps;
			if (map.TryGetValue("record_audio_hz", out var rah) && int.TryParse(rah, out var rAhz))
				o.Record.AudioHz = rAhz;
			if (map.TryGetValue("record_audio_mono", out var ram))
				o.Record.AudioMono = parsebool(ram, false);
			var hasShort = map.ContainsKey("record_short") || map.ContainsKey("record_short_px");
			if (hasShort) {
				if (map.TryGetValue("record_short", out var rsh))
					o.Record.MaxSizeEnabled = parsebool(rsh, false);
				if (map.TryGetValue("record_short_px", out var rsp) && int.TryParse(rsp, out var rShort))
					o.Record.ShortPx = rShort;
			}
			else {
				if (map.TryGetValue("record_max_size", out var rms))
					o.Record.MaxSizeEnabled = parsebool(rms, false);
				var rw = 0;
				var rh = 0;
				var hasW = map.TryGetValue("record_max_w", out var rmw) && int.TryParse(rmw, out rw);
				var hasH = map.TryGetValue("record_max_h", out var rmh) && int.TryParse(rmh, out rh);
				if (hasW && hasH) o.Record.ShortPx = Math.Min(rw, rh);
				else if (hasW) o.Record.ShortPx = rw;
				else if (hasH) o.Record.ShortPx = rh;
			}
			if (map.TryGetValue("record_lock_aspect", out var rla))
				o.Record.LockAspectWhileRecording = parsebool(rla, true);
			if (map.TryGetValue("record_mouse", out var rmo))
				o.Record.RecordMouse = parsebool(rmo, true);
			if (map.TryGetValue("record_click_highlight", out var rch))
				o.Record.HighlightClicks = parsebool(rch, true);
			o.Record.Clamp();
			// GIF 录屏
			o.GifRecord ??= new GifOptions();
			if (map.TryGetValue("gif_fps", out var gf) && int.TryParse(gf, out var gFps))
				o.GifRecord.Fps = gFps;
			if (map.TryGetValue("gif_max_size", out var gms))
				o.GifRecord.MaxSizeEnabled = parsebool(gms, true);
			if (map.TryGetValue("gif_max_w", out var gmw) && int.TryParse(gmw, out var gMaxW))
				o.GifRecord.MaxWidth = gMaxW;
			if (map.TryGetValue("gif_max_h", out var gmh) && int.TryParse(gmh, out var gMaxH))
				o.GifRecord.MaxHeight = gMaxH;
			if (map.TryGetValue("gif_colors", out var gc) && int.TryParse(gc, out var gColors))
				o.GifRecord.Colors = gColors;
			if (map.TryGetValue("gif_scale", out var gs) && int.TryParse(gs, out var gScale))
				o.GifRecord.ScalePercent = gScale;
			if (map.TryGetValue("gif_mouse", out var gmo))
				o.GifRecord.RecordMouse = parsebool(gmo, true);
			if (map.TryGetValue("gif_click_highlight", out var gch))
				o.GifRecord.HighlightClicks = parsebool(gch, true);
			o.GifRecord.Clamp();
			// TTS
			if (map.TryGetValue("tts_engine", out var te) && !string.IsNullOrWhiteSpace(te))
				o.TtsEngine = te.Trim();
			if (map.TryGetValue("chrome_exe", out var tchrome))
				o.ChromeExe = (tchrome ?? "").Trim();
			if (map.TryGetValue("chrome_idle", out var tidle) && int.TryParse(tidle, out var idleSec))
				o.ChromeIdleSec = ChromeTts.ClampIdle(idleSec);
			if (map.TryGetValue("tts_compute", out var tc) && !string.IsNullOrWhiteSpace(tc))
				o.TtsCompute = tc.Trim();
			if (map.TryGetValue("tts_model", out var tm))
				o.TtsModel = (tm ?? "").Trim();
			if (map.TryGetValue("tts_voice", out var tv))
				o.TtsVoice = (tv ?? "").Trim();
			if (map.TryGetValue("tts_lang", out var tl))
				o.TtsLangFilter = (tl ?? "").Trim();
			if (map.TryGetValue("tts_gender", out var tg))
				o.TtsGenderFilter = (tg ?? "").Trim();
			if (map.TryGetValue("tts_rate", out var tr) && double.TryParse(tr, NumberStyles.Float, CultureInfo.InvariantCulture, out var rate))
				o.TtsRate = Compat.Clamp(rate, 0.5, 2.0);
			if (map.TryGetValue("tts_volume", out var tvol) && int.TryParse(tvol, out var vol))
				o.TtsVolume = Compat.Clamp(vol, 0, 100);
			if (map.TryGetValue("tts_kbps", out var tkb) && int.TryParse(tkb, out var kbps))
				o.TtsKbps = Compat.Clamp(kbps, 32, 320);
			// ASR
			if (map.TryGetValue("asr_model", out var am))
				o.AsrModel = (am ?? "").Trim();
			if (map.TryGetValue("asr_model_stream", out var ams))
				o.AsrModelStream = (ams ?? "").Trim();
			if (map.TryGetValue("asr_compute", out var ac) && !string.IsNullOrWhiteSpace(ac))
				o.AsrCompute = ac.Trim();
			if (map.TryGetValue("asr_lang", out var al) && !string.IsNullOrWhiteSpace(al))
				o.AsrLang = al.Trim();
			if (map.TryGetValue("asr_itn", out var aitn))
				o.AsrItn = parsebool(aitn, true);
			if (map.TryGetValue("asr_audio_source", out var aas) && !string.IsNullOrWhiteSpace(aas))
				o.AsrAudioSource = aas.Trim();
			if (map.TryGetValue("asr_voice_mode", out var avm) && !string.IsNullOrWhiteSpace(avm))
				o.AsrVoiceMode = avm.Trim();
			if (map.TryGetValue("asr_voice_polish", out var avp))
				o.AsrVoicePolish = parsebool(avp, true);
			if (map.TryGetValue("asr_voice_split", out var avs))
				o.AsrVoiceSplit = parsebool(avs, true);
			if (map.TryGetValue("asr_voice_split_sec", out var avss) && int.TryParse(avss, out var splitSec))
				o.AsrVoiceSplitSec = Compat.Clamp(splitSec, 1, 30);
			if (map.TryGetValue("asr_live_mode", out var almde) && !string.IsNullOrWhiteSpace(almde))
				o.AsrLiveMode = almde.Trim();
			if (map.TryGetValue("asr_live_polish", out var alpsh))
				o.AsrLivePolish = parsebool(alpsh, false);
			if (map.TryGetValue("asr_live_split", out var als))
				o.AsrLiveSplit = parsebool(als, true);
			if (map.TryGetValue("asr_llm", out var asrLlm))
				o.AsrLlm = (asrLlm ?? "").Trim();
			if (map.TryGetValue("asr_llm_prompt", out var alp)) {
				var p = (alp ?? "").Replace("\\n", "\n").Replace("\\t", "\t");
				o.AsrLlmPrompt = string.IsNullOrWhiteSpace(p) ? OcrOptions.DefaultPolishPrompt() : p;
			}
			if (map.TryGetValue("chat_llm", out var chatLlm))
				o.ChatLlm = (chatLlm ?? "").Trim();
			if (map.TryGetValue("chat_llm_prompt", out var clp)) {
				var p = (clp ?? "").Replace("\\n", "\n").Replace("\\t", "\t");
				o.ChatLlmPrompt = string.IsNullOrWhiteSpace(p) ? OcrOptions.DefaultChatLlmPrompt() : p;
			}
			if (map.TryGetValue("chat_agent", out var chatAg))
				o.ChatAgent = parsebool(chatAg, true);
			if (map.TryGetValue("chat_auto_tts", out var chatAt))
				o.ChatAutoTts = parsebool(chatAt, true);
			o.LlmList = parsellm(text);
			// 翻译
			if (map.TryGetValue("translate_compute", out var trc) && !string.IsNullOrWhiteSpace(trc))
				o.TranslateCompute = trc.Trim();
			if (map.TryGetValue("translate_llm", out var trLlm))
				o.TranslateLlm = (trLlm ?? "").Trim();
			if (map.TryGetValue("translate_llm_prompt", out var trlp)) {
				var p = (trlp ?? "").Replace("\\n", "\n").Replace("\\t", "\t");
				o.TranslateLlmPrompt = string.IsNullOrWhiteSpace(p)
					? OcrOptions.DefaultTranslatePrompt() : p;
			}
			if (map.TryGetValue("translate_llm_batch", out var trb) && int.TryParse(trb, out var trBatch))
				o.TranslateLlmBatch = Compat.Clamp(trBatch, 1, OcrOptions.TranslateLlmBatchMax);
			if (map.TryGetValue("translate_auto_native", out var tran) && TrLang.IsLlm(tran))
				o.TranslateAutoNative = TrLang.Normalize(tran);
			if (map.TryGetValue("translate_auto_learn", out var tral) && TrLang.IsLlm(tral))
				o.TranslateAutoLearn = TrLang.Normalize(tral);
			if (map.TryGetValue("face_compute", out var fc) && !string.IsNullOrWhiteSpace(fc))
				o.FaceCompute = fc.Trim();
			if (map.TryGetValue("face_det_model", out var fdm))
				o.FaceDetModel = (fdm ?? "").Trim();
			if (map.TryGetValue("face_reg_model", out var frm))
				o.FaceRegModel = (frm ?? "").Trim();
			if (map.TryGetValue("face_lmk_model", out var flm))
				o.FaceLmkModel = (flm ?? "").Trim();
			if (map.TryGetValue("face_attr_model", out var fam))
				o.FaceAttrModel = (fam ?? "").Trim();
			if (map.TryGetValue("face_threshold", out var fth) && float.TryParse(fth, NumberStyles.Float, CultureInfo.InvariantCulture, out var faceTh))
				o.FaceThreshold = Compat.Clamp(faceTh, 0.2f, 0.9f);
			// 桌面字幕 OSD
			o.AsrCaption ??= new AsrCaptionStyle();
			var cap = o.AsrCaption;
			if (map.TryGetValue("asr_cap_x", out var cx) && double.TryParse(cx, NumberStyles.Float, CultureInfo.InvariantCulture, out var capX))
				cap.X = capX;
			if (map.TryGetValue("asr_cap_y", out var cy) && double.TryParse(cy, NumberStyles.Float, CultureInfo.InvariantCulture, out var capY))
				cap.Y = capY;
			if (map.TryGetValue("asr_cap_font", out var cf) && !string.IsNullOrWhiteSpace(cf))
				cap.FontFamily = cf.Trim().Trim('"');
			if (map.TryGetValue("asr_cap_size", out var cs) && double.TryParse(cs, NumberStyles.Float, CultureInfo.InvariantCulture, out var capSz))
				cap.FontSize = Compat.Clamp(capSz, 10, 96);
			if (map.TryGetValue("asr_cap_fg", out var cfgc) && !string.IsNullOrWhiteSpace(cfgc))
				cap.Foreground = cfgc.Trim().Trim('"');
			if (map.TryGetValue("asr_cap_outline", out var col) && !string.IsNullOrWhiteSpace(col))
				cap.Outline = col.Trim().Trim('"');
			if (map.TryGetValue("asr_cap_bg", out var cbg) && !string.IsNullOrWhiteSpace(cbg))
				cap.Background = cbg.Trim().Trim('"');
			if (map.TryGetValue("asr_cap_border", out var cbd) && !string.IsNullOrWhiteSpace(cbd))
				cap.BorderColor = cbd.Trim().Trim('"');
			if (map.TryGetValue("asr_cap_border_th", out var cbt) && double.TryParse(cbt, NumberStyles.Float, CultureInfo.InvariantCulture, out var capBt))
				cap.BorderThickness = Compat.Clamp(capBt, 0, 12);
			if (map.TryGetValue("asr_cap_align", out var cal) && int.TryParse(cal, out var capAl))
				cap.Align = Compat.Clamp(capAl, 0, 2);
			if (map.TryGetValue("asr_cap_w", out var cw) && double.TryParse(cw, NumberStyles.Float, CultureInfo.InvariantCulture, out var capW))
				cap.Width = Compat.Clamp(capW, 80, 4000);
			if (map.TryGetValue("asr_cap_h", out var ch) && double.TryParse(ch, NumberStyles.Float, CultureInfo.InvariantCulture, out var capH))
				cap.Height = Compat.Clamp(capH, 40, 3000);
			if (map.TryGetValue("asr_cap_maxw", out var cmw) && double.TryParse(cmw, NumberStyles.Float, CultureInfo.InvariantCulture, out var capMw))
				cap.MaxWidth = Compat.Clamp(capMw, 100, 4000);
			if (map.TryGetValue("asr_cap_autow", out var caw))
				cap.AutoWidth = parsebool(caw, false);
			if (map.TryGetValue("asr_cap_autoh", out var cah))
				cap.AutoHeight = parsebool(cah, false);
		}
		catch {
			// 配置损坏时用默认，不崩溃
		}
		// 同步诊断日志开关（缺省关闭）：截图 capture.log + 录屏 record_*.log
		applylogswitch(o.CaptureLog);
		LlmLog.Enabled = o.LlmLog;
	}

	/// <summary>统一诊断日志开关（CaptureLog + RecordLog + DocViewLog）。</summary>
	public static void applylogswitch(bool on) {
		CaptureLog.Enabled = on;
		RecordLog.Enabled = on;
		DocView.DocViewLog.Enabled = on;
	}

	public static void Save(OcrOptions o) {
		if (o == null) return;
		var sb = new StringBuilder();
		sb.AppendLine("# ScreenKit config — 可手工编辑，保存后部分项下次识别/重注册热键生效");
		sb.AppendLine();
		sb.AppendLine("[ocr]");
		sb.AppendLine($"model_pack = \"{esc(o.ModelPackId ?? "winocr")}\"");
		sb.AppendLine($"model_variant = \"{esc(o.ModelVariant ?? "")}\"");
		sb.AppendLine("# Windows 系统 OCR 语言，一个 BCP-47（仅 model_pack=winocr）");
		sb.AppendLine($"win_ocr_langs = \"{esc(o.WinOcrLangs ?? "")}\"");
		sb.AppendLine($"device = \"{o.Device}\"");
		sb.AppendLine($"det_limit = {o.DetLimitSideLen}");
		sb.AppendLine($"det_thresh = {o.DetThresh.ToString(CultureInfo.InvariantCulture)}");
		sb.AppendLine($"det_box_thresh = {o.DetBoxThresh.ToString(CultureInfo.InvariantCulture)}");
		sb.AppendLine($"use_cls = {(o.UseCls ? "true" : "false")}");
		sb.AppendLine();
		sb.AppendLine("[ui]");
		// 空字符串表示禁用热键，禁止写回默认值
		sb.AppendLine($"# 热键留空 = 禁用（默认 Ctrl+Alt+O / Q / W）");
		sb.AppendLine($"hotkey = \"{esc((o.Hotkey ?? "").Trim())}\"");
		sb.AppendLine($"# 截图标注（框选 → 画框/线/箭头/文字 → 保存或复制）");
		sb.AppendLine($"hotkey_snap = \"{esc((o.HotkeySnap ?? "").Trim())}\"");
		sb.AppendLine($"# 重复上次区域截图（须先做过一次框选截图；默认 Ctrl+Alt+G；留空=禁用）");
		sb.AppendLine($"hotkey_screen_snap = \"{esc((o.HotkeyScreenSnap ?? "").Trim())}\"");
		sb.AppendLine($"snap_last_left = {o.SnapLastLeft}");
		sb.AppendLine($"snap_last_top = {o.SnapLastTop}");
		sb.AppendLine($"snap_last_width = {o.SnapLastWidth}");
		sb.AppendLine($"snap_last_height = {o.SnapLastHeight}");
		sb.AppendLine($"# 截图并识别文字");
		sb.AppendLine($"hotkey_snap_ocr = \"{esc((o.HotkeySnapOcr ?? "").Trim())}\"");
		sb.AppendLine($"# 屏幕画板（全屏冻结后标注；默认空=禁用）");
		sb.AppendLine($"hotkey_board = \"{esc((o.HotkeyBoard ?? "").Trim())}\"");
		sb.AppendLine($"# 语音输入（麦克风听写注入焦点窗口；再按一次结束）");
		sb.AppendLine($"hotkey_voice_input = \"{esc((o.HotkeyVoiceInput ?? "").Trim())}\"");
		sb.AppendLine($"# 系统实时字幕（桌面流式字幕；再按一次结束；默认 Ctrl+Alt+B）");
		sb.AppendLine($"hotkey_live_caption = \"{esc((o.HotkeyLiveCaption ?? "").Trim())}\"");
		sb.AppendLine($"# 翻译小窗（呼出/隐藏；默认 Ctrl+Alt+T）");
		sb.AppendLine($"hotkey_translate = \"{esc((o.HotkeyTranslate ?? "").Trim())}\"");
		sb.AppendLine($"# 切换截图复制方式（图片 / 文件 / 路径循环；默认 Ctrl+Alt+P）");
		sb.AppendLine($"hotkey_snap_copy = \"{esc((o.HotkeySnapCopy ?? "").Trim())}\"");
		sb.AppendLine($"# 词典页（前台不是主窗则唤出、置顶并切换；剪贴板像单词才搜索；已是主窗则隐藏；默认空=不注册）");
		sb.AppendLine($"hotkey_dict = \"{esc((o.HotkeyDict ?? "").Trim())}\"");
		sb.AppendLine("# 划词浮窗开关（留空=不注册）");
		sb.AppendLine($"hotkey_dict_sel = \"{esc((o.HotkeyDictSel ?? "").Trim())}\"");
		sb.AppendLine("# web 工具主页（浏览器打开本机工具页；默认 Ctrl+Alt+H；留空=禁用）");
		sb.AppendLine($"hotkey_web_home = \"{esc((o.HotkeyWebHome ?? "").Trim())}\"");
		sb.AppendLine("# 文档查看器（打开或关闭；默认空=不注册）");
		sb.AppendLine($"hotkey_mdread = \"{esc((o.HotkeyMdRead ?? "").Trim())}\"");
		sb.AppendLine("# 符号输入面板（不抢焦点；默认 Ctrl+Alt+4；留空=不注册）");
		sb.AppendLine($"hotkey_symbol = \"{esc((o.HotkeySymbol ?? "").Trim())}\"");
		sb.AppendLine("# 切换语言，最后一项之后关闭。默认 Ctrl+`");
		sb.AppendLine($"hotkey_ime_cycle = \"{esc((o.HotkeyImeCycle ?? "").Trim())}\"");
		sb.AppendLine("# 五笔 / 日语 / 韩语：不是这门语言就切过去，已经是这门语言就关闭输入");
		sb.AppendLine($"hotkey_ime_wubi = \"{esc((o.HotkeyImeWubi ?? "").Trim())}\"");
		sb.AppendLine($"hotkey_ime_ja = \"{esc((o.HotkeyImeJa ?? "").Trim())}\"");
		sb.AppendLine($"hotkey_ime_ko = \"{esc((o.HotkeyImeKo ?? "").Trim())}\"");
		sb.AppendLine($"hotkey_ime_off = \"{esc((o.HotkeyImeOff ?? "").Trim())}\"");
		sb.AppendLine("# 上次的输入法：wubi / ja / ko");
		sb.AppendLine($"ime_lang = \"{esc((o.ImeLang ?? "ko").Trim())}\"");
		sb.AppendLine("# 启用的输入法：五笔 / 日语 / 韩语。关掉的不进切换循环，快捷键也不切过去");
		sb.AppendLine($"ime_wubi_on = {(o.ImeWubiOn ? "true" : "false")}");
		sb.AppendLine($"ime_ja_on = {(o.ImeJaOn ? "true" : "false")}");
		sb.AppendLine($"ime_ko_on = {(o.ImeKoOn ? "true" : "false")}");
		sb.AppendLine($"ime_trad = {(o.ImeTrad ? "true" : "false")}");
		sb.AppendLine("# 五笔候选里带生僻字（词库里没有词频的字词）");
		sb.AppendLine($"ime_rare = {(o.ImeRare ? "true" : "false")}");
		sb.AppendLine($"ime_gvim_mode = {(o.ImeGvimMode ? "true" : "false")}");
		sb.AppendLine("# 自动按键：开始/停止热键。留空 = 只用窗口按钮。默认 F6");
		sb.AppendLine($"autokey_hotkey = \"{esc((o.AutoKeyHotkey ?? "").Trim())}\"");
		sb.AppendLine("# key / left / right / middle");
		sb.AppendLine($"autokey_mode = \"{esc((o.AutoKeyMode ?? "key").Trim())}\"");
		sb.AppendLine($"autokey_key = \"{esc((o.AutoKeyKey ?? "Space").Trim())}\"");
		sb.AppendLine($"autokey_interval = {AutoKey.ClampInterval(o.AutoKeyIntervalMs <= 0 ? AutoKey.INTERVAL_DEFAULT : o.AutoKeyIntervalMs)}");
		sb.AppendLine("# 词典一次列出的条数。1～4000，默认 1000");
		sb.AppendLine($"dict_limit = {Compat.Clamp(o.DictLimit < 1 ? 1000 : o.DictLimit, 1, DictDb.SEARCH_MAX)}");
		sb.AppendLine("# 词典数据库空闲多少分钟后关闭。默认 1。0 = 不自动关闭");
		sb.AppendLine($"dict_db_hold = {OnnxIdle.ClampMin(o.DictDbHoldMin)}");
		sb.AppendLine("# 划词浮窗（本程序和其它程序里拖选或双击；词典词条里始终可用；默认关）");
		sb.AppendLine($"dict_selbar = {(o.DictSelBar ? "true" : "false")}");
		sb.AppendLine($"selbar_w = {(o.SelBarW >= 296 && o.SelBarW <= 2400 ? o.SelBarW : 0)}");
		sb.AppendLine($"selbar_h = {(o.SelBarH >= 168 && o.SelBarH <= 1800 ? o.SelBarH : 0)}");
		sb.AppendLine("# 词典发音（与语音合成页无关）。引擎 auto|onnx|sapi|winrt|edge|chrome；语速 0.5～2；发音人留空=自动");
		sb.AppendLine("# 中日韩英始终写出。其它语言有 dict_tts_<语言>_engine 才保留");
		writedictttsmap(sb, o);
		sb.AppendLine($"# 系统诊断日志（默认 false）：log/capture.log + 录屏 log/record_*.log");
		sb.AppendLine($"capture_log = {(o.CaptureLog ? "true" : "false")}");
		sb.AppendLine($"# LLM 请求日志（默认 false）：log/llm.log，勿提交含隐私的日志");
		sb.AppendLine($"llm_log = {(o.LlmLog ? "true" : "false")}");
		sb.AppendLine($"# 截图保存目录。留空 = 有 D 盘时 D:/s/，否则程序目录 screenshots/。路径用 /");
		var shotDir = "";
		try { shotDir = ImageUtil.NormScreenshotDir(o.ScreenshotDir); } catch { shotDir = ""; }
		shotDir = shotDir.Replace('\\', '/');
		sb.AppendLine($"screenshot_dir = \"{esc(shotDir)}\"");
		sb.AppendLine($"# 截图文件名。yyyy MM dd HH mm ss fff 为时间；rrr 为随机数字；#### 为序号（相同前缀取下一个）");
		var shotName = ImageUtil.ScreenshotNameDefault;
		try { shotName = ImageUtil.NormScreenshotName(o.ScreenshotName); } catch { }
		sb.AppendLine($"screenshot_name = \"{esc(shotName)}\"");
		sb.AppendLine($"# 截图历史保留天数（默认 3；0=不限；启动时以及每 24 小时后台清理当前保存目录）");
		sb.AppendLine($"screenshot_keep_days = {Compat.Clamp(o.ScreenshotKeepDays < 0 ? 0 : o.ScreenshotKeepDays, 0, 3650)}");
		sb.AppendLine($"# 截图完成时剪贴板：复制为图片 / 复制为文件 / 复制为路径（三选一）");
		var snapPath = o.SnapCopyAsPath && !o.SnapCopyAsImage && !o.SnapCopyAsFile;
		var snapFile = !snapPath && o.SnapCopyAsFile && !o.SnapCopyAsImage;
		sb.AppendLine($"snap_copy_as_image = {(!snapFile && !snapPath ? "true" : "false")}");
		sb.AppendLine($"snap_copy_as_file = {(snapFile ? "true" : "false")}");
		sb.AppendLine($"snap_copy_as_path = {(snapPath ? "true" : "false")}");
		sb.AppendLine($"# 截图标注上次工具：none | rect | ellipse | line | arrow | text");
		sb.AppendLine($"snap_ann_tool = \"{ImageUtil.NormSnapAnnTool(o.SnapAnnTool)}\"");
		sb.AppendLine($"# 截图标注上次颜色 #RRGGBB、线粗、字号");
		sb.AppendLine($"snap_ann_color = \"{ImageUtil.NormSnapAnnColor(o.SnapAnnColor)}\"");
		sb.AppendLine($"snap_ann_thick = {ImageUtil.NormSnapAnnThick(o.SnapAnnThick).ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"snap_ann_font = {ImageUtil.NormSnapAnnFont(o.SnapAnnFont).ToString("0.##", CultureInfo.InvariantCulture)}");
		// 截图保存参数
		var shotFmt = string.Equals(o.ScreenshotFormat, "jpg", StringComparison.OrdinalIgnoreCase)
			|| string.Equals(o.ScreenshotFormat, "jpeg", StringComparison.OrdinalIgnoreCase)
			? "jpg" : "png";
		sb.AppendLine($"# 截图保存格式 png | jpg；jpg 质量 1–100；较短边可关（超过则等比缩小，不放大）");
		sb.AppendLine($"screenshot_format = \"{shotFmt}\"");
		sb.AppendLine($"screenshot_jpg_quality = {Compat.Clamp(o.ScreenshotJpgQuality <= 0 ? 60 : o.ScreenshotJpgQuality, 1, 100)}");
		sb.AppendLine($"screenshot_short = {(o.ScreenshotShortEnabled ? "true" : "false")}");
		sb.AppendLine($"screenshot_short_px = {Compat.Clamp(o.ScreenshotShortPx < 16 ? 1080 : o.ScreenshotShortPx, 16, 16384)}");
		var icFmt = ImgConvert.NormFmt(o.ImgConvFormat);
		var icOut = ImgConvert.NormOutMode(o.ImgConvOutMode);
		sb.AppendLine($"# 图片格式转换：jpg | png | png8 | bmp；png8 为调色板，颜色数 2/4/8/16/32/64/128/256；输出 beside | other | replace | recycle");
		sb.AppendLine($"imgconv_format = \"{icFmt}\"");
		sb.AppendLine($"imgconv_png_colors = {ImgConvert.NormPngColors(o.ImgConvPngColors)}");
		sb.AppendLine($"imgconv_jpg_quality = {Compat.Clamp(o.ImgConvJpgQuality <= 0 ? 60 : o.ImgConvJpgQuality, 1, 100)}");
		sb.AppendLine($"# 较短边上限：宽高里较小的一边超过则等比缩小，不放大");
		sb.AppendLine($"imgconv_short = {(o.ImgConvShortEnabled ? "true" : "false")}");
		sb.AppendLine($"imgconv_short_px = {Compat.Clamp(o.ImgConvShortPx < 16 ? 1080 : o.ImgConvShortPx, 16, 16384)}");
		sb.AppendLine($"imgconv_out_mode = \"{icOut}\"");
		sb.AppendLine($"imgconv_out_dir = \"{esc((o.ImgConvOutDir ?? "").Trim())}\"");
		sb.AppendLine($"imgconv_thumb_view = {(o.ImgConvThumbView ? "true" : "false")}");
		sb.AppendLine($"sf_browse_thumb_view = {(o.SfBrowseThumbView ? "true" : "false")}");
		sb.AppendLine($"# 压缩后体积仍 ≥ 原图该比例则复制原文件（旋转/缩放除外）");
		sb.AppendLine($"imgconv_keep_orig = {(o.ImgConvKeepOrigEnabled ? "true" : "false")}");
		sb.AppendLine($"imgconv_keep_orig_pct = {Compat.Clamp(o.ImgConvKeepOrigPct <= 0 ? 80 : o.ImgConvKeepOrigPct, 1, 100)}");
		sb.AppendLine($"# MD 阅读器主题：light | dark | sepia | green | night");
		sb.AppendLine($"mdread_theme = \"{MdRead.ThemeOf(o.MdReadTheme).Id}\"");
		var vcFmt = VidConvert.NormFmt(o.VidConvFormat);
		sb.AppendLine($"# 视频批量转换：mp4 | mkv | webm；输出 beside | other | replace | recycle");
		sb.AppendLine($"vidconv_format = \"{vcFmt}\"");
		sb.AppendLine($"vidconv_codec = \"{VidConvert.NormCodec(o.VidConvCodec)}\"");
		sb.AppendLine($"vidconv_crf = {VidConvert.NormCrf(vcFmt, o.VidConvCrf < 0 ? 40 : o.VidConvCrf)}");
		sb.AppendLine($"vidconv_short = {(o.VidConvShortEnabled ? "true" : "false")}");
		sb.AppendLine($"vidconv_short_px = {Compat.Clamp(o.VidConvShortPx < 16 ? 480 : o.VidConvShortPx, 16, 7680)}");
		sb.AppendLine($"vidconv_fps = {VidConvert.NormFps(o.VidConvFps)}");
		sb.AppendLine($"vidconv_hw = {(o.VidConvHw ? "true" : "false")}");
		sb.AppendLine($"vidconv_audio = {(o.VidConvAudio ? "true" : "false")}");
		sb.AppendLine($"vidconv_audio_kbps = {VidConvert.NormKbps(o.VidConvAudioKbps)}");
		sb.AppendLine($"vidconv_audio_hz = {VidConvert.NormHz(o.VidConvAudioHz)}");
		sb.AppendLine($"vidconv_audio_mono = {(o.VidConvAudioMono ? "true" : "false")}");
		sb.AppendLine($"vidconv_out_mode = \"{VidConvert.NormOutMode(o.VidConvOutMode)}\"");
		sb.AppendLine($"vidconv_out_dir = \"{esc((o.VidConvOutDir ?? "").Trim())}\"");
		SavePlayer(sb, o);
		sb.AppendLine($"# 视频转 GIF：帧率、调色板 32|64|128|256、较短边");
		sb.AppendLine($"vidgif_fps = {VidGif.NormFps(o.VidGifFps)}");
		sb.AppendLine($"vidgif_colors = {VidGif.NormColors(o.VidGifColors)}");
		sb.AppendLine($"vidgif_short = {(o.VidGifShortEnabled ? "true" : "false")}");
		sb.AppendLine($"vidgif_short_px = {Compat.Clamp(o.VidGifShortPx < 16 ? 480 : o.VidGifShortPx, 16, 7680)}");
		sb.AppendLine($"# 快速复制：同名 overwrite | skip | rename；方式 copy | move | symlink | hardlink");
		sb.AppendLine($"fc_workers = {FastCopy.NormWorkers(o.FastCopyWorkers)}");
		sb.AppendLine($"fc_conflict = \"{FastCopy.NormConflict(o.FastCopyConflict)}\"");
		sb.AppendLine($"fc_mode = \"{FastCopy.NormMode(o.FastCopyMode)}\"");
		sb.AppendLine($"# 密码生成器上次设置");
		sb.AppendLine($"pwgen_len = {Compat.Clamp(o.PwLen <= 0 ? 6 : o.PwLen, 4, 128)}");
		sb.AppendLine($"pwgen_count = {Compat.Clamp(o.PwCount <= 0 ? 10 : o.PwCount, 1, 50)}");
		sb.AppendLine($"pwgen_lower = {(o.PwLower ? "true" : "false")}");
		sb.AppendLine($"pwgen_upper = {(o.PwUpper ? "true" : "false")}");
		sb.AppendLine($"pwgen_digit = {(o.PwDigit ? "true" : "false")}");
		sb.AppendLine($"pwgen_symbol = {(o.PwSymbol ? "true" : "false")}");
		sb.AppendLine($"pwgen_noamb = {(o.PwNoAmbiguous ? "true" : "false")}");
		sb.AppendLine($"pwgen_each = {(o.PwEachClass ? "true" : "false")}");
		sb.AppendLine($"pwgen_custom = {(o.PwCustom ? "true" : "false")}");
		sb.AppendLine($"pwgen_charset = \"{esc(o.PwCharset ?? "")}\"");
		sb.AppendLine($"pwgen_llm = \"{esc((o.PwLexLlm ?? "").Trim())}\"");
		sb.AppendLine("# 界面语言：程序目录 lang/ 下的 toml 文件名，如 zh、en、ja、ko");
		sb.AppendLine($"ui_lang = \"{esc(Loc.Normalize(o.UiLang))}\"");
		sb.AppendLine("# 启动后隐藏到托盘：启动时不显示主窗口（也不闪一下），热键和托盘照常可用");
		sb.AppendLine($"start_hidden = {(o.StartHidden ? "true" : "false")}");
		sb.AppendLine("# 开发者配置：true 时保留 web/tools 里合并前的工具脚本。发布包不带 config.toml，按 false 处理");
		sb.AppendLine($"dev = {(o.Dev ? "true" : "false")}");
		sb.AppendLine($"# 功能开关。false 隐藏页面并停用热键、托盘；HTTP 接口由 [http] 下各 http_* 单独控制；默认 true");
		sb.AppendLine($"mod_ocr = {(o.ModOcr ? "true" : "false")}");
		sb.AppendLine($"mod_tts = {(o.ModTts ? "true" : "false")}");
		sb.AppendLine($"mod_asr = {(o.ModAsr ? "true" : "false")}");
		sb.AppendLine($"mod_translate = {(o.ModTranslate ? "true" : "false")}");
		sb.AppendLine($"mod_chat = {(o.ModChat ? "true" : "false")}");
		sb.AppendLine($"mod_face = {(o.ModFace ? "true" : "false")}");
		sb.AppendLine($"mod_dict = {(o.ModDict ? "true" : "false")}");
		sb.AppendLine($"# 功能开关页面。与上面的 mod_* 一起写入。LLM 日志和 HTTP 页只有这个开关");
		sb.AppendLine($"tab_ocr_visible = {(o.TabOcrVisible ? "true" : "false")}");
		sb.AppendLine($"tab_tts_visible = {(o.TabTtsVisible ? "true" : "false")}");
		sb.AppendLine($"tab_asr_visible = {(o.TabAsrVisible ? "true" : "false")}");
		sb.AppendLine($"tab_chat_visible = {(o.TabChatVisible ? "true" : "false")}");
		sb.AppendLine($"tab_llmlog_visible = {(o.TabLlmLogVisible ? "true" : "false")}");
		sb.AppendLine($"tab_translate_visible = {(o.TabTranslateVisible ? "true" : "false")}");
		sb.AppendLine($"tab_face_visible = {(o.TabFaceVisible ? "true" : "false")}");
		sb.AppendLine($"tab_http_visible = {(o.TabHttpVisible ? "true" : "false")}");
		sb.AppendLine($"tab_sendfile_visible = {(o.TabSendFileVisible ? "true" : "false")}");
		sb.AppendLine($"tab_cast_visible = {(o.TabCastVisible ? "true" : "false")}");
		sb.AppendLine($"tab_dict_visible = {(o.TabDictVisible ? "true" : "false")}");
		sb.AppendLine($"tab_ftpsrv_visible = {(o.TabFtpSrvVisible ? "true" : "false")}");
		sb.AppendLine($"tab_tools_visible = {(o.TabToolsVisible ? "true" : "false")}");
		sb.AppendLine($"# 工具页收藏的卡片 id，逗号分隔。没有这张卡片的 id 下次保存时丢掉");
		sb.AppendLine($"tool_fav = \"{esc(o.ToolFav ?? "")}\"");
		sb.AppendLine($"# 简易 FTP 服务端。默认关闭；根目录留空表示程序目录下的 ftproot\\；用户名留空表示允许匿名");
		sb.AppendLine($"ftpsrv_enabled = {(o.FtpSrvEnabled ? "true" : "false")}");
		sb.AppendLine($"ftpsrv_port = {Compat.Clamp(o.FtpSrvPort <= 0 ? 21 : o.FtpSrvPort, 1, 65535)}");
		sb.AppendLine($"ftpsrv_root = \"{esc((o.FtpSrvRoot ?? "").Trim())}\"");
		sb.AppendLine($"ftpsrv_user = \"{esc((o.FtpSrvUser ?? "").Trim())}\"");
		sb.AppendLine($"ftpsrv_pass = \"{esc((o.FtpSrvPass ?? "").Trim())}\"");
		sb.AppendLine($"# 简易 TFTP 服务端（UDP）。与 FTP 共用根目录；TFTP 协议没有登录，用户名密码对它无效");
		sb.AppendLine($"tftp_enabled = {(o.TftpEnabled ? "true" : "false")}");
		sb.AppendLine($"tftp_port = {Compat.Clamp(o.TftpPort <= 0 ? 69 : o.TftpPort, 1, 65535)}");		sb.AppendLine($"# 启动时自动检查更新间隔（天）。默认 7；0=不自动检查。菜单「检查更新」不受限");
		sb.AppendLine($"update_check_days = {Compat.Clamp(o.UpdateCheckDays < 0 ? 0 : o.UpdateCheckDays, 0, 3650)}");
		sb.AppendLine($"# 自建更新地址。空=仍查 GitHub。填写后请求该地址下的 latest.json，以及 changelog.json 或 releases.json");
		sb.AppendLine($"update_url = \"{esc((o.UpdateUrl ?? "").Trim())}\"");
		sb.AppendLine($"# 上次成功查询更新的 UTC unix 秒（0=从未）");
		sb.AppendLine($"update_last_check = {(o.LastUpdateCheckUnix < 0 ? 0 : o.LastUpdateCheckUnix)}");
		var proxyMode = HttpProxy.NormalizeMode(string.IsNullOrWhiteSpace(o.HttpProxyMode)
			? (o.HttpProxyEnabled ? "manual" : "system") : o.HttpProxyMode);
		sb.AppendLine($"# HTTP 代理：system 跟随系统，manual 用下面的地址，off 不用代理。国内镜像和 .cn 直连");
		sb.AppendLine($"http_proxy_mode = \"{proxyMode}\"");
		sb.AppendLine($"http_proxy = {(proxyMode == "manual" ? "true" : "false")}");
		var proxyAddr = string.IsNullOrWhiteSpace(o.HttpProxyAddr) ? "127.0.0.1:7897" : o.HttpProxyAddr.Trim();
		sb.AppendLine($"http_proxy_addr = \"{esc(proxyAddr)}\"");
		sb.AppendLine($"# OCR 页叠字/结果翻译目标语言：空=不翻译；LLM 语言代码（zh/en/ja/ko/fr/de/…）");
		var ocrTr = (o.OcrTranslateLang ?? "").Trim().ToLowerInvariant();
		if (ocrTr is not "zh" and not "en" and not "ja" and not "ko") ocrTr = "";
		sb.AppendLine($"ocr_translate_lang = \"{ocrTr}\"");
		sb.AppendLine($"# 首次启动安装向导是否已提示过");
		sb.AppendLine($"install_prompt_done = {(o.InstallPromptDone ? "true" : "false")}");
		sb.AppendLine($"# 主窗位置与大小（DIP）");
		sb.AppendLine($"win_w = {o.WinW.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"win_h = {o.WinH.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"win_l = {o.WinL.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"win_t = {o.WinT.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"win_max = {(o.WinMax ? "true" : "false")}");
		sb.AppendLine();
		sb.AppendLine("[http]");
		sb.AppendLine($"http_enabled = {(o.HttpEnabled ? "true" : "false")}");
		sb.AppendLine("# 各接口模块。false 时该路径返回未启用；默认 true");
		sb.AppendLine($"http_ocr = {(o.HttpOcr ? "true" : "false")}");
		sb.AppendLine($"http_tts = {(o.HttpTts ? "true" : "false")}");
		sb.AppendLine($"http_asr = {(o.HttpAsr ? "true" : "false")}");
		sb.AppendLine($"http_translate = {(o.HttpTranslate ? "true" : "false")}");
		sb.AppendLine($"http_chat = {(o.HttpChat ? "true" : "false")}");
		sb.AppendLine($"http_face = {(o.HttpFace ? "true" : "false")}");
		sb.AppendLine($"http_rtsp = {(o.HttpRtsp ? "true" : "false")}");
		sb.AppendLine("# 允许局域网访问。false 时只监听 127.0.0.1");
		sb.AppendLine($"http_lan = {(o.HttpLan ? "true" : "false")}");
		sb.AppendLine($"http_port = {o.HttpPort}");
		sb.AppendLine("# 长连接（Keep-Alive）空闲最多保持几秒。0=每个请求处理完就断开。默认 10");
		sb.AppendLine($"http_keepalive = {Compat.Clamp(o.HttpKeepAlive, 0, 300)}");
		sb.AppendLine($"# 服务模式：引擎常驻预热。开启时不按空闲卸载");
		sb.AppendLine($"service_mode = {(o.ServiceMode ? "true" : "false")}");
		sb.AppendLine($"# ONNX 空闲卸载（分钟）。识别/翻译/人脸/语音。0=不自动卸载。服务模式不卸载");
		sb.AppendLine($"onnx_unload_min = {OnnxIdle.ClampMin(o.OnnxUnloadMin)}");
		sb.AppendLine();
		sb.AppendLine("[sendfile]");
		sb.AppendLine("# 局域网文件传输（手机 App com.whj.screenkit）；需首次配对");
		sb.AppendLine($"sendfile_enabled = {(o.SendFileEnabled ? "true" : "false")}");
		sb.AppendLine($"# 文件传输 HTTP 与 http_port 共用");
		sb.AppendLine($"sendfile_udp_port = {(o.SendFileUdpPort <= 0 ? 17531 : o.SendFileUdpPort)}");
		sb.AppendLine($"sendfile_name = \"{esc(o.SendFileName ?? "")}\"");
		sb.AppendLine($"sendfile_pc_id = \"{esc(o.SendFilePcId ?? "")}\"");
		sb.AppendLine($"# 网页管理登录密码（空则启动时自动生成）；下载 /f/ 无需登录");
		sb.AppendLine($"sendfile_web_pass = \"{esc(o.SendFileWebPass ?? "")}\"");
		sb.AppendLine($"# 手机 App / 网页拍照上传：jpg|png，质量 1–100，较短边上限");
		var photoFmt = string.Equals(o.PhotoFmt, "png", StringComparison.OrdinalIgnoreCase) ? "png" : "jpg";
		sb.AppendLine($"photo_fmt = \"{photoFmt}\"");
		sb.AppendLine($"photo_jpg_quality = {Compat.Clamp(o.PhotoJpgQuality <= 0 ? 60 : o.PhotoJpgQuality, 1, 100)}");
		sb.AppendLine($"photo_limit = {(o.PhotoLimitSize ? "true" : "false")}");
		sb.AppendLine($"photo_max_px = {Compat.Clamp(o.PhotoMaxPx <= 0 ? 2000 : o.PhotoMaxPx, 64, 16000)}");
		if (o.SendFileDevices != null) {
			foreach (var d in o.SendFileDevices) {
				if (d == null || string.IsNullOrWhiteSpace(d.Id)) continue;
				sb.AppendLine("[[sendfile_device]]");
				sb.AppendLine($"id = \"{esc(d.Id ?? "")}\"");
				sb.AppendLine($"name = \"{esc(d.Name ?? "")}\"");
				sb.AppendLine($"token = \"{esc(d.Token ?? "")}\"");
				sb.AppendLine();
			}
		}
		sb.AppendLine();
		sb.AppendLine("[cast]");
		sb.AppendLine("# 局域网 / USB 投屏接收（手机或另一台电脑）");
		sb.AppendLine($"cast_recv_enabled = {(o.CastRecvEnabled ? "true" : "false")}");
		sb.AppendLine($"# USB 配件主机；true 时启动后开启，2 分钟无连接会写回 false");
		sb.AppendLine($"cast_usb_accessory = {(o.CastUsbAccessory ? "true" : "false")}");
		sb.AppendLine($"cast_quality = \"{esc(string.IsNullOrWhiteSpace(o.CastQuality) ? "均衡 720p" : o.CastQuality)}\"");
		sb.AppendLine($"cast_audio = {(o.CastAudio ? "true" : "false")}");
		sb.AppendLine($"# 声音来源 Speakers / Mic / MicAndSpeakers");
		sb.AppendLine($"cast_audio_src = \"{esc(string.IsNullOrWhiteSpace(o.CastAudioSrc) ? "Speakers" : o.CastAudioSrc)}\"");
		sb.AppendLine($"# 最近投屏的电脑 name|ip|port，分号分隔");
		sb.AppendLine($"cast_recent = \"{esc(o.CastRecent ?? "")}\"");
		sb.AppendLine($"# 投屏页最大宽高（等比缩小进框内，不放大）");
		sb.AppendLine($"cast_max_w = {Compat.Clamp(o.CastMaxW <= 0 ? 1000 : o.CastMaxW, 160, 8192)}");
		sb.AppendLine($"cast_max_h = {Compat.Clamp(o.CastMaxH <= 0 ? 1000 : o.CastMaxH, 160, 8192)}");
		sb.AppendLine($"# 画面窗：false=适应窗口(fit) true=铺满窗口(fill)");
		sb.AppendLine($"cast_view_fill = {(o.CastViewFill ? "true" : "false")}");
		sb.AppendLine();
		sb.AppendLine("[pdf]");
		sb.AppendLine($"# PDF 识别后叠加不可见文字层（可检索/复制）");
		sb.AppendLine($"pdf_invisible_text = {(o.PdfInvisibleText ? "true" : "false")}");
		sb.AppendLine($"# 内部光栅 DPI（页面物理尺寸按原 PDF；一般无需改）");
		sb.AppendLine($"pdf_dpi = {Compat.Clamp(o.PdfDpi <= 0 ? 150 : o.PdfDpi, 72, 400)}");
		sb.AppendLine();
		var rec = o.Record ?? new RecordOptions();
		rec.Clamp();
		sb.AppendLine("[record]");
		sb.AppendLine($"# 录屏：x264 / x265 / av1 / mf（mjpeg 已隐藏，读入后改为 mf）");
		sb.AppendLine($"record_codec = \"{esc(rec.Codec)}\"");
		sb.AppendLine($"record_fps = {rec.Fps}");
		sb.AppendLine($"# x264/x265 CRF 0~51，越大体积越小");
		sb.AppendLine($"record_crf = {rec.Crf}");
		sb.AppendLine($"# AV1 专用 CRF 0~63（刻度不同于 x264/x265；默认 56 约 x265 CRF28 一半体积）");
		sb.AppendLine($"record_av1_crf = {rec.Av1Crf}");
		sb.AppendLine($"# 声音：record_audio / Speakers|Mic|MicAndSpeakers / kbps 8~128 / Hz 常用 22050 / mono");
		sb.AppendLine($"record_audio = {(rec.AudioEnabled ? "true" : "false")}");
		sb.AppendLine($"record_audio_src = \"{esc(rec.AudioSource)}\"");
		sb.AppendLine($"# 麦克风设备 ID，空字符串表示系统默认");
		sb.AppendLine($"record_mic_dev = \"{esc(rec.MicDevice ?? "")}\"");
		sb.AppendLine($"record_audio_kbps = {rec.AudioKbps}");
		sb.AppendLine($"record_audio_hz = {rec.AudioHz}");
		sb.AppendLine($"record_audio_mono = {(rec.AudioMono ? "true" : "false")}");
		sb.AppendLine($"# 限制较短边：宽高里较小的一边超过则等比缩小，不放大");
		sb.AppendLine($"record_short = {(rec.MaxSizeEnabled ? "true" : "false")}");
		sb.AppendLine($"record_short_px = {Compat.Clamp(rec.ShortPx < 16 ? 1080 : rec.ShortPx, 16, 16384)}");
		sb.AppendLine($"# 录制中 HUD 缩放选区时锁定宽高比（开始前不限制）");
		sb.AppendLine($"record_lock_aspect = {(rec.LockAspectWhileRecording ? "true" : "false")}");
		sb.AppendLine($"# 叠加鼠标指针 / 点击高亮圈（GDI 抓屏不含光标）");
		sb.AppendLine($"record_mouse = {(rec.RecordMouse ? "true" : "false")}");
		sb.AppendLine($"record_click_highlight = {(rec.HighlightClicks ? "true" : "false")}");
		sb.AppendLine();
		var gif = o.GifRecord ?? new GifOptions();
		gif.Clamp();
		sb.AppendLine("[gif_record]");
		sb.AppendLine($"# GIF 录屏：采集固定 24fps；gif_fps 为预览默认输出帧率 1~24");
		sb.AppendLine($"gif_fps = {gif.Fps}");
		sb.AppendLine($"# 限制输出最大宽高（等比 fit；GIF 体积敏感，默认开启）");
		sb.AppendLine($"gif_max_size = {(gif.MaxSizeEnabled ? "true" : "false")}");
		sb.AppendLine($"gif_max_w = {gif.MaxWidth}");
		sb.AppendLine($"gif_max_h = {gif.MaxHeight}");
		sb.AppendLine($"# 预览默认：调色板颜色数 32|64|128|256；缩放 25~100%");
		sb.AppendLine($"gif_colors = {gif.Colors}");
		sb.AppendLine($"gif_scale = {gif.ScalePercent}");
		sb.AppendLine($"# 叠加鼠标指针 / 点击高亮圈");
		sb.AppendLine($"gif_mouse = {(gif.RecordMouse ? "true" : "false")}");
		sb.AppendLine($"gif_click_highlight = {(gif.HighlightClicks ? "true" : "false")}");
		sb.AppendLine();
		sb.AppendLine("[tts]");
		sb.AppendLine("# 引擎 Sapi | WinRt | Edge | Chrome | Sherpa；空则启动时有 Windows 语音用 WinRT，否则 Edge");
		sb.AppendLine($"tts_engine = \"{esc(o.TtsEngine ?? "")}\"");
		sb.AppendLine("# chrome.exe 完整路径；空则自动查找");
		sb.AppendLine($"chrome_exe = \"{esc(o.ChromeExe ?? "")}\"");
		sb.AppendLine("# 隐藏的 Chrome 空闲多少秒后关闭；0 表示不自动关");
		sb.AppendLine($"chrome_idle = {ChromeTts.ClampIdle(o.ChromeIdleSec)}");
		sb.AppendLine($"tts_compute = \"{esc(string.IsNullOrWhiteSpace(o.TtsCompute) ? "Auto" : o.TtsCompute)}\"");
		sb.AppendLine($"tts_model = \"{esc(o.TtsModel ?? "")}\"");
		sb.AppendLine($"tts_voice = \"{esc(o.TtsVoice ?? "")}\"");
		sb.AppendLine($"# 筛选语言码（zh/en/ko/vi 等）或空；male|female|空");
		sb.AppendLine($"tts_lang = \"{esc(o.TtsLangFilter ?? "")}\"");
		sb.AppendLine($"tts_gender = \"{esc(o.TtsGenderFilter ?? "")}\"");
		sb.AppendLine($"tts_rate = {o.TtsRate.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"tts_volume = {Compat.Clamp(o.TtsVolume, 0, 100)}");
		sb.AppendLine($"tts_kbps = {Compat.Clamp(o.TtsKbps, 32, 320)}");
		sb.AppendLine();
		sb.AppendLine("[asr]");
		sb.AppendLine("# 语音识别：asr_model=离线/字幕；asr_model_stream=流式；asr_voice_mode / asr_live_mode=stream|offline");
		sb.AppendLine($"asr_model = \"{esc(o.AsrModel ?? "")}\"");
		sb.AppendLine($"asr_model_stream = \"{esc(o.AsrModelStream ?? "")}\"");
		sb.AppendLine($"asr_compute = \"{esc(string.IsNullOrWhiteSpace(o.AsrCompute) ? "Auto" : o.AsrCompute)}\"");
		sb.AppendLine($"asr_lang = \"{esc(string.IsNullOrWhiteSpace(o.AsrLang) ? "auto" : o.AsrLang)}\"");
		sb.AppendLine($"asr_itn = {(o.AsrItn ? "true" : "false")}");
		sb.AppendLine($"# 录音/实时字幕声音：Mic | System | MicAndSystem");
		sb.AppendLine($"asr_audio_source = \"{esc(string.IsNullOrWhiteSpace(o.AsrAudioSource) ? "Mic" : o.AsrAudioSource)}\"");
		var voiceMode = string.Equals((o.AsrVoiceMode ?? "").Trim(), "offline", StringComparison.OrdinalIgnoreCase)
			|| (o.AsrVoiceMode ?? "") == "离线"
			? "offline" : "stream";
		sb.AppendLine($"asr_voice_mode = \"{voiceMode}\"");
		sb.AppendLine($"asr_voice_polish = {(o.AsrVoicePolish ? "true" : "false")}");
		sb.AppendLine($"asr_voice_split = {(o.AsrVoiceSplit ? "true" : "false")}");
		sb.AppendLine($"# 自动分句间隔秒：仅静音达到此时长才切一句（1–30，默认 5；连续说话不切）");
		sb.AppendLine($"asr_voice_split_sec = {Compat.Clamp(o.AsrVoiceSplitSec, 1, 30)}");
		var liveMode = string.Equals((o.AsrLiveMode ?? "").Trim(), "offline", StringComparison.OrdinalIgnoreCase)
			|| (o.AsrLiveMode ?? "") == "离线"
			? "offline" : "stream";
		sb.AppendLine($"asr_live_mode = \"{liveMode}\"");
		sb.AppendLine($"asr_live_polish = {(o.AsrLivePolish ? "true" : "false")}");
		sb.AppendLine($"asr_live_split = {(o.AsrLiveSplit ? "true" : "false")}");
		sb.AppendLine($"asr_llm = \"{esc(o.AsrLlm ?? "")}\"");
		var promptSave = string.IsNullOrWhiteSpace(o.AsrLlmPrompt)
			? OcrOptions.DefaultAsrLlmPrompt : o.AsrLlmPrompt;
		promptSave = promptSave.Replace("\r\n", "\n").Replace("\n", "\\n").Replace("\t", "\\t");
		sb.AppendLine($"asr_llm_prompt = \"{esc(promptSave)}\"");
		sb.AppendLine($"# LLM 对话（主窗 Tab；chat_llm 空=用润色所选；chat_agent=搜索/tmp/llm/脚本）");
		sb.AppendLine($"chat_llm = \"{esc(o.ChatLlm ?? "")}\"");
		var chatPromptSave = string.IsNullOrWhiteSpace(o.ChatLlmPrompt)
			? OcrOptions.DefaultChatLlmPrompt() : o.ChatLlmPrompt;
		chatPromptSave = chatPromptSave.Replace("\r\n", "\n").Replace("\n", "\\n").Replace("\t", "\\t");
		sb.AppendLine($"chat_llm_prompt = \"{esc(chatPromptSave)}\"");
		sb.AppendLine($"chat_agent = {(o.ChatAgent ? "true" : "false")}");
		sb.AppendLine($"chat_auto_tts = {(o.ChatAutoTts ? "true" : "false")}");
		sb.AppendLine();
		sb.AppendLine("# LLM 接口列表（OpenAI 兼容）；think 为预设或手输；key 勿提交公开仓库");
		if (o.LlmList != null) {
			foreach (var it in o.LlmList) {
				if (it == null) continue;
				if (string.IsNullOrWhiteSpace(it.Name) && string.IsNullOrWhiteSpace(it.Url)
					&& string.IsNullOrWhiteSpace(it.Key) && string.IsNullOrWhiteSpace(it.Model))
					continue;
				sb.AppendLine("[[llm]]");
				sb.AppendLine($"name = \"{esc(it.Name ?? "")}\"");
				sb.AppendLine($"url = \"{esc(it.Url ?? "")}\"");
				sb.AppendLine($"key = \"{esc(it.Key ?? "")}\"");
				sb.AppendLine($"model = \"{esc(it.Model ?? "")}\"");
				sb.AppendLine($"think = \"{esc(LlmEndpoint.NormThink(it.Think))}\"");
				sb.AppendLine();
			}
		}
		sb.AppendLine("[translate]");
		sb.AppendLine("# 翻译：translate_llm 空=本地 ONNX；chrome=本机 Chrome；否则为 [[llm]] 显示名称");
		sb.AppendLine($"translate_compute = \"{esc(string.IsNullOrWhiteSpace(o.TranslateCompute) ? "Auto" : o.TranslateCompute)}\"");
		sb.AppendLine($"translate_llm = \"{esc(o.TranslateLlm ?? "")}\"");
		var trPromptSave = string.IsNullOrWhiteSpace(o.TranslateLlmPrompt)
			? OcrOptions.DefaultTranslateLlmPrompt : o.TranslateLlmPrompt;
		trPromptSave = trPromptSave.Replace("\r\n", "\n").Replace("\n", "\\n").Replace("\t", "\\t");
		sb.AppendLine($"translate_llm_prompt = \"{esc(trPromptSave)}\"");
		sb.AppendLine($"translate_llm_batch = {Compat.Clamp(o.TranslateLlmBatch <= 0 ? 8 : o.TranslateLlmBatch, 1, OcrOptions.TranslateLlmBatchMax)}");
		sb.AppendLine("# 自动互译：原文不是母语时译成母语；原文是母语时译成学习语言。默认 中文 ↔ 英文");
		o.AutoTranslatePair(out var trAutoNative, out var trAutoLearn);
		sb.AppendLine($"translate_auto_native = \"{esc(trAutoNative)}\"");
		sb.AppendLine($"translate_auto_learn = \"{esc(trAutoLearn)}\"");
		sb.AppendLine();
		sb.AppendLine("[face]");
		sb.AppendLine("# 人脸识别 InsightFace ONNX：模型在程序旁 facemodels/");
		sb.AppendLine($"face_compute = \"{esc(string.IsNullOrWhiteSpace(o.FaceCompute) ? "Auto" : o.FaceCompute)}\"");
		sb.AppendLine($"face_det_model = \"{esc(o.FaceDetModel ?? "")}\"");
		sb.AppendLine($"face_reg_model = \"{esc(o.FaceRegModel ?? "")}\"");
		sb.AppendLine($"face_lmk_model = \"{esc(o.FaceLmkModel ?? "")}\"");
		sb.AppendLine($"face_attr_model = \"{esc(o.FaceAttrModel ?? "")}\"");
		sb.AppendLine($"face_threshold = {o.FaceThreshold.ToString("0.##", CultureInfo.InvariantCulture)}");
		var cap = o.AsrCaption ?? new AsrCaptionStyle();
		sb.AppendLine("# 桌面实时字幕 OSD：位置/字体/颜色/宽高（#AARRGGBB）");
		if (!double.IsNaN(cap.X))
			sb.AppendLine($"asr_cap_x = {cap.X.ToString("0.##", CultureInfo.InvariantCulture)}");
		if (!double.IsNaN(cap.Y))
			sb.AppendLine($"asr_cap_y = {cap.Y.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"asr_cap_font = \"{esc(cap.FontFamily ?? "Microsoft YaHei UI")}\"");
		sb.AppendLine($"asr_cap_size = {cap.FontSize.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"asr_cap_fg = \"{esc(cap.Foreground ?? "#FFFFFFFF")}\"");
		sb.AppendLine($"asr_cap_outline = \"{esc(cap.Outline ?? "#CC000000")}\"");
		sb.AppendLine($"asr_cap_bg = \"{esc(cap.Background ?? "#66000000")}\"");
		sb.AppendLine($"asr_cap_border = \"{esc(cap.BorderColor ?? "#00000000")}\"");
		sb.AppendLine($"asr_cap_border_th = {cap.BorderThickness.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"asr_cap_align = {Compat.Clamp(cap.Align, 0, 2)}");
		sb.AppendLine($"asr_cap_w = {cap.Width.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"asr_cap_h = {cap.Height.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"asr_cap_maxw = {cap.MaxWidth.ToString("0.##", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"asr_cap_autow = {(cap.AutoWidth ? "true" : "false")}");
		sb.AppendLine($"asr_cap_autoh = {(cap.AutoHeight ? "true" : "false")}");
		File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		applylogswitch(o.CaptureLog);
		LlmLog.Enabled = o.LlmLog;
	}

	static string esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

	static bool tryparsedevice(string s, out OcrDevice dev) {
		s = (s ?? "").Trim().Trim('"');
		if (s.Equals("Gpu", StringComparison.OrdinalIgnoreCase)) {
			dev = OcrDevice.Gpu;
			return true;
		}
		if (s.Equals("IntelGpu", StringComparison.OrdinalIgnoreCase)) {
			dev = OcrDevice.IntelGpu;
			return true;
		}
		if (s.Equals("Cpu", StringComparison.OrdinalIgnoreCase)) {
			dev = OcrDevice.Cpu;
			return true;
		}
		dev = OcrDevice.Cpu;
		return false;
	}

	// ==================== 媒体播放器 ====================
	static void LoadPlayer(Dictionary<string, string> map, OcrOptions o) {
		if (map.TryGetValue("play_mode", out var pm)) o.PlayMode = normplaymode(pm);
		if (map.TryGetValue("play_volume", out var pv) &&
			double.TryParse(pv, NumberStyles.Float, CultureInfo.InvariantCulture, out var pvd))
			o.PlayVolume = Compat.Clamp(pvd, 0, 1);
		if (map.TryGetValue("play_sub_on", out var pso)) o.PlaySubOn = parsebool(pso, true);
		if (map.TryGetValue("play_sub_font", out var psf) && !string.IsNullOrWhiteSpace(psf))
			o.PlaySubFont = psf.Trim().Trim('"');
		if (map.TryGetValue("play_sub_size", out var pss) && int.TryParse(pss, out var pssN))
			o.PlaySubSize = Compat.Clamp(pssN, 10, 120);
		if (map.TryGetValue("play_sub_outline", out var psoN) && !string.IsNullOrWhiteSpace(psoN))
			o.PlaySubOutline = psoN.Trim().Trim('"');
		if (map.TryGetValue("play_sub_bottom", out var psb) && int.TryParse(psb, out var psbN))
			o.PlaySubBottom = Compat.Clamp(psbN, 0, 400);
		if (map.TryGetValue("play_kara_mode", out var pkm))
			o.PlayKaraMode = string.Equals((pkm ?? "").Trim().Trim('"'), "char", StringComparison.OrdinalIgnoreCase) ? "char" : "sweep";
		if (map.TryGetValue("play_kara_sung", out var pks) && !string.IsNullOrWhiteSpace(pks))
			o.PlayKaraSung = pks.Trim().Trim('"');
		if (map.TryGetValue("play_kara_unsung", out var pku) && !string.IsNullOrWhiteSpace(pku))
			o.PlayKaraUnsung = pku.Trim().Trim('"');
		if (map.TryGetValue("play_kara_feather", out var pkf) && int.TryParse(pkf, out var pkfN))
			o.PlayKaraFeather = Compat.Clamp(pkfN, 0, 40);
		if (map.TryGetValue("play_clip_lead", out var pcl) &&
			double.TryParse(pcl, NumberStyles.Float, CultureInfo.InvariantCulture, out var pclD))
			o.PlayClipLead = Compat.Clamp(pclD, 0, 3);
		if (map.TryGetValue("play_list_mode", out var plm)) o.PlayListMode = Playlist.modeparse(plm) switch {
			PlayMode.Shuffle => "shuffle",
			PlayMode.RepeatOne => "repeatone",
			PlayMode.RepeatAll => "repeatall",
			_ => "sequential",
		};
	}

	static string normplaymode(string s) {
		var v = (s ?? "").Trim().Trim('"').ToLowerInvariant();
		return v == "fullscreen" ? "fullscreen" : "normal";
	}

	static void SavePlayer(StringBuilder sb, OcrOptions o) {
		sb.AppendLine("# 媒体播放器：形态 normal 窗口 | fullscreen 全屏播放页");
		sb.AppendLine($"play_mode = \"{normplaymode(o.PlayMode)}\"");
		var vol = o.PlayVolume <= 0 || o.PlayVolume > 1 ? 0.8 : o.PlayVolume;
		sb.AppendLine($"play_volume = {vol.ToString("0.###", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"play_sub_on = {(o.PlaySubOn ? "true" : "false")}");
		sb.AppendLine($"play_sub_font = \"{esc(string.IsNullOrWhiteSpace(o.PlaySubFont) ? "Microsoft YaHei UI" : o.PlaySubFont)}\"");
		sb.AppendLine($"play_sub_size = {Compat.Clamp(o.PlaySubSize <= 0 ? 32 : o.PlaySubSize, 10, 120)}");
		sb.AppendLine($"play_sub_outline = \"{esc(o.PlaySubOutline ?? "#CC000000")}\"");
		sb.AppendLine($"play_sub_bottom = {Compat.Clamp(o.PlaySubBottom, 0, 400)}");
		sb.AppendLine("# 进度蒙版：sweep 连续扫 | char 按字吸附");
		sb.AppendLine($"play_kara_mode = \"{esc(o.PlayKaraMode == "char" ? "char" : "sweep")}\"");
		sb.AppendLine($"play_kara_sung = \"{esc(o.PlayKaraSung ?? "#FFFFD84D")}\"");
		sb.AppendLine($"play_kara_unsung = \"{esc(o.PlayKaraUnsung ?? "#B0FFFFFF")}\"");
		sb.AppendLine($"play_kara_feather = {Compat.Clamp(o.PlayKaraFeather, 0, 40)}");
		sb.AppendLine("# 点字幕播放时声音前后各多放多少秒（0~3）");
		sb.AppendLine($"play_clip_lead = {Compat.Clamp(o.PlayClipLead, 0, 3).ToString("0.###", CultureInfo.InvariantCulture)}");
		sb.AppendLine($"play_list_mode = \"{esc(o.PlayListMode ?? "sequential")}\"");
	}

	static bool parsebool(string s, bool def) {
		if (string.IsNullOrWhiteSpace(s)) return def;
		s = s.Trim();
		if (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1" || s.Equals("yes", StringComparison.OrdinalIgnoreCase))
			return true;
		if (s.Equals("false", StringComparison.OrdinalIgnoreCase) || s == "0" || s.Equals("no", StringComparison.OrdinalIgnoreCase))
			return false;
		return def;
	}

	/// <summary>解析 <c>[[sendfile_device]]</c> 数组表。</summary>
	static List<SendFileDevice> parsesendfiledevices(string text) {
		var list = new List<SendFileDevice>();
		if (string.IsNullOrEmpty(text)) return list;
		SendFileDevice cur = null;
		foreach (var raw in text.Replace("\r\n", "\n").Split('\n')) {
			var line = raw.Trim();
			if (line.Length == 0 || line[0] == '#') continue;
			if (line[0] == '[') {
				cur = null;
				if (line.StartsWith("[[", StringComparison.Ordinal) && line.EndsWith("]]")) {
					var name = line[2..^2].Trim();
					if (name.Equals("sendfile_device", StringComparison.OrdinalIgnoreCase)) {
						cur = new SendFileDevice();
						list.Add(cur);
					}
				}
				continue;
			}
			if (cur == null) continue;
			var eq = line.IndexOf('=');
			if (eq <= 0) continue;
			var key = line[..eq].Trim();
			var val = unquote(striphash(line[(eq + 1)..].Trim()));
			if (key.Equals("id", StringComparison.OrdinalIgnoreCase))
				cur.Id = val;
			else if (key.Equals("name", StringComparison.OrdinalIgnoreCase))
				cur.Name = val;
			else if (key.Equals("token", StringComparison.OrdinalIgnoreCase)
				|| key.Equals("key", StringComparison.OrdinalIgnoreCase))
				cur.Token = val;
		}
		list.RemoveAll(d => d == null || string.IsNullOrWhiteSpace(d.Id));
		return list;
	}

	/// <summary>解析 <c>[[llm]]</c> 数组表。</summary>
	static List<LlmEndpoint> parsellm(string text) {
		var list = new List<LlmEndpoint>();
		if (string.IsNullOrEmpty(text)) return list;
		LlmEndpoint cur = null;
		foreach (var raw in text.Replace("\r\n", "\n").Split('\n')) {
			var line = raw.Trim();
			if (line.Length == 0 || line[0] == '#') continue;
			if (line[0] == '[') {
				cur = null;
				if (line.StartsWith("[[", StringComparison.Ordinal) && line.EndsWith("]]")) {
					var name = line[2..^2].Trim();
					if (name.Equals("llm", StringComparison.OrdinalIgnoreCase)) {
						cur = new LlmEndpoint();
						list.Add(cur);
					}
				}
				continue;
			}
			if (cur == null) continue;
			var eq = line.IndexOf('=');
			if (eq <= 0) continue;
			var key = line[..eq].Trim();
			var val = unquote(striphash(line[(eq + 1)..].Trim()));
			if (key.Equals("name", StringComparison.OrdinalIgnoreCase))
				cur.Name = val;
			else if (key.Equals("url", StringComparison.OrdinalIgnoreCase))
				cur.Url = val;
			else if (key.Equals("key", StringComparison.OrdinalIgnoreCase)
				|| key.Equals("token", StringComparison.OrdinalIgnoreCase))
				cur.Key = val;
			else if (key.Equals("model", StringComparison.OrdinalIgnoreCase))
				cur.Model = val;
			else if (key.Equals("think", StringComparison.OrdinalIgnoreCase)
				|| key.Equals("thinking", StringComparison.OrdinalIgnoreCase)
				|| key.Equals("reasoning_effort", StringComparison.OrdinalIgnoreCase))
				cur.Think = LlmEndpoint.NormThink(val);
		}
		return list;
	}

	/// <summary>极简 TOML：忽略节名，收集 key = value（支持引号字符串与裸值）。</summary>
	static void readdictttsmap(Dictionary<string, string> map, OcrOptions o) {
		if (o.DictTtsMap == null) o.DictTtsMap = DictTts.NewMap();
		DictTts.EnsureMap(o.DictTtsMap);
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var key in map.Keys) {
			const string head = "dict_tts_";
			const string tail = "_engine";
			if (key.Length <= head.Length + tail.Length) continue;
			if (!key.StartsWith(head, StringComparison.OrdinalIgnoreCase)) continue;
			if (!key.EndsWith(tail, StringComparison.OrdinalIgnoreCase)) continue;
			var lang = DictTts.NormLang(key.Substring(head.Length, key.Length - head.Length - tail.Length));
			if (lang.Length == 0 || !seen.Add(lang)) continue;
			if (!o.DictTtsMap.TryGetValue(lang, out var pref) || pref == null) {
				pref = DictTtsLang.Make(DictTts.DefaultEdge(lang));
				o.DictTtsMap[lang] = pref;
			}
			readdicttts(map, lang, pref, DictTts.DefaultEdge(lang));
		}
		DictTts.EnsureMap(o.DictTtsMap);
	}

	static void writedictttsmap(StringBuilder sb, OcrOptions o) {
		var map = o.DictTtsMap ?? DictTts.NewMap();
		foreach (var lang in DictTts.LangsOf(map)) {
			if (!map.TryGetValue(lang, out var pref)) pref = null;
			writedicttts(sb, lang, pref, DictTts.DefaultEdge(lang));
		}
	}

	static void readdicttts(Dictionary<string, string> map, string lang, DictTtsLang pref, string defEdge) {
		if (pref == null) return;
		if (map.TryGetValue("dict_tts_" + lang + "_engine", out var eng))
			pref.Engine = DictTts.NormEngine(eng);
		if (map.TryGetValue("dict_tts_" + lang + "_sapi", out var sapi))
			pref.Sapi = (sapi ?? "").Trim();
		if (map.TryGetValue("dict_tts_" + lang + "_edge", out var edge)) {
			var name = (edge ?? "").Trim();
			if (name.Length > 0) pref.Edge = name;
		}
		if (map.TryGetValue("dict_tts_" + lang + "_onnx", out var onnx))
			pref.Onnx = (onnx ?? "").Trim();
		if (map.TryGetValue("dict_tts_" + lang + "_winrt", out var winrt))
			pref.WinRt = (winrt ?? "").Trim();
		if (map.TryGetValue("dict_tts_" + lang + "_chrome", out var chrome))
			pref.Chrome = (chrome ?? "").Trim();
		if (map.TryGetValue("dict_tts_" + lang + "_rate", out var rate)
			&& double.TryParse(rate, NumberStyles.Float, CultureInfo.InvariantCulture, out var rv))
			pref.Rate = DictTts.NormRate(rv);
		if (string.IsNullOrWhiteSpace(pref.Edge)) pref.Edge = defEdge;
	}

	static void writedicttts(StringBuilder sb, string lang, DictTtsLang pref, string defEdge) {
		if (pref == null) pref = DictTtsLang.Make(defEdge);
		var edge = (pref.Edge ?? "").Trim();
		if (edge.Length == 0) edge = defEdge;
		var rate = DictTts.NormRate(pref.Rate).ToString("0.0#", CultureInfo.InvariantCulture);
		sb.AppendLine($"dict_tts_{lang}_engine = \"{esc(DictTts.NormEngine(pref.Engine))}\"");
		sb.AppendLine($"dict_tts_{lang}_sapi = \"{esc((pref.Sapi ?? "").Trim())}\"");
		sb.AppendLine($"dict_tts_{lang}_winrt = \"{esc((pref.WinRt ?? "").Trim())}\"");
		sb.AppendLine($"dict_tts_{lang}_onnx = \"{esc((pref.Onnx ?? "").Trim())}\"");
		sb.AppendLine($"dict_tts_{lang}_edge = \"{esc(edge)}\"");
		sb.AppendLine($"dict_tts_{lang}_chrome = \"{esc((pref.Chrome ?? "").Trim())}\"");
		sb.AppendLine($"dict_tts_{lang}_rate = {rate}");
	}

	static Dictionary<string, string> parsetoml(string text) {
		var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (string.IsNullOrEmpty(text)) return map;
		foreach (var raw in text.Replace("\r\n", "\n").Split('\n')) {
			var line = raw.Trim();
			if (line.Length == 0 || line[0] == '#' || line[0] == '[') continue;
			var eq = line.IndexOf('=');
			if (eq <= 0) continue;
			var key = line[..eq].Trim();
			if (key.Length == 0) continue;
			map[key] = unquote(striphash(line[(eq + 1)..].Trim()));
		}
		return map;
	}

	/// <summary>去掉引号外的行尾注释。引号里的 # 是内容。</summary>
	static string striphash(string val) {
		if (string.IsNullOrEmpty(val)) return val ?? "";
		var inq = false;
		var escaped = false;
		for (int i = 0; i < val.Length; i++) {
			var c = val[i];
			if (escaped) { escaped = false; continue; }
			if (inq && c == '\\') { escaped = true; continue; }
			if (c == '"') { inq = !inq; continue; }
			if (c == '#' && !inq) return val.Substring(0, i).Trim();
		}
		return val;
	}

	static string unquote(string val) {
		if (val.Length >= 2 && val[0] == '"' && val[val.Length - 1] == '"')
			return val.Substring(1, val.Length - 2).Replace("\\\"", "\"").Replace("\\\\", "\\");
		return val;
	}

	internal static string ParseScalarForTest(string line, string key) {
		var map = parsetoml(line);
		return map.TryGetValue(key, out var v) ? v : null;
	}
}
