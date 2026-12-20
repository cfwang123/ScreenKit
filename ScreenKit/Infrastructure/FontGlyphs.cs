using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace ScreenKit;

sealed class FontGlyphs {
	HashSet<int> cps = new();
	Typeface face;
	RunProps props;
	Source source;
	ParProps para;
	TextFormatter formatter;
	readonly Dictionary<string, bool> shaped = new(StringComparer.Ordinal);

	public int Count => cps.Count;

	public FontGlyphs(string family) {
		try {
			var ff = new FontFamily(family);
			face = new Typeface(ff, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
			GlyphTypeface gt = null;
			if (!face.TryGetGlyphTypeface(out gt)) {
				foreach (var tf in ff.GetTypefaces()) {
					if (tf.TryGetGlyphTypeface(out var hit)) {
						face = tf;
						gt = hit;
						break;
					}
				}
			}
			if (gt == null) return;
			var map = gt.CharacterToGlyphMap;
			cps = new HashSet<int>(map.Keys);
			props = new RunProps(face) { PixelsPerDip = 1 };
			source = new Source(props) { PixelsPerDip = 1 };
			para = new ParProps(props);
			formatter = TextFormatter.Create();
		}
		catch { }
	}

	public bool Covers(string text) {
		if (string.IsNullOrEmpty(text) || cps.Count == 0) return false;
		var n = 0;
		for (var i = 0; i < text.Length; i++) {
			var cp = (int)text[i];
			if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				cp = char.ConvertToUtf32(text[i], text[++i]);
			n++;
			if (cp is 0x200D or 0xFE0E or 0xFE0F) continue;
			if (!cps.Contains(cp)) return false;
		}
		return n <= 1 || shapeone(text);
	}

	bool shapeone(string text) {
		if (shaped.TryGetValue(text, out var ok)) return ok;
		ok = false;
		try {
			source.Text = text;
			var line = formatter.FormatLine(source, 0, 10000, para, null);
			if (line != null) {
				var n = 0;
				foreach (var igr in line.GetIndexedGlyphRuns()) {
					var gr = igr?.GlyphRun;
					if (gr?.GlyphIndices == null) continue;
					var adv = gr.AdvanceWidths;
					for (var i = 0; i < gr.GlyphIndices.Count; i++) {
						var w = adv != null && i < adv.Count ? adv[i] : 1;
						if (w > 0.01) n++;
					}
				}
				ok = n == 1;
			}
		}
		catch { ok = false; }
		shaped[text] = ok;
		return ok;
	}

	sealed class RunProps : TextRunProperties {
		readonly Typeface face;

		public RunProps(Typeface face) => this.face = face;

		public override Typeface Typeface => face;
		public override double FontRenderingEmSize => 17;
		public override double FontHintingEmSize => 17;
		public override TextDecorationCollection TextDecorations => null;
		public override Brush ForegroundBrush => Brushes.Black;
		public override Brush BackgroundBrush => null;
		public override CultureInfo CultureInfo => CultureInfo.CurrentUICulture;
		public override TextEffectCollection TextEffects => null;
		public override BaselineAlignment BaselineAlignment => BaselineAlignment.Baseline;
		public override TextRunTypographyProperties TypographyProperties => null;
		public override NumberSubstitution NumberSubstitution => null;
	}

	sealed class Source : TextSource {
		readonly RunProps props;
		public string Text = "";

		public Source(RunProps props) => this.props = props;

		public override TextRun GetTextRun(int index) {
			if (index >= Text.Length) return new TextEndOfParagraph(1);
			return new TextCharacters(Text.Substring(index), props);
		}

		public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int limit) =>
			new(0, new CultureSpecificCharacterBufferRange(
				CultureInfo.CurrentUICulture, new CharacterBufferRange("", 0, 0)));

		public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int index) => index;
	}

	sealed class ParProps : TextParagraphProperties {
		readonly RunProps props;

		public ParProps(RunProps props) => this.props = props;

		public override FlowDirection FlowDirection => FlowDirection.LeftToRight;
		public override TextAlignment TextAlignment => TextAlignment.Left;
		public override double LineHeight => 0;
		public override bool FirstLineInParagraph => true;
		public override TextRunProperties DefaultTextRunProperties => props;
		public override TextWrapping TextWrapping => TextWrapping.NoWrap;
		public override TextMarkerProperties TextMarkerProperties => null;
		public override double Indent => 0;
	}
}
