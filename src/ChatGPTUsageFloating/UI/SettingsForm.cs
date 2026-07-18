using System;
using System.Drawing;
using System.Windows.Forms;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Font _titleFont;
        private readonly Font _subtitleFont;
        private readonly Font _fieldFont;
        private readonly Font _noteFont;
        private readonly Label _titleLabel;
        private readonly Label _subtitleLabel;
        private readonly Label _opacityLabel;
        private readonly Label _planLabel;
        private readonly Label _themeLabel;
        private readonly Label _languageLabel;
        private readonly Label _noteLabel;
        private readonly Panel _panel;
        private readonly TrackBar _opacityTrackBar;
        private readonly Label _opacityValue;
        private readonly CheckBox _startupCheckBox;
        private readonly ComboBox _planComboBox;
        private readonly ComboBox _themeComboBox;
        private readonly ComboBox _languageComboBox;
        private readonly Button _closeButton;
        private ThemePalette _palette;
        private bool _loading;

        public SettingsForm(AppSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException("settings");

            _settings = settings;
            var text = UiText.For(_settings.LanguageMode);
            _palette = ResolvePalette();
            _titleFont = PixelFont(SettingsVisualStyle.TitleFontPixels);
            _subtitleFont = PixelFont(SettingsVisualStyle.SubtitleFontPixels);
            _fieldFont = PixelFont(SettingsVisualStyle.FieldFontPixels);
            _noteFont = PixelFont(SettingsVisualStyle.NoteFontPixels);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = _palette.Background;
            ClientSize = SettingsVisualStyle.ClientSize;
            Font = _fieldFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = text.SettingsWindowTitle;
            TopMost = true;

            _titleLabel = CreateLabel(text.SettingsHeading, 18, 16, 300, 25, _titleFont, _palette.PrimaryText);
            _subtitleLabel = CreateLabel(text.SettingsSubtitle, 20, 43, 300, 18, _subtitleFont, _palette.SecondaryText);
            Controls.Add(_titleLabel);
            Controls.Add(_subtitleLabel);

            _panel = new Panel
            {
                BackColor = _palette.Panel,
                Location = new Point(14, 70),
                Size = SettingsVisualStyle.PanelSize
            };
            Controls.Add(_panel);

            _opacityLabel = CreateLabel(text.OpacityLabel, 14, 12, 70, 20, _fieldFont, _palette.PrimaryText);
            _panel.Controls.Add(_opacityLabel);
            _opacityValue = CreateLabel(string.Empty, 267, 12, 48, 20, _fieldFont, _palette.SecondaryText);
            _opacityValue.TextAlign = ContentAlignment.MiddleRight;
            _panel.Controls.Add(_opacityValue);

            _opacityTrackBar = new TrackBar
            {
                AutoSize = false,
                Location = new Point(78, SettingsVisualStyle.OpacityControlTop),
                Size = new Size(190, 28),
                Minimum = 45,
                Maximum = 100,
                TickFrequency = 5,
                SmallChange = 1,
                LargeChange = 5,
                Value = _settings.OpacityPercent
            };
            _opacityTrackBar.ValueChanged += OnOpacityChanged;
            _panel.Controls.Add(_opacityTrackBar);

            _startupCheckBox = new CheckBox
            {
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                Font = _fieldFont,
                ForeColor = _palette.PrimaryText,
                Location = new Point(14, SettingsVisualStyle.StartupControlTop),
                Text = text.StartupLabel
            };
            _startupCheckBox.CheckedChanged += OnStartupChanged;
            _panel.Controls.Add(_startupCheckBox);

            _planLabel = CreateLabel(
                text.PlanLabel,
                14,
                SettingsVisualStyle.PlanControlTop + 2,
                70,
                23,
                _fieldFont,
                _palette.PrimaryText);
            _panel.Controls.Add(_planLabel);
            _planComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _fieldFont,
                Location = new Point(92, SettingsVisualStyle.PlanControlTop),
                Size = new Size(222, 24)
            };
            _planComboBox.SelectedIndexChanged += OnPlanChanged;
            _panel.Controls.Add(_planComboBox);

            _themeLabel = CreateLabel(
                text.ThemeLabel,
                14,
                SettingsVisualStyle.ThemeControlTop + 2,
                70,
                23,
                _fieldFont,
                _palette.PrimaryText);
            _panel.Controls.Add(_themeLabel);
            _themeComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _fieldFont,
                Location = new Point(92, SettingsVisualStyle.ThemeControlTop),
                Size = new Size(222, 24)
            };
            _themeComboBox.SelectedIndexChanged += OnThemeChanged;
            _panel.Controls.Add(_themeComboBox);

            _languageLabel = CreateLabel(
                text.LanguageLabel,
                14,
                SettingsVisualStyle.LanguageControlTop + 2,
                70,
                23,
                _fieldFont,
                _palette.PrimaryText);
            _panel.Controls.Add(_languageLabel);
            _languageComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _fieldFont,
                Location = new Point(92, SettingsVisualStyle.LanguageControlTop),
                Size = new Size(222, 24)
            };
            _languageComboBox.SelectedIndexChanged += OnLanguageChanged;
            _panel.Controls.Add(_languageComboBox);

            _noteLabel = CreateLabel(
                text.SettingsNote,
                18,
                SettingsVisualStyle.FooterNoteTop,
                260,
                30,
                _noteFont,
                _palette.SecondaryText);
            Controls.Add(_noteLabel);

            _closeButton = new Button
            {
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                Font = _fieldFont,
                Location = new Point(286, SettingsVisualStyle.FooterButtonTop),
                Size = new Size(60, 26),
                Text = text.CloseButton
            };
            _closeButton.Click += delegate { Close(); };
            Controls.Add(_closeButton);
            CancelButton = _closeButton;

            ApplyLanguage();
            LoadCurrentValues();
            ApplyTheme();
        }

        public event EventHandler SettingsChanged;

        public event EventHandler LanguageChanged;

        public void RefreshTheme()
        {
            ApplyTheme();
        }

        private void LoadCurrentValues()
        {
            _loading = true;
            try
            {
                _opacityTrackBar.Value = _settings.OpacityPercent;
                _opacityValue.Text = _settings.OpacityPercent + "%";
                _startupCheckBox.Checked = StartupRegistration.IsEnabled();
                SelectCurrentChoices();
            }
            finally
            {
                _loading = false;
            }
        }

        private void OnOpacityChanged(object sender, EventArgs e)
        {
            _opacityValue.Text = _opacityTrackBar.Value + "%";
            if (_loading)
                return;

            _settings.OpacityPercent = _opacityTrackBar.Value;
            SaveAndNotify();
        }

        private void OnStartupChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            var desired = _startupCheckBox.Checked;
            var current = !desired;
            var succeeded = StartupRegistration.SetEnabled(desired);
            _loading = true;
            _startupCheckBox.Checked = StartupToggleState.ResolveAfterAttempt(
                current,
                desired,
                succeeded);
            _loading = false;
        }

        private void OnPlanChanged(object sender, EventArgs e)
        {
            if (_loading || _planComboBox.SelectedItem == null)
                return;

            _settings.PlanDisplayMode = ((PlanChoice)_planComboBox.SelectedItem).Mode;
            SaveAndNotify();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (_loading || _themeComboBox.SelectedItem == null)
                return;

            _settings.ThemeMode = ((ThemeChoice)_themeComboBox.SelectedItem).Mode;
            _settings.Save();
            ApplyTheme();
            NotifySettingsChanged();
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (_loading || _languageComboBox.SelectedItem == null)
                return;

            _settings.LanguageMode = ((LanguageChoice)_languageComboBox.SelectedItem).Mode;
            _settings.Save();
            ApplyLanguage();
            NotifyLanguageChanged();
        }

        private void ApplyLanguage()
        {
            var wasLoading = _loading;
            _loading = true;
            try
            {
                var text = UiText.For(_settings.LanguageMode);
                Text = text.SettingsWindowTitle;
                _titleLabel.Text = text.SettingsHeading;
                _subtitleLabel.Text = text.SettingsSubtitle;
                _opacityLabel.Text = text.OpacityLabel;
                _startupCheckBox.Text = text.StartupLabel;
                _planLabel.Text = text.PlanLabel;
                _themeLabel.Text = text.ThemeLabel;
                _languageLabel.Text = text.LanguageLabel;
                _noteLabel.Text = text.SettingsNote;
                _closeButton.Text = text.CloseButton;

                _planComboBox.Items.Clear();
                _planComboBox.Items.Add(new PlanChoice(text.PlanAutoChoice, PlanDisplayMode.Auto));
                _planComboBox.Items.Add(new PlanChoice("Plus", PlanDisplayMode.Plus));
                _planComboBox.Items.Add(new PlanChoice("Pro 5x", PlanDisplayMode.Pro5x));
                _planComboBox.Items.Add(new PlanChoice("Pro 20x", PlanDisplayMode.Pro20x));

                _themeComboBox.Items.Clear();
                _themeComboBox.Items.Add(new ThemeChoice(text.ThemeAutoChoice, ThemeMode.Auto));
                _themeComboBox.Items.Add(new ThemeChoice(text.ThemeDarkChoice, ThemeMode.Dark));
                _themeComboBox.Items.Add(new ThemeChoice(text.ThemeLightChoice, ThemeMode.Light));

                _languageComboBox.Items.Clear();
                _languageComboBox.Items.Add(new LanguageChoice(text.ChineseChoice, LanguageMode.Chinese));
                _languageComboBox.Items.Add(new LanguageChoice(text.EnglishChoice, LanguageMode.English));
                SelectCurrentChoices();
            }
            finally
            {
                _loading = wasLoading;
            }
        }

        private void SelectCurrentChoices()
        {
            for (var index = 0; index < _planComboBox.Items.Count; index++)
            {
                if (((PlanChoice)_planComboBox.Items[index]).Mode == _settings.PlanDisplayMode)
                {
                    _planComboBox.SelectedIndex = index;
                    break;
                }
            }
            if (_planComboBox.SelectedIndex < 0 && _planComboBox.Items.Count > 0)
                _planComboBox.SelectedIndex = 0;

            for (var index = 0; index < _themeComboBox.Items.Count; index++)
            {
                if (((ThemeChoice)_themeComboBox.Items[index]).Mode == _settings.ThemeMode)
                {
                    _themeComboBox.SelectedIndex = index;
                    break;
                }
            }
            if (_themeComboBox.SelectedIndex < 0 && _themeComboBox.Items.Count > 0)
                _themeComboBox.SelectedIndex = 0;

            for (var index = 0; index < _languageComboBox.Items.Count; index++)
            {
                if (((LanguageChoice)_languageComboBox.Items[index]).Mode == _settings.LanguageMode)
                {
                    _languageComboBox.SelectedIndex = index;
                    break;
                }
            }
            if (_languageComboBox.SelectedIndex < 0 && _languageComboBox.Items.Count > 0)
                _languageComboBox.SelectedIndex = 0;
        }

        private void ApplyTheme()
        {
            _palette = ResolvePalette();
            BackColor = _palette.Background;
            _titleLabel.BackColor = _palette.Background;
            _titleLabel.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.Background);
            _subtitleLabel.BackColor = _palette.Background;
            _subtitleLabel.ForeColor = ThemePalette.CompositeText(_palette.SecondaryText, _palette.Background);
            _noteLabel.BackColor = _palette.Background;
            _noteLabel.ForeColor = ThemePalette.CompositeText(_palette.TertiaryText, _palette.Background);

            _panel.BackColor = _palette.Panel;
            _opacityLabel.BackColor = _palette.Panel;
            _opacityLabel.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.Panel);
            _opacityValue.BackColor = _palette.Panel;
            _opacityValue.ForeColor = ThemePalette.CompositeText(_palette.SecondaryText, _palette.Panel);
            _planLabel.BackColor = _palette.Panel;
            _planLabel.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.Panel);
            _themeLabel.BackColor = _palette.Panel;
            _themeLabel.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.Panel);
            _languageLabel.BackColor = _palette.Panel;
            _languageLabel.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.Panel);
            _startupCheckBox.BackColor = _palette.Panel;
            _startupCheckBox.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.Panel);
            _startupCheckBox.FlatAppearance.BorderColor = _palette.Divider;
            _opacityTrackBar.BackColor = _palette.Panel;
            _opacityTrackBar.ForeColor = _palette.Accent;

            ApplyComboTheme(_planComboBox);
            ApplyComboTheme(_themeComboBox);
            ApplyComboTheme(_languageComboBox);
            _closeButton.UseVisualStyleBackColor = false;
            _closeButton.BackColor = _palette.InputBackground;
            _closeButton.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.InputBackground);
            _closeButton.FlatAppearance.BorderColor = _palette.Divider;
            Invalidate(true);
        }

        private ThemePalette ResolvePalette()
        {
            var resolved = ThemeResolver.Resolve(
                _settings.ThemeMode,
                WindowsThemeProvider.UsesLightTheme());
            return ThemePalette.For(resolved);
        }

        private void ApplyComboTheme(ComboBox comboBox)
        {
            comboBox.BackColor = _palette.InputBackground;
            comboBox.ForeColor = ThemePalette.CompositeText(_palette.PrimaryText, _palette.InputBackground);
        }

        private void SaveAndNotify()
        {
            _settings.Save();
            NotifySettingsChanged();
        }

        private void NotifySettingsChanged()
        {
            var handler = SettingsChanged;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void NotifyLanguageChanged()
        {
            var handler = LanguageChanged;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private static Label CreateLabel(
            string text,
            int x,
            int y,
            int width,
            int height,
            Font font,
            Color color)
        {
            return new Label
            {
                AutoEllipsis = true,
                Font = font,
                ForeColor = color,
                Location = new Point(x, y),
                Size = new Size(width, height),
                Text = text
            };
        }

        private static Font PixelFont(float size)
        {
            return new Font(
                "Microsoft YaHei UI",
                size,
                FontStyle.Regular,
                GraphicsUnit.Pixel);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _subtitleFont.Dispose();
                _fieldFont.Dispose();
                _noteFont.Dispose();
            }
        }

        private sealed class PlanChoice
        {
            public PlanChoice(string text, PlanDisplayMode mode)
            {
                Text = text;
                Mode = mode;
            }

            public string Text { get; private set; }

            public PlanDisplayMode Mode { get; private set; }

            public override string ToString()
            {
                return Text;
            }
        }

        private sealed class ThemeChoice
        {
            public ThemeChoice(string text, ThemeMode mode)
            {
                Text = text;
                Mode = mode;
            }

            public string Text { get; private set; }

            public ThemeMode Mode { get; private set; }

            public override string ToString()
            {
                return Text;
            }
        }

        private sealed class LanguageChoice
        {
            public LanguageChoice(string text, LanguageMode mode)
            {
                Text = text;
                Mode = mode;
            }

            public string Text { get; private set; }

            public LanguageMode Mode { get; private set; }

            public override string ToString()
            {
                return Text;
            }
        }
    }
}
