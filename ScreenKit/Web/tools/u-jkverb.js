(function(){
	var page = null;
	var timer = 0, gen = 0;

	if (typeof SK === "undefined" || !SK.regutil) return;

	var PICKMEAN = {};
	// 中文界面示例说明用中文，其余界面用英文。
	var PICKS = [
		["ko", "먹고 싶었어요", "想吃", "wanted to eat"],
		["ko", "먹을 수 없었어요", "没能吃", "could not eat"],
		["ko", "먹어야 했어요", "不得不吃", "had to eat"],
		["ko", "먹지 말아요", "别吃", "don't eat"],
		["ko", "먹지 마세요", "请不要吃", "please don't eat"],
		["ko", "먹을 거예요", "要吃 · 打算吃", "will eat · intend to eat"],
		["ko", "먹고 싶지 않았어요", "不想吃", "didn't want to eat"],
		["ko", "먹으셨어요", "吃了（敬语·过去）", "ate (honorific, past)"],
		["ko", "가셨겠네요", "（他）去了吧", "so (he) went"],
		["ko", "먹으시겠어요", "您要吃吗？", "will you eat?"],
		["ko", "읽으시겠어요", "您要读吗？", "will you read?"],
		["ko", "도와 드렸어요", "帮了（谦让）", "helped (humble)"],
		["ko", "먹었네요", "原来吃了", "ate, I see"],
		["ko", "먹을까요", "要吃吗？", "shall we eat?"],
		["ko", "먹는군요", "（他）原来在吃", "so (he) is eating"],
		["ko", "공부해야 했어요", "不得不学习", "had to study"],
		["ko", "살 수 있어요", "能活", "can live"],
		["ko", "몰라요", "不知道", "don't know"],
		["ko", "갔어요", "去了", "went"],
		["ko", "먹나", "吃吗？（庆尚方言）", "eat? (Gyeongsang)"],
		["ko", "먹슴다", "吃（咸镜方言）", "eat (Hamgyong)"],
		["ja", "食べさせられました", "被迫吃了", "was made to eat"],
		["ja", "食べています", "正在吃", "is eating"],
		["ja", "書かなかった", "没写", "didn't write"],
		["ja", "飲んでいる", "正在喝", "is drinking"],
		["ja", "食べへん", "不吃（关西方言）", "doesn't eat (Kansai)"],
		["ja", "食べず", "没吃（书面语）", "without eating (literary)"],
		["ja", "静かだった", "很安静", "was quiet"]
	];

	SK.regutil("u-jkverb", {
		title: "日韩语变形分析",
		go: "分析",
		live: true,
		own: true,
		noGo: true,
		hideCopy: true,
		hideOut: true,
		body: body,
		open: open,
		relang: open,
		run: run
	});

	var tx = SK.tx;
	var esc = SK.esc;
	var setlab = SK.setlab;

	function body(t){
		page = t;
		var sel = F.CreateDOM(t, { x: "select.pz-sel", name: "pzSel", c: [
			{ x: "option", value: "auto" },
			{ x: "option", value: "ko" },
			{ x: "option", value: "ja" }
		] });
		return [
			F.CreateDOM(t, { x: "p.kv-hint.hint", name: "pzHint" }),
			F.CreateDOM(t, { x: "div.row.pz-row", name: "pzRow", c: [
				{ x: "label.kv-type", name: "pzLang", c: sel },
				{ x: "label.kv-word", name: "pzWord", c: SK.combo("pz-in", "먹고 싶었어요", "输入变形后的词，如 먹으세요、食べさせられました") }
			] }),
			F.CreateDOM(t, { x: "div.pz-out", name: "pzOut" })
		];
	}

	function open(t){
		if (t) page = t;
		if (!page || !page.doms) return;
		var hint = page.doms.pzHint;
		if (hint) {
			F.seta(hint, "data-k", "web.jkverb.hint");
			hint.textContent = tx("web.jkverb.hint", "输入变形后的日语句或韩语句，反推原形、释义，并按语尾逐层拆开：语法、意思、累积形、变形规则、缩略过程。方言和古语在规则栏开头标出。");
		}
		var title = SK.doms.boxTitle;
		if (title) title.textContent = tx("web.tool.jkverb", "日韩语变形分析");
		setlab("pz-word", "web.jkverb.word", "变形后的词");
		setlab("pz-lang", "web.jkverb.lang", "语言");
		SK.combofill("pz-in", pickgroups());
		SK.setopt("pz-sel", "auto", "web.jkverb.auto", "自动");
		SK.setopt("pz-sel", "ko", "web.jkverb.ko", "韩语");
		SK.setopt("pz-sel", "ja", "web.jkverb.ja", "日语");
		var sel = page.doms.pzSel;
		if (sel && !F.attr(sel, "data-bind")) {
			F.seta(sel, "data-bind", "1");
			sel.onchange = run;
		}
		var box = page.doms.pzIn;
		if (box) {
			F.seta(box, "data-kph", "web.jkverb.ph");
			box.placeholder = tx("web.jkverb.ph", "输入变形后的词，如 먹으세요、食べさせられました");
		}
		run();
	}

	function pickgroups(){
		var groups = [], cur = null, i, row;
		var lang = SK.langcode();
		PICKMEAN = {};
		for (i = 0; i < PICKS.length; i++) {
			row = PICKS[i];
			var gloss = lang === "zh" ? row[2] : row[3];
			PICKMEAN[row[1]] = gloss;
			var name = tx("web.jkverb." + row[0], row[0] === "ko" ? "韩语" : "日语");
			if (!cur || cur.g !== name) {
				cur = { g: name, items: [] };
				groups.push(cur);
			}
			cur.items.push({ v: row[1], t: row[1] + "  " + gloss });
		}
		return groups;
	}

	function run(){
		if (timer) SK.cancelafter(timer);
		timer = SK.after(go, 200);
	}

	function go(){
		timer = 0;
		if (!page || !page.doms) return;
		var n = ++gen;
		var box = page.doms.pzIn;
		var sel = page.doms.pzSel;
		var word = String(box ? box.value : "").trim();
		var out = page.doms.pzOut;
		if (!word) {
			if (out) out.innerHTML = "";
			SK.msg("box-msg", "");
			return;
		}
		var qs = "q=" + encodeURIComponent(word) + "&lang=" + encodeURIComponent(sel ? sel.value : "auto") + "&ui=" + encodeURIComponent(SK.langcode());
		fetch("/api/conj/parse?" + qs).then(function(r){ return r.json(); }).then(function(jo){
			if (n !== gen) return;
			if (!jo || jo.code !== 100 || !jo.data) {
				if (out) out.innerHTML = "";
				SK.msg("box-msg", tx("web.jkverb.down", "分析接口不可用"), true);
				return;
			}
			paint(jo.data, word);
			SK.msg("box-msg", "");
		}, function(){
			if (n !== gen) return;
			if (out) out.innerHTML = "";
			SK.msg("box-msg", tx("web.jkverb.down", "分析接口不可用"), true);
		});
	}

	function paint(d, word){
		var out = page.doms.pzOut;
		if (!out) return;
		if (!d.ok) {
			out.innerHTML = '<p class="pz-empty">' + esc(errtip(d.err, word)) + "</p>";
			return;
		}
		var alts = d.alts || [], html = "", i, j, a, l;
		var pick = PICKMEAN[String(word || "").trim()] || "";
		var tm = timestr(d.ms);
		if (tm) html += '<div class="pz-time">' + esc(tm) + "</div>";
		for (i = 0; i < alts.length; i++) {
			a = alts[i];
			var pm = i === 0 ? pick : "";
			html += '<div class="pz-alt">';
			html += '<div class="pz-head"><span class="pz-lemma">' + esc(a.lemma) + "</span>";
			var note = kindname(a.kind, a.irr);
			if (note) html += '<span class="pz-kind">' + esc(note) + "</span>";
			var mean = pm || a.mean || "";
			if (mean) html += '<span class="pz-mean">' + esc(mean) + "</span>";
			for (j = 0; j < (a.tags || []).length; j++) {
				if (pm && pm.indexOf(a.tags[j]) >= 0) continue;
				html += '<span class="pz-tag">' + esc(a.tags[j]) + "</span>";
			}
			html += "</div>";
			html += '<table class="pz-tbl"><thead><tr>'
				+ "<th>" + esc(tx("web.jkverb.c1", "语法")) + "</th>"
				+ "<th>" + esc(tx("web.jkverb.c2", "意思")) + "</th>"
				+ "<th>" + esc(tx("web.jkverb.c3", "累积形")) + "</th>"
				+ "<th>" + esc(tx("web.jkverb.c4", "变形规则")) + "</th>"
				+ "<th>" + esc(tx("web.jkverb.c5", "缩略应用过程")) + "</th>"
				+ "</tr></thead><tbody>";
			for (j = 0; j < (a.layers || []).length; j++) {
				l = a.layers[j];
				html += "<tr>"
					+ '<td class="pz-g">' + esc(l.g) + "</td>"
					+ '<td class="pz-m">' + esc(l.m) + "</td>"
					+ '<td class="pz-c">' + esc(l.c) + "</td>"
					+ '<td class="pz-r">' + esc(l.r) + "</td>"
					+ '<td class="pz-s">' + esc(l.s || "—") + "</td>"
					+ "</tr>";
			}
			html += "</tbody></table></div>";
		}
		out.innerHTML = html;
	}

	function kindname(k, irr){
		var s = k === "a" ? tx("web.jkverb.adj", "adjective")
			: k === "itda" ? "있다"
			: k === "v" ? tx("web.jkverb.verb", "verb") : "";
		var cls = { hada: "하다", reo: "러", reu: "르", eu: "으", d: "ㄷ", b: "ㅂ", s: "ㅅ", h: "ㅎ", si: "시", noa: "놓" };
		if (s && cls[irr]) s += " (" + cls[irr] + ")";
		return s;
	}

	function timestr(ms){
		if (!ms) return "";
		var a = tx("web.verb.tdict", "查词") + " " + fmtms(ms.dict);
		a += " · " + tx("web.verb.tcalc", "计算") + " " + fmtms(ms.calc);
		return a;
	}

	function fmtms(v){
		v = Math.round(Number(v || 0) * 10) / 10;
		return v < 1 ? "<1 ms" : Math.round(v) + " ms";
	}

	function errtip(err, word){
		if (err === "empty") return tx("web.jkverb.empty", "请输入要分析的词");
		if (err === "toolong") return tx("web.jkverb.toolong", "词太长了");
		if (err === "none") return tx("web.jkverb.miss", "没有拆出合适的词形：" + word);
		return err || tx("web.jkverb.miss", "没有拆出合适的词形：" + word);
	}
})();

