using System.Collections.Generic;

namespace ScreenKit;

/// <summary>一层语法：语法点写法、意思、累积形、变形规则、缩略过程。</summary>
sealed class ParseLayer {
	public string Gram = "";
	public string Mean = "";
	public string Cum = "";
	public string Rule = "";
	public string Con = "";
	public string Surf = "";
}

/// <summary>一种解读。</summary>
sealed class ParseAlt {
	public string Lemma = "";
	public string Kind = "";
	public string Irr = "";
	public string Mean = "";
	public List<string> Tags = new();
	public List<ParseLayer> Layers = new();
	public bool Verified;
	public int Score;
}

/// <summary>HANGUL 等词形分析结果。</summary>
sealed class ParseResult {
	public bool Ok = true;
	public string Err = "";
	public string Q = "";
	public string Lang = "";
	public List<ParseAlt> Alts = new();
	public double MsDict;
	public double MsCalc;
}

