(function(){
	var page = null;
	var ZHS = "零一二三四五六七八九";
	var ZHB = "零壹贰叁肆伍陆柒捌玖";
	var ZU = ["千", "百", "十", ""];
	var ZB = ["仟", "佰", "拾", ""];
	// 小数逢十，中数逢万，大数自乘。万在三套里都是 10^4。
	var BIGU = ["万", "亿", "兆", "京", "垓", "秭", "穰", "沟", "涧", "正", "载", "极", "恒河沙", "阿僧祇", "那由他", "不可思议", "无量大数"];
	var FRACU = ["分", "厘", "毫", "丝", "忽", "微", "纤", "沙", "尘", "埃", "渺", "漠", "模糊", "逡巡", "须臾", "瞬息", "弹指", "刹那", "六德", "虚空", "清净", "阿赖耶", "阿摩罗", "涅槃寂静"];
	var EN1 = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen"];
	var EN10 = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];
	var ENS = ["", " thousand", " million", " billion", " trillion", " quadrillion"];
	var SUP = { "0": "⁰", "1": "¹", "2": "²", "3": "³", "4": "⁴", "5": "⁵", "6": "⁶", "7": "⁷", "8": "⁸", "9": "⁹" };
	// 每千进一位，从 10^-30 到 10^30。下标 10 是个位，没有词头。
	var SI = [
		["quecto", "q"], ["ronto", "r"], ["yocto", "y"], ["zepto", "z"], ["atto", "a"],
		["femto", "f"], ["pico", "p"], ["nano", "n"], ["micro", "μ"], ["milli", "m"],
		null,
		["kilo", "k"], ["mega", "M"], ["giga", "G"], ["tera", "T"], ["peta", "P"],
		["exa", "E"], ["zetta", "Z"], ["yotta", "Y"], ["ronna", "R"], ["quetta", "Q"]
	];
	var ROM = [[1000, "M"], [900, "CM"], [500, "D"], [400, "CD"], [100, "C"], [90, "XC"], [50, "L"], [40, "XL"], [10, "X"], [9, "IX"], [5, "V"], [4, "IV"], [1, "I"]];
	var UNI_ROM_UP = "ⅠⅡⅢⅣⅤⅥⅦⅧⅨⅩⅪⅫⅬⅭⅮⅯ";
	var UNI_ROM_LO = "ⅰⅱⅲⅳⅴⅵⅶⅷⅸⅹⅺⅻⅼⅽⅾⅿ";
	var UNI_ROM_N = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 50, 100, 500, 1000];
	// 罗马数字单字符只覆盖 UNI_ROM_N 里的值；下面几组按数值减一取字符，带圈/括号/点到 20，深色带圈到 9，另两种带圈到 10。
	var UNI_CIRC = "①②③④⑤⑥⑦⑧⑨⑩⑪⑫⑬⑭⑮⑯⑰⑱⑲⑳";
	var UNI_PAREN = "⑴⑵⑶⑷⑸⑹⑺⑻⑼⑽⑾⑿⒀⒁⒂⒃⒄⒅⒆⒇";
	var UNI_DOT = "⒈⒉⒊⒋⒌⒍⒎⒏⒐⒑⒒⒓⒔⒕⒖⒗⒘⒙⒚⒛";
	var UNI_NEG = "❶❷❸❹❺❻❼❽❾";
	var UNI_CIRC2 = "➀➁➂➃➄➅➆➇➈➉";
	var UNI_NEG2 = "➊➋➌➍➎➏➐➑➒➓";
	var UNI_SUP = "⁰¹²³⁴⁵⁶⁷⁸⁹";
	var UNI_SUB = "₀₁₂₃₄₅₆₇₈₉";
	// 一行的结果超过这么多字符就不显示，免得几万字的一行把页面撑坏。
	var MAXROW = 400;
	var KO_N10 = ["", "열", "스물", "서른", "마흔", "쉰", "예순", "일흔", "여든", "아흔"];
	var KO_N1 = ["", "하나", "둘", "셋", "넷", "다섯", "여섯", "일곱", "여덟", "아홉"];
	var KO_D = ["영", "일", "이", "삼", "사", "오", "육", "칠", "팔", "구"];
	var KO_U4 = ["천", "백", "십", ""];
	var KO_SC = ["", "만", "억", "조", "경", "해", "자", "양", "구", "간", "정", "재", "극", "항하사", "아승기", "나유타", "불가사의", "무량대수"];
	var JA_D = ["", "いち", "に", "さん", "よん", "ご", "ろく", "なな", "はち", "きゅう"];
	var JA_DIG = ["れい", "いち", "に", "さん", "よん", "ご", "ろく", "なな", "はち", "きゅう"];
	var JA_SC = ["", "まん", "おく", "ちょう", "けい", "がい", "じょ", "じょう", "こう", "かん", "せい", "さい", "ごく", "ごうがしゃ", "あそうぎ", "なゆた", "ふかしぎ", "むりょうたいすう"];
	var JA_K = ["〇", "一", "二", "三", "四", "五", "六", "七", "八", "九"];
	var JA_KU = ["千", "百", "十", ""];
	var JA_KSC = ["", "万", "億", "兆", "京", "垓", "秭", "穣", "溝", "澗", "正", "載", "極", "恒河沙", "阿僧祇", "那由他", "不可思議", "無量大数"];
	// 促音：いち、はち、ろく、じゅう、ひゃく 碰上清音开头的单位要收尾成 っ。
	var JA_GEM = [["いち", "いっ"], ["はち", "はっ"], ["ろく", "ろっ"], ["じゅう", "じゅっ"], ["ひゃく", "ひゃっ"], ["びゃく", "びゃっ"], ["ぴゃく", "ぴゃっ"]];
	var JA_SEION = "かきくけこさしすせそたちつてと";
	var JA_HAGYO = "はひふへほ";
	var DE_U = ["", "ein", "zwei", "drei", "vier", "fünf", "sechs", "sieben", "acht", "neun"];
	var DE_DIG = ["null", "eins", "zwei", "drei", "vier", "fünf", "sechs", "sieben", "acht", "neun"];
	var DE_BIG = [null, null, ["Million", "Millionen"], ["Milliarde", "Milliarden"], ["Billion", "Billionen"], ["Billiarde", "Billiarden"], ["Trillion", "Trillionen"]];
	var FR_D = ["zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf"];
	var FR_TEEN = ["dix", "onze", "douze", "treize", "quatorze", "quinze", "seize"];
	var FR_TENS = ["", "", "vingt", "trente", "quarante", "cinquante", "soixante"];
	var FR_SC = ["", "", "million", "milliard", "billion", "billiard", "trillion", "trilliard"];
	var ES_1 = ["", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve"];
	var ES_20 = ["", "", "veintidós", "veintitrés", "veinticuatro", "veinticinco", "veintiséis", "veintisiete", "veintiocho", "veintinueve"];
	var ES_10 = ["", "", "veinte", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];
	var ES_100 = ["", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos"];
	var ES_LL = [["millón", "millones"], ["billón", "billones"], ["trillón", "trillones"], ["cuatrillón", "cuatrillones"]];
	var ES_DIG = ["cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve"];
	var PT_1 = ["", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove", "dez", "onze", "doze", "treze", "catorze", "quinze", "dezesseis", "dezessete", "dezoito", "dezenove"];
	var PT_10 = ["", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa"];
	var PT_100 = ["", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos"];
	var PT_BIG = [null, null, ["milhão", "milhões"], ["bilhão", "bilhões"], ["trilhão", "trilhões"], ["quatrilhão", "quatrilhões"], ["quintilhão", "quintilhões"], ["sextilhão", "sextilhões"], ["septilhão", "septilhões"], ["octilhão", "octilhões"]];
	var PT_DIG = ["zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove"];
	var RU_M = ["", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять"];
	var RU_DIG = ["ноль", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять"];
	var RU_F = ["", "одна", "две", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять"];
	var RU_TEEN = ["десять", "одиннадцать", "двенадцать", "тринадцать", "четырнадцать", "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать"];
	var RU_10 = ["", "", "двадцать", "тридцать", "сорок", "пятьдесят", "шестьдесят", "семьдесят", "восемьдесят", "девяносто"];
	var RU_100 = ["", "сто", "двести", "триста", "четыреста", "пятьсот", "шестьсот", "семьсот", "восемьсот", "девятьсот"];
	var RU_SC = [null, ["тысяча", "тысячи", "тысяч", true], ["миллион", "миллиона", "миллионов", false], ["миллиард", "миллиарда", "миллиардов", false], ["биллион", "биллиона", "биллионов", false], ["биллиард", "биллиарда", "биллиардов", false], ["триллион", "триллиона", "триллионов", false]];
	var RU_DEN1 = ["", "десятая", "сотая", "тысячная", "десятитысячная", "стотысячная", "миллионная", "десятимиллионная", "стомиллионная", "миллиардная"];
	var RU_DEN = ["", "десятых", "сотых", "тысячных", "десятитысячных", "стотысячных", "миллионных", "десятимиллионных", "стомиллионных", "миллиардных"];
	var SPEAK = {
		"数字": "zh-CN",
		"中文读法": "zh-CN",
		"中文大写": "zh-CN",
		"人民币大写": "zh-CN",
		"小数": "zh-CN",
		"中数": "zh-CN",
		"大数": "zh-CN",
		"英文读法": "en-US",
		"英语多边形": "en-US",
		"韩文固有": "ko-KR",
		"韩文汉字": "ko-KR",
		"日语": "ja-JP",
		"德语": "de-DE",
		"法语": "fr-FR",
		"西班牙语": "es-ES",
		"葡萄牙语": "pt-BR",
		"俄语": "ru-RU",
		"SI": "en-US",
		"千分位": "zh-CN",
		"科学计数": "en-US",
		"百分数": "zh-CN",
		"罗马数字": "en-US",
		"Unicode序号": "zh-CN",
		"二进制": "zh-CN",
		"八进制": "zh-CN",
		"十六进制": "zh-CN",
		"FP64": "en-US",
		"FP32": "en-US",
		"FP16": "en-US",
		"BF16": "en-US",
		"FP8 E4M3": "en-US",
		"FP8 E5M2": "en-US"
	};
	var KINDS = [
		"数字", "中文读法", "中文大写", "人民币大写", "小数", "中数", "大数",
		"英文读法", "韩文固有", "韩文汉字", "日语", "德语", "法语", "西班牙语",
		"葡萄牙语", "俄语", "SI", "千分位", "科学计数", "百分数", "罗马数字",
		"Unicode序号", "英语多边形", "二进制", "八进制", "十六进制",
		"FP64", "FP32", "FP16", "BF16", "FP8 E4M3", "FP8 E5M2"
	];

	SK.regutil("u-numread", {
		title: "数字表记转换",
		go: "转换",
		noGo: true,
		hideOut: true,
		live: false,
		body: function(t){
			page = t;
			var kinds = [["all", "全部"]];
			var i;
			for (i = 0; i < KINDS.length; i++) kinds.push([KINDS[i], KINDS[i]]);
			return [
				SK.row2(
					SK.lab("数字", SK.textin("box-in", "", "例如 12345.67 或 1e9、1e-9")),
					SK.lab("输出类型", F.CreateDOM(t, { x: "select.box-kind", name: "boxKind", c: SK.opts(kinds, "all") }))),
				F.CreateDOM(t, { x: "span.num-msg.msg", name: "numMsg" }),
				F.CreateDOM(t, { x: "p.hint", c: "小数逢十进，中数逢万进，大数自乘。小数点后依次是分、厘、毫、丝。另有韩文固有、韩文汉字、日语，以及德、法、西、葡、俄。SI 每千进一位，如 kilo、mega、zepto、yocto。正整数另给英语多边形名，如 pentagon、chiliagon、myriagon，超过 1 亿边继续按 myriad 叠乘。另给 Unicode 序号字符，如 Ⅰ ⅰ ① ❶ ➀。人民币大写精确到分。没有值的行不显示，结果超过 400 字符的行也不显示。超过一万位、大数还能读时，只列出大数和科学计数。大数可重复「无量大数」，指数最多九位。能转成有限浮点数时，另给 FP64、FP32、FP16、BF16 和 FP8（E4M3、E5M2）的十六进制与 a * 2^x。输出类型默认全部，选一种就只列这一种。" }),
				F.CreateDOM(t, { x: "div.num-list.num-list", name: "numList" })
			];
		},
		open: function(t){
			page = t;
			var box = page.doms.boxIn;
			var list = page.doms.numList;
			// 每一行都自带复制和发音，底部那行「复制结果」整条不要，消息改到 num-msg。
			var bar = SK.doms.boxCopy && SK.doms.boxCopy.parentElement;
			if (bar) bar.style.display = "none";
			if (box) box.oninput = rerun;
			if (page.doms.boxKind) page.doms.boxKind.onchange = rerun;
			if (list && !F.attr(list, "data-bind")) {
				F.seta(list, "data-bind", "1");
				list.onclick = onlist;
			}
		},
		run: function(){
			return numread(SK.val("box-in"), SK.val("box-kind"));
		},
		dispose: function(){
			if (SK.stopwav) SK.stopwav();
		}
	});

	function rerun(){
		if (!String(SK.val("box-in")).trim()) {
			paint([]);
			if (SK.doms.boxOut) SK.doms.boxOut.value = "";
			SK.msg("num-msg", "");
			return;
		}
		SK.utilrun();
	}

	function onlist(ev){
		var btn = ev.target;
		var list = page.doms.numList;
		while (btn && btn !== list && btn.tagName !== "BUTTON") btn = btn.parentNode;
		if (!btn || btn === list) return;
		var text = F.attr(btn, "data-v") || "";
		if (!text) return;
		if (F.attr(btn, "data-act") === "speak") speak(text, F.attr(btn, "data-lang") || "");
		else SK.copytext(text, "num-msg");
	}

	function speak(text, lang){
		SK.stopwav();
		SK.post("/api/tts", {
			text: text,
			lang: lang || ""
		}, function(data){
			SK.playwav(data && data.wav_base64, "num-msg");
		}, "num-msg");
	}

	function numread(text, kind){
		var parsed;
		var rows;
		var kept;
		var i;
		try {
			parsed = parsenum(text);
			if (!parsed) {
				paint([]);
				SK.msg("num-msg", "");
				return "";
			}
			rows = makerows(parsed);
			if (kind && kind !== "all") {
				kept = [];
				for (i = 0; i < rows.length; i++) {
					if (rows[i][0] === kind) kept.push(rows[i]);
				}
				rows = kept;
			}
		}
		catch (ex) {
			paint([]);
			SK.msg("num-msg", ex && ex.message ? ex.message : "失败", true);
			return "";
		}
		SK.msg("num-msg", "");
		paint(rows);
		return joinrows(rows);
	}

	function parsenum(text){
		var s = String(text).trim().replace(/[\s,，]/g, "");
		if (!s) return null;
		if (s.length > 10000) throw new Error("太长");
		var neg = false;
		var c0 = s.charAt(0);
		if (c0 === "+" || c0 === "-" || c0 === "−") {
			neg = c0 !== "+";
			s = s.slice(1);
			if (!s || s === ".") return null;
		}
		if (s.charAt(s.length - 1) === ".") s = s.slice(0, -1);
		if (!s) return null;
		var exp = 0;
		var em = /^(\d+(?:\.\d+)?)[eE]([+\-−]?\d+)$/.exec(s);
		if (em) {
			s = em[1];
			exp = readexp(em[2]);
		}
		else if (!/^\d+(\.\d+)?$/.test(s)) throw new Error("请输入数字");
		var shifted = shiftdigits(s, exp);
		var ip = shifted.ip.replace(/^0+/, "") || "0";
		var fp = shifted.fp.replace(/0+$/, "");
		var z = shifted.z || 0;
		if (ip === "0" && !fp) {
			neg = false;
			z = 0;
		}
		return { neg: neg, ip: ip, fp: fp, z: z };
	}

	function readexp(raw){
		var t = raw.replace("−", "-");
		var digits = t.charAt(0) === "+" || t.charAt(0) === "-" ? t.slice(1) : t;
		// 九位以内靠重复「无量大数」还能读。再长读出来会有上百万个字。
		if (digits.length > 9) throw new Error("太长");
		return parseInt(t, 10);
	}

	// 按指数挪小数点。位数用字符串保存，不经过浮点。超过一万位不补零，记在 z 上。
	function shiftdigits(s, exp){
		var dot = s.indexOf(".");
		var digits = dot < 0 ? s : s.slice(0, dot) + s.slice(dot + 1);
		var point = (dot < 0 ? digits.length : dot) + exp;
		var i;
		if (point >= digits.length) {
			var pad = point - digits.length;
			if (point > 10000) return wideint(digits, pad);
			if (pad) digits += zeros(pad);
			return { ip: digits, fp: "" };
		}
		if (point <= 0) {
			var lead = -point;
			if (digits.length + lead > 10000) throw new Error("太长");
			var bits = [];
			for (i = 0; i < lead; i++) bits.push("0");
			bits.push(digits);
			return { ip: "0", fp: bits.join("") };
		}
		return { ip: digits.slice(0, point), fp: digits.slice(point) };
	}

	function wideint(digits, pad){
		var z = pad;
		var end = digits.length;
		while (end > 0 && digits.charAt(end - 1) === "0") {
			end--;
			z++;
		}
		var ip = digits.slice(0, end).replace(/^0+/, "") || "0";
		if (ip === "0") return { ip: "0", fp: "", z: 0 };
		return { ip: ip, fp: "", z: z };
	}

	function zeros(n){
		var block = "0000000000";
		var parts = [];
		while (n >= 10) {
			parts.push(block);
			n -= 10;
		}
		if (n > 0) parts.push(block.slice(0, n));
		return parts.join("");
	}

	function makerows(p){
		if (p.z || p.ip.length > 10000) {
			var big = scaleread(p, "big");
			if (!big) throw new Error("太长");
			return [
				["大数", big],
				["科学计数", sciform(p)]
			];
		}
		var plain = sign(p) + p.ip + (p.fp ? "." + p.fp : "");
		var rows = [
			["数字", plain],
			["中文读法", zhread(p, false)],
			["中文大写", zhread(p, true)],
			["人民币大写", rmbof(p)],
			["小数", scaleread(p, "small")],
			["中数", scaleread(p, "mid")],
			["大数", scaleread(p, "big")],
			["英文读法", enread(p)],
			["韩文固有", koNative(p)],
			["韩文汉字", koSino(p)],
			["日语", jaRead(p), jaSpeak(p)],
			["德语", deRead(p)],
			["法语", frRead(p)],
			["西班牙语", esRead(p)],
			["葡萄牙语", ptRead(p)],
			["俄语", ruRead(p)],
			["SI", siread(p)],
			["千分位", sign(p) + group3(p.ip) + (p.fp ? "." + p.fp : "")],
			["科学计数", sciform(p)],
			["百分数", percent(p)],
			["罗马数字", romanof(p)],
			["Unicode序号", unicodeof(p)],
			["英语多边形", polyof(p)],
			["二进制", baseof(p, 2)],
			["八进制", baseof(p, 8)],
			["十六进制", baseof(p, 16)]
		];
		var fl = floatrows(p);
		var i;
		for (i = 0; i < fl.length; i++) rows.push(fl[i]);
		var out = [];
		for (i = 0; i < rows.length; i++) {
			if (rows[i][1] && rows[i][1].length <= MAXROW) out.push(rows[i]);
		}
		return out;
	}

	function sign(p){
		return p.neg ? "-" : "";
	}

	// 非负、整数不超过 12 位。只看小数第三位做四舍五入，进位后仍超过 12 位则没有这一行。
	function rmbof(p){
		if (p.neg || p.ip.length > 12) return "";
		var yuan = parseInt(p.ip, 10);
		var frac = (p.fp || "") + "000";
		var fen = parseInt(frac.slice(0, 2), 10);
		if (parseInt(frac.charAt(2), 10) >= 5) fen++;
		var all = yuan * 100 + fen;
		if (!isFinite(all) || Math.floor(all / 100) > 999999999999) return "";
		if (all === 0) return "零元整";
		var small = ["", "拾", "佰", "仟"];
		var big = ["", "万", "亿"];
		var y = Math.floor(all / 100);
		var jiao = Math.floor(all / 10) % 10;
		var f = all % 10;
		var chunks = [];
		while (y > 0) {
			chunks.push(y % 10000);
			y = Math.floor(y / 10000);
		}
		var body = "";
		var gap = false;
		var gi;
		for (gi = chunks.length - 1; gi >= 0; gi--) {
			var sec = chunks[gi];
			if (!sec) {
				gap = true;
				continue;
			}
			var piece = "";
			var zero = false;
			var left = sec;
			var i;
			for (i = 0; i < 4; i++) {
				var d = left % 10;
				if (d === 0) {
					if (piece) zero = true;
				}
				else {
					piece = ZHB.charAt(d) + small[i] + (zero ? "零" : "") + piece;
					zero = false;
				}
				left = Math.floor(left / 10);
			}
			if (body && (gap || sec < 1000)) body += "零";
			body += piece + big[gi];
			gap = false;
		}
		var tail;
		if (jiao === 0 && f === 0) tail = "整";
		else {
			tail = "";
			if (jiao) tail += ZHB.charAt(jiao) + "角";
			else if (f && yuan) tail += "零";
			if (f) tail += ZHB.charAt(f) + "分";
		}
		if (!body) return tail;
		return body + "元" + tail;
	}

	function zhread(p, formal){
		var body = zhint(p.ip, formal);
		if (p.fp) body += "点" + zhdigits(p.fp, formal);
		return (p.neg ? "负" : "") + body;
	}

	// 八位一节，节名是若干个「亿」，节内才用万。一万亿零一亿写成一万零一亿。
	function zhint(ip, formal){
		if (ip === "0") return "零";
		var chunks = splitend(ip, 8);
		var body = "";
		var gap = false;
		var hi = chunks.length - 1;
		var gi;
		for (gi = hi; gi >= 0; gi--) {
			var raw = chunks[gi].replace(/^0+/, "");
			if (!raw) {
				gap = true;
				continue;
			}
			var piece = readwan(raw, formal, gi === hi);
			if (body && (gap || raw.length < 8)) body += "零";
			body += piece + yiname(gi);
			gap = false;
		}
		return body;
	}

	function readwan(raw, formal, drop){
		var parts = splitend(raw, 4);
		var body = "";
		var gap = false;
		var hi = parts.length - 1;
		var gi;
		for (gi = hi; gi >= 0; gi--) {
			var sec = parseInt(parts[gi], 10);
			if (!sec) {
				gap = true;
				continue;
			}
			var piece = read4(parts[gi], formal, drop && gi === hi);
			if (body && (gap || sec < 1000)) body += "零";
			body += piece + (gi ? "万" : "");
			gap = false;
		}
		return body;
	}

	function yiname(i){
		var s = "";
		var k;
		for (k = 0; k < i; k++) s += "亿";
		return s;
	}

	// 小写只在最高一节省掉「一十」的「一」：10 是十，110000 是十一万；下一节仍写一十，如 100010 是十万零一十。大写保留壹拾。
	function read4(raw, formal, drop){
		var digs = formal ? ZHB : ZHS;
		var units = formal ? ZB : ZU;
		var s = ("0000" + raw).slice(-4);
		var out = "";
		var zero = false;
		var started = false;
		var i;
		for (i = 0; i < 4; i++) {
			var d = s.charCodeAt(i) - 48;
			if (!d) {
				if (started) zero = true;
				continue;
			}
			if (zero) out += "零";
			zero = false;
			var ch = digs.charAt(d);
			if (!formal && drop && !started && i === 2 && d === 1) ch = "";
			out += ch + units[i];
			started = true;
		}
		return out;
	}

	function expsFor(mode){
		var exps = [];
		var e = 4;
		var i;
		for (i = 0; i < BIGU.length; i++) {
			exps.push(e);
			if (mode === "small") e += 1;
			else if (mode === "mid") e += 4;
			else e = i === 0 ? 8 : e * 2;
		}
		return exps;
	}

	function scaleread(p, mode){
		if (p.fp.length > FRACU.length) return "";
		var body = "";
		if (p.ip !== "0") {
			if (p.z) body = readCompact(p.ip, p.z, expsFor("big"), true);
			else body = readscale(p.ip, expsFor(mode));
		}
		if (p.fp) {
			if (body) body += "又";
			body += readfrac(p.fp);
		}
		if (!body) body = "零";
		return (p.neg ? "负" : "") + body;
	}

	function readscale(ip, exps){
		if (ip === "0") return "零";
		return readat(ip, exps, true);
	}

	function readat(ip, exps, drop){
		var exp = -1;
		var name = "";
		var i;
		for (i = exps.length - 1; i >= 0; i--) {
			if (exps[i] < ip.length) {
				exp = exps[i];
				name = BIGU[i];
				break;
			}
		}
		if (exp < 0) return read4(ip, false, drop);
		var q = ip.slice(0, ip.length - exp).replace(/^0+/, "");
		var r = ip.slice(ip.length - exp).replace(/^0+/, "");
		var left = readat(q, exps, drop) + name;
		if (!r) return left;
		if (r.length < exp) left += "零";
		return left + readat(r, exps, false);
	}

	// head 后面有 zeros 个 0，不把零展开成字符串。最大单位反复出现时先剥掉，避免深层递归。
	function readCompact(head, zeros, exps, drop){
		var tail = [];
		while (head !== "0") {
			var len = head.length + zeros;
			var idx = -1;
			var i;
			for (i = exps.length - 1; i >= 0; i--) {
				if (exps[i] < len) {
					idx = i;
					break;
				}
			}
			if (idx < 0) {
				var small = head;
				var k;
				for (k = 0; k < zeros; k++) small += "0";
				return read4(small, false, drop) + tail.join("");
			}
			var exp = exps[idx];
			var name = BIGU[idx];
			if (zeros >= exp) {
				zeros -= exp;
				tail.unshift(name);
				continue;
			}
			var cut = exp - zeros;
			var q = head.slice(0, head.length - cut);
			var rRaw = head.slice(head.length - cut);
			var lead = 0;
			while (lead < rRaw.length && rRaw.charAt(lead) === "0") lead++;
			var left = readCompact(q, 0, exps, drop) + name;
			if (lead === rRaw.length) return left + tail.join("");
			var rSig = rRaw.slice(lead);
			if (rSig.length + zeros < exp) left += "零";
			return left + readCompact(rSig, zeros, exps, false) + tail.join("");
		}
		return "零";
	}

	function readfrac(fp){
		var out = "";
		var zero = false;
		var started = false;
		var i;
		for (i = 0; i < fp.length; i++) {
			var d = fp.charCodeAt(i) - 48;
			if (!d) {
				if (started) zero = true;
				continue;
			}
			if (zero) out += "零";
			zero = false;
			out += ZHS.charAt(d) + FRACU[i];
			started = true;
		}
		return out;
	}

	function zhdigits(fp, formal){
		var digs = formal ? ZHB : ZHS;
		var out = "";
		var i;
		for (i = 0; i < fp.length; i++) out += digs.charAt(fp.charCodeAt(i) - 48);
		return out;
	}

	function enread(p){
		if (p.ip.length > 18) return "";
		var body = enint(p.ip);
		if (p.fp) body += " point " + endigits(p.fp);
		return (p.neg ? "negative " : "") + body;
	}

	function enint(ip){
		if (ip === "0") return "zero";
		if (ip.length > 18) return "";
		var chunks = splitend(ip, 3);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			parts.push(en999(n) + ENS[i]);
		}
		return parts.join(" ");
	}

	function en999(n){
		var s = "";
		if (n >= 100) {
			s = EN1[Math.floor(n / 100)] + " hundred";
			n = n % 100;
			if (n) s += " ";
		}
		if (n >= 20) {
			s += EN10[Math.floor(n / 10)];
			if (n % 10) s += "-" + EN1[n % 10];
		}
		else if (n) s += EN1[n];
		return s;
	}

	function endigits(fp){
		var out = [];
		var i;
		for (i = 0; i < fp.length; i++) out.push(EN1[fp.charCodeAt(i) - 48]);
		return out.join(" ");
	}

	function spellDigits(fp, words, sep){
		var out = [];
		var i;
		for (i = 0; i < fp.length; i++) out.push(words[fp.charCodeAt(i) - 48]);
		return out.join(sep || "");
	}

	// 固有数词只到九十九，用来数东西；小数一律读汉字音，所以有小数位时这一行不显示。
	function koNative(p){
		if (p.fp || p.ip.length > 2) return "";
		var n = parseInt(p.ip, 10);
		var body = n ? KO_N10[Math.floor(n / 10)] + KO_N1[n % 10] : "영";
		return (p.neg ? "마이너스 " : "") + body;
	}

	function koSino(p){
		if (p.ip.length > KO_SC.length * 4) return "";
		var body = koInt(p.ip);
		if (p.fp) body += " 점 " + spellDigits(p.fp, KO_D);
		return (p.neg ? "마이너스 " : "") + body;
	}

	function koInt(ip){
		if (ip === "0") return "영";
		var chunks = splitend(ip, 4);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			parts.push(ko4(n) + KO_SC[i]);
		}
		return parts.join(" ");
	}

	// 十、百、千前的「일」省掉，万及以上保留。中间空位不补「영」。
	function ko4(n){
		var s = ("0000" + n).slice(-4);
		var out = "";
		var i;
		for (i = 0; i < 4; i++) {
			var d = s.charCodeAt(i) - 48;
			if (!d) continue;
			if (!(d === 1 && KO_U4[i])) out += KO_D[d];
			out += KO_U4[i];
		}
		return out;
	}

	// 日语行写成「汉字（读法）」，括号里是假名读法；发音念整段读法。
	function jaRead(p){
		if (p.ip.length > JA_SC.length * 4) return "";
		var kanji = jaKanji(p.ip);
		if (p.fp) kanji += "点" + spellDigits(p.fp, JA_K);
		return (p.neg ? "マイナス" : "") + kanji + "（" + jaBody(p) + "）";
	}

	function jaSpeak(p){
		if (p.ip.length > JA_SC.length * 4) return "";
		return (p.neg ? "マイナス" : "") + jaBody(p);
	}

	function jaBody(p){
		var body = p.ip === "0" ? "ゼロ" : jaInt(p.ip);
		if (p.fp) body += " てん " + spellDigits(p.fp, JA_DIG);
		return body;
	}

	function jaKanji(ip){
		if (ip === "0") return "零";
		var chunks = splitend(ip, 4);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			parts.push(jaKanji4(n) + JA_KSC[i]);
		}
		return parts.join("");
	}

	// 和读法一致：十、百、千 前的「一」省掉。
	function jaKanji4(n){
		var s = ("0000" + n).slice(-4);
		var out = "";
		var i;
		for (i = 0; i < 4; i++) {
			var d = s.charCodeAt(i) - 48;
			if (!d) continue;
			if (!(d === 1 && i < 3)) out += JA_K[d];
			out += JA_KU[i];
		}
		return out;
	}

	function jaInt(ip){
		var chunks = splitend(ip, 4);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			parts.push(jaGroup(n, i));
		}
		return parts.join(" ");
	}

	// いち / はち / ろく / じゅう / ひゃく 在清音开头的单位前促音：いっちょう、いっけい、ろっけい。
	// は行碰上促音再变半浊音：いっぷかしぎ。
	function jaGroup(n, i){
		var piece = ja4(n);
		if (!i) return piece;
		var unit = JA_SC[i];
		var k;
		for (k = 0; k < JA_GEM.length; k++) {
			var tail = JA_GEM[k][0];
			if (piece.slice(-tail.length) !== tail) continue;
			var head = piece.slice(0, -tail.length) + JA_GEM[k][1];
			var ha = JA_HAGYO.indexOf(unit.charAt(0));
			if (ha >= 0) return head + "ぱぴぷぺぽ".charAt(ha) + unit.slice(1);
			if (JA_SEION.indexOf(unit.charAt(0)) >= 0) return head + unit;
			return piece + unit;
		}
		return piece + unit;
	}

	function ja4(n){
		var s = ("0000" + n).slice(-4);
		var d0 = s.charCodeAt(0) - 48;
		var d1 = s.charCodeAt(1) - 48;
		var d2 = s.charCodeAt(2) - 48;
		var d3 = s.charCodeAt(3) - 48;
		var out = "";
		if (d0 === 1) out += "せん";
		else if (d0 === 3) out += "さんぜん";
		else if (d0 === 8) out += "はっせん";
		else if (d0) out += JA_D[d0] + "せん";
		if (d1 === 1) out += "ひゃく";
		else if (d1 === 3) out += "さんびゃく";
		else if (d1 === 6) out += "ろっぴゃく";
		else if (d1 === 8) out += "はっぴゃく";
		else if (d1) out += JA_D[d1] + "ひゃく";
		if (d2 === 1) out += "じゅう";
		else if (d2) out += JA_D[d2] + "じゅう";
		if (d3) out += JA_D[d3];
		return out;
	}

	function deRead(p){
		if (p.ip.length > 21) return "";
		var body = deInt(p.ip);
		if (p.fp) body += " Komma " + spellDigits(p.fp, DE_DIG, " ");
		return (p.neg ? "minus " : "") + body;
	}

	function deInt(ip){
		if (ip === "0") return "null";
		var chunks = splitend(ip, 3);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 2; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			var pair = DE_BIG[i];
			parts.push((n === 1 ? "eine" : de999(n, true)) + " " + (n === 1 ? pair[0] : pair[1]));
		}
		var low = parseInt(chunks[0], 10);
		if (chunks.length > 1) low += parseInt(chunks[1], 10) * 1000;
		if (low) parts.push(deBelow(low));
		return parts.join(" ");
	}

	function deBelow(n){
		if (n < 1000) return de999(n, true);
		var th = Math.floor(n / 1000);
		var rest = n % 1000;
		var s = (th === 1 ? "ein" : de999(th, false)) + "tausend";
		if (rest) s += de999(rest, true);
		return s;
	}

	function de999(n, end){
		var s = "";
		if (n >= 100) {
			var h = Math.floor(n / 100);
			s = (h === 1 ? "ein" : DE_U[h]) + "hundert";
			n = n % 100;
		}
		if (n) s += de99(n, end);
		return s;
	}

	function de99(n, end){
		if (n < 10) return n === 1 ? (end ? "eins" : "ein") : DE_U[n];
		if (n === 11) return "elf";
		if (n === 12) return "zwölf";
		if (n < 20) {
			if (n === 16) return "sechzehn";
			if (n === 17) return "siebzehn";
			return DE_U[n - 10] + "zehn";
		}
		var u = n % 10;
		var ten = deTen(Math.floor(n / 10));
		if (!u) return ten;
		return (u === 1 ? "ein" : DE_U[u]) + "und" + ten;
	}

	function deTen(t){
		if (t === 2) return "zwanzig";
		if (t === 3) return "dreißig";
		if (t === 6) return "sechzig";
		if (t === 7) return "siebzig";
		return DE_U[t] + "zig";
	}

	function frRead(p){
		if (p.ip.length > 24) return "";
		var body = frInt(p.ip);
		if (p.fp) body += " virgule " + spellDigits(p.fp, FR_D, " ");
		return (p.neg ? "moins " : "") + body;
	}

	function frInt(ip){
		if (ip === "0") return "zéro";
		var chunks = splitend(ip, 3);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			if (i === 0) parts.push(fr999(n, true));
			else if (i === 1) parts.push((n === 1 ? "" : fr999(n, false) + " ") + "mille");
			else parts.push(fr999(n, false) + " " + FR_SC[i] + (n > 1 ? "s" : ""));
		}
		return parts.join(" ");
	}

	// final：这一段后面没有别的成分，vingt / cent 才加 s。
	function fr999(n, final){
		var h = Math.floor(n / 100);
		var rest = n % 100;
		var s = "";
		if (h === 1) s = "cent";
		else if (h) s = FR_D[h] + " " + (rest || !final ? "cent" : "cents");
		if (rest) s += (s ? " " : "") + fr99(rest, final);
		return s;
	}

	function fr99(n, final){
		if (n < 10) return FR_D[n];
		if (n < 17) return FR_TEEN[n - 10];
		if (n < 20) return "dix-" + FR_D[n - 10];
		if (n < 70) {
			var u = n % 10;
			var name = FR_TENS[Math.floor(n / 10)];
			if (!u) return name;
			if (u === 1) return name + " et un";
			return name + "-" + FR_D[u];
		}
		if (n < 80) {
			if (n === 71) return "soixante et onze";
			return "soixante-" + fr99(n - 60, final);
		}
		var r = n - 80;
		if (!r) return final ? "quatre-vingts" : "quatre-vingt";
		if (n === 81) return "quatre-vingt-un";
		return "quatre-vingt-" + fr99(r, final);
	}

	function esRead(p){
		if (p.ip.length > 30) return "";
		var body = esInt(p.ip);
		if (p.fp) body += " coma " + spellDigits(p.fp, ES_DIG, " ");
		return (p.neg ? "menos " : "") + body;
	}

	function esInt(ip){
		if (ip === "0") return "cero";
		var chunks = splitend(ip, 3);
		var items = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			items.push([n, esPart(n, i)]);
		}
		if (items.length === 1) return items[0][1];
		var text = items[0][1];
		for (i = 1; i < items.length; i++) {
			var last = i === items.length - 1 && items[i][0] < 100;
			text += (last ? " y " : " ") + items[i][1];
		}
		return text;
	}

	function esPart(n, i){
		if (i === 0) return es999(n, false);
		if (i === 1) return n === 1 ? "mil" : es999(n, true) + " mil";
		var pair = ES_LL[Math.floor((i - 2) / 2)];
		if (i % 2 === 0) return (n === 1 ? "un" : es999(n, true)) + " " + (n === 1 ? pair[0] : pair[1]);
		if (n === 1) return "mil " + pair[1];
		return es999(n, true) + " mil " + pair[1];
	}

	function es999(n, apo){
		if (n === 100) return "cien";
		var h = Math.floor(n / 100);
		var rest = n % 100;
		var s = h ? ES_100[h] : "";
		if (rest) s += (s ? " " : "") + es99(rest, apo);
		return s;
	}

	function es99(n, apo){
		if (n < 20) return n === 1 && apo ? "un" : ES_1[n];
		if (n === 20) return "veinte";
		if (n < 30) return n === 21 ? (apo ? "veintiún" : "veintiuno") : ES_20[n - 20];
		var u = n % 10;
		var s = ES_10[Math.floor(n / 10)];
		if (!u) return s;
		return s + " y " + (u === 1 && apo ? "un" : ES_1[u]);
	}

	function ptRead(p){
		if (p.ip.length > 30) return "";
		var body = ptInt(p.ip);
		if (p.fp) body += " vírgula " + spellDigits(p.fp, PT_DIG, " ");
		return (p.neg ? "menos " : "") + body;
	}

	function ptInt(ip){
		if (ip === "0") return "zero";
		var chunks = splitend(ip, 3);
		var items = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			items.push([n, ptPart(n, i)]);
		}
		var text = items[0][1];
		for (i = 1; i < items.length; i++) {
			var n = items[i][0];
			var last = i === items.length - 1 && (n < 100 || n % 100 === 0);
			text += (last ? " e " : " ") + items[i][1];
		}
		return text;
	}

	function ptPart(n, i){
		if (i === 0) return pt999(n);
		if (i === 1) return n === 1 ? "mil" : pt999(n) + " mil";
		var pair = PT_BIG[i];
		return (n === 1 ? "um " + pair[0] : pt999(n) + " " + pair[1]);
	}

	function pt999(n){
		if (n === 100) return "cem";
		var h = Math.floor(n / 100);
		var rest = n % 100;
		var s = h ? PT_100[h] : "";
		if (!rest) return s;
		return s ? s + " e " + pt99(rest) : pt99(rest);
	}

	function pt99(n){
		if (n < 20) return PT_1[n];
		var u = n % 10;
		var s = PT_10[Math.floor(n / 10)];
		if (!u) return s;
		return s + " e " + PT_1[u];
	}

	function ruRead(p){
		if (p.ip.length > 21) return "";
		var fem = p.fp && p.fp.length <= 9;
		var body = ruInt(p.ip, fem);
		if (p.fp) {
			if (fem) {
				var num = parseInt(p.fp, 10);
				var one = ruForm(num) === "one";
				var cel = ruForm(parseInt(p.ip.slice(-2), 10)) === "one" ? "целая" : "целых";
				body += " " + cel + " " + ruInt(String(num), true) + " " + (one ? RU_DEN1[p.fp.length] : RU_DEN[p.fp.length]);
			}
			else body += " запятая " + spellDigits(p.fp, RU_DIG, " ");
		}
		return (p.neg ? "минус " : "") + body;
	}

	function ruInt(ip, fem){
		if (ip === "0") return "ноль";
		var chunks = splitend(ip, 3);
		var parts = [];
		var i;
		for (i = chunks.length - 1; i >= 0; i--) {
			var n = parseInt(chunks[i], 10);
			if (!n) continue;
			if (i === 0) parts.push(ru999(n, fem));
			else {
				var sc = RU_SC[i];
				var form = ruForm(n);
				var name = form === "one" ? sc[0] : form === "few" ? sc[1] : sc[2];
				parts.push(ru999(n, sc[3]) + " " + name);
			}
		}
		return parts.join(" ");
	}

	function ru999(n, fem){
		var ones = fem ? RU_F : RU_M;
		var h = Math.floor(n / 100);
		var rest = n % 100;
		var parts = [];
		if (h) parts.push(RU_100[h]);
		if (rest >= 10 && rest < 20) parts.push(RU_TEEN[rest - 10]);
		else {
			var t = Math.floor(rest / 10);
			var u = rest % 10;
			if (t) parts.push(RU_10[t]);
			if (u) parts.push(ones[u]);
		}
		return parts.join(" ");
	}

	function ruForm(n){
		var m100 = n % 100;
		var m10 = n % 10;
		if (m100 >= 11 && m100 <= 14) return "many";
		if (m10 === 1) return "one";
		if (m10 >= 2 && m10 <= 4) return "few";
		return "many";
	}

	function siread(p){
		if (p.ip === "0" && !p.fp) return "0";
		var exp;
		var digits;
		if (p.ip !== "0") {
			exp = p.ip.length - 1;
			digits = (p.ip + p.fp).replace(/0+$/, "");
		}
		else {
			var i = 0;
			while (p.fp.charAt(i) === "0") i++;
			exp = -(i + 1);
			digits = p.fp.slice(i);
		}
		var idx = Math.floor(exp / 3);
		if (idx > 10) idx = 10;
		if (idx < -10) idx = -10;
		var mant = placePoint(digits, exp - idx * 3 + 1);
		var unit = SI[idx + 10];
		var text = mant;
		if (unit) text += " " + unit[0] + " (" + unit[1] + ")";
		return sign(p) + text;
	}

	function placePoint(digits, point){
		var left;
		var right;
		var z;
		if (point <= 0) {
			left = "0";
			right = digits;
			for (z = 0; z < -point; z++) right = "0" + right;
		}
		else if (point >= digits.length) {
			left = digits;
			for (z = digits.length; z < point; z++) left += "0";
			right = "";
		}
		else {
			left = digits.slice(0, point);
			right = digits.slice(point);
		}
		right = right.replace(/0+$/, "");
		return left + (right ? "." + right : "");
	}

	function group3(ip){
		var s = ip;
		var out = "";
		while (s.length > 3) {
			out = "," + s.slice(-3) + out;
			s = s.slice(0, -3);
		}
		return s + out;
	}

	function sciform(p){
		if (p.z) {
			var ez = p.z + p.ip.length - 1;
			var rz = p.ip.slice(1);
			return sign(p) + p.ip.charAt(0) + (rz ? "." + rz : "") + " × 10" + sup(ez);
		}
		if (p.ip === "0" && !p.fp) return "0";
		var exp;
		var mant;
		if (p.ip !== "0") {
			exp = p.ip.length - 1;
			var rest = (p.ip.slice(1) + p.fp).replace(/0+$/, "");
			mant = p.ip.charAt(0) + (rest ? "." + rest : "");
		}
		else {
			var i = 0;
			while (p.fp.charAt(i) === "0") i++;
			exp = -(i + 1);
			var tail = p.fp.slice(i + 1).replace(/0+$/, "");
			mant = p.fp.charAt(i) + (tail ? "." + tail : "");
		}
		return sign(p) + mant + " × 10" + sup(exp);
	}

	function sup(exp){
		var n = exp < 0 ? -exp : exp;
		var s = String(n);
		var out = exp < 0 ? "⁻" : "";
		var i;
		for (i = 0; i < s.length; i++) out += SUP[s.charAt(i)];
		return out;
	}

	function percent(p){
		var all = p.ip + p.fp;
		var point = p.ip.length + 2;
		var left;
		var right;
		if (point >= all.length) {
			left = all;
			var k;
			for (k = all.length; k < point; k++) left += "0";
			right = "";
		}
		else {
			left = all.slice(0, point);
			right = all.slice(point).replace(/0+$/, "");
		}
		left = left.replace(/^0+/, "") || "0";
		return sign(p) + left + (right ? "." + right : "") + "%";
	}

	// 英语多边形。四位一组：第 1 组 myriad，再上一组 myriakis myriad，可一直叠到整数上限。
	function polyof(p){
		if (p.neg || p.fp || p.ip === "0") return "";
		return polyName(p.ip);
	}

	function polyName(ip){
		if (ip === "3") return "triangle";
		if (ip === "4") return "quadrilateral";
		var groups = splitend(ip, 4);
		var est = 0;
		var i;
		for (i = 1; i < groups.length; i++) {
			if (+groups[i]) est += 8 * i + 24;
		}
		if (est > 200000) return "";
		var parts = [];
		for (i = groups.length - 1; i >= 0; i--) {
			var k = parseInt(groups[i], 10);
			if (!k) continue;
			parts.push(i ? groupPrefix(k, i) : stemUnderMyriad(k));
		}
		var name = parts.join("kai") + "gon";
		var alias = megaAlias(ip);
		if (alias) name += " (" + alias + ")";
		return name;
	}

	function groupPrefix(k, order){
		var bits = [];
		var i;
		for (i = 1; i < order; i++) bits.push("myriakis");
		bits.push("myria");
		var unit = bits.join("");
		if (k === 1) return unit;
		if (k === 2) return "dis" + unit;
		if (k === 3) return "tris" + unit;
		return polyAdverb(k) + unit;
	}

	function stemUnderMyriad(n){
		if (n < 1000) return stemUnder1000(n);
		var t = Math.floor(n / 1000);
		var rest = n % 1000;
		var th = polyThousand(t);
		if (!rest) return th;
		return th + "kai" + stemUnder1000(rest);
	}

	function stemUnder1000(n){
		if (n < 100) return stemUnder100(n);
		var h = Math.floor(n / 100);
		var rest = n % 100;
		if (!rest) return h === 1 ? "hecto" : polyUnit(h) + "hecta";
		if (h === 1) return "hecaton" + stemUnder100(rest);
		return polyUnit(h) + "hecta" + stemUnder100(rest);
	}

	function stemUnder100(n){
		var ones = n % 10;
		var tens = Math.floor(n / 10);
		if (n < 10) return polyUnit(n);
		if (n < 20) return polyTeen(n - 10);
		if (n === 20) return "icosa";
		if (n < 30) return "icosikai" + polyUnit(ones);
		var ten = polyTen(tens);
		if (!ones) return ten;
		return ten + "kai" + polyUnit(ones);
	}

	function polyUnit(d){
		return ["", "hena", "di", "tri", "tetra", "penta", "hexa", "hepta", "octa", "ennea"][d];
	}

	function polyTeen(i){
		return ["deca", "hendeca", "dodeca", "trideca", "tetradeca", "pentadeca", "hexadeca", "heptadeca", "octadeca", "enneadeca"][i];
	}

	function polyTen(t){
		if (t === 2) return "icosa";
		return ["", "", "", "triaconta", "tetraconta", "pentaconta", "hexaconta", "heptaconta", "octaconta", "enneaconta"][t];
	}

	function polyThousand(t){
		return ["", "chilia", "dischilia", "trischilia", "tetrakischilia", "pentakischilia", "hexakischilia", "heptakischilia", "octakischilia", "enneakischilia"][t];
	}

	function polyAdverb(k){
		if (k === 2) return "dis";
		if (k === 3) return "tris";
		return kisStem(k) + "kis";
	}

	function kisStem(k){
		if (k < 100) return stemUnder100(k);
		if (k < 1000) {
			var h = Math.floor(k / 100);
			var rest = k % 100;
			if (!rest) return h === 1 ? "hecatonta" : polyCosi(h, "cosa");
			return (h === 1 ? "hecaton" : polyCosi(h, "cosi")) + "kai" + stemUnder100(rest);
		}
		var t = Math.floor(k / 1000);
		var low = k % 1000;
		var th = polyThousand(t);
		if (!low) return th;
		return th + "kai" + kisStem(low);
	}

	function polyCosi(d, tail){
		var p = polyUnit(d);
		if (p.charAt(p.length - 1) === "a") p = p.slice(0, -1);
		return p + "a" + tail;
	}

	function megaAlias(ip){
		if (ip.length > 6 && ip.slice(-6) === "000000") {
			var head = ip.slice(0, -6);
			if (head === "1") return "megagon";
			if (head === "10") return "decamegagon";
			if (head === "20") return "icosamegagon";
			if (head === "100") return "hectamegagon";
			if (head.length === 1) {
				var d = head.charCodeAt(0) - 48;
				if (d >= 2 && d <= 9) return polyUnit(d) + "megagon";
			}
			if (head.length === 2 && head.charAt(1) === "0") {
				var t = head.charCodeAt(0) - 48;
				if (t >= 3 && t <= 9) return stemUnder100(t * 10) + "megagon";
			}
		}
		if (ip === "1" + polyZeros(9)) return "gigagon";
		if (ip === "1" + polyZeros(12)) return "teragon";
		if (ip === "1" + polyZeros(15)) return "petagon";
		return "";
	}

	function polyZeros(n){
		var s = "";
		var i;
		for (i = 0; i < n; i++) s += "0";
		return s;
	}

	function romanof(p){
		if (p.neg || p.fp || p.ip.length > 4) return "";
		var n = parseInt(p.ip, 10);
		if (!(n >= 1 && n <= 3999)) return "";
		var out = "";
		var i;
		for (i = 0; i < ROM.length; i++) {
			while (n >= ROM[i][0]) {
				out += ROM[i][1];
				n -= ROM[i][0];
			}
		}
		return out;
	}

	// 用单字符的 Unicode 序号表示非负整数：罗马数字、带圈/括号/点、上标下标。
	function unicodeof(p){
		if (p.neg || p.fp || !p.ip || p.ip.length > 20) return "";
		var n = parseInt(p.ip, 10);
		var parts = [];
		var ri = UNI_ROM_N.indexOf(n);
		if (ri >= 0) {
			parts.push(UNI_ROM_UP.charAt(ri));
			parts.push(UNI_ROM_LO.charAt(ri));
		}
		if (n === 0) parts.push("⓪⓿");
		else {
			if (n <= 20) {
				parts.push(UNI_CIRC.charAt(n - 1));
				parts.push(UNI_PAREN.charAt(n - 1));
				parts.push(UNI_DOT.charAt(n - 1));
			}
			if (n <= 9) parts.push(UNI_NEG.charAt(n - 1));
			if (n <= 10) {
				parts.push(UNI_CIRC2.charAt(n - 1));
				parts.push(UNI_NEG2.charAt(n - 1));
			}
		}
		var sup = "";
		var sub = "";
		var i;
		for (i = 0; i < p.ip.length; i++) {
			var d = p.ip.charCodeAt(i) - 48;
			sup += UNI_SUP.charAt(d);
			sub += UNI_SUB.charAt(d);
		}
		parts.push(sup);
		parts.push(sub);
		return parts.join(" ");
	}

	function baseof(p, radix){
		if (p.fp) return "";
		if (typeof BigInt !== "function") return "";
		return sign(p) + BigInt(p.ip).toString(radix).toUpperCase();
	}

	// 先转成 Number。NaN、无穷不显示。十六进制是位型；a×2^x 里 a 是有效数字，x 是无偏指数。
	function floatrows(p){
		var plain = sign(p) + p.ip + (p.fp ? "." + p.fp : "");
		var n = Number(plain);
		if (n !== n || n === Infinity || n === -Infinity) return [];
		var parts = readF64(n);
		if (!parts) return [];
		var specs = [
			["FP64", 52, 11, 1023, "ieee"],
			["FP32", 23, 8, 127, "ieee"],
			["FP16", 10, 5, 15, "ieee"],
			["BF16", 7, 8, 127, "ieee"],
			["FP8 E4M3", 3, 4, 7, "e4m3"],
			["FP8 E5M2", 2, 5, 15, "ieee"]
		];
		var out = [];
		var i;
		for (i = 0; i < specs.length; i++) {
			var s = specs[i];
			out.push([s[0], floatcell(parts, s[1], s[2], s[3], s[4])]);
		}
		return out;
	}

	var F64BUF = null;
	var F64LE = false;

	function f64msb(n){
		if (!F64BUF) {
			F64BUF = new ArrayBuffer(8);
			new Float64Array(F64BUF)[0] = 1;
			F64LE = new Uint8Array(F64BUF)[0] === 0;
		}
		new Float64Array(F64BUF)[0] = n;
		var u = new Uint8Array(F64BUF);
		var b = [];
		var i;
		for (i = 0; i < 8; i++) b.push(F64LE ? u[7 - i] : u[i]);
		return b;
	}

	function readF64(n){
		var b = f64msb(n);
		var sign = b[0] >> 7;
		var exp = ((b[0] & 127) << 4) | (b[1] >> 4);
		if (exp === 2047) return null;
		var frac = (b[1] & 15) * 281474976710656
			+ b[2] * 1099511627776
			+ b[3] * 4294967296
			+ b[4] * 16777216
			+ b[5] * 65536
			+ b[6] * 256
			+ b[7];
		var hex = "0x";
		var i;
		for (i = 0; i < 8; i++) hex += byteHex(b[i]);
		var sig = frac;
		var binExp = -1074;
		if (exp !== 0) {
			sig = frac + 4503599627370496;
			binExp = exp - 1075;
		}
		return { sign: sign, exp: exp, frac: frac, sig: sig, binExp: binExp, hex: hex };
	}

	function floatcell(parts, mant, expBits, bias, mode){
		var st;
		var hex;
		if (mant === 52 && expBits === 11) {
			st = { sign: parts.sign, exp: parts.exp, frac: parts.frac };
			hex = parts.hex;
		}
		else {
			st = encodeFloat(parts, mant, expBits, bias, mode);
			var nibbles = (1 + expBits + mant) / 4;
			hex = "0x" + pad0(packBits(st, mant, expBits).toString(16).toUpperCase(), nibbles);
		}
		return hex + "  " + axText(st, mant, expBits, bias, mode);
	}

	function packBits(st, mant, expBits){
		var bits = st.frac + st.exp * Math.pow(2, mant);
		if (st.sign) bits += Math.pow(2, expBits + mant);
		return bits;
	}

	// 用未舍入的指数判断次正规。E4M3 没有无穷，超过 448 饱和到最大有限值。
	function encodeFloat(parts, mant, expBits, bias, mode){
		var sign = parts.sign;
		var sig = parts.sig;
		var allExp = Math.pow(2, expBits) - 1;
		var emax = mode === "e4m3" ? 8 : allExp - 1 - bias;
		var emin = 1 - bias;
		if (sig === 0) return { sign: sign, exp: 0, frac: 0 };
		var trueExp = parts.binExp + floorLog2(sig);
		if (trueExp < emin) return encodeSub(sign, sig, parts.binExp, mant, emin);
		var top = floorLog2(sig);
		var keep = mant + 1;
		var extra = top + 1 - keep;
		var main = sig;
		if (extra > 0) {
			var div = Math.pow(2, extra);
			main = Math.floor(sig / div);
			var rest = sig - main * div;
			var half = div / 2;
			if (rest > half || (rest === half && main % 2 === 1)) main++;
		}
		else if (extra < 0) main = sig * Math.pow(2, -extra);
		if (main >= Math.pow(2, keep)) {
			main = Math.pow(2, mant);
			trueExp++;
		}
		var frac = main - Math.pow(2, mant);
		if (mode === "e4m3") {
			if (trueExp > emax || (trueExp === emax && frac > 6)) return { sign: sign, exp: 15, frac: 6 };
		}
		else if (trueExp > emax) return { sign: sign, exp: allExp, frac: 0, inf: true };
		return { sign: sign, exp: trueExp + bias, frac: frac };
	}

	function encodeSub(sign, sig, binExp, mant, emin){
		var sh = binExp - emin + mant;
		var q = 0;
		var rest = 0;
		var half = 0;
		var extra = 0;
		if (sh >= 0) q = sig * Math.pow(2, sh);
		else {
			extra = -sh;
			if (extra < 54) {
				var div = Math.pow(2, extra);
				q = Math.floor(sig / div);
				rest = sig - q * div;
				half = div / 2;
			}
		}
		if (extra > 0 && extra < 54 && (rest > half || (rest === half && q % 2 === 1))) q++;
		if (q >= Math.pow(2, mant)) return { sign: sign, exp: 1, frac: 0 };
		return { sign: sign, exp: 0, frac: q };
	}

	function axText(st, mant, expBits, bias, mode){
		var all = Math.pow(2, expBits) - 1;
		if (st.inf || (mode !== "e4m3" && st.exp === all)) {
			if (st.frac) return "NaN";
			return st.sign ? "-Inf" : "Inf";
		}
		if (mode === "e4m3" && st.exp === 15 && st.frac === 7) return "NaN";
		var a;
		var x;
		if (st.exp === 0 && st.frac === 0) {
			a = st.sign ? "-0" : "0";
			x = 0;
		}
		else if (st.exp === 0) {
			a = signedA(st.sign, dyadic(st.frac, mant));
			x = 1 - bias;
		}
		else {
			a = signedA(st.sign, dyadic(Math.pow(2, mant) + st.frac, mant));
			x = st.exp - bias;
		}
		var b = 2;
		return a + "×" + b + sup(x);
	}

	function signedA(signBit, a){
		if (!signBit) return a;
		return "-" + a;
	}

	function dyadic(num, denPow){
		if (!denPow) return String(num);
		if (typeof BigInt !== "function") return String(num / Math.pow(2, denPow));
		var v = BigInt(num) * fivePow(denPow);
		var digits = pad0(v.toString(), denPow + 1);
		var ip = digits.slice(0, digits.length - denPow);
		var fp = digits.slice(digits.length - denPow).replace(/0+$/, "");
		if (!fp) return ip;
		return ip + "." + fp;
	}

	var FIVE = null;
	function fivePow(n){
		if (!FIVE) FIVE = [BigInt(1)];
		var i;
		for (i = FIVE.length; i <= n; i++) FIVE[i] = FIVE[i - 1] * BigInt(5);
		return FIVE[n];
	}

	function floorLog2(n){
		var e = 0;
		var step = [32, 16, 8, 4, 2, 1];
		var val = [4294967296, 65536, 256, 16, 4, 2];
		var i;
		for (i = 0; i < step.length; i++) {
			if (n >= val[i]) {
				n = Math.floor(n / val[i]);
				e += step[i];
			}
		}
		return e;
	}

	function byteHex(b){
		var s = b.toString(16).toUpperCase();
		return s.length < 2 ? "0" + s : s;
	}

	function pad0(s, n){
		while (s.length < n) s = "0" + s;
		return s;
	}

	function splitend(s, n){
		var chunks = [];
		var left = s;
		while (left.length) {
			var take = left.length > n ? n : left.length;
			chunks.push(left.slice(-take));
			left = left.slice(0, -take);
		}
		return chunks;
	}

	function joinrows(rows){
		var lines = [];
		var i;
		for (i = 0; i < rows.length; i++) lines.push(rows[i][0] + "\t" + rows[i][1]);
		return lines.join("\n");
	}

	function paint(rows){
		var list = page.doms.numList;
		if (!list) return;
		if (!rows.length) {
			list.innerHTML = "";
			return;
		}
		var html = "";
		var copyName = esc(SK.t("web.copy") || "复制");
		var speakName = esc(SK.t("dict.speak") || "发音");
		var i;
		for (i = 0; i < rows.length; i++) {
			var raw = rows[i][1] || "";
			var v = esc(raw);
			var say = esc(rows[i][2] || raw);
			var lang = SPEAK[rows[i][0]] || "";
			html += "<span>" + esc(rows[i][0]) + "</span><div class=\"num-v\">" + v + "</div><div class=\"num-ops\">";
			if (raw) {
				html += "<button type=\"button\" data-act=\"copy\" data-v=\"" + v + "\" data-k=\"web.copy\">" + copyName + "</button>";
				html += "<button type=\"button\" data-act=\"speak\" data-lang=\"" + lang + "\" data-v=\"" + say + "\" data-k=\"dict.speak\">" + speakName + "</button>";
			}
			html += "</div>";
		}
		list.innerHTML = html;
	}

	var esc = SK.esc;

	SK.numread = numread;
})();
