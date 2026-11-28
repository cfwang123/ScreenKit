namespace ScreenKit;

/// <summary>日/韩/英动词变形的统一入口。网页走 HTTP，词典工具以后直接调这里。</summary>
static class ConjApi {
	/// <summary>按语言分发。ko/en 用 type（也接受 kind），ja 用 kind/flag/sub。obj1/obj2 只给英语动词。
	/// read 是日语词条的假名读法，只给口语强调形用。</summary>
	public static ConjResult Build(string lang, string word, string kind, string flag, string sub, string type, string uiLang, string obj1 = "", string obj2 = "", string read = "") {
		var l = (lang ?? "ja").Trim().ToLowerInvariant();
		if (l.StartsWith("ko", StringComparison.Ordinal))
			return KoConj.Build(word, pick(type, kind), uiLang);
		if (l.StartsWith("en", StringComparison.Ordinal))
			return EnConj.Build(word, pick(type, kind), uiLang, obj1, obj2);
		return JpConj.Build(word, kind, flag, sub, uiLang, read);
	}

	static string pick(string a, string b) =>
		string.IsNullOrWhiteSpace(a) ? (b ?? "") : a;
}
