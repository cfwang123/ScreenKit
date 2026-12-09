namespace ScreenKit;

public enum OcrDevice {
	/// <summary>NVIDIA CUDA GPU。</summary>
	Gpu,
	/// <summary>Intel 核显等：DirectML 加速。</summary>
	IntelGpu,
	Cpu,
}

public sealed class OcrLine {
	public string Text;
	public float Score;
	public Point2f[] Box; // 四点，顺时针
}

public sealed class OcrResult {
	public List<OcrLine> Lines = new();
	public string FullText => string.Join(Environment.NewLine, Lines.Select(x => x.Text));
	public string DeviceUsed;
	public string ModelLabel;
	public int LoadMs;
	public int InferMs;
	public int Width;
	public int Height;
}

public readonly struct Point2f {
	public readonly float X;
	public readonly float Y;
	public Point2f(float x, float y) { X = x; Y = y; }
	public override string ToString() => $"({X:F1},{Y:F1})";
}

/// <summary>词典某语言的发音。引擎 auto|onnx|sapi|winrt|edge。语速 0.5～2。</summary>
public sealed class DictTtsLang {
	public string Engine = "auto";
	public string Sapi = "";
	public string Edge = "";
	/// <summary>ONNX：模型显示名 + TAB + 发音人 id。</summary>
	public string Onnx = "";
	/// <summary>Windows 语音 id。</summary>
	public string WinRt = "";
	/// <summary>Chrome 发音人名。留空=按语言自动。</summary>
	public string Chrome = "";
	/// <summary>语速倍率，1 为常速。</summary>
	public double Rate = 1;

	public DictTtsLang Clone() => new() {
		Engine = Engine ?? "auto",
		Sapi = Sapi ?? "",
		Edge = Edge ?? "",
		Onnx = Onnx ?? "",
		WinRt = WinRt ?? "",
		Chrome = Chrome ?? "",
		Rate = Rate,
	};

	/// <summary>新建一行时的默认值：引擎 Edge，发音人按语言取。</summary>
	public static DictTtsLang Make(string edge) => new() {
		Engine = DictTts.EDGE,
		Sapi = "",
		Edge = edge ?? "",
		Onnx = "",
		WinRt = "",
		Rate = 1,
	};
}

public sealed class OcrOptions {
	/// <summary>模型包 Id。默认 Windows 系统 OCR（<c>winocr</c>）；ONNX 包为 ocrmodels 子目录名。</summary>
	public string ModelPackId = "winocr";
	/// <summary>变体标题（configs.txt 第一行，如「简体中文 (det-v4)」）。</summary>
	public string ModelVariant = "";
	/// <summary>Windows 系统 OCR 语言（一个 BCP-47，如 zh-Hans-CN）。仅 <c>model_pack=winocr</c> 时使用。</summary>
	public string WinOcrLangs = "";
	/// <summary>解析后的模型包路径（程序目录 ocrmodels/&lt;packId&gt;，由 ModelPackId 推导，非用户配置项）。</summary>
	public string ModelsDir;
	public OcrDevice Device = OcrDevice.Cpu;
	/// <summary>检测边长上限（默认 1024）。只约束 ONNX。Windows OCR 不按它缩小。</summary>
	public int DetLimitSideLen = 1024;
	/// <summary>检测前白边 padding（Umi Rapid 默认 50）。</summary>
	public int DetPadding = 50;
	public float DetThresh = 0.3f;
	public float DetBoxThresh = 0.5f;
	public float DetUnclipRatio = 1.6f;
	public bool DetUseDilation = true;
	public int RecImgH = 48;
	/// <summary>识别基准宽（对应 Rapid rec_img_shape 的 320）；长行会按比例放宽。</summary>
	public int RecMaxWidth = 320;
	/// <summary>识别绝对最大宽，防止超长行爆显存。</summary>
	public int RecAbsMaxWidth = 3200;
	/// <summary>识别批大小（Rapid 默认 6）；1=逐条，结果与批处理在 pad 语义下一致。</summary>
	public int RecBatchNum = 6;
	public bool UseCls = true;
	/// <summary>全局热键，如 Ctrl+Alt+O：前台不是主窗则唤出并置顶，已是主窗则隐藏。空字符串 = 禁用。</summary>
	public string Hotkey = "Ctrl+Alt+O";
	/// <summary>截图标注热键，默认 Ctrl+Alt+Q。空字符串 = 禁用。</summary>
	public string HotkeySnap = "Ctrl+Alt+Q";
	/// <summary>重复上次区域截图热键。默认 Ctrl+Alt+G。空 = 禁用。</summary>
	public string HotkeyScreenSnap = "Ctrl+Alt+G";
	/// <summary>上次区域截图：虚拟屏像素矩形（与 Screen.Bounds 坐标系一致）。宽高 &lt; 1 表示尚无记录。</summary>
	public int SnapLastLeft;
	public int SnapLastTop;
	public int SnapLastWidth;
	public int SnapLastHeight;
	/// <summary>已停用：保留字段避免旧 config 键干扰新逻辑。</summary>
	public int SnapScreenIndex;
	/// <summary>截图识别热键，默认 Ctrl+Alt+W。空字符串 = 禁用。</summary>
	public string HotkeySnapOcr = "Ctrl+Alt+W";
	/// <summary>屏幕画板热键：全屏冻结后标注。默认空 = 禁用。</summary>
	public string HotkeyBoard = "";
	/// <summary>语音输入热键：开始/结束听写并注入焦点窗口。默认 Ctrl+Alt+V。空 = 禁用。</summary>
	public string HotkeyVoiceInput = "Ctrl+Alt+V";
	/// <summary>系统实时字幕热键：开始/结束桌面流式字幕。默认 Ctrl+Alt+B。空 = 禁用。</summary>
	public string HotkeyLiveCaption = "Ctrl+Alt+B";
	/// <summary>翻译小窗热键：呼出/隐藏。默认 Ctrl+Alt+T。空 = 禁用。</summary>
	public string HotkeyTranslate = "Ctrl+Alt+T";
	/// <summary>切换截图复制方式（图片 → 文件 → 路径）。默认 Ctrl+Alt+P。空 = 禁用。</summary>
	public string HotkeySnapCopy = "Ctrl+Alt+P";
	/// <summary>词典页热键：前台不是主窗则唤出、置顶并切到词典；已是主窗则隐藏。默认空 = 不注册。</summary>
	public string HotkeyDict = "";
	/// <summary>划词浮窗：其它程序里拖选或双击时弹出查词浮窗。默认关。</summary>
	public bool DictSelBar;
	/// <summary>划词浮窗上次宽高（DIP）。0 = 按内容。</summary>
	public int SelBarW;
	public int SelBarH;
	/// <summary>切换划词浮窗。默认空 = 不注册。</summary>
	public string HotkeyDictSel = "";
	/// <summary>在浏览器打开 web 工具主页。默认 Ctrl+Alt+H。空 = 禁用。</summary>
	public string HotkeyWebHome = "Ctrl+Alt+H";
	/// <summary>文档查看器：打开或关闭。默认空 = 不注册。</summary>
	public string HotkeyMdRead = "";
	/// <summary>符号输入面板：呼出/隐藏，不抢焦点。默认 Ctrl+Alt+4。空 = 不注册。</summary>
	public string HotkeySymbol = "Ctrl+Alt+4";
	/// <summary>输入法切换语言，轮到末尾后关闭。默认 Ctrl+`。</summary>
	public string HotkeyImeCycle = "Ctrl+`";
	/// <summary>输入法切到五笔；已经是五笔就关闭输入。默认 Ctrl+Alt+1。</summary>
	public string HotkeyImeWubi = "Ctrl+Alt+1";
	/// <summary>输入法切到日语；已经是日语就关闭输入。默认 Ctrl+Alt+2。</summary>
	public string HotkeyImeJa = "Ctrl+Alt+2";
	/// <summary>输入法切到韩语；已经是韩语就关闭输入。默认 Ctrl+Alt+3。</summary>
	public string HotkeyImeKo = "Ctrl+Alt+3";
	/// <summary>输入法切到关闭，按键交给当前窗口。默认 Ctrl+Alt+4。</summary>
	public string HotkeyImeOff = "Ctrl+Alt+4";
	/// <summary>上次使用的输入法：wubi / ja / ko。</summary>
	public string ImeLang = "ko";
	/// <summary>启用五笔。禁用后切换循环跳过，Ctrl+Alt+1 也不切过去。</summary>
	public bool ImeWubiOn = true;
	/// <summary>启用日语。禁用后切换循环跳过，Ctrl+Alt+2 也不切过去。</summary>
	public bool ImeJaOn = true;
	/// <summary>启用韩语。禁用后切换循环跳过，Ctrl+Alt+3 也不切过去。</summary>
	public bool ImeKoOn = true;
	/// <summary>五笔候选用繁体。</summary>
	public bool ImeTrad;
	/// <summary>五笔候选里带生僻字（词库里没有词频的字词）。</summary>
	public bool ImeRare;
	/// <summary>gVim 下按 Vim 模式自动切英文/恢复插入记忆。</summary>
	public bool ImeGvimMode = true;
	/// <summary>自动按键开始/停止。默认 F6。空 = 只能用窗口里的按钮。</summary>
	public string AutoKeyHotkey = "F6";
	/// <summary>key / left / right / middle。</summary>
	public string AutoKeyMode = "key";
	/// <summary>mode=key 时连续发送的按键，如 Space、Ctrl+V。</summary>
	public string AutoKeyKey = "Space";
	/// <summary>发送间隔，毫秒。20～60000，默认 200。</summary>
	public int AutoKeyIntervalMs = 200;
	/// <summary>词典一次列出的条数。1～4000，默认 1000。</summary>
	public int DictLimit = 1000;
	/// <summary>词典数据库空闲多少分钟后关闭。默认 1。0 表示不自动关闭。</summary>
	public int DictDbHoldMin = 1;
	/// <summary>词典发音，按语言。中日韩英始终在表里。与语音合成页无关。</summary>
	public Dictionary<string, DictTtsLang> DictTtsMap = DictTts.NewMap();
	/// <summary>是否启用 HTTP 识图 API（Umi 风格）。</summary>
	public bool HttpEnabled = true;
	/// <summary>允许局域网访问。关闭时 HTTP 只听 127.0.0.1。</summary>
	public bool HttpLan = true;
	/// <summary>状态栏与诊断里显示的监听地址。</summary>
	public string HttpShowHost() => HttpLan ? "0.0.0.0" : "127.0.0.1";
	/// <summary>HTTP 端口，默认与 Umi-OCR 一致 1224。</summary>
	public int HttpPort = 1224;
	/// <summary>长连接（Keep-Alive）空闲最多保持几秒。0 表示每个请求处理完就断开。默认 10。</summary>
	public int HttpKeepAlive = 10;
	/// <summary>局域网文件传输服务（手机 App）。</summary>
	public bool SendFileEnabled = true;
	/// <summary>旧字段，文件传输 HTTP 已与 HttpPort 共用；仅测试单独起服务时使用。</summary>
	public int SendFilePort = 1224;
	/// <summary>UDP 发现端口。</summary>
	public int SendFileUdpPort = 17531;
	/// <summary>局域网显示名；空则用机器名。</summary>
	public string SendFileName = "";
	/// <summary>本机稳定 id，供手机记住电脑。</summary>
	public string SendFilePcId = "";
	/// <summary>已配对手机。</summary>
	public List<SendFileDevice> SendFileDevices = new();
	/// <summary>网页文件管理登录密码；空则启动时自动生成。</summary>
	public string SendFileWebPass = "";
	/// <summary>手机/网页拍照上传：jpg 或 png。</summary>
	public string PhotoFmt = "jpg";
	/// <summary>拍照 JPG 质量 1–100。</summary>
	public int PhotoJpgQuality = 60;
	/// <summary>拍照是否限制较短边（超过则等比缩小，不放大）。</summary>
	public bool PhotoLimitSize = true;
	/// <summary>拍照较短边上限（像素）。宽高里较小的一边不超过此值。</summary>
	public int PhotoMaxPx = 2000;
	/// <summary>局域网投屏接收（UDP 17531 发现 / HTTP /cast 媒体）。</summary>
	public bool CastRecvEnabled = true;	/// <summary>USB 配件主机（AOA）。关闭时不拉起助手；开启后 2 分钟无连接会自动关掉。</summary>
	public bool CastUsbAccessory;
	/// <summary>投屏画质档名（流畅 540p / 均衡 720p / 高清 1080p）。</summary>
	public string CastQuality = "均衡 720p";
	/// <summary>投屏是否发送声音。</summary>
	public bool CastAudio = true;
	/// <summary>投屏声音来源：Speakers / Mic / MicAndSpeakers。</summary>
	public string CastAudioSrc = "Speakers";
	/// <summary>画面窗铺满（fill）或适应（fit）。</summary>
	public bool CastViewFill;
	/// <summary>最近投屏目标，name|ip|port 用分号分隔，最新在前。</summary>
	public string CastRecent = "";
	/// <summary>投屏页输出最大宽（等比进框，不放大）。</summary>
	public int CastMaxW = 1000;
	/// <summary>投屏页输出最大高（等比进框，不放大）。</summary>
	public int CastMaxH = 1000;
	/// <summary>
	/// 服务模式：启动/改参后立即预热引擎并常驻，不按空闲时间卸载。
	/// 关闭时保持懒加载（改参后丢弃，下次识别再加载），并按 <see cref="OnnxUnloadMin"/> 空闲卸载。
	/// </summary>
	public bool ServiceMode = false;
	/// <summary>
	/// ONNX / Sherpa 会话空闲多少分钟后卸载。默认 5。0 = 不自动卸载。
	/// 服务模式开启时忽略此项。
	/// </summary>
	public int OnnxUnloadMin = OnnxIdle.DefaultMin;
	/// <summary>PDF 导出时叠加不可见文字层（可检索/可复制）。</summary>
	public bool PdfInvisibleText = true;
	/// <summary>
	/// PDF 光栅化 DPI（仅内部识别用，非页面物理尺寸）。
	/// 导出页大小按原 PDF 页面比例还原；界面不再暴露此项。
	/// </summary>
	public int PdfDpi = 150;
	/// <summary>系统诊断日志：log/capture.log 与录屏 log/record_*.log，默认关闭。</summary>
	public bool CaptureLog = false;
	/// <summary>LLM 请求日志：log/llm.log，默认关闭（勿把含 key 的日志提交公开仓库）。</summary>
	public bool LlmLog = false;
	/// <summary>
	/// 截图历史（screenshots/）保留天数。默认 3；0 = 不限（不自动删除）。
	/// 启动时以及之后每 24 小时后台清理，截图保存与改设置时不删。
	/// </summary>
	public int ScreenshotKeepDays = 3;
	/// <summary>截图保存格式：png / jpg（默认 jpg）。</summary>
	public string ScreenshotFormat = "jpg";
	/// <summary>JPG 质量 1–100（仅 format=jpg 时生效；默认 60）。</summary>
	public int ScreenshotJpgQuality = 60;
	/// <summary>是否限制截图保存较短边（超过则等比缩小，不放大）。</summary>
	public bool ScreenshotShortEnabled = false;
	/// <summary>截图较短边上限（像素）。宽高里较小的一边不超过此值。</summary>
	public int ScreenshotShortPx = 1080;
	/// <summary>
	/// 截图保存目录。空 = 有 D 盘时 D:/s/，否则程序目录下 screenshots/。
	/// screenshots 仍表示程序旁的目录。
	/// </summary>
	public string ScreenshotDir = "";
	/// <summary>截图文件名格式。默认 dd_##。#### 为序号，rrr 为随机数字。</summary>
	public string ScreenshotName = ImageUtil.ScreenshotNameDefault;
	/// <summary>图片格式转换：目标格式 jpg / png / png8 / bmp（默认 jpg）。png8 为调色板 PNG。</summary>
	public string ImgConvFormat = "jpg";
	/// <summary>PNG 调色板颜色数：2/4/8/16/32/64/128/256（默认 256）。</summary>
	public int ImgConvPngColors = 256;
	/// <summary>图片格式转换 JPG 质量 1–100（默认 60）。</summary>
	public int ImgConvJpgQuality = 60;
	/// <summary>图片格式转换是否限制较短边（超过则等比缩小，不放大）。</summary>
	public bool ImgConvShortEnabled = false;
	/// <summary>较短边上限（像素）。宽高里较小的一边不超过此值。</summary>
	public int ImgConvShortPx = 1080;
	/// <summary>由 ImgConvOutMode 是否为 beside 得出。</summary>
	public bool ImgConvOutBeside = true;
	/// <summary>beside / other / replace / recycle。</summary>
	public string ImgConvOutMode = "beside";
	/// <summary>图片格式转换自定义输出目录。</summary>
	public string ImgConvOutDir = "";
	/// <summary>true = 图片（缩略图）视图；false = 列表。</summary>
	public bool ImgConvThumbView = true;
	/// <summary>文件同步接收目录：true = 缩略图；false = 列表。</summary>
	public bool SfBrowseThumbView = false;
	/// <summary>压缩后体积仍 ≥ 原图该比例时用原图（旋转/缩放除外）。</summary>
	public bool ImgConvKeepOrigEnabled = true;
	/// <summary>用原图的体积阈值，百分数，默认 80（100KB 原图则 ≥80KB 用原图）。</summary>
	public int ImgConvKeepOrigPct = 80;
	/// <summary>视频批量转换：mp4 / mkv / webm。</summary>
	public string VidConvFormat = "mp4";
	/// <summary>视频编码：x264 / x265。WebM 仍用 VP9。</summary>
	public string VidConvCodec = "x265";
	/// <summary>视频 CRF。x264 / x265 为 0–51，WebM 为 0–63，默认 40。</summary>
	public int VidConvCrf = 40;
	/// <summary>视频是否限制较短边（超过则等比缩小，不放大）。</summary>
	public bool VidConvShortEnabled = true;
	/// <summary>视频较短边上限（像素），默认 480。</summary>
	public int VidConvShortPx = 480;
	/// <summary>视频帧率上限，超过则降帧；0 表示不限制，默认 20。</summary>
	public int VidConvFps = 20;
	/// <summary>优先用硬件编码（NVENC / QSV），失败自动回退 CPU。</summary>
	public bool VidConvHw = false;
	/// <summary>转换时保留声音。</summary>
	public bool VidConvAudio = true;
	/// <summary>音频码率 kbps，8–512，默认 64。</summary>
	public int VidConvAudioKbps = 64;
	/// <summary>MD 阅读器主题：light / dark / sepia / green / night（见 MdRead.Themes）。</summary>
	public string MdReadTheme = "light";
	/// <summary>音频采样率 Hz，默认 22050。</summary>
	public int VidConvAudioHz = 22050;
	/// <summary>压成单声道。未勾选时保留源声道数。默认单声道。</summary>
	public bool VidConvAudioMono = true;
	/// <summary>beside / other / replace / recycle。</summary>
	public string VidConvOutMode = "beside";
	/// <summary>视频转换自定义输出目录。</summary>
	public string VidConvOutDir = "";
	/// <summary>视频转 GIF 输出帧率，默认 8。</summary>
	public int VidGifFps = 8;
	/// <summary>调色板颜色数 32/64/128/256，默认 128。</summary>
	public int VidGifColors = 128;
	/// <summary>GIF 是否限制较短边。</summary>
	public bool VidGifShortEnabled = true;
	/// <summary>GIF 较短边，默认 480。</summary>
	public int VidGifShortPx = 480;
	/// <summary>快速复制线程数，1–32，默认 8。</summary>
	public int FastCopyWorkers = 8;
	/// <summary>同名文件：overwrite / skip / rename。</summary>
	public string FastCopyConflict = "overwrite";
	/// <summary>copy、move、symlink 或 hardlink。</summary>
	public string FastCopyMode = "copy";
	/// <summary>密码生成器上次设置。</summary>
	public int PwLen = 6;
	public int PwCount = 10;
	public bool PwLower = true;
	public bool PwUpper;
	public bool PwDigit = true;
	public bool PwSymbol;
	public bool PwNoAmbiguous;
	public bool PwEachClass;
	/// <summary>true 时随机密码只用 <see cref="PwCharset"/>。</summary>
	public bool PwCustom;
	public string PwCharset = "";
	/// <summary>单词译音所用 LLM 显示名；空则回退翻译/对话/润色所选。</summary>
	public string PwLexLlm = "";
	/// <summary>截图完成时复制为图片（与 AsFile / AsPath 三选一）。</summary>
	public bool SnapCopyAsImage = true;
	/// <summary>截图完成时复制为文件 FileDrop（与 AsImage / AsPath 三选一）。</summary>
	public bool SnapCopyAsFile = false;
	/// <summary>截图完成时复制文件完整路径文本（与 AsImage / AsFile 三选一）。</summary>
	public bool SnapCopyAsPath = false;
	/// <summary>截图标注上次工具：none / rect / ellipse / line / arrow / text。默认矩形。</summary>
	public string SnapAnnTool = "rect";
	/// <summary>截图标注上次颜色 #RRGGBB。默认微信红。</summary>
	public string SnapAnnColor = "#FA5151";
	/// <summary>截图标注上次线粗。</summary>
	public double SnapAnnThick = 3;
	/// <summary>截图标注上次字号。</summary>
	public double SnapAnnFont = 18;
	/// <summary>界面语言：zh / en。</summary>
	public string UiLang = "zh";
	/// <summary>启动后隐藏到托盘：不调用 Show，主窗口不显示也不闪一下；热键和托盘照常可用。</summary>
	public bool StartHidden = false;
	/// <summary>开发者配置：保留 web/tools 里合并前的工具脚本。发布包不带 config.toml，按 false 处理。</summary>
	public bool Dev = false;
	/// <summary>功能模块是否启用。与对应 Tab 开关一起由「功能开关」写入。关闭后隐藏页面，停用热键、托盘并释放已加载模型；HTTP 接口由 web/接口 的模块开关单独控制。</summary>
	public bool ModOcr = true;
	public bool ModTts = true;
	public bool ModAsr = true;
	public bool ModTranslate = true;
	public bool ModChat = false;
	public bool ModFace = true;
	public bool ModDict = true;
	/// <summary>媒体播放器形态：normal（窗口）/ fullscreen（全屏播放页）。</summary>
	public string PlayMode = "normal";
	public double PlayVolume = 0.8;
	public bool PlaySubOn = true;
	public string PlaySubFont = "Microsoft YaHei UI";
	public int PlaySubSize = 32;
	public string PlaySubOutline = "#CC000000";
	public int PlaySubBottom = 48;
	public string PlayKaraMode = "sweep";
	public string PlayKaraSung = "#FFFFD84D";
	public string PlayKaraUnsung = "#B0FFFFFF";
	public int PlayKaraFeather;
	/// <summary>点字幕播放时，声音前后各多放多少秒。默认 0。</summary>
	public double PlayClipLead;
	public string PlayListMode = "sequential";
	/// <summary>HTTP 各模块。关闭后该路径返回未启用。总开关 HttpEnabled 优先。</summary>
	public bool HttpOcr = true;
	public bool HttpTts = true;
	public bool HttpAsr = true;
	public bool HttpTranslate = true;
	public bool HttpChat = true;
	public bool HttpFace = true;
	/// <summary>WebSocket /rtsp 转发。关闭后不接收该请求。</summary>
	public bool HttpRtsp = true;
	/// <summary>功能开关：页面是否显示。识别、语音、翻译、对话、人脸、词典与 mod_* 同时关闭。文件同步和投屏同时停服务。</summary>
	public bool TabOcrVisible = true;
	public bool TabTtsVisible = true;
	public bool TabAsrVisible = true;
	public bool TabChatVisible = false;
	public bool TabLlmLogVisible = false;
	public bool TabTranslateVisible = true;
	public bool TabFaceVisible = true;
	public bool TabHttpVisible = false;
	public bool TabSendFileVisible = true;
	public bool TabCastVisible = true;
	public bool TabDictVisible = true;
	/// <summary>FTP 服务页是否显示。隐藏时同时停服务。</summary>
	public bool TabFtpSrvVisible = false;
	/// <summary>工具页是否显示。只隐藏页面，不影响菜单和托盘。</summary>
	public bool TabToolsVisible = true;
	/// <summary>工具页收藏的卡片 id，逗号分隔。没有这张卡片的 id 读入时丢掉。</summary>
	public string ToolFav = "";

	/// <summary>FTP 服务端。默认关闭，端口 21，根目录为程序目录下 ftproot\；用户名留空表示匿名。</summary>
	public bool FtpSrvEnabled;
	public int FtpSrvPort = 21;
	public string FtpSrvRoot = "";
	public string FtpSrvUser = "";
	public string FtpSrvPass = "";

	/// <summary>TFTP 服务端。与 FTP 共用根目录和用户名密码；默认关闭，端口 69。</summary>
	public bool TftpEnabled;
	public int TftpPort = 69;

	/// <summary>TFTP 选项。目录沿用 FTP 的设置，用户参数对 TFTP 无效（协议本身没有登录）。</summary>
	public TftpOptions TftpOpts() => new() {
		Enabled = TftpEnabled,
		Port = TftpPort,
		Root = FtpSrvRoot,
	};

	/// <summary>把配置里的字段收成一个服务选项对象。</summary>
	public FtpSrvOptions FtpSrvOpts() => new() {
		Enabled = FtpSrvEnabled,
		Port = FtpSrvPort,
		Root = FtpSrvRoot,
		User = FtpSrvUser,
		Pass = FtpSrvPass,
	};

	/// <summary>隐藏的功能页同时关掉模块。文件同步和投屏同时停服务。</summary>
	public void ApplyFeatureOff() {
		if (!TabOcrVisible) ModOcr = false;
		if (!TabTtsVisible) ModTts = false;
		if (!TabAsrVisible) ModAsr = false;
		if (!TabChatVisible) ModChat = false;
		if (!TabTranslateVisible) ModTranslate = false;
		if (!TabFaceVisible) ModFace = false;
		if (!TabDictVisible) ModDict = false;
		if (!TabSendFileVisible) SendFileEnabled = false;
		if (!TabCastVisible) CastRecvEnabled = false;
		if (!TabFtpSrvVisible) FtpSrvEnabled = false;
	}

	/// <summary>启动时自动检查更新的间隔（天）。默认 7；0 = 不自动检查。菜单「检查更新」不受限。</summary>
	public int UpdateCheckDays = 7;
	/// <summary>自建更新服务器根地址。空则仍查询 GitHub Releases。</summary>
	public string UpdateUrl = "";
	/// <summary>上次成功查询更新的 UTC unix 秒；0 = 从未检查。</summary>
	public long LastUpdateCheckUnix;
	/// <summary>访问 GitHub 等非中国站点时使用 HTTP 代理。true 仅表示手动地址。</summary>
	public bool HttpProxyEnabled;
	/// <summary>代理地址，如 127.0.0.1:7897。</summary>
	public string HttpProxyAddr = "127.0.0.1:7897";
	/// <summary>system 跟随系统；manual 手动地址；off 不用代理。</summary>
	public string HttpProxyMode = "system";
	/// <summary>OCR 页叠字翻译目标语言：空=不翻译；zh / en / ja / ko。</summary>
	public string OcrTranslateLang = "";
	/// <summary>是否已弹出过首次「安装功能」向导（false = 下次启动仍提示）。</summary>
	public bool InstallPromptDone;
	/// <summary>录屏编码参数。</summary>
	public RecordOptions Record = new();
	/// <summary>GIF 录屏参数（低帧率、无声）。</summary>
	public GifOptions GifRecord = new();
	/// <summary>主窗宽度（DIP）；≤0 表示用默认。</summary>
	public double WinW;
	/// <summary>主窗高度（DIP）。</summary>
	public double WinH;
	/// <summary>主窗 Left（DIP）。</summary>
	public double WinL;
	/// <summary>主窗 Top（DIP）。</summary>
	public double WinT;
	/// <summary>启动时是否最大化。</summary>
	public bool WinMax;

	// ─── TTS 上次参数（config.toml [tts]） ───
	/// <summary>Sapi / WinRt / Edge / Chrome / Sherpa。空表示启动时有 Windows 语音用 WinRT，否则 Edge。</summary>
	public string TtsEngine = "";
	/// <summary>chrome.exe 完整路径。空则自动查找。</summary>
	public string ChromeExe = "";
	/// <summary>Chrome 朗读空闲多少秒后关闭。0 表示不自动关。</summary>
	public int ChromeIdleSec = 60;
	/// <summary>Auto / Gpu / Cpu / Igpu。</summary>
	public string TtsCompute = "Auto";
	/// <summary>模型目录名（DisplayName）。</summary>
	public string TtsModel = "";
	/// <summary>发音人 Name 或 SAPI Voice.Name。</summary>
	public string TtsVoice = "";
	/// <summary>筛选：语言码（zh / en / ko / vi 等），空=全部。</summary>
	public string TtsLangFilter = "";
	/// <summary>筛选：male / female / 空=全部。</summary>
	public string TtsGenderFilter = "";
	/// <summary>语速 0.5～2.0。</summary>
	public double TtsRate = 1.0;
	/// <summary>SAPI 音量 0～100。</summary>
	public int TtsVolume = 100;
	/// <summary>导出 MP3 码率 kbps。</summary>
	public int TtsKbps = 192;

	// ─── ASR 上次参数（config.toml [asr]） ───
	/// <summary>离线/字幕 ASR 模型目录名。</summary>
	public string AsrModel = "";
	/// <summary>流式语音输入 ASR 模型目录名。</summary>
	public string AsrModelStream = "";
	/// <summary>Auto / Gpu / Cpu / Igpu。</summary>
	public string AsrCompute = "Auto";
	/// <summary>SenseVoice 语言：auto / zh / en / ja / ko / yue。</summary>
	public string AsrLang = "auto";
	/// <summary>SenseVoice 逆文本归一化（标点）。</summary>
	public bool AsrItn = true;
	/// <summary>录音/实时字幕声音来源：Mic / System / MicAndSystem。</summary>
	public string AsrAudioSource = "Mic";
	/// <summary>桌面实时字幕 OSD 样式。</summary>
	public AsrCaptionStyle AsrCaption = new();
	/// <summary>语音输入：stream 流式边说边出 / offline 整段录音，停止后一次性输出。</summary>
	public string AsrVoiceMode = "stream";
	/// <summary>语音输入是否走 LLM 润色（需在 LLM 列表中选中填了 URL 与模型 id 的接口）。</summary>
	public bool AsrVoicePolish = true;
	/// <summary>语音输入句末自动补「，」，成句即润色并输出。</summary>
	public bool AsrVoiceSplit = true;
	/// <summary>自动分句间隔（秒）：静音达到此时长才切一句。默认 5，范围 1–30。连续说话不切。</summary>
	public int AsrVoiceSplitSec = 5;
	/// <summary>实时字幕：stream 流式 / offline 离线（静音切句后识别）。</summary>
	public string AsrLiveMode = "stream";
	/// <summary>实时字幕是否走 LLM 润色（每句完成后；需所选 LLM 填了 URL 与模型 id）。</summary>
	public bool AsrLivePolish = false;
	/// <summary>实时字幕润色后（或未润色的成句）自动补句末「，」。</summary>
	public bool AsrLiveSplit = true;
	/// <summary>OpenAI 兼容接口列表（config.toml <c>[[llm]]</c>）。</summary>
	public List<LlmEndpoint> LlmList = new();
	/// <summary>语音润色选用的 LLM 显示名称（空则用列表第一项）。</summary>
	public string AsrLlm = "";
	/// <summary>润色系统提示词；空则用默认。</summary>
	public string AsrLlmPrompt = DefaultAsrLlmPromptZh;
	/// <summary>LLM 对话选用的接口显示名称（空则用润色所选 / 列表第一项）。</summary>
	public string ChatLlm = "";
	/// <summary>对话系统提示词；空则用默认。</summary>
	public string ChatLlmPrompt = DefaultChatLlmPromptZh;
	/// <summary>LLM 对话是否启用简单 Agent 工具（搜索 / tmp/llm 读写 / 脚本）。</summary>
	public bool ChatAgent = true;
	/// <summary>LLM 对话助手回复后是否自动 TTS 朗读。</summary>
	public bool ChatAutoTts = true;

	/// <summary>离线听写润色默认提示词（中文）。</summary>
	public const string DefaultAsrLlmPromptZh =
		"请润色以下语音识别文本：纠正错别字和明显识别错误，补全标点，保持原意与口语，不要扩写、不要解释、不要加引号。只输出润色后的正文。";
	/// <summary>离线听写润色默认提示词（英文）。</summary>
	public const string DefaultAsrLlmPromptEn =
		"Polish the following speech-recognition transcript: fix typos and obvious recognition errors, add punctuation, keep the original meaning and spoken style. Do not expand, explain, or add quotation marks. Output only the polished text.";
	/// <summary>兼容旧名：中文默认。</summary>
	public const string DefaultAsrLlmPrompt = DefaultAsrLlmPromptZh;
	/// <summary>按当前界面语言取润色默认提示词。</summary>
	public static string DefaultPolishPrompt() =>
		Loc.IsEn ? DefaultAsrLlmPromptEn : DefaultAsrLlmPromptZh;

	/// <summary>LLM 对话默认提示词（中文）。</summary>
	public const string DefaultChatLlmPromptZh =
		"你是 ScreenKit 里的助手。用用户使用的语言简洁回答。不要编造本机路径、密钥或未提供的事实。";
	/// <summary>LLM 对话默认提示词（英文）。</summary>
	public const string DefaultChatLlmPromptEn =
		"You are an assistant in ScreenKit. Reply concisely in the user's language. Do not invent local paths, secrets, or facts that were not provided.";
	/// <summary>按当前界面语言取对话默认提示词。</summary>
	public static string DefaultChatLlmPrompt() =>
		Loc.IsEn ? DefaultChatLlmPromptEn : DefaultChatLlmPromptZh;

	// ─── 翻译（config.toml [translate]） ───
	/// <summary>Auto / Gpu / Cpu / Igpu（Opus-MT 进程内 ONNX）。</summary>
	public string TranslateCompute = "Auto";
	/// <summary>翻译用 LLM 显示名称；空则走本地 ONNX。</summary>
	public string TranslateLlm = "";
	/// <summary>LLM 翻译系统提示词；空则用默认。<c>{src}</c>/<c>{dst}</c> 替换为语言名。</summary>
	public string TranslateLlmPrompt = DefaultTranslateLlmPromptZh;
	/// <summary>LLM 一批翻译的条数（1–<see cref="TranslateLlmBatchMax"/>，默认 8）。</summary>
	public int TranslateLlmBatch = 8;
	/// <summary>一批翻译条数上限。</summary>
	public const int TranslateLlmBatchMax = 64;
	/// <summary>「自动」互译的母语：原文不是它时译成它。默认 zh。</summary>
	public string TranslateAutoNative = TrLang.Zh;
	/// <summary>「自动」互译的学习语言：原文是母语时译成它。默认 en。</summary>
	public string TranslateAutoLearn = TrLang.En;

	/// <summary>自动互译的两个语言（已规范化、保证不相同）。</summary>
	public void AutoTranslatePair(out string native, out string learn) =>
		TrLang.NormalizeAuto(TranslateAutoNative, TranslateAutoLearn, out native, out learn);

	/// <summary>LLM 翻译默认提示词（中文）。</summary>
	public const string DefaultTranslateLlmPromptZh =
		"请将用户给出的文本翻译为{dst}。忠实原文，不要扩写、不要解释、不要加引号。只输出译文。";
	/// <summary>LLM 翻译默认提示词（英文）。</summary>
	public const string DefaultTranslateLlmPromptEn =
		"Translate the user's text to {dst}. Stay faithful to the original. Do not expand, explain, or add quotation marks. Output only the translation.";
	/// <summary>兼容旧名：中文默认。</summary>
	public const string DefaultTranslateLlmPrompt = DefaultTranslateLlmPromptZh;
	/// <summary>按当前界面语言取翻译默认提示词。</summary>
	public static string DefaultTranslatePrompt() =>
		Loc.IsEn ? DefaultTranslateLlmPromptEn : DefaultTranslateLlmPromptZh;

	// ─── 人脸识别（config.toml [face]） ───
	/// <summary>Auto / Gpu / Cpu / Igpu。</summary>
	public string FaceCompute = "Auto";
	public string FaceDetModel = "";
	public string FaceRegModel = "";
	public string FaceLmkModel = "";
	public string FaceAttrModel = "";
	/// <summary>判定同一人的余弦相似度阈值。</summary>
	public float FaceThreshold = 0.5f;

	/// <summary>深拷贝，供 HTTP / 设置窗后台线程使用。</summary>
	public OcrOptions Clone() => new() {
		ModelPackId = ModelPackId,
		ModelVariant = ModelVariant,
		WinOcrLangs = WinOcrLangs ?? "",
		ModelsDir = ModelsDir,
		Device = Device,
		DetLimitSideLen = DetLimitSideLen,
		DetPadding = DetPadding,
		DetThresh = DetThresh,
		DetBoxThresh = DetBoxThresh,
		DetUnclipRatio = DetUnclipRatio,
		DetUseDilation = DetUseDilation,
		RecImgH = RecImgH,
		RecMaxWidth = RecMaxWidth,
		RecAbsMaxWidth = RecAbsMaxWidth,
		RecBatchNum = RecBatchNum,
		UseCls = UseCls,
		Hotkey = Hotkey,
		HotkeySnap = HotkeySnap,
		HotkeyScreenSnap = HotkeyScreenSnap ?? "",
		SnapLastLeft = SnapLastLeft,
		SnapLastTop = SnapLastTop,
		SnapLastWidth = SnapLastWidth,
		SnapLastHeight = SnapLastHeight,
		SnapScreenIndex = SnapScreenIndex,
		HotkeySnapOcr = HotkeySnapOcr,
		HotkeyBoard = HotkeyBoard,
		HotkeyVoiceInput = HotkeyVoiceInput,
		HotkeyLiveCaption = HotkeyLiveCaption,
		HotkeyTranslate = HotkeyTranslate,
		HotkeySnapCopy = HotkeySnapCopy,
		HotkeyDict = HotkeyDict,
		DictSelBar = DictSelBar,
		SelBarW = SelBarW,
		SelBarH = SelBarH,
		HotkeyDictSel = HotkeyDictSel ?? "",
		HotkeyWebHome = HotkeyWebHome ?? "",
		HotkeyMdRead = HotkeyMdRead ?? "",
		HotkeySymbol = HotkeySymbol ?? "",
		HotkeyImeCycle = HotkeyImeCycle ?? "",
		HotkeyImeWubi = HotkeyImeWubi ?? "",
		HotkeyImeJa = HotkeyImeJa ?? "",
		HotkeyImeKo = HotkeyImeKo ?? "",
		HotkeyImeOff = HotkeyImeOff ?? "",
		ImeLang = string.IsNullOrWhiteSpace(ImeLang) ? "ko" : ImeLang,
		ImeWubiOn = ImeWubiOn,
		ImeJaOn = ImeJaOn,
		ImeKoOn = ImeKoOn,
		ImeTrad = ImeTrad,
		ImeRare = ImeRare,
		ImeGvimMode = ImeGvimMode,
		AutoKeyHotkey = AutoKeyHotkey ?? "",
		AutoKeyMode = string.IsNullOrWhiteSpace(AutoKeyMode) ? "key" : AutoKeyMode,
		AutoKeyKey = string.IsNullOrWhiteSpace(AutoKeyKey) ? "Space" : AutoKeyKey,
		AutoKeyIntervalMs = AutoKeyIntervalMs,
		DictLimit = DictLimit,
		DictDbHoldMin = DictDbHoldMin,
		DictTtsMap = DictTts.CopyMap(DictTtsMap),
		HttpEnabled = HttpEnabled,
		HttpLan = HttpLan,
		HttpPort = HttpPort,
		SendFileEnabled = SendFileEnabled,
		SendFilePort = SendFilePort,
		SendFileUdpPort = SendFileUdpPort,
		SendFileName = SendFileName ?? "",
		SendFilePcId = SendFilePcId ?? "",
		SendFileDevices = (SendFileDevices ?? new List<SendFileDevice>())
			.Where(x => x != null).Select(x => x.Clone()).ToList(),
		SendFileWebPass = SendFileWebPass ?? "",
		PhotoFmt = PhotoFmt ?? "jpg",
		PhotoJpgQuality = PhotoJpgQuality,
		PhotoLimitSize = PhotoLimitSize,
		PhotoMaxPx = PhotoMaxPx,
		CastRecvEnabled = CastRecvEnabled,
		CastUsbAccessory = CastUsbAccessory,
		CastQuality = CastQuality ?? "均衡 720p",
		CastAudio = CastAudio,
		CastAudioSrc = string.IsNullOrWhiteSpace(CastAudioSrc) ? "Speakers" : CastAudioSrc,
		CastViewFill = CastViewFill,
		CastRecent = CastRecent ?? "",
		CastMaxW = CastMaxW,
		CastMaxH = CastMaxH,
		ServiceMode = ServiceMode,
		OnnxUnloadMin = OnnxUnloadMin,
		PdfInvisibleText = PdfInvisibleText,
		PdfDpi = PdfDpi,
		CaptureLog = CaptureLog,
		LlmLog = LlmLog,
		ScreenshotKeepDays = ScreenshotKeepDays,
		ScreenshotFormat = ScreenshotFormat ?? "jpg",
		ScreenshotJpgQuality = ScreenshotJpgQuality,
		ScreenshotShortEnabled = ScreenshotShortEnabled,
		ScreenshotShortPx = ScreenshotShortPx,
		ScreenshotDir = ScreenshotDir ?? "",
		ScreenshotName = string.IsNullOrWhiteSpace(ScreenshotName)
			? ImageUtil.ScreenshotNameDefault : ScreenshotName,
		ImgConvFormat = ImgConvFormat ?? "jpg",
		ImgConvPngColors = ImgConvPngColors,
		ImgConvJpgQuality = ImgConvJpgQuality,
		ImgConvShortEnabled = ImgConvShortEnabled,
		ImgConvShortPx = ImgConvShortPx,
		ImgConvOutBeside = ImgConvOutBeside,
		ImgConvOutMode = ImgConvOutMode ?? "beside",
		ImgConvOutDir = ImgConvOutDir ?? "",
		ImgConvThumbView = ImgConvThumbView,
		SfBrowseThumbView = SfBrowseThumbView,
		ImgConvKeepOrigEnabled = ImgConvKeepOrigEnabled,
		ImgConvKeepOrigPct = ImgConvKeepOrigPct,
		VidConvFormat = VidConvFormat ?? "mp4",
		VidConvCodec = VidConvCodec ?? "x265",
		VidConvCrf = VidConvCrf,
		VidConvShortEnabled = VidConvShortEnabled,
		VidConvShortPx = VidConvShortPx,
		VidConvFps = VidConvFps,
		VidConvHw = VidConvHw,
		VidConvAudio = VidConvAudio,
		VidConvAudioKbps = VidConvAudioKbps,
		VidConvAudioHz = VidConvAudioHz,
		VidConvAudioMono = VidConvAudioMono,
		VidConvOutMode = VidConvOutMode ?? "beside",
		VidConvOutDir = VidConvOutDir ?? "",
		VidGifFps = VidGifFps,
		VidGifColors = VidGifColors,
		VidGifShortEnabled = VidGifShortEnabled,
		VidGifShortPx = VidGifShortPx,
		FastCopyWorkers = FastCopyWorkers,
		FastCopyConflict = FastCopyConflict ?? "overwrite",
		FastCopyMode = FastCopyMode ?? "copy",
		PwLen = PwLen,
		PwCount = PwCount,
		PwLower = PwLower,
		PwUpper = PwUpper,
		PwDigit = PwDigit,
		PwSymbol = PwSymbol,
		PwNoAmbiguous = PwNoAmbiguous,
		PwEachClass = PwEachClass,
		PwCustom = PwCustom,
		PwCharset = PwCharset ?? "",
		PwLexLlm = PwLexLlm ?? "",
		SnapCopyAsImage = SnapCopyAsImage,
		SnapCopyAsFile = SnapCopyAsFile,
		SnapCopyAsPath = SnapCopyAsPath,
		SnapAnnTool = string.IsNullOrWhiteSpace(SnapAnnTool) ? "rect" : SnapAnnTool,
		SnapAnnColor = ImageUtil.NormSnapAnnColor(SnapAnnColor),
		SnapAnnThick = ImageUtil.NormSnapAnnThick(SnapAnnThick),
		SnapAnnFont = ImageUtil.NormSnapAnnFont(SnapAnnFont),
		UiLang = UiLang ?? "zh",
		StartHidden = StartHidden,
		Dev = Dev,
		ModOcr = ModOcr,
		ModTts = ModTts,
		ModAsr = ModAsr,
		ModTranslate = ModTranslate,
		ModChat = ModChat,
		ModFace = ModFace,
		ModDict = ModDict,
		HttpOcr = HttpOcr,
		HttpTts = HttpTts,
		HttpAsr = HttpAsr,
		HttpTranslate = HttpTranslate,
		HttpChat = HttpChat,
		HttpFace = HttpFace,
		HttpRtsp = HttpRtsp,
		TabOcrVisible = TabOcrVisible,
		TabTtsVisible = TabTtsVisible,
		TabAsrVisible = TabAsrVisible,
		TabChatVisible = TabChatVisible,
		TabLlmLogVisible = TabLlmLogVisible,
		TabTranslateVisible = TabTranslateVisible,
		TabFaceVisible = TabFaceVisible,
		TabHttpVisible = TabHttpVisible,
		TabSendFileVisible = TabSendFileVisible,
		TabCastVisible = TabCastVisible,
		TabDictVisible = TabDictVisible,
		TabFtpSrvVisible = TabFtpSrvVisible,
		TabToolsVisible = TabToolsVisible,
		ToolFav = ToolFav ?? "",
		FtpSrvEnabled = FtpSrvEnabled,
		FtpSrvPort = FtpSrvPort,
		FtpSrvRoot = FtpSrvRoot ?? "",
		FtpSrvUser = FtpSrvUser ?? "",
		FtpSrvPass = FtpSrvPass ?? "",
		TftpEnabled = TftpEnabled,
		TftpPort = TftpPort,
		UpdateCheckDays = UpdateCheckDays,
		UpdateUrl = UpdateUrl ?? "",
		LastUpdateCheckUnix = LastUpdateCheckUnix,
		HttpProxyEnabled = HttpProxyEnabled,
		HttpProxyAddr = HttpProxyAddr ?? "127.0.0.1:7897",
		HttpProxyMode = string.IsNullOrWhiteSpace(HttpProxyMode) ? "system" : HttpProxyMode,
		OcrTranslateLang = OcrTranslateLang ?? "",
		InstallPromptDone = InstallPromptDone,
		Record = (Record ?? new RecordOptions()).Clone(),
		GifRecord = (GifRecord ?? new GifOptions()).Clone(),
		WinW = WinW,
		WinH = WinH,
		WinL = WinL,
		WinT = WinT,
		WinMax = WinMax,
		TtsEngine = TtsEngine,
		ChromeExe = ChromeExe ?? "",
		ChromeIdleSec = ChromeIdleSec < 0 ? 60 : ChromeIdleSec,
		TtsCompute = TtsCompute,
		TtsModel = TtsModel,
		TtsVoice = TtsVoice,
		TtsLangFilter = TtsLangFilter,
		TtsGenderFilter = TtsGenderFilter,
		TtsRate = TtsRate,
		TtsVolume = TtsVolume,
		TtsKbps = TtsKbps,
		AsrModel = AsrModel,
		AsrModelStream = AsrModelStream,
		AsrCompute = AsrCompute,
		AsrLang = AsrLang,
		AsrItn = AsrItn,
		AsrAudioSource = AsrAudioSource,
		AsrCaption = (AsrCaption ?? new AsrCaptionStyle()).Clone(),
		AsrVoiceMode = AsrVoiceMode ?? "stream",
		AsrVoicePolish = AsrVoicePolish,
		AsrVoiceSplit = AsrVoiceSplit,
		AsrVoiceSplitSec = AsrVoiceSplitSec,
		AsrLiveMode = AsrLiveMode ?? "stream",
		AsrLivePolish = AsrLivePolish,
		AsrLiveSplit = AsrLiveSplit,
		LlmList = (LlmList ?? new List<LlmEndpoint>())
			.Where(x => x != null).Select(x => x.Clone()).ToList(),
		AsrLlm = AsrLlm ?? "",
		AsrLlmPrompt = AsrLlmPrompt ?? DefaultAsrLlmPrompt,
		ChatLlm = ChatLlm ?? "",
		ChatLlmPrompt = ChatLlmPrompt ?? DefaultChatLlmPromptZh,
		ChatAgent = ChatAgent,
		ChatAutoTts = ChatAutoTts,
		TranslateCompute = TranslateCompute,
		TranslateLlm = TranslateLlm ?? "",
		TranslateLlmPrompt = TranslateLlmPrompt ?? DefaultTranslateLlmPrompt,
		TranslateLlmBatch = TranslateLlmBatch,
		TranslateAutoNative = TranslateAutoNative,
		TranslateAutoLearn = TranslateAutoLearn,
		FaceCompute = FaceCompute,
		FaceDetModel = FaceDetModel,
		FaceRegModel = FaceRegModel,
		FaceLmkModel = FaceLmkModel,
		FaceAttrModel = FaceAttrModel,
		FaceThreshold = FaceThreshold,
		MdReadTheme = MdReadTheme ?? "light",
	};

	/// <summary>按显示名称或模型 id 查找；找不到返回 null。</summary>
	public LlmEndpoint FindLlm(string name) {
		if (LlmList == null || LlmList.Count == 0) return null;
		var want = (name ?? "").Trim();
		if (want.Length == 0) return null;
		return LlmList.FirstOrDefault(x =>
				string.Equals(x.DisplayName, want, StringComparison.OrdinalIgnoreCase))
			?? LlmList.FirstOrDefault(x =>
				string.Equals(x.Model, want, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>当前润色用的 LLM；未选或找不到时用列表第一项。</summary>
	public LlmEndpoint SelectedLlm() {
		var hit = FindLlm(AsrLlm);
		if (hit != null) return hit;
		if (LlmList == null || LlmList.Count == 0) return null;
		return LlmList[0];
	}

	/// <summary>翻译选用的 LLM；未选或找不到返回 null（走本地 ONNX）。</summary>
	public bool ChromeTranslate() =>
		string.Equals((TranslateLlm ?? "").Trim(), "chrome", StringComparison.OrdinalIgnoreCase);

	public LlmEndpoint SelectedTranslateLlm() => ChromeTranslate() ? null : FindLlm(TranslateLlm);

	/// <summary>对话用 LLM；未选则回退润色所选 / 列表第一项。</summary>
	public LlmEndpoint SelectedChatLlm() {
		var hit = FindLlm(ChatLlm);
		if (hit != null) return hit;
		return SelectedLlm();
	}

	/// <summary>单词译音用 LLM；未选则回退翻译 / 对话 / 润色。</summary>
	public LlmEndpoint SelectedPwLexLlm() {
		var hit = FindLlm(PwLexLlm);
		if (hit != null) return hit;
		return SelectedTranslateLlm() ?? SelectedChatLlm() ?? SelectedLlm();
	}
}

/// <summary>已配对的手机端。</summary>
public sealed class SendFileDevice {
	public string Id = "";
	public string Name = "";
	public string Token = "";

	public SendFileDevice Clone() => new() {
		Id = Id ?? "",
		Name = Name ?? "",
		Token = Token ?? "",
	};

	public override string ToString() {
		var n = string.IsNullOrWhiteSpace(Name) ? Id : Name;
		return n ?? "";
	}
}

/// <summary>OpenAI 兼容 Chat Completions 接口（显示名称默认等于模型 id）。</summary>
public sealed class LlmEndpoint {
	public string Name = "";
	public string Url = "";
	public string Key = "";
	public string Model = "";
	/// <summary>思考强度：预设 off / low / medium / high / max，也可手输（如 minimal）。</summary>
	public string Think = "low";

	public string DisplayName {
		get {
			var n = (Name ?? "").Trim();
			return n.Length > 0 ? n : (Model ?? "").Trim();
		}
	}

	public LlmEndpoint Clone() => new() {
		Name = Name ?? "",
		Url = Url ?? "",
		Key = Key ?? "",
		Model = Model ?? "",
		Think = NormThink(Think),
	};

	/// <summary>预设规范为 off | low | medium | high | max；其它字母数字手输原样保留。空视为 low。</summary>
	public static string NormThink(string s) {
		s = (s ?? "").Trim();
		if (s.Length == 0) return "low";
		if (s.Equals("off", StringComparison.OrdinalIgnoreCase)
			|| s.Equals("disabled", StringComparison.OrdinalIgnoreCase)
			|| s.Equals("none", StringComparison.OrdinalIgnoreCase)
			|| s.Equals("false", StringComparison.OrdinalIgnoreCase)
			|| s == "关闭" || s == "关")
			return "off";
		if (s.Equals("low", StringComparison.OrdinalIgnoreCase) || s == "低")
			return "low";
		if (s.Equals("high", StringComparison.OrdinalIgnoreCase) || s == "高")
			return "high";
		if (s.Equals("max", StringComparison.OrdinalIgnoreCase)
			|| s.Equals("highest", StringComparison.OrdinalIgnoreCase)
			|| s == "最高" || s == "最大")
			return "max";
		if (s.Equals("medium", StringComparison.OrdinalIgnoreCase)
			|| s.Equals("mid", StringComparison.OrdinalIgnoreCase)
			|| s == "中")
			return "medium";
		var buf = new char[32];
		var n = 0;
		foreach (var ch in s) {
			var ok = (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')
				|| ch == '_' || ch == '-';
			if (!ok) continue;
			buf[n++] = ch;
			if (n >= buf.Length) break;
		}
		return n == 0 ? "low" : new string(buf, 0, n);
	}

	public override string ToString() {
		var n = DisplayName;
		return n.Length > 0 ? n : "(未命名)";
	}
}
