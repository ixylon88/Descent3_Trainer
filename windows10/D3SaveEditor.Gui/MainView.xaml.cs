// SPDX-License-Identifier: GPL-3.0-or-later
using D3SaveEditor.Core;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using static D3SaveEditor.Gui.LocalizationService;

namespace D3SaveEditor.Gui
{
    public partial class MainView : Window
    {
        private const string EditorTitle = "Descent 3 · Savegame Editor";
        private const float MaxAfterburnerSeconds = 1000000;
        private const string HighPlayerValue = "999999";
        private readonly string programDirectory;
        private readonly ShipLimits limits = new ShipLimits();
        private readonly WeaponGroup primary = new WeaponGroup(0);
        private readonly WeaponGroup secondary = new WeaponGroup(10);
        private readonly HashSet<CheckBox> touchedEffects = new HashSet<CheckBox>();
        private LauncherAnimation launcherAnimation;
        private SupplyRow[] cargoRows;
        private CountermeasureGroup countermeasures;
        private ShipRow[] shipRows;
        private GuideBotSupplyRow[] guideBotSupplies;
        private SaveGame game;
        private WeaponRow savedSecondaryPrimary;
        private string openedPath;
        private bool inspectingBackup;
        private bool loading;
        private bool dirty;
        private bool preferBlackPyro;

        private LocalizationService Localization => (LocalizationService)Resources["Localization"];

        public MainView() : this(AppDomain.CurrentDomain.BaseDirectory)
        {
        }

        internal MainView(string programDirectory, string modUserDirectory = null)
        {
            this.programDirectory = programDirectory;
            this.modUserDirectory = modUserDirectory ?? DefaultModUserDirectory();
            string language = InitialLanguage(CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            InitializeComponent();
            EditorTabs.SelectedItem = HelpTab;
            InitializeWeaponMod();
            RefreshSaveFolder();
            HelpIllustration.Source = OptionalBitmap.TryLoad(programDirectory, "SETUP.BMP", decodePixelHeight: 103);
            ShipIllustration.Source = OptionalBitmap.TryLoad(programDirectory, "flashmen_1.jpg", decodePixelWidth: 200);

            SetAboutDocument(AboutLicenseText, AboutLicenseLink, "LICENSE");
            SetAboutDocument(AboutHistoricalLicenseText, AboutHistoricalLicenseLink,
                Path.Combine("docs", "origin", "LICENSE-MIT-from-old-Win98-package.txt"));
            RefreshAboutNotices();
            var version = typeof(MainView).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            string[] build = version.InformationalVersion.Split(new[] { '+' }, 2);
            VersionNumber.Text = "v" + build[0];
            if (build.Length == 2 && build[1].Length == 40 && build[1].All(Uri.IsHexDigit))
            {
                VersionNumber.Text += " ";
                VersionCommit.Text = "(" + build[1].Substring(0, 8) + ")";
                VersionCommitLink.NavigateUri = new Uri(AboutRepositoryLink.NavigateUri.AbsoluteUri + "/commit/" + build[1]);
            }
            PrimaryWeaponEditor.Content = primary;
            SecondaryWeaponEditor.Content = secondary;
            foreach (var row in primary.Rows.Concat(secondary.Rows))
                row.PropertyChanged += OnWeaponChanged;
            Loaded += OnViewLoaded;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            if (WindowState == WindowState.Normal)
                FitToWorkArea(MonitorWorkArea.ForWindow(this));
        }

        internal void FitToWorkArea(Rect workArea)
        {
            // WPF has already centered the requested size. Move only the edges that
            // would be off screen and leave subsequent resizing and maximizing free.
            if (Width > workArea.Width)
            {
                MinWidth = Math.Min(MinWidth, workArea.Width);
                Width = workArea.Width;
                Left = workArea.Left;
            }
            if (Height > workArea.Height)
            {
                MinHeight = Math.Min(MinHeight, workArea.Height);
                Height = workArea.Height;
                Top = workArea.Top;
            }
        }

        private void OnViewLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnViewLoaded;
            launcherAnimation = LauncherAnimation.TryStart(LauncherOrb, programDirectory);
        }

        protected override void OnClosed(EventArgs e)
        {
            launcherAnimation?.Stop();
            base.OnClosed(e);
        }

        public bool OpenPath(string path)
        {
            if (!MaybeDiscard())
                return false;

            try
            {
                string fullPath = Path.GetFullPath(path);
                var parsed = SaveFiles.Open(fullPath);
                LoadGame(parsed, fullPath);
                Status.Text = T("Loaded");
                return true;
            }
            catch (Exception ex)
            {
                ShowError(ex);
                return false;
            }
        }

        internal void ShowTab(int index)
        {
            int target = Math.Max(0, Math.Min(EditorTabs.Items.Count - 1, index));
            if (EditorTabs.Items[target] is TabItem tab && tab.IsEnabled)
                EditorTabs.SelectedItem = tab;
        }

        private void OnChooseOpen(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = T("OpenTitle"),
                Filter = $"{T("OpenFilter")}|saveg*|{T("AllFiles")}|*.*",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) == true)
                OpenPath(dialog.FileName);
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            e.Effects = files?.Length == 1 ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files?.Length == 1)
                OpenPath(files[0]);
            e.Handled = true;
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            e.Cancel = !MaybeDiscard();
        }

        private bool MaybeDiscard(Window owner = null)
        {
            return !dirty || MessageBox.Show(owner ?? this, T("DiscardQuestion"),
                T("UnsavedChanges"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        private void OnReset(object sender, RoutedEventArgs e)
        {
            LoadValues();
            Status.Text = T("ValuesReset");
        }

        private void LoadGame(SaveGame parsed, string fullPath, bool backup = false)
        {
            bool firstSave = game == null;
            game = parsed;
            openedPath = fullPath;
            inspectingBackup = backup;
            RefreshSaveFolder();
            LoadValues();
            if (firstSave)
                EditorTabs.SelectedItem = PlayerTab;
        }

        private void LoadValues()
        {
            loading = true;
            try
            {
                var original = game.CurrentOptions();
                EnergyInput.Text = EditorNumber.Format(original.Energy);
                ShieldsInput.Text = EditorNumber.Format(Math.Max(0, original.Shields));
                AfterburnerInput.Text = EditorNumber.Format(original.AfterburnerSeconds);
                LivesInput.Text = original.Lives.ToString();
                ScoreInput.Text = original.Score.ToString();
                GodModeInput.IsChecked = game.Invulnerable;
                CloakInput.IsChecked = game.IsCloaked;
                RapidFireInput.IsChecked = game.HasRapidFire;
                CoolerInput.IsChecked = game.HasEquipment("Afterburner");
                ConverterInput.IsChecked = game.HasEquipment("Converter");
                QuadInput.IsChecked = game.HasQuad;

                RefreshEquipmentAvailability();

                foreach (var row in primary.Rows.Concat(secondary.Rows))
                {
                    row.Owned = original.Owned[row.Index];
                    row.Ammo = original.Ammo[row.Index].ToString();
                }
                primary.SelectedIndex = original.Primary < primary.Rows.Length ? original.Primary : -1;
                savedSecondaryPrimary = primary.SelectedIndex < 0 ? secondary.Rows[original.Primary - primary.Rows.Length] : null;
                secondary.SelectedIndex = original.Owned.Skip(10).Any(owned => owned) ? original.Secondary - 9 : 0;
                RefreshWeaponLimits();
                LoadInventory();
                LoadGuideBot();

                touchedEffects.Clear();
                RefreshEffectTimers();
                RefreshMap(loadState: true);
                SaveTitle.Text = $"{Path.GetFileName(openedPath)}  ·  {game.Description}";
                RefreshSaveDetails();
                Review.Text = FileReport() + "\r\n" + T("NoPlannedChanges") + "\r\n";

                SaveButton.IsEnabled = !inspectingBackup;
                CopyButton.IsEnabled = ResetButton.IsEnabled = true;
                PlayerTab.IsEnabled = PrimaryTab.IsEnabled = SecondaryTab.IsEnabled = CountermeasureTab.IsEnabled = InventoryTab.IsEnabled = ReviewButton.IsEnabled = true;
                GuideBotTab.IsEnabled = true;
                dirty = false;
                Title = EditorTitle;
                RefreshInputWarning();
            }
            finally
            {
                loading = false;
            }
        }

        private void RefreshMap(bool loadState)
        {
            int visible = game.RevealedRooms;
            int total = game.HighestRoom + 1;
            MapInfo.Text = T("RoomsVisible", visible, total);
            if (loadState)
            {
                MapInput.IsChecked = visible == total;
                MapInput.IsEnabled = visible < total;
            }
        }

        private static void SetEquipmentAvailability(CheckBox box, bool enabled, string available, string unavailable)
        {
            box.IsEnabled = enabled;
            box.ToolTip = enabled ? available : unavailable;
        }

        private void RefreshEquipmentAvailability()
        {
            bool cooler = game.FindEquipment("Afterburner") >= 0;
            bool converter = game.FindEquipment("Converter") >= 0;
            bool quad = game.FindEquipment("QuadLaser") >= 0 && game.SupportsQuad;
            SetEquipmentAvailability(CoolerInput, cooler, T("CoolerTip"), T("CoolerMissing"));
            SetEquipmentAvailability(ConverterInput, converter, T("ConverterTip"), T("ConverterMissing"));
            SetEquipmentAvailability(QuadInput, quad, T("QuadTip"), T("QuadMissing"));
            EquipmentRestriction.Visibility = cooler && converter && quad
                ? Visibility.Collapsed : Visibility.Visible;
        }

        private void LoadInventory()
        {
            cargoRows = SaveGame.CargoItems.Select(item => new SupplyRow(game, item)).ToArray();
            countermeasures = new CountermeasureGroup(game);
            shipRows = SaveGame.StandardShips.Select(name => new ShipRow(game, name)).ToArray();
            foreach (var row in cargoRows.Concat<SupplyRow>(countermeasures.Rows))
                row.PropertyChanged += OnInventoryChanged;
            foreach (var row in shipRows)
                row.PropertyChanged += OnInventoryChanged;
            CargoInputs.ItemsSource = cargoRows;
            CountermeasureEditor.Content = countermeasures;
            ShipInputs.ItemsSource = shipRows;
            bool blackPyroDefined = game.IsShipDefined(SaveGame.BlackPyro);
            BlackPyroUnlockInput.Content = blackPyroDefined ? SaveGame.BlackPyro : T("Missing", SaveGame.BlackPyro);
            BlackPyroUnlockInput.IsChecked = game.IsShipAllowed(SaveGame.BlackPyro);
            BlackPyroUnlockInput.IsEnabled = blackPyroDefined && BlackPyroUnlockInput.IsChecked != true;
            preferBlackPyro = false;
            RefreshBlackPyroButton();

            var entries = game.InventoryItems.Select(InventoryLine).ToArray();
            SavedInventory.ItemsSource = entries.Length == 0 ? new[] { T("InventoryEmpty") } : entries;
        }

        private static string InventoryLine(InventoryItem item)
        {
            string name = string.IsNullOrEmpty(item.Name) ? $"ID {(item.Id < 0 ? item.OriginalId : item.Id)}" : item.Name;
            return $"{name} × {item.Count}";
        }

        private void RefreshGuideBotInfo() =>
            GuideBotInfo.Text = game.GuideBot == null ? T("Bot" + game.BotStatus) : T("BotHelp");

        private void LoadGuideBot()
        {
            var bot = game.GuideBot;
            GuideBotEditor.Visibility = bot == null ? Visibility.Collapsed : Visibility.Visible;
            RefreshGuideBotInfo();
            if (bot == null)
            {
                GuideBotName.Clear();
                GuideBotShield.Text = string.Empty;
                GuideBotChatter.IsChecked = false;
                GuideBotSupplies.ItemsSource = guideBotSupplies = null;
                return;
            }

            GuideBotName.Text = bot.Name;
            GuideBotChatter.IsChecked = bot.Chatter;
            GuideBotShield.Text = T("BotShields", bot.Shields);
            var names = new[] { "BotExtinguisher", "BotWingnut", "BotControl", "BotGuardian", "BotAntivirus" };
            guideBotSupplies = names.Select((name, index) => new GuideBotSupplyRow(name, bot.Counts[index])).ToArray();
            foreach (var row in guideBotSupplies)
                row.PropertyChanged += OnInventoryChanged;
            GuideBotSupplies.ItemsSource = guideBotSupplies;
        }

        private void OnPreferBlackPyro(object sender, RoutedEventArgs e)
        {
            if (game == null || !game.IsShipDefined(SaveGame.BlackPyro))
                return;

            preferBlackPyro = true;
            foreach (var row in shipRows)
            {
                row.Allowed = false;
                row.CanUnlock = row.Defined;
            }
            BlackPyroUnlockInput.IsChecked = true;
            BlackPyroUnlockInput.IsEnabled = false;
            RefreshBlackPyroButton();
            MarkDirty();
        }

        private void RefreshBlackPyroButton()
        {
            PreferBlackPyroButton.IsEnabled = game.IsShipDefined(SaveGame.BlackPyro) &&
                ((!preferBlackPyro && !game.PrefersBlackPyro) || shipRows.Any(row => row.Allowed));
        }

        private void RefreshEffectTimers()
        {
            GodTime.Text = EffectTime(ReadEffect(GodModeInput), game.Invulnerable, game.InvulnerableTime);
            CloakTime.Text = EffectTime(ReadEffect(CloakInput), game.IsCloaked, game.CloakTime);
            GodRenewButton.IsEnabled = game.Invulnerable && !touchedEffects.Contains(GodModeInput);
            CloakRenewButton.IsEnabled = game.IsCloaked && !touchedEffects.Contains(CloakInput);
        }

        private static string EffectTime(bool? edit, bool enabled, float seconds)
        {
            if (edit.HasValue)
                return edit.Value ? T("TimerOnSave") : T("InactiveOnSave");
            if (!enabled)
                return T("SavedInactive");
            return seconds >= 100000000
                ? T("SavedLong")
                : T("SavedTime", seconds);
        }

        private void OnInputChanged(object sender, RoutedEventArgs e)
        {
            if (loading || game == null) return;
            MarkDirty();
            if (sender == EnergyInput || sender == ShieldsInput || sender == AfterburnerInput)
                RefreshInputWarning();
        }

        private void OnInventoryChanged(object sender, PropertyChangedEventArgs e)
        {
            if (loading)
                return;

            if (sender is ShipRow && e.PropertyName == nameof(ShipRow.Allowed))
                RefreshBlackPyroButton();
            if (sender is CountermeasureRow && e.PropertyName == nameof(CountermeasureRow.Owned))
                countermeasures.SelectPresent();
            MarkDirty();
        }

        private void OnEffectChanged(object sender, RoutedEventArgs e)
        {
            if (loading || game == null)
                return;

            touchedEffects.Add((CheckBox)sender);
            RefreshEffectTimers();
            MarkDirty();
        }

        private void OnRenewEffect(object sender, RoutedEventArgs e)
        {
            var box = (CheckBox)((Button)sender).Tag;
            box.IsChecked = true;
            OnEffectChanged(box, e);
        }

        private void MarkDirty()
        {
            dirty = true;
            Title = "* " + EditorTitle;
            Status.Text = T("Pending");
        }

        private void OnMaxEnergy(object sender, RoutedEventArgs e) => EnergyInput.Text = "200";
        private void OnHighEnergy(object sender, RoutedEventArgs e) => EnergyInput.Text = HighPlayerValue;
        private void OnMaxShields(object sender, RoutedEventArgs e) => ShieldsInput.Text = "200";
        private void OnHighShields(object sender, RoutedEventArgs e) => ShieldsInput.Text = HighPlayerValue;
        private void OnMaxAfterburner(object sender, RoutedEventArgs e) => AfterburnerInput.Text = "5";
        private void OnHighAfterburner(object sender, RoutedEventArgs e) => AfterburnerInput.Text = HighPlayerValue;

        private void OnMaxGuideBotSupply(object sender, RoutedEventArgs e)
        {
            var row = (GuideBotSupplyRow)((Button)sender).DataContext;
            row.SetCount(GuideBotData.MaximumCount);
        }

        private void OnClearGuideBotSupplies(object sender, RoutedEventArgs e)
        {
            foreach (var row in guideBotSupplies)
                row.SetCount(0);
        }

        private void OnSelectGuideBotSupplies(object sender, RoutedEventArgs e)
        {
            foreach (var row in guideBotSupplies.Where(row => !row.HasStock))
                row.SetCount(1);
        }

        private void OnFillOwnedGuideBotSupplies(object sender, RoutedEventArgs e)
        {
            foreach (var row in guideBotSupplies.Where(row => row.HasStock))
                row.SetCount(GuideBotData.MaximumCount);
        }

        private void OnWeaponChanged(object sender, PropertyChangedEventArgs e)
        {
            if (loading || game == null)
                return;

            var row = (WeaponRow)sender;
            if (e.PropertyName == nameof(WeaponRow.Owned))
            {
                if (!row.Owned)
                    row.Ammo = "0";
                if (row.Index >= 10)
                    secondary.SelectOwnedWeapon();
                if (savedSecondaryPrimary?.Owned != true)
                {
                    savedSecondaryPrimary = null;
                    primary.SelectOwnedWeapon();
                }
            }

            if (e.PropertyName == nameof(WeaponRow.Ammo) || e.PropertyName == nameof(WeaponRow.Owned))
                MarkDirty();
        }

        private void OnActiveWeaponChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = (ComboBox)sender;
            int selection = combo.SelectedIndex;
            if (loading || game == null || selection < 0)
                return;

            if (combo.DataContext is CountermeasureGroup measures)
            {
                if (selection == measures.SelectedIndex)
                    return;
                measures.Select(selection);
                combo.SetCurrentValue(ComboBox.SelectedIndexProperty, measures.SelectedIndex);
                MarkDirty();
                return;
            }

            var group = combo.DataContext as WeaponGroup;
            if (group == null || selection == group.SelectedIndex)
                return;

            var weapon = group.WeaponForChoice(selection);
            if (weapon == null)
                SetWeapons(group, false);
            else
                weapon.Owned = true;

            if (group == primary)
                savedSecondaryPrimary = null;
            group.SelectedIndex = selection;
            MarkDirty();
        }

        private void OnSelectWeapons(object sender, RoutedEventArgs e) => SetOwned(((Button)sender).DataContext, true);
        private void OnClearWeapons(object sender, RoutedEventArgs e) => SetOwned(((Button)sender).DataContext, false);

        private static void SetOwned(object group, bool owned)
        {
            if (group is CountermeasureGroup measures)
                measures.SetOwned(owned);
            else
                SetWeapons((WeaponGroup)group, owned);
        }

        private static void SetWeapons(WeaponGroup group, bool owned)
        {
            foreach (var row in group.Rows)
                row.Owned = owned;
        }

        private void OnMaxWeapon(object sender, RoutedEventArgs e)
        {
            var context = ((Button)sender).DataContext;
            if (context is CountermeasureRow measure)
            {
                measure.Fill();
                return;
            }

            var row = (WeaponRow)context;
            var caps = limits.ForShip(game.ShipName);
            row.Ammo = (caps == null ? ushort.MaxValue : caps[row.Index]).ToString();
        }

        private void OnMaxShipWeapons(object sender, RoutedEventArgs e)
        {
            var context = ((Button)sender).DataContext;
            if (context is CountermeasureGroup measures)
            {
                foreach (var row in measures.Rows.Where(row => row.CanToggle && row.Owned))
                    row.Fill();
            }
            else
                MaxWeapons((WeaponGroup)context, true);
        }
        private void OnMaxStorageWeapons(object sender, RoutedEventArgs e) => MaxWeapons((WeaponGroup)((Button)sender).DataContext, false);

        private void MaxWeapons(WeaponGroup group, bool useShipLimit)
        {
            var caps = useShipLimit ? limits.ForShip(game.ShipName) : null;
            if (useShipLimit && caps == null)
            {
                MessageBox.Show(this, T("LoadLimitsFirst"),
                    T("NoShipLimits"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var row in group.Rows.Where(row => row.CanEditAmmo))
                row.Ammo = (caps == null ? ushort.MaxValue : caps[row.Index]).ToString();
        }

        private void OnLoadLimits(object sender, RoutedEventArgs e)
        {
            var dialog = FolderPicker.CreateLimitsDialog();
            if (dialog.ShowDialog(this) != true) return;

            try { LoadShipLimits(dialog.FileName); }
            catch (Exception ex) { ShowError(ex); }
        }

        internal void LoadShipLimits(string path)
        {
            limits.Load(path);
            FolderPicker.RememberGameData(Path.GetDirectoryName(path));
            if (game != null) RefreshWeaponLimits();
            Status.Text = T("LimitsLoaded", limits.Ships.Count, limits.Source);
        }

        private void RefreshWeaponLimits()
        {
            var caps = limits.ForShip(game.ShipName);
            foreach (var row in primary.Rows.Concat(secondary.Rows))
                row.Limit = !row.UsesAmmo ? T("EnergyWeapon") : caps == null ? T("LimitUnavailable") : caps[row.Index].ToString("N0");

            string hint = caps == null
                ? T("LimitsMissingHint")
                : T("LimitsLoadedHint", game.ShipName);
            primary.Hint = secondary.Hint = hint;
        }

        private string PlayerValueError(TextBox input, out float value)
        {
            bool afterburner = input == AfterburnerInput;
            if (EditorNumber.TryParse(input.Text, out value, afterburner ? MaxAfterburnerSeconds : float.MaxValue))
                return null;
            return afterburner ? T("BadAfterburner") : T("BadPlayerValue", T(input == EnergyInput ? "Energy" : "Shields"));
        }

        private void Highlight(TextBox input, bool invalid)
        {
            if (invalid) input.Background = (Brush)FindResource("InvalidCost");
            else input.ClearValue(Control.BackgroundProperty);
        }

        private void RefreshInputWarning()
        {
            // Keep the normal status while the active tab shows its first error.
            string message = null;
            if (game != null)
            {
                foreach (var input in new[] { EnergyInput, ShieldsInput, AfterburnerInput })
                {
                    string error = PlayerValueError(input, out _);
                    Highlight(input, error != null);
                    if (PlayerTab.IsSelected && message == null) message = error;
                }
            }
            bool invalidMod = modGameData != null && !TryReadModEnergy(out _, out _);
            Highlight(ModEnergyInput, invalidMod);
            if (WeaponModTab.IsSelected && invalidMod) message = T("ModBadEnergy");
            InputWarning.Text = message;
            InputWarning.Visibility = message == null ? Visibility.Collapsed : Visibility.Visible;
            Status.Visibility = message == null ? Visibility.Visible : Visibility.Collapsed;
        }

        private float ReadFloat(TextBox input, float original)
        {
            string error = PlayerValueError(input, out float value);
            if (error != null)
            {
                EditorTabs.SelectedItem = PlayerTab;
                input.Focus();
                throw new FormatProblem(error);
            }
            return value == original ? original : value;
        }

        private static int ReadInteger(string text, int minimum, int maximum, string name)
        {
            int value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value) && value >= minimum && value <= maximum)
                return value;

            throw new FormatProblem(T("IntegerRange", name, minimum, maximum));
        }

        private EditOptions ReadOptions()
        {
            var options = game.CurrentOptions();
            options.Energy = ReadFloat(EnergyInput, options.Energy);
            options.Shields = ReadFloat(ShieldsInput, options.Shields);
            options.AfterburnerSeconds = ReadFloat(AfterburnerInput, options.AfterburnerSeconds);
            options.Lives = (byte)ReadInteger(LivesInput.Text, 0, 255, T("Lives"));
            options.Score = ReadInteger(ScoreInput.Text, int.MinValue, int.MaxValue, T("Score"));

            foreach (var row in primary.Rows.Concat(secondary.Rows))
            {
                options.Owned[row.Index] = row.Owned;
                options.Ammo[row.Index] = (ushort)ReadInteger(row.Ammo, 0, ushort.MaxValue, row.AmmoLabel);
            }
            options.Primary = primary.WeaponForChoice(primary.SelectedIndex)?.Index ?? savedSecondaryPrimary?.Index ?? -1;
            options.Secondary = secondary.WeaponForChoice(secondary.SelectedIndex)?.Index ?? options.Secondary;

            options.GodMode = ReadEffect(GodModeInput);
            options.Cloaked = ReadEffect(CloakInput);
            options.RapidFire = ReadEffect(RapidFireInput);
            options.Cooler = ReadEffect(CoolerInput);
            options.Converter = ReadEffect(ConverterInput);
            options.QuadLasers = ReadEffect(QuadInput);
            options.RevealMap = MapInput.IsEnabled && MapInput.IsChecked == true;
            ReadSupplies(cargoRows, options.CargoCounts);
            ReadSupplies(countermeasures.Rows, options.CountermeasureCounts);
            int activeMeasure = countermeasures.ActiveWeaponId;
            if (activeMeasure >= 0 && (game.ActiveCountermeasure?.Type != 5 || game.ActiveCountermeasure.Id != activeMeasure))
                options.ActiveCountermeasureWeaponId = activeMeasure;
            options.PreferBlackPyro = preferBlackPyro;
            for (int i = 0; i < shipRows.Length; i++)
                options.UnlockShips[i] = shipRows[i].CanUnlock && shipRows[i].Allowed;
            options.UnlockBlackPyro = !options.PreferBlackPyro && BlackPyroUnlockInput.IsChecked == true && !game.IsShipAllowed(SaveGame.BlackPyro);
            var bot = game.GuideBot;
            if (bot != null)
            {
                if (GuideBotName.Text != bot.Name)
                    options.GuideBotName = GuideBotName.Text;
                if (GuideBotChatter.IsChecked != bot.Chatter)
                    options.GuideBotChatter = GuideBotChatter.IsChecked;
                int[] counts = guideBotSupplies.Select(row => ReadInteger(row.CountText, 0, GuideBotData.MaximumCount, row.Name)).ToArray();
                if (!counts.SequenceEqual(bot.Counts))
                    options.GuideBotCounts = counts;
            }

            return options;
        }

        private bool? ReadEffect(CheckBox box) => touchedEffects.Contains(box) ? box.IsChecked : null;

        private static void ReadSupplies(SupplyRow[] rows, int?[] counts)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (!row.CanEdit)
                    continue;
                int count = ReadInteger(row.CountText, 0, row.Maximum, row.Item.DisplayName);
                if (count != row.OriginalCount)
                    counts[i] = count;
            }
        }

        private string FileReport()
        {
            return T("FileReport", openedPath, game.Hash, game.Version, game.Layout.Name, game.PlayerOffset,
                game.MapCount, game.InventoryItems.Count, game.CountermeasureItems.Count);
        }

        private void RefreshSaveDetails()
        {
            SaveDetails.Text = $"{game.Callsign}  ·  {game.ShipName}  ·  {game.Mission} / Level {game.Level}  ·  Format {game.Version}  ·  {game.Layout.Name}";
        }

        private void OnCheckChanges(object sender, RoutedEventArgs e) => CheckChanges();

        private EditResult CheckChanges()
        {
            try
            {
                var result = game.Edit(ReadOptions());
                string changes = result.Changes.Count == 0
                    ? T("Identical")
                    : string.Join("\r\n", result.Changes.Select(change => "• " + change));
                Review.Text = FileReport() + T("VerifiedHeading") + "\r\n" + changes +
                    "\r\n\r\n" + T("VerifiedSize", game.Bytes.Length, result.Bytes.Length);
                Status.Text = result.Changes.Count == 0
                    ? T("VerifiedNoChanges")
                    : T("VerifiedChanges", result.Changes.Count);
                return result;
            }
            catch (Exception ex)
            {
                Review.Text = FileReport() + T("CheckFailed") + "\r\n" + ex.Message;
                ShowError(ex);
                return null;
            }
        }

        private void OnSave(object sender, RoutedEventArgs e) => SaveTo(false);
        private void OnSaveCopy(object sender, RoutedEventArgs e) => SaveTo(true);

        private void SaveTo(bool asCopy)
        {
            var result = CheckChanges();
            if (result == null)
                return;

            string destination = openedPath;
            if (asCopy)
            {
                var dialog = new SaveFileDialog
                {
                    Title = T("SaveCopyTitle"),
                    Filter = $"{T("AllFiles")}|*.*",
                    AddExtension = false,
                    FileName = Path.GetFileName(openedPath) + ".edited",
                    InitialDirectory = Path.GetDirectoryName(openedPath),
                    OverwritePrompt = true
                };
                if (dialog.ShowDialog(this) != true)
                    return;
                destination = dialog.FileName;
            }

            try
            {
                if (inspectingBackup && UsesSave(Path.GetFullPath(destination)))
                    throw new InvalidOperationException(T("BackupCopyOnly"));

                string backup = SaveFiles.Write(destination, result, openedPath, game.Hash);
                LoadGame(result.Parsed, Path.GetFullPath(destination));
                Status.Text = T("Saved", Path.GetFileName(destination)) +
                    (backup == null ? "" : $" · Backup: {Path.GetFileName(backup)}");
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void ShowError(Exception ex)
        {
            Status.Text = T("Error", ex.Message);
            MessageBox.Show(this, ex.Message, EditorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void SetAboutDocument(TextBlock row, Hyperlink link, params string[] fileNames)
        {
            string path = fileNames.Select(name => Path.Combine(programDirectory, name))
                .FirstOrDefault(File.Exists);
            link.NavigateUri = path == null ? null : new Uri(path);
            row.Visibility = path == null ? Visibility.Collapsed : Visibility.Visible;
        }

        private void RefreshAboutNotices()
        {
            SetAboutDocument(AboutNoticesText, AboutNoticesLink,
                IsEnglish ? "NOTICE.txt" : "HINWEIS.txt", IsEnglish ? "HINWEIS.txt" : "NOTICE.txt");
        }

        private void OnOpenHelpLink(object sender, RequestNavigateEventArgs e)
        {
            e.Handled = true;
            try
            {
                var start = new ProcessStartInfo { UseShellExecute = true };
                if (e.Uri.IsFile)
                {
                    if (!File.Exists(e.Uri.LocalPath))
                    {
                        if (sender is Hyperlink link && link.Parent is TextBlock row)
                            row.Visibility = Visibility.Collapsed;
                        throw new FileNotFoundException(T("AboutDocumentMissing", Path.GetFileName(e.Uri.LocalPath)),
                            e.Uri.LocalPath);
                    }
                    // Open the bundled text files without relying on file associations.
                    start.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "notepad.exe");
                    start.Arguments = "\"" + e.Uri.LocalPath + "\"";
                }
                else
                {
                    start.FileName = e.Uri.AbsoluteUri;
                }
                Process.Start(start)?.Dispose();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void OnOpenLanguageMenu(object sender, RoutedEventArgs e)
        {
            var menu = LanguageButton.ContextMenu;
            foreach (MenuItem item in menu.Items)
                item.IsChecked = Equals(item.Tag, CultureInfo.CurrentUICulture.Name);
            menu.PlacementTarget = LanguageButton;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnSelectLanguage(object sender, RoutedEventArgs e)
        {
            var item = (MenuItem)sender;
            string code = (string)item.Tag;
            loading = true;
            try
            {
                Localization.ChangeLanguage(code);
                RefreshAboutNotices();
                RefreshWeaponModText();
                primary.RefreshText();
                secondary.RefreshText();
                Status.Text = dirty ? T("Pending") : game == null ? T("Ready") : T(inspectingBackup ? "BackupCopyOnly" : "Loaded");
                if (game == null)
                {
                    RefreshEmptySave();
                    return;
                }

                EnergyInput.Text = EditorNumber.LocalizeDraft(EnergyInput.Text);
                ShieldsInput.Text = EditorNumber.LocalizeDraft(ShieldsInput.Text);
                AfterburnerInput.Text = EditorNumber.LocalizeDraft(AfterburnerInput.Text, MaxAfterburnerSeconds);
                RefreshInputWarning();
                countermeasures.RefreshText();
                foreach (var row in cargoRows)
                    row.RefreshText();
                foreach (var row in shipRows)
                    row.RefreshText();
                if (!game.IsShipDefined(SaveGame.BlackPyro))
                    BlackPyroUnlockInput.Content = T("Missing", SaveGame.BlackPyro);
                if (game.InventoryItems.Count == 0)
                    SavedInventory.ItemsSource = new[] { T("InventoryEmpty") };
                RefreshGuideBotInfo();
                if (game.GuideBot != null)
                {
                    GuideBotShield.Text = T("BotShields", game.GuideBot.Shields);
                    foreach (var row in guideBotSupplies)
                        row.RefreshText();
                }
                RefreshWeaponLimits();
                RefreshEquipmentAvailability();
                RefreshEffectTimers();
                RefreshMap(loadState: false);
                RefreshSaveDetails();
                Review.Text = FileReport() + (dirty ? T("Pending") : T("NoPlannedChanges"));
            }
            finally
            {
                item.IsChecked = true;
                LanguageButton.ContextMenu.IsOpen = false;
                loading = false;
            }
        }
    }
}
