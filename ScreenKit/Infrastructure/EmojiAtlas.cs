namespace ScreenKit;

/// <summary>emoji 图集：构建时用网页同款 Noto Color Emoji 渲染成 Assets\emoji-atlas.png（64px 格，40 列）。</summary>
static class EmojiAtlas {
	public const int Cell = 64;
	const int Cols = 40;

	static BitmapSource sheet;
	static bool tried;

	public static BitmapSource Get(int idx) {
		if (idx < 0) return null;
		ensure();
		if (sheet == null) return null;
		var x = idx % Cols * Cell;
		var y = idx / Cols * Cell;
		if (x + Cell > sheet.PixelWidth || y + Cell > sheet.PixelHeight) return null;
		try {
			var crop = new CroppedBitmap(sheet, new Int32Rect(x, y, Cell, Cell));
			crop.Freeze();
			return crop;
		}
		catch {
			return null;
		}
	}

	static void ensure() {
		if (tried) return;
		tried = true;
		try {
			var p = Path.Combine(AppContext.BaseDirectory, "Assets", "emoji-atlas.png");
			if (!File.Exists(p)) return;
			var bmp = new BitmapImage();
			bmp.BeginInit();
			bmp.CacheOption = BitmapCacheOption.OnLoad;
			bmp.UriSource = new Uri("file:///" + p.Replace('\\', '/'));
			bmp.EndInit();
			bmp.Freeze();
			sheet = bmp;
		}
		catch (Exception ex) {
			try { CaptureLog.Info("symbol: atlas " + ex.Message); } catch { }
		}
	}
}
