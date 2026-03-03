using System;
using MelonLoader;
using NativeUGUI;
using UnityEngine;

// Explicit aliases keep the demo source clear and avoid the usual Unity/System naming collisions.
using Color = UnityEngine.Color;
using Vector2 = UnityEngine.Vector2;

[assembly: MelonInfo(typeof(SimpleDemo.SimpleDemoMod), "Native UGUI Simple Demo", "1.0.0", "KalilaViolette")]
[assembly: MelonGame("Moon Studios", "NoRestForTheWicked")]

namespace SimpleDemo
{
    /// <summary>
    /// A very small example mod meant to show the "first step" usage of Native UGUI.
    /// This is intentionally much simpler than UGUIDemo:
    /// - one window
    /// - one short explanation block
    /// - a few common widgets
    /// - MelonLoader preference saving so values survive a restart
    /// </summary>
    public sealed class SimpleDemoMod : MelonMod
    {
        private const KeyCode ToggleKey = KeyCode.F12;

        // Use a flat category name here instead of a dotted name.
        // MelonLoader will happily accept dotted category names, but for a very small teaching demo
        // they can be confusing when inspecting the saved config by hand.
        private const string PrefCategoryName = "NativeUGUI_SimpleDemo";
        private const string PrefEnabledKey = "feature_enabled";
        private const string PrefVolumeKey = "volume";
        private const string PrefPlayerNameKey = "player_name";

        private const bool DefaultEnabled = true;
        private const float DefaultVolume = 65f;
        private const string DefaultPlayerName = "Wicked Modder";

        private MelonPreferences_Category _preferencesCategory = null!;
        private MelonPreferences_Entry<bool> _enabledEntry = null!;
        private MelonPreferences_Entry<float> _volumeEntry = null!;
        private MelonPreferences_Entry<string> _playerNameEntry = null!;

        private Canvas _canvas = null!;
        private UIWindow _window = null!;

        private UIToggleHandle _enabledToggle = null!;
        private UISliderHandle _volumeSlider = null!;
        private UIInputHandle _playerNameInput = null!;
        private UITextHandle _savedValuesText = null!;

        private bool _isApplyingSavedState;

        public override void OnInitializeMelon()
        {
            // Create a dedicated preference category for the simple demo.
            // Keeping demo settings in their own category makes it easy for other modders
            // to see how a small mod can organize persistent values.
            _preferencesCategory = MelonPreferences.CreateCategory(PrefCategoryName, "Native UGUI Simple Demo");

            _enabledEntry = _preferencesCategory.CreateEntry(
                PrefEnabledKey,
                DefaultEnabled,
                "Feature Enabled",
                "Example boolean setting used by the simple Native UGUI demo.");

            _volumeEntry = _preferencesCategory.CreateEntry(
                PrefVolumeKey,
                DefaultVolume,
                "Volume",
                "Example float setting used by the simple Native UGUI demo.");

            _playerNameEntry = _preferencesCategory.CreateEntry(
                PrefPlayerNameKey,
                DefaultPlayerName,
                "Player Name",
                "Example string setting used by the simple Native UGUI demo.");

            MelonPreferences.Save();
            LoggerInstance.Msg("SimpleDemo initialized. Press F12 in-game to toggle the example window.");
            LoggerInstance.Msg(
                "Loaded saved values -> " +
                "Enabled=" + (_enabledEntry.Value ? "True" : "False") + ", " +
                "Volume=" + _volumeEntry.Value.ToString("0") + ", " +
                "PlayerName=" + _playerNameEntry.Value);
        }

        public override void OnUpdate()
        {
            if (Input.GetKeyDown(ToggleKey))
            {
                ToggleWindow();
            }
        }

        public override void OnApplicationQuit()
        {
            MelonPreferences.Save();
        }

        private void ToggleWindow()
        {
            if (_window == null || _window.Root == null || _window.Root.gameObject == null)
            {
                CreateUi();
                return;
            }

            GameObject windowObject = _window.Root.gameObject;
            bool nextState = !windowObject.activeSelf;
            windowObject.SetActive(nextState);

            if (nextState)
            {
                _window.Root.SetAsLastSibling();
                SyncWidgetsFromPreferences();
            }
        }

        private void CreateUi()
        {
            if (_canvas == null || _canvas.gameObject == null)
            {
                _canvas = UI.CreateCanvas("NativeUGUI_SimpleDemo_Canvas", 9999);
            }

            _window = UI.CreateWindow(_canvas.transform, new WindowOptions
            {
                Name = "SimpleDemoWindow",
                Title = "Native UGUI Simple Demo",
                Size = new Vector2(460f, 320f),
                MinSize = new Vector2(420f, 280f),
                AnchoredPosition = new Vector2(24f, -24f),
                Resizable = true
            }, HideWindow);

            Transform content = _window.ScrollView.Content;

            UI.CreateText(content, new TextOptions
            {
                Name = "IntroTitle",
                Text = "Getting started",
                FontSize = 20,
                Bold = true,
                Wrap = false,
                AutoHeight = true,
                MinHeight = 28f,
                PreferredWidth = 360f
            });

            UI.CreateText(content, new TextOptions
            {
                Name = "IntroBody",
                Text = "This lightweight sample keeps the UI intentionally small. It shows a saved toggle, a saved slider, a saved input field, and a reset button using MelonLoader preferences.",
                FontSize = 14,
                Wrap = true,
                AutoHeight = true,
                MinHeight = 42f,
                PreferredWidth = 400f,
                Color = new Color(0.88f, 0.88f, 0.88f, 1f)
            });

            _enabledToggle = UI.CreateToggle(
                content,
                "Enable sample feature",
                _enabledEntry.Value,
                OnEnabledChanged,
                new ToggleOptions
                {
                    Height = 26f,
                    FontSize = 14
                });

            UI.CreateText(content, new TextOptions
            {
                Name = "VolumeLabel",
                Text = "Volume",
                FontSize = 14,
                Bold = true,
                Wrap = false,
                AutoHeight = true,
                MinHeight = 22f,
                PreferredWidth = 120f
            });

            _volumeSlider = UI.CreateSlider(
                content,
                0f,
                100f,
                _volumeEntry.Value,
                OnVolumeChanged,
                new SliderOptions
                {
                    Height = 24f,
                    WholeNumbers = true,
                    ShowValueLabel = true,
                    ValueFormat = "0"
                });

            UI.CreateText(content, new TextOptions
            {
                Name = "NameLabel",
                Text = "Player name",
                FontSize = 14,
                Bold = true,
                Wrap = false,
                AutoHeight = true,
                MinHeight = 22f,
                PreferredWidth = 120f
            });

            _playerNameInput = UI.CreateInputField(
                content,
                _playerNameEntry.Value,
                "Type a name...",
                OnPlayerNameChanged,
                new InputOptions
                {
                    Height = 32f,
                    CharacterLimit = 24
                });

            UI.CreateButton(
                content,
                "Reset saved values",
                ResetToDefaults,
                new ButtonOptions
                {
                    Height = 30f,
                    MinWidth = 160f,
                    PreferredWidth = 180f,
                    FlexibleWidth = 0f
                });

            _savedValuesText = UI.CreateText(content, new TextOptions
            {
                Name = "SavedValuesText",
                Text = string.Empty,
                FontSize = 13,
                Wrap = true,
                AutoHeight = true,
                MinHeight = 56f,
                PreferredWidth = 400f,
                Color = new Color(0.78f, 0.90f, 1f, 1f)
            });

            UI.CreateText(content, new TextOptions
            {
                Name = "FooterText",
                Text = "Tip: Press F12 to hide or show this window. Change a value, restart the game, and this demo will load the saved preference automatically.",
                FontSize = 12,
                Wrap = true,
                AutoHeight = true,
                MinHeight = 40f,
                PreferredWidth = 400f,
                Color = new Color(0.72f, 0.72f, 0.72f, 1f)
            });

            SyncWidgetsFromPreferences();
            _window.Root.SetAsLastSibling();
        }

        private void HideWindow()
        {
            if (_window != null && _window.Root != null && _window.Root.gameObject != null)
            {
                _window.Root.gameObject.SetActive(false);
            }
        }

        private void SyncWidgetsFromPreferences()
        {
            if (_window == null)
                return;

            _isApplyingSavedState = true;

            try
            {
                if (_enabledToggle != null && _enabledToggle.Toggle != null)
                {
                    _enabledToggle.Toggle.isOn = _enabledEntry.Value;
                }

                if (_volumeSlider != null && _volumeSlider.Slider != null)
                {
                    _volumeSlider.Slider.value = _volumeEntry.Value;
                    _volumeSlider.ValueLabel?.SetText(_volumeEntry.Value.ToString("0"));
                }

                if (_playerNameInput != null && _playerNameInput.Input != null)
                {
                    _playerNameInput.Input.text = _playerNameEntry.Value;
                }

                RefreshSavedValuesText();
            }
            finally
            {
                _isApplyingSavedState = false;
            }
        }

        private void OnEnabledChanged(bool value)
        {
            if (_isApplyingSavedState)
                return;

            _enabledEntry.Value = value;
            SavePreferencesAndRefresh();
        }

        private void OnVolumeChanged(float value)
        {
            if (_isApplyingSavedState)
                return;

            float rounded = Mathf.Round(value);
            _volumeEntry.Value = rounded;

            _volumeSlider?.ValueLabel?.SetText(rounded.ToString("0"));

            SavePreferencesAndRefresh();
        }

        private void OnPlayerNameChanged(string value)
        {
            if (_isApplyingSavedState)
                return;

            _playerNameEntry.Value = value ?? string.Empty;
            SavePreferencesAndRefresh();
        }

        private void ResetToDefaults()
        {
            _enabledEntry.Value = DefaultEnabled;
            _volumeEntry.Value = DefaultVolume;
            _playerNameEntry.Value = DefaultPlayerName;

            MelonPreferences.Save();
            SyncWidgetsFromPreferences();
        }

        private void SavePreferencesAndRefresh()
        {
            MelonPreferences.Save();
            RefreshSavedValuesText();
        }

        private void RefreshSavedValuesText()
        {
            if (_savedValuesText == null)
                return;

            _savedValuesText.SetText(
                "Saved values loaded from MelonLoader preferences:\n" +
                "Enabled: " + (_enabledEntry.Value ? "True" : "False") + "\n" +
                "Volume: " + _volumeEntry.Value.ToString("0") + "\n" +
                "Player Name: " + _playerNameEntry.Value);
        }
    }
}
