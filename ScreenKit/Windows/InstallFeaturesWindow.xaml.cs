using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace ScreenKit;

/// <summary>
/// 安装功能：功能选择（确认即安装/卸载）、onnx 语音模型、Windows 语音、语音识别与 OCR。
/// 各类语音模型与系统语言功能包不在功能选择树里处理。
/// </summary>
partial class InstallFeaturesWindow : Window {
	// 状态徽章色（未安装用强对比，避免与「已安装」混淆）
	static readonly Brush MissBg = freeze(Color.FromRgb(0xFE, 0xE2, 0xE2));
	static readonly Brush MissFg = freeze(Color.FromRgb(0xB9, 0x1C, 0x1C));
	static readonly Brush PartBg = freeze(Color.FromRgb(0xFE, 0xF3, 0xC7));
	static readonly Brush PartFg = freeze(Color.FromRgb(0xB4, 0x53, 0x09));
	static readonly Brush OkBg = freeze(Color.FromRgb(0xD1, 0xFA, 0xE5));
	static readonly Brush OkFg = freeze(Color.FromRgb(0x04, 0x78, 0x57));
	static readonly Brush AddBg = freeze(Color.FromRgb(0xDC, 0xFC, 0xE7));

	readonly List<FeaturePickNode> pickRoots = new();
	bool picksync;
	readonly List<FeatureItem> featItems = new();
	readonly ObservableCollection<FeatRow> featRows = new();
	bool featUiLoading;

	readonly ObservableCollection<TtsRow> ttsRows = new();
	List<TtsInstallItem> ttsAll = new();
	readonly bool firstRun;
	readonly FeatureKind[] preferSelect;
	readonly bool openTtsTab;
	bool ttsLoaded;
	bool ttsUiLoading;
	CancellationTokenSource cts;
	bool busy;
	bool proxyui;

	static SolidColorBrush freeze(Color c) {
		var b = new SolidColorBrush(c);
		if (b.CanFreeze) b.Freeze();
		return b;
	}

	public bool NeedRefresh { get; private set; }
	public bool NeedRestart { get; private set; }

	/// <param name="firstRun">首次启动：默认不勾选。</param>
	/// <param name="preferSelect">使用前提示时预勾选的组件。</param>
	/// <param name="openTtsTab">打开时切到 onnx语音模型 Tab。</param>
	public InstallFeaturesWindow(bool firstRun = false, FeatureKind[] preferSelect = null, bool openTtsTab = false) {
		this.firstRun = firstRun;
		this.preferSelect = preferSelect;
		this.openTtsTab = openTtsTab;
		InitializeComponent();
		applyinstlang();
		if (openTtsTab) {
			try { tabmain.SelectedItem = tabtts; } catch { }
		}
		else {
			try { tabmain.SelectedItem = tabpick; } catch { }
		}
		WindowEsc.Attach(this, () => {
			if (busy) return;
			Close();
		});
		bconfirm.Click += async (_, _) => await confirmpick();
		breset.Click += (_, _) => resetpick();
		etree.AddHandler(CheckBox.PreviewMouseLeftButtonDownEvent,
			new MouseButtonEventHandler(onpickcheckdown), true);
		etree.AddHandler(CheckBox.ClickEvent, new RoutedEventHandler(onpickclick), true);
		binstall.Click += async (_, _) => {
			if (tabmain.SelectedItem == tabwinlang) await runwinlang(true);
			else if (tabmain.SelectedItem == tabchrome) await runchrome(true);
			else if (tabmain.SelectedItem == tabfeat) await runfeat(true);
			else await runinstall();
		};
		bdelete.Click += async (_, _) => {
			if (tabmain.SelectedItem == tabwinlang) await runwinlang(false);
			else if (tabmain.SelectedItem == tabchrome) await runchrome(false);
			else if (tabmain.SelectedItem == tabfeat) await runfeat(false);
			else await rundelete();
		};
		bcancel.Click += (_, _) => {
			try { cts?.Cancel(); } catch { }
		};
		bclose.Click += (_, _) => {
			if (busy) {
				MessageBox.Show(this, Loc.T("inst.busy"), Title,
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}
			Close();
		};
		bmissing.Click += (_, _) => selectmissing();
		bnone.Click += (_, _) => selectall(false);
		ball.Click += (_, _) => selectall(true);
		bttsrefresh.Click += async (_, _) => await loadtts(force: true);
		ettslang.SelectionChanged += (_, _) => {
			if (!ttsUiLoading) applyttsfilter();
		};
		cttsmissing.Checked += (_, _) => applyttsfilter();
		cttsmissing.Unchecked += (_, _) => applyttsfilter();
		cttssupported.Checked += (_, _) => applyttsfilter();
		cttssupported.Unchecked += (_, _) => applyttsfilter();
		cttsheader.Checked += (_, _) => setttscheckall(true);
		cttsheader.Unchecked += (_, _) => {
			// 仅在用户点表头时清空；避免筛选重建误触
			if (!ttsUiLoading) setttscheckall(false);
		};
		bwinlangrefresh.Click += async (_, _) => await loadwinlang(true);
		bwinlangcopy.Click += (_, _) => copywinlangcmd();
		cwinlangonly.Checked += (_, _) => applywinlangfilter();
		cwinlangonly.Unchecked += (_, _) => applywinlangfilter();
		cwinlangheader.Checked += (_, _) => setwinlangcheck(true);
		cwinlangheader.Unchecked += (_, _) => {
			if (!winlangUiLoading) setwinlangcheck(false);
		};
		bchromerefresh.Click += async (_, _) => await loadchrome();
		bchromemodel.Click += (_, _) => openchromemodel();
		lkchromepage.Click += (_, _) => openchromepage();
		echromekind.SelectionChanged += (_, _) => {
			if (!chromeUiLoading) applychromefilter();
		};
		echromelang.SelectionChanged += (_, _) => {
			if (!chromeUiLoading) applychromefilter();
		};
		cchromeonly.Checked += (_, _) => applychromefilter();
		cchromeonly.Unchecked += (_, _) => applychromefilter();
		cchromeheader.Checked += (_, _) => setchromecheck(true);
		cchromeheader.Unchecked += (_, _) => {
			if (!chromeUiLoading) setchromecheck(false);
		};
		cfeatheader.Checked += (_, _) => {
			if (!featUiLoading) setfeatcheck(true);
		};
		cfeatheader.Unchecked += (_, _) => {
			if (!featUiLoading) setfeatcheck(false);
		};
		tabmain.SelectionChanged += async (_, _) => {
			applytabbuttons();
			if (tabmain.SelectedItem == tabtts && !ttsLoaded && !busy)
				await loadtts(force: false);
			if (tabmain.SelectedItem == tabwinlang && !winlangLoaded && !busy)
				await loadwinlang(false);
			if (tabmain.SelectedItem == tabchrome && !chromeLoaded && !busy)
				await loadchrome();
		};
		lvtss.ItemsSource = ttsRows;
		lvchrome.ItemsSource = chromeRows;
		lvfeat.ItemsSource = featRows;
		loadproxy();
		rproxysys.Checked += (_, _) => onproxy();
		rproxyman.Checked += (_, _) => onproxy();
		rproxyoff.Checked += (_, _) => onproxy();
		eproxyaddr.LostFocus += (_, _) => saveproxy();
		eproxyaddr.KeyDown += (_, e) => {
			if (e.Key != Key.Enter) return;
			saveproxy();
			e.Handled = true;
		};
		Loaded += async (_, _) => {
			rebuildpick();
			loadfeat();
			applytabbuttons();
			_ = loadtts(force: false);
		};
		Closing += (_, e) => {
			if (busy) {
				e.Cancel = true;
				MessageBox.Show(this, Loc.T("inst.busy"), Title,
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}
			try { cts?.Cancel(); } catch { }
		};
	}

	void applyinstlang() {
		if (firstRun) Title = Loc.T("inst.welcome");
		else if (preferSelect != null && preferSelect.Length > 0) Title = Loc.T("inst.need.title");
		else Title = Loc.T("inst.title");
		lbtitle.Text = Title;
		tabpick.Header = Loc.T("inst.tab.pick");
		tabfeat.Header = Loc.T("inst.tab.feat");
		tabtts.Header = Loc.T("inst.tab.tts");
		tabwinlang.Header = Loc.T("inst.tab.winlang");
		tabchrome.Header = Loc.T("inst.tab.chrome");
		lbpickhint.Text = Loc.T(firstRun ? "inst.pick.hint.first" : "inst.pick.hint");
		lbfeathint.Text = Loc.T("inst.feat.hint");
		cfeatheader.ToolTip = Loc.T("inst.tts.selectall");
		bconfirm.Content = Loc.T("inst.pick.confirm");
		bconfirm.ToolTip = Loc.T("inst.pick.confirm.tip");
		breset.Content = Loc.T("inst.pick.reset");
		breset.ToolTip = Loc.T(firstRun ? "inst.pick.reset.tip.first" : "inst.pick.reset.tip");
		lbttshint.Text = Loc.T("inst.tts.hint");
		lbttslang.Text = Loc.T("inst.tts.lang");
		cttsmissing.Content = Loc.T("inst.tts.onlymissing");
		cttssupported.Content = Loc.T("inst.tts.onlysupported");
		cttssupported.ToolTip = Loc.T("inst.tts.onlysupported.tip");
		bttsrefresh.Content = Loc.T("inst.tts.refresh");
		cttsheader.ToolTip = Loc.T("inst.tts.selectall");
		lbwinlanghint.Text = Loc.T("inst.winlang.hint");
		cwinlangonly.Content = Loc.T("inst.win.only");
		bwinlangrefresh.Content = Loc.T("inst.win.refresh");
		bwinlangcopy.Content = Loc.T("inst.win.copy");
		cwinlangheader.ToolTip = Loc.T("inst.tts.selectall");
		lbwinlangadmin.Text = WinTtsPack.IsAdmin() ? Loc.T("inst.win.admin") : Loc.T("inst.win.user");
		lbwinlangcolitem.Text = Loc.T("inst.winlang.col.item");
		lbwinlangcoldetail.Text = Loc.T("inst.winlang.col.detail");
		lbwinlangcolstate.Text = Loc.T("inst.win.col.state");
		lbwinlangcolpack.Text = Loc.T("inst.win.col.pack");
		lbchromehint.Text = Loc.T("inst.chrome.hint");
		lbchromelang.Text = Loc.T("inst.tts.lang");
		lbchromekind.Text = Loc.T("inst.chrome.kind");
		cchromeonly.Content = Loc.T("inst.chrome.onlymissing");
		bchromerefresh.Content = Loc.T("inst.chrome.refresh");
		bchromemodel.Content = Loc.T("inst.chrome.model");
		bchromemodel.ToolTip = Loc.T("inst.chrome.model.tip");
		rnchromepage.Text = Loc.T("inst.chrome.page");
		lkchromepage.ToolTip = Loc.T("inst.chrome.page.tip");
		cchromeheader.ToolTip = Loc.T("inst.tts.selectall");
		fillchromekind();
		bmissing.Content = Loc.T("inst.sel.missing");
		bmissing.ToolTip = Loc.T("inst.sel.missing.tip");
		bnone.Content = Loc.T("inst.sel.none");
		ball.Content = Loc.T("inst.sel.all");
		bcancel.Content = Loc.T("cancel");
		bdelete.Content = Loc.T("inst.delete");
		bdelete.ToolTip = Loc.T("inst.delete.tip");
		binstall.Content = Loc.T("inst.install");
		bclose.Content = Loc.T("close");
		lbproxy.Text = Loc.T("set.proxy");
		rproxysys.Content = Loc.T("set.proxy.system");
		rproxyman.Content = Loc.T("set.proxy.manual");
		rproxyoff.Content = Loc.T("set.proxy.off");
		eproxyaddr.ToolTip = Loc.T("set.proxy.hint");
		if (lvfeat.View is GridView gfeat && gfeat.Columns.Count >= 6) {
			gfeat.Columns[1].Header = Loc.T("inst.col.name");
			gfeat.Columns[2].Header = Loc.T("inst.col.cat");
			gfeat.Columns[3].Header = Loc.T("inst.col.detail");
			gfeat.Columns[4].Header = Loc.T("inst.col.size");
			gfeat.Columns[5].Header = Loc.T("inst.col.state");
		}
		if (lvtss.View is GridView gv && gv.Columns.Count >= 6) {
			gv.Columns[1].Header = Loc.T("inst.col.model");
			gv.Columns[2].Header = Loc.T("inst.col.lang");
			gv.Columns[3].Header = Loc.T("inst.col.engine");
			gv.Columns[4].Header = Loc.T("inst.col.size");
			gv.Columns[5].Header = Loc.T("inst.col.state");
		}
		if (string.IsNullOrWhiteSpace(lbstatus.Text) || lbstatus.Text == "就绪" || lbstatus.Text == Loc.T("ready"))
			lbstatus.Text = Loc.T("ready");
	}

	void applytabbuttons() {
		var onPack = tabmain.SelectedItem == tabtts
			|| tabmain.SelectedItem == tabwinlang
			|| tabmain.SelectedItem == tabchrome
			|| tabmain.SelectedItem == tabfeat;
		var ready = !busy && !winlangQuerying;
		binstall.IsEnabled = ready && onPack;
		bdelete.IsEnabled = ready && onPack;
		bconfirm.IsEnabled = !busy;
		breset.IsEnabled = !busy;
		bcancel.IsEnabled = busy || winlangQuerying;
		binstall.IsDefault = ready && onPack;
		bconfirm.IsDefault = !onPack && ready;
	}

	// ───────── 功能选择 Tab ─────────

	void rebuildpick() {
		pickRoots.Clear();
		pickRoots.AddRange(FeaturePick.BuildTree());
		applypickdefault();
		etree.ItemsSource = null;
		etree.ItemsSource = pickRoots;
		foreach (var n in pickRoots)
			watchpick(n);
		updatepicksum();
		Dispatcher.BeginInvoke(new Action(() => expandpick(etree)),
			System.Windows.Threading.DispatcherPriority.Loaded);
	}

	void applypickdefault() {
		if (preferSelect != null && preferSelect.Length > 0)
			FeaturePick.ApplyInstalled(pickRoots, extraKinds: preferSelect);
		else if (firstRun)
			FeaturePick.ApplyNone(pickRoots);
		else
			FeaturePick.ApplyInstalled(pickRoots);
		FeaturePick.RefreshDiff(pickRoots);
	}

	void resetpick() {
		if (busy) return;
		applypickdefault();
		updatepicksum();
	}

	void watchpick(FeaturePickNode n) {
		if (n == null) return;
		n.PropertyChanged += (_, e) => {
			if (e.PropertyName != nameof(FeaturePickNode.IsChecked) || picksync) return;
			picksync = true;
			try { FeaturePick.SyncShared(pickRoots); }
			finally { picksync = false; }
			updatepicksum();
		};
		foreach (var c in n.Children)
			watchpick(c);
	}

	void expandpick(ItemsControl ic) {
		if (ic == null) return;
		foreach (var o in ic.Items) {
			if (ic.ItemContainerGenerator.ContainerFromItem(o) is TreeViewItem tvi) {
				tvi.IsExpanded = true;
				expandpick(tvi);
			}
		}
	}

	void onpickcheckdown(object sender, MouseButtonEventArgs e) {
		if (busy) {
			e.Handled = true;
			return;
		}
		var src = e.OriginalSource as DependencyObject;
		var cb = src as CheckBox ?? findparent<CheckBox>(src);
		if (cb?.DataContext is not FeaturePickNode n || !n.IsGroup) return;
		var allOn = n.Children.Count > 0 && n.Children.All(c => c.IsChecked == true);
		n.SetCheck(!allOn, fromUi: true);
		e.Handled = true;
		updatepicksum();
	}

	void onpickclick(object sender, RoutedEventArgs e) {
		if (busy) return;
		updatepicksum();
	}

	void updatepicksum() {
		if (lbadd == null || lbdel == null) return;
		FeaturePick.DiffSelection(pickRoots, out var addN, out var addSz, out var delN, out var delSz, firstRun);
		lbadd.Text = Loc.T("inst.pick.delta.add", addN, FeatureInstaller.FormatBytes(addSz));
		lbdel.Text = Loc.T("inst.pick.delta.del", delN, FeatureInstaller.FormatBytes(delSz));
		var muted = (Brush)FindResource("TextMuted");
		if (addN > 0) {
			badd.Background = AddBg;
			lbadd.Foreground = OkFg;
		}
		else {
			badd.Background = Brushes.Transparent;
			lbadd.Foreground = muted;
		}
		if (delN > 0) {
			bdel.Background = MissBg;
			lbdel.Foreground = MissFg;
		}
		else {
			bdel.Background = Brushes.Transparent;
			lbdel.Foreground = muted;
		}
	}

	async Task confirmpick() {
		if (busy) return;
		foreach (var it in featItems)
			FeatureInstaller.RefreshState(it);
		FeaturePick.CollectDelta(pickRoots, out var addKinds, out var delKinds, firstRun);
		var add = featItems.Where(x => addKinds.Contains(x.Kind)).ToList();
		var del = featItems.Where(x => delKinds.Contains(x.Kind)).ToList();
		if (add.Count == 0 && del.Count == 0) {
			MessageBox.Show(this, Loc.T("inst.pick.nodelta"), Title,
				MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}
		await runpick(add, del);
	}

	void loadfeat() {
		featItems.Clear();
		featItems.AddRange(FeatureInstaller.BuildCatalog(
			firstRunDefaults: firstRun,
			preferSelect: firstRun ? null : preferSelect));
		fillfeatrows();
		refreshmirror();
	}

	void refreshmirror() {
		var prefix = firstRun ? Loc.T("inst.mirror.firstrun")
			: preferSelect != null && preferSelect.Length > 0 ? Loc.T("inst.mirror.prefer")
			: Loc.T("inst.mirror.default");
		lbmirror.Text = prefix + FeatureInstaller.MirrorHint();
	}

	void loadproxy() {
		proxyui = true;
		var mode = HttpProxy.NormalizeMode(HttpProxy.Mode);
		rproxysys.IsChecked = mode == "system";
		rproxyman.IsChecked = mode == "manual";
		rproxyoff.IsChecked = mode == "off";
		eproxyaddr.Text = string.IsNullOrWhiteSpace(HttpProxy.Addr) ? "127.0.0.1:7897" : HttpProxy.Addr;
		syncproxybox();
		proxyui = false;
	}

	void onproxy() {
		if (proxyui) return;
		syncproxybox();
		saveproxy();
		refreshmirror();
	}

	void syncproxybox() {
		var man = rproxyman.IsChecked == true;
		eproxyaddr.IsEnabled = man;
		eproxyaddr.Opacity = man ? 1 : 0.55;
	}

	void saveproxy() {
		var mode = rproxyman.IsChecked == true ? "manual"
			: rproxyoff.IsChecked == true ? "off" : "system";
		var addr = (eproxyaddr.Text ?? "").Trim();
		if (addr.Length == 0) addr = "127.0.0.1:7897";
		var mw = Application.Current?.Windows.OfType<MainWindow>().FirstOrDefault();
		if (mw != null) mw.SetHttpProxy(mode, addr);
		else {
			HttpProxy.Mode = mode;
			HttpProxy.Addr = addr;
			HttpProxy.Enabled = mode == "manual";
		}
	}

	// ───────── 发音人 Tab ─────────

	async Task loadtts(bool force) {
		if (busy && force) return;
		setstatus(Loc.T("inst.tts.loading"));
		var log = new Progress<string>(appendlog);
		try {
			bttsrefresh.IsEnabled = false;
			var list = await Task.Run(async () =>
				await TtsInstallCatalog.LoadAllAsync(log, CancellationToken.None, force)
					.ConfigureAwait(false)).ConfigureAwait(true);
			ttsAll = list ?? new List<TtsInstallItem>();
			ttsLoaded = true;
			lbttssource.Text = string.Format(Loc.T("inst.tts.source"), TtsInstallCatalog.LastSource, ttsAll.Count);
			filllangcombo();
			applyttsfilter();
			setstatus(string.Format(Loc.T("inst.tts.ready"), ttsAll.Count, TtsInstallCatalog.LastSource));
		}
		catch (Exception ex) {
			appendlog(string.Format(Loc.T("inst.tts.loadfail.log"), ex.Message));
			setstatus(Loc.T("inst.tts.loadfail"));
			CaptureLog.Ex("loadtts", ex);
		}
		finally {
			bttsrefresh.IsEnabled = !busy;
		}
	}

	void filllangcombo() {
		ttsUiLoading = true;
		var prev = (ettslang.SelectedItem as ComboBoxItem)?.Tag as string;
		ettslang.Items.Clear();
		foreach (var (code, label) in TtsInstallCatalog.LanguageOptions(ttsAll)) {
			ettslang.Items.Add(new ComboBoxItem {
				Content = label,
				Tag = code ?? "",
			});
		}
		// 恢复选择
		var pick = 0;
		for (var i = 0; i < ettslang.Items.Count; i++) {
			if (ettslang.Items[i] is ComboBoxItem ci
				&& string.Equals(ci.Tag as string, prev, StringComparison.OrdinalIgnoreCase)) {
				pick = i;
				break;
			}
		}
		// 默认中文（若有）
		if (string.IsNullOrEmpty(prev)) {
			for (var i = 0; i < ettslang.Items.Count; i++) {
				if (ettslang.Items[i] is ComboBoxItem ci && (ci.Tag as string) == "zh") {
					pick = i;
					break;
				}
			}
		}
		if (ettslang.Items.Count > 0)
			ettslang.SelectedIndex = pick;
		ttsUiLoading = false;
	}

	void applyttsfilter() {
		ttsUiLoading = true;
		var lang = (ettslang.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
		var onlyMissing = cttsmissing.IsChecked == true;
		var onlySupported = cttssupported.IsChecked == true;

		// 同步 Selected 从现有 rows
		var selectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var r in ttsRows) {
			if (r.Selected) selectedIds.Add(r.Item.Id);
			// 写回 item
			r.Item.Selected = r.Selected;
		}

		ttsRows.Clear();
		IEnumerable<TtsInstallItem> q = ttsAll;
		if (onlySupported)
			q = q.Where(x => x.AppSupported);
		q = TtsInstallCatalog.Filter(q, lang, onlyMissing);

		foreach (var it in q) {
			// 保持用户已勾选；否则不默认勾选
			it.Selected = selectedIds.Contains(it.Id);
			ttsRows.Add(new TtsRow(it));
		}
		cttsheader.IsChecked = false;
		ttsUiLoading = false;
		var miss = ttsRows.Count(r => r.IsMissing);
		var ok = ttsRows.Count - miss;
		lbttssource.Text = miss > 0
			? string.Format(Loc.T("inst.tts.filter"), TtsInstallCatalog.LastSource, ttsRows.Count, ttsAll.Count, miss, ok)
			: string.Format(Loc.T("inst.tts.filter.all"), TtsInstallCatalog.LastSource, ttsRows.Count, ttsAll.Count);
		lbttssource.Foreground = miss > 0 ? MissFg : (Brush)FindResource("TextMuted");
	}

	void setttscheckall(bool on) {
		foreach (var r in ttsRows) {
			r.Selected = on;
			r.Item.Selected = on;
			r.Notify();
		}
	}

	// ───────── 选择 / 安装 ─────────

	void selectmissing() {
		if (busy) return;
		if (tabmain.SelectedItem == tabtts) {
			foreach (var r in ttsRows) {
				r.Selected = r.Item.State != FeatureInstallState.Installed;
				r.Item.Selected = r.Selected;
				r.Notify();
			}
		}
		else if (tabmain.SelectedItem == tabwinlang) {
			winlangUiLoading = true;
			foreach (var row in winlangleaves())
				row.SetCheck(row.CanSelect && !row.PackInstalled, false);
			foreach (var root in winlangRoots) root.RefreshCheck();
			winlangUiLoading = false;
			refreshwinlangcmd();
		}
		else if (tabmain.SelectedItem == tabchrome) {
			foreach (var r in chromeRows) {
				r.Selected = r.Item.State != FeatureInstallState.Installed;
				r.Notify();
			}
		}
		else if (tabmain.SelectedItem == tabfeat) {
			setfeatcheckmissing();
		}
		else {
			FeaturePick.SelectMissing(pickRoots);
			updatepicksum();
		}
	}

	void selectall(bool on) {
		if (busy) return;
		if (tabmain.SelectedItem == tabtts) {
			setttscheckall(on);
			cttsheader.IsChecked = on;
		}
		else if (tabmain.SelectedItem == tabwinlang) {
			setwinlangcheck(on);
			cwinlangheader.IsChecked = on;
		}
		else if (tabmain.SelectedItem == tabchrome) {
			setchromecheck(on);
			cchromeheader.IsChecked = on;
		}
		else if (tabmain.SelectedItem == tabfeat) {
			featUiLoading = true;
			cfeatheader.IsChecked = on;
			featUiLoading = false;
			setfeatcheck(on);
		}
		else {
			FeaturePick.SelectAll(pickRoots, on);
			updatepicksum();
		}
	}

	static T findparent<T>(DependencyObject d) where T : class {
		while (d != null) {
			if (d is T t) return t;
			d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
		}
		return null;
	}

	static Brush statefg(FeatureInstallState st) => st switch {
		FeatureInstallState.Installed => OkFg,
		FeatureInstallState.Partial => PartFg,
		FeatureInstallState.Update => PartFg,
		_ => MissFg,
	};

	static Brush statebg(FeatureInstallState st) => st switch {
		FeatureInstallState.Installed => OkBg,
		FeatureInstallState.Partial => PartBg,
		FeatureInstallState.Update => PartBg,
		_ => MissBg,
	};

	void setbusy(bool on) {
		busy = on;
		bmissing.IsEnabled = !on;
		bnone.IsEnabled = !on;
		ball.IsEnabled = !on;
		bttsrefresh.IsEnabled = !on;
		ettslang.IsEnabled = !on;
		cttsmissing.IsEnabled = !on;
		cttssupported.IsEnabled = !on;
		etree.IsEnabled = !on;
		lvtss.IsEnabled = !on;
		etreewinlang.IsEnabled = !on;
		bwinlangrefresh.IsEnabled = !on;
		cwinlangonly.IsEnabled = !on;
		cwinlangheader.IsEnabled = !on;
		bchromerefresh.IsEnabled = !on;
		echromelang.IsEnabled = !on;
		echromekind.IsEnabled = !on;
		cchromeonly.IsEnabled = !on;
		cchromeheader.IsEnabled = !on;
		lvchrome.IsEnabled = !on;
		lvfeat.IsEnabled = !on;
		cfeatheader.IsEnabled = !on;
		applytabbuttons();
	}

	void appendlog(string line) {
		if (string.IsNullOrEmpty(line)) return;
		if (!Dispatcher.CheckAccess()) {
			Dispatcher.Invoke(() => appendlog(line));
			return;
		}
		var ts = DateTime.Now.ToString("HH:mm:ss");
		elog.AppendText($"[{ts}] {line}\n");
		elog.ScrollToEnd();
	}

	void setprogress(double v) {
		if (!Dispatcher.CheckAccess()) {
			Dispatcher.Invoke(() => setprogress(v));
			return;
		}
		if (v < 0) v = 0;
		if (v > 1) v = 1;
		pbar.Value = v;
		lbprog.Text = $"{(int)(v * 100)}%";
	}

	void setstatus(string s) {
		if (!Dispatcher.CheckAccess()) {
			Dispatcher.Invoke(() => setstatus(s));
			return;
		}
		lbstatus.Text = s ?? "";
	}

	void setbytes(string s) {
		if (!Dispatcher.CheckAccess()) {
			Dispatcher.Invoke(() => setbytes(s));
			return;
		}
		lbbytes.Text = s ?? "";
	}

	void applyitemprogress(int itemIndex, int itemCount, long batchDone, long batchTotal, long itemExpect, InstallProgress p) {
		if (p == null) return;
		if (!Dispatcher.CheckAccess()) {
			Dispatcher.Invoke(() => applyitemprogress(itemIndex, itemCount, batchDone, batchTotal, itemExpect, p));
			return;
		}
		var baseP = itemIndex / (double)itemCount;
		var span = 1.0 / itemCount;
		var overall = baseP + Math.Max(0, Math.Min(1, p.Overall)) * span;
		setprogress(overall);
		// 合计 = 已完成项 + 当前项已下。当前包比该项预估更大时，分母加上超出的部分。
		var done = batchDone + Math.Max(0L, p.BytesDone);
		if (batchTotal > 0 || done > 0 || p.BytesTotal > 0) {
			var total = ProgressTotal(batchTotal, batchDone, itemExpect, p.BytesDone, p.BytesTotal);
			var bytes = FeatureInstaller.FormatBytes(done)
				+ " / "
				+ (total > 0 ? FeatureInstaller.FormatBytes(total) : "?");
			if (!string.IsNullOrEmpty(p.FileName))
				bytes += " · " + p.FileName;
			if (!string.IsNullOrEmpty(p.Note))
				bytes += " · " + p.Note;
			setbytes(bytes);
		}
		else if (!string.IsNullOrEmpty(p.Note)) {
			setbytes(p.Note + (string.IsNullOrEmpty(p.FileName) ? "" : " · " + p.FileName));
		}
	}

	/// <summary>进度分母。当前包比该项预估更大时，把超出的字节加进整批合计。</summary>
	internal static long ProgressTotal(long batchTotal, long batchDone, long itemExpect, long bytesDone, long bytesTotal) {
		var doneNow = bytesDone < 0 ? 0 : bytesDone;
		var known = bytesTotal > doneNow ? bytesTotal : doneNow;
		var done = batchDone + doneNow;
		var total = batchTotal;
		if (itemExpect > 0 && known > itemExpect)
			total = batchTotal + (known - itemExpect);
		else if (itemExpect <= 0 && batchDone + known > total)
			total = batchDone + known;
		if (total < done) total = done;
		if (total < 0) total = 0;
		return total;
	}

	void refreshfeat(FeatureItem it) {
		if (it == null) return;
		FeatureInstaller.RefreshState(it);
		if (it.Kind == FeatureKind.EmojiFont) {
			EmojiFont.Reset();
			SymbolCatalog.Invalidate();
		}
	}

	void afterpickchange() {
		foreach (var it in featItems)
			refreshfeat(it);
		foreach (var r in featRows)
			r.Notify();
		picksync = true;
		try { FeaturePick.SyncShared(pickRoots); }
		finally { picksync = false; }
		FeaturePick.RefreshDiff(pickRoots);
		updatepicksum();
		updatefeatsum();
	}

	void fillfeatrows() {
		featRows.Clear();
		foreach (var it in featItems) {
			it.Selected = false;
			featRows.Add(new FeatRow(it));
		}
		featUiLoading = true;
		cfeatheader.IsChecked = false;
		featUiLoading = false;
		updatefeatsum();
	}

	void updatefeatsum() {
		if (lbfeatsum == null) return;
		var n = featRows.Count;
		var miss = 0;
		var part = 0;
		var ok = 0;
		foreach (var r in featRows) {
			if (r.Item.State == FeatureInstallState.Installed) ok++;
			else if (r.Item.State == FeatureInstallState.Partial || r.Item.State == FeatureInstallState.Update) part++;
			else miss++;
		}
		lbfeatsum.Text = miss == 0 && part == 0
			? Loc.T("inst.feat.allok", n)
			: Loc.T("inst.feat.sum", n, miss, part, ok);
		lbfeatsum.Foreground = miss > 0 || part > 0 ? MissFg : (Brush)FindResource("TextMuted");
	}

	void setfeatcheck(bool on) {
		foreach (var r in featRows) {
			if (!r.CanSelect) continue;
			r.Selected = on;
			r.Notify();
		}
	}

	void setfeatcheckmissing() {
		foreach (var r in featRows) {
			r.Selected = r.CanSelect && r.Item.State != FeatureInstallState.Installed;
			r.Notify();
		}
	}

	async Task runfeat(bool install) {
		if (busy) return;
		foreach (var r in featRows)
			r.Item.Selected = r.Selected && r.CanSelect;
		foreach (var it in featItems)
			refreshfeat(it);
		var picked = featItems.Where(x => x.Selected).ToList();
		if (install) {
			var add = picked.Where(x => x.State != FeatureInstallState.Installed).ToList();
			if (add.Count == 0) {
				MessageBox.Show(this, Loc.T("inst.feat.install.none"), Title,
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}
			await runpick(add, new List<FeatureItem>());
			clearfeatdone(true);
			return;
		}
		var del = picked.Where(x => x.State != FeatureInstallState.Missing).ToList();
		if (del.Count == 0) {
			MessageBox.Show(this, Loc.T("inst.feat.delete.none"), Title,
				MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}
		var names = del.Select(t => t.Title).Take(12).ToList();
		var more = del.Count - names.Count;
		var msg = string.Format(Loc.T("inst.delete.confirm"),
			string.Join("\n· ", names),
			more > 0 ? string.Format(Loc.T("inst.delete.more"), more) : "");
		if (MessageBox.Show(this, msg, Loc.T("inst.delete.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning)
			!= MessageBoxResult.Yes)
			return;
		await runpick(new List<FeatureItem>(), del);
		clearfeatdone(false);
	}

	void clearfeatdone(bool install) {
		foreach (var r in featRows) {
			if (!r.Selected) continue;
			var done = install
				? r.Item.State == FeatureInstallState.Installed
				: r.Item.State == FeatureInstallState.Missing;
			if (done) r.Selected = false;
		}
	}

	async Task runpick(List<FeatureItem> add, List<FeatureItem> del) {
		cts = new CancellationTokenSource();
		setbusy(true);
		setprogress(0);
		setbytes("");
		var ok = 0;
		var fail = 0;
		var needRestart = false;
		var anyRefresh = false;
		var log = new Progress<string>(appendlog);
		long batchTotal = 0;
		foreach (var it in add)
			batchTotal += it.SizeBytes > 0 ? it.SizeBytes : FeatureInstaller.ExpectedSize(it.Kind);
		var totalSteps = add.Count + del.Count;
		var step = 0;
		long batchDone = 0;
		appendlog(FeatureInstaller.MirrorHint());
		appendlog(Loc.T("inst.pick.apply.start", add.Count, del.Count, FeatureInstaller.FormatBytes(batchTotal)));
		setbytes(batchTotal > 0
			? FeatureInstaller.FormatBytes(0) + " / " + FeatureInstaller.FormatBytes(batchTotal)
			: "");
		try {
			foreach (var it in del) {
				cts.Token.ThrowIfCancellationRequested();
				setstatus(string.Format(Loc.T("inst.delete.step"), step + 1, totalSteps, it.Title));
				appendlog(string.Format(Loc.T("inst.delete.log"), it.Title));
				try {
					await Task.Run(() => FeatureInstaller.Uninstall(it.Kind, log)).ConfigureAwait(true);
					ok++;
					anyRefresh = true;
					if (it.NeedsRestart) needRestart = true;
					refreshfeat(it);
					appendlog(string.Format(Loc.T("inst.delete.ok"), it.Title));
				}
				catch (OperationCanceledException) {
					appendlog(Loc.T("inst.log.cancel"));
					setstatus(Loc.T("inst.log.cancel"));
					goto done;
				}
				catch (Exception ex) {
					fail++;
					appendlog(string.Format(Loc.T("inst.delete.fail"), ex.Message));
					CaptureLog.Ex("Uninstall " + it.Id, ex);
					refreshfeat(it);
				}
				step++;
				setprogress(totalSteps > 0 ? step / (double)totalSteps : 1);
			}
			for (var i = 0; i < add.Count; i++) {
				cts.Token.ThrowIfCancellationRequested();
				var it = add[i];
				var expect = it.SizeBytes > 0 ? it.SizeBytes : FeatureInstaller.ExpectedSize(it.Kind);
				setstatus(string.Format(Loc.T("inst.install.step"), step + 1, totalSteps, it.Title, FeatureInstaller.FormatBytes(expect)));
				if (batchTotal > 0)
					setbytes(FeatureInstaller.FormatBytes(batchDone) + " / " + FeatureInstaller.FormatBytes(batchTotal));
				appendlog("── " + it.Title + " · " + (it.SizeText ?? ""));
				var idx = step;
				var doneBase = batchDone;
				var itemProg = new Progress<InstallProgress>(p =>
					applyitemprogress(idx, totalSteps, doneBase, batchTotal, expect, p));
				try {
					await Task.Run(async () => {
						await FeatureInstaller.InstallAsync(it.Kind, log, itemProg, cts.Token)
							.ConfigureAwait(false);
					}, cts.Token).ConfigureAwait(true);
					ok++;
					anyRefresh = true;
					if (it.NeedsRestart) needRestart = true;
					refreshfeat(it);
					appendlog(string.Format(Loc.T("inst.log.ok"), it.Title));
				}
				catch (OperationCanceledException) {
					appendlog(Loc.T("inst.log.cancel"));
					setstatus(Loc.T("inst.log.cancel"));
					goto done;
				}
				catch (Exception ex) {
					fail++;
					appendlog(string.Format(Loc.T("inst.log.err"), ex.Message));
					CaptureLog.Ex("InstallFeatures " + it.Id, ex);
					refreshfeat(it);
				}
				batchDone += expect;
				if (batchTotal > 0 && batchDone > batchTotal) batchDone = batchTotal;
				step++;
			}
		done:
			setprogress(1);
			NeedRefresh = anyRefresh && ok > 0;
			NeedRestart = needRestart;
			afterpickchange();
			var summary = string.Format(Loc.T("inst.install.done"), ok, fail);
			setstatus(summary);
			setbytes("");
			appendlog(summary);
			if (needRestart && ok > 0)
				appendlog(Loc.T("inst.restart.hint"));
			if (ok > 0) {
				var msg = summary;
				if (needRestart)
					msg += Loc.T("inst.restart.msg");
				MessageBox.Show(this, msg, Title, MessageBoxButton.OK,
					fail > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
			}
			else if (fail > 0) {
				MessageBox.Show(this, Loc.T("inst.install.allfail"), Title,
					MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
		finally {
			setbusy(false);
			try { cts?.Dispose(); } catch { }
			cts = null;
		}
	}

	async Task rundelete() {
		foreach (var r in ttsRows)
			r.Item.Selected = r.Selected;
		var tts = ttsAll.Where(x => x.Selected && x.State == FeatureInstallState.Installed).ToList();
		if (tts.Count == 0) {
			MessageBox.Show(this, Loc.T("inst.delete.none"), Title,
				MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}
		var names = tts.Select(t => t.Title).Take(12).ToList();
		var more = tts.Count - names.Count;
		var msg = string.Format(Loc.T("inst.delete.confirm"),
			string.Join("\n· ", names),
			more > 0 ? string.Format(Loc.T("inst.delete.more"), more) : "");
		if (MessageBox.Show(this, msg, Loc.T("inst.delete.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning)
			!= MessageBoxResult.Yes)
			return;

		var log = new Progress<string>(appendlog);
		setbusy(true);
		setprogress(0);
		setbytes("");
		var ok = 0;
		var fail = 0;
		var total = tts.Count;
		var step = 0;
		try {
			appendlog(string.Format(Loc.T("inst.delete.start"), total));
			foreach (var it in tts) {
				setstatus(string.Format(Loc.T("inst.delete.step"), step + 1, total, it.Title));
				appendlog(string.Format(Loc.T("inst.delete.tts.log"), it.Title));
				try {
					await Task.Run(() => TtsInstallCatalog.Uninstall(it, log)).ConfigureAwait(true);
					ok++;
					NeedRefresh = true;
					TtsInstallCatalog.RefreshState(it);
					it.Selected = false;
					foreach (var r in ttsRows) {
						if (r.Item.Id == it.Id) {
							r.SyncFromItem();
							r.Notify();
						}
					}
					appendlog(string.Format(Loc.T("inst.delete.ok"), it.Title));
				}
				catch (Exception ex) {
					fail++;
					appendlog(string.Format(Loc.T("inst.delete.fail"), ex.Message));
					CaptureLog.Ex("UninstallTts " + it.Id, ex);
				}
				step++;
				setprogress(step / (double)total);
			}
			if (tts.Count > 0) applyttsfilter();
			var summary = string.Format(Loc.T("inst.delete.done"), ok, fail);
			setstatus(summary);
			appendlog(summary);
			MessageBox.Show(this, summary, Title, MessageBoxButton.OK,
				fail > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
		}
		finally {
			setbusy(false);
		}
	}

	async Task runinstall() {
		foreach (var r in ttsRows)
			r.Item.Selected = r.Selected;
		var tts = ttsAll.Where(x => x.Selected && x.State != FeatureInstallState.Installed).ToList();

		if (tts.Count == 0) {
			MessageBox.Show(this, Loc.T("inst.install.none"), Title,
				MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}

		cts = new CancellationTokenSource();
		setbusy(true);
		setprogress(0);
		setbytes("");
		var ok = 0;
		var fail = 0;
		var needRestart = false;
		var anyRefresh = false;
		var log = new Progress<string>(appendlog);

		long batchTotal = 0;
		foreach (var it in tts)
			batchTotal += it.SizeBytes;

		appendlog(FeatureInstaller.MirrorHint());
		appendlog(string.Format(Loc.T("inst.install.start"), 0, tts.Count, FeatureInstaller.FormatBytes(batchTotal)));

		var totalSteps = tts.Count;
		var step = 0;
		long batchDone = 0;
		setbytes(batchTotal > 0
			? FeatureInstaller.FormatBytes(0) + " / " + FeatureInstaller.FormatBytes(batchTotal)
			: "");

		try {
			for (var i = 0; i < tts.Count; i++) {
				cts.Token.ThrowIfCancellationRequested();
				var it = tts[i];
				var expect = it.SizeBytes;
				setstatus($"({step + 1}/{totalSteps}) {it.Title} · {it.SizeText}");
				if (batchTotal > 0)
					setbytes(FeatureInstaller.FormatBytes(batchDone) + " / " + FeatureInstaller.FormatBytes(batchTotal));
				appendlog("── TTS " + it.Title + " · " + it.SizeText + " · " + it.LangLabel);
				var idx = step;
				var doneBase = batchDone;
				var itemProg = new Progress<InstallProgress>(p =>
					applyitemprogress(idx, totalSteps, doneBase, batchTotal, expect, p));
				try {
					await Task.Run(async () => {
						await TtsInstallCatalog.InstallAsync(it, log, itemProg, cts.Token)
							.ConfigureAwait(false);
					}, cts.Token).ConfigureAwait(true);
					ok++;
					anyRefresh = true;
					TtsInstallCatalog.RefreshState(it);
					it.Selected = false;
					// 更新 UI 行
					foreach (var r in ttsRows) {
						if (r.Item.Id == it.Id) {
							r.SyncFromItem();
							r.Notify();
						}
					}
					appendlog(string.Format(Loc.T("inst.log.ok"), it.Title));
				}
				catch (OperationCanceledException) {
					appendlog(Loc.T("inst.log.cancel"));
					setstatus(Loc.T("inst.log.cancel"));
					goto done;
				}
				catch (Exception ex) {
					fail++;
					appendlog(string.Format(Loc.T("inst.log.err"), ex.Message));
					CaptureLog.Ex("InstallTts " + it.Id, ex);
					TtsInstallCatalog.RefreshState(it);
				}
				batchDone += expect;
				if (batchTotal > 0 && batchDone > batchTotal) batchDone = batchTotal;
				step++;
			}

		done:
			setprogress(1);
			NeedRefresh = anyRefresh && ok > 0;
			NeedRestart = needRestart;
			var summary = string.Format(Loc.T("inst.install.done"), ok, fail);
			setstatus(summary);
			setbytes("");
			appendlog(summary);
			if (needRestart && ok > 0)
				appendlog(Loc.T("inst.restart.hint"));
			// 刷新 TTS 筛选显示
			if (tts.Count > 0)
				applyttsfilter();

			if (ok > 0) {
				var msg = summary;
				if (needRestart)
					msg += Loc.T("inst.restart.msg");
				MessageBox.Show(this, msg, Title, MessageBoxButton.OK,
					fail > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
			}
			else if (fail > 0) {
				MessageBox.Show(this, Loc.T("inst.install.allfail"), Title,
					MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
		finally {
			setbusy(false);
			try { cts?.Dispose(); } catch { }
			cts = null;
		}
	}

	/// <summary>ListView 行：可通知勾选与状态样式。</summary>
	sealed class TtsRow : INotifyPropertyChanged {
		public TtsInstallItem Item { get; }
		bool selected;

		public TtsRow(TtsInstallItem item) {
			Item = item;
			selected = item.Selected;
		}

		public bool Selected {
			get => selected;
			set {
				if (selected == value) return;
				selected = value;
				Item.Selected = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
			}
		}

		public string Title => Item.Title;
		public string LangLabel => Item.LangLabel;
		public string Engine => Item.Engine;
		public string SizeText => Item.SizeText;
		public string StateText => Item.StateText;
		public bool IsMissing => Item.State == FeatureInstallState.Missing;
		public Brush StateBg => statebg(Item.State);
		public Brush StateFg => statefg(Item.State);

		public void SyncFromItem() {
			selected = Item.Selected;
		}

		public void Notify() {
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SizeText)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StateText)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsMissing)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StateBg)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StateFg)));
		}

		public event PropertyChangedEventHandler PropertyChanged;
	}

	/// <summary>单个组件列表行。</summary>
	sealed class FeatRow : INotifyPropertyChanged {
		public FeatureItem Item { get; }
		bool selected;

		public FeatRow(FeatureItem item) {
			Item = item;
			selected = false;
		}

		public bool CanSelect =>
			Item.Kind is not FeatureKind.MediaFoundation and not FeatureKind.Mjpeg;

		public bool Selected {
			get => selected;
			set {
				if (!CanSelect) value = false;
				if (selected == value) return;
				selected = value;
				Item.Selected = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
			}
		}

		public string Title => Item.Title;
		public string Detail => Item.Detail;
		public string Category {
			get {
				var key = "feat.cat." + (Item.Category ?? "");
				var text = Loc.T(key);
				return text == key ? Item.Category : text;
			}
		}
		public string SizeText => Item.SizeText;
		public string StateText => Item.StateText;
		public Brush StateBg => statebg(Item.State);
		public Brush StateFg => statefg(Item.State);

		public void Notify() {
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Detail)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SizeText)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StateText)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StateBg)));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StateFg)));
		}

		public event PropertyChangedEventHandler PropertyChanged;
	}
}
