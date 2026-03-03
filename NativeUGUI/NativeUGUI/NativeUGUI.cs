using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Explicit aliases to resolve ambiguity errors between System libraries and UnityEngine
using Color = UnityEngine.Color;
using Image = UnityEngine.UI.Image;
using Text = UnityEngine.UI.Text;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;
using Quaternion = UnityEngine.Quaternion;

namespace NativeUGUI
{
    // NativeUGUI is a retained-mode wrapper over Unity UGUI meant for mod code.
    // The goal is to hide the repetitive setup work (parenting, layout groups, colors,
    // event wiring, default sprites, etc.) so a modder can focus on behavior instead of plumbing.
    //
    // Most widgets return lightweight handles. Those handles expose the important runtime pieces
    // (root object, label, background, button, slider, etc.) without forcing a modder to dig
    // back through the hierarchy later.


    /// <summary>
    /// Runtime handle for a top-level movable/resizable window created by the library.
    /// Keep this around if you need to toggle collapse state, destroy the window, or reach
    /// into the header/body content after creation.
    /// </summary>
    public sealed class UIWindow
    {
        public UIWindow(RectTransform root, RectTransform header, UITextHandle title, RectTransform body, UIScrollViewHandle scrollView, UIButtonHandle? minimizeButton, UIButtonHandle? closeButton, RectTransform? resizeHandle, WindowOptions options)
        {
            Root = root;
            Header = header;
            Title = title;
            Body = body;
            ScrollView = scrollView;
            MinimizeButton = minimizeButton;
            CloseButton = closeButton;
            ResizeHandle = resizeHandle;
            Options = options;
            ExpandedSize = root.sizeDelta;
        }

        public RectTransform Root { get; }
        public RectTransform Header { get; }
        public UITextHandle Title { get; }
        public RectTransform Body { get; }
        public UIScrollViewHandle ScrollView { get; }
        public UIButtonHandle? MinimizeButton { get; }
        public UIButtonHandle? CloseButton { get; }
        public RectTransform? ResizeHandle { get; }
        public WindowOptions Options { get; }
        public bool IsCollapsed { get; private set; }
        public Vector2 ExpandedSize { get; private set; }

        public void ToggleCollapsed() => SetCollapsed(!IsCollapsed);

        public void SetCollapsed(bool collapsed)
        {
            if (collapsed == IsCollapsed)
                return;

            if (collapsed)
            {
                ExpandedSize = Root.sizeDelta;
                Root.sizeDelta = new Vector2(Root.sizeDelta.x, Options.HeaderHeight);
                Body.gameObject.SetActive(false);
                ResizeHandle?.gameObject.SetActive(false);
                IsCollapsed = true;
            }
            else
            {
                Root.sizeDelta = new Vector2(Root.sizeDelta.x, Mathf.Max(Options.MinSize.y, ExpandedSize.y));
                Body.gameObject.SetActive(true);
                ResizeHandle?.gameObject.SetActive(true);
                IsCollapsed = false;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(Root);
        }

        public void Destroy()
        {
            if (Root != null && Root.gameObject != null)
            {
                UnityEngine.Object.Destroy(Root.gameObject);
            }
        }
    }

    /// <summary>
    /// Bundle of references for a scroll view created by the library.
    /// Exposes the root, viewport, content, and scrollbar so callers can build into the
    /// content transform and still adjust scroll behavior later.
    /// </summary>
    public sealed class UIScrollViewHandle
    {
        public UIScrollViewHandle(GameObject root, ScrollRect scrollRect, RectTransform viewport, RectTransform content, Scrollbar scrollbar, GameObject scrollbarRoot)
        {
            Root = root;
            ScrollRect = scrollRect;
            Viewport = viewport;
            Content = content;
            Scrollbar = scrollbar;
            ScrollbarRoot = scrollbarRoot;
        }

        public GameObject Root { get; }
        public ScrollRect ScrollRect { get; }
        public RectTransform Viewport { get; }
        public RectTransform Content { get; }
        public Scrollbar Scrollbar { get; }
        public GameObject ScrollbarRoot { get; }
    }

    /// <summary>
    /// Handle for a text element. This keeps the actual Text component accessible, but also
    /// wraps a couple of common operations that come up constantly in UI code.
    /// </summary>
    public sealed class UITextHandle
    {
        public UITextHandle(GameObject root, Text text, Image? underline = null)
        {
            Root = root;
            Text = text;
            Underline = underline;
        }

        public GameObject Root { get; }
        public Text Text { get; }
        public Image? Underline { get; }

        public void SetText(string value) => Text.text = value;
        public void SetColor(Color color)
        {
            Text.color = color;
            if (Underline != null) Underline.color = color;
        }
    }

    /// <summary>
    /// Handle for a button and the pieces that usually matter after construction:
    /// the Button, its background image, and the label text.
    /// </summary>
    public sealed class UIButtonHandle
    {
        public UIButtonHandle(GameObject root, Button button, Image background, UITextHandle label)
        {
            Root = root;
            Button = button;
            Background = background;
            Label = label;
        }

        public GameObject Root { get; }
        public Button Button { get; }
        public Image Background { get; }
        public UITextHandle Label { get; }
    }

    /// <summary>
    /// Handle for a checkbox-style toggle.
    /// </summary>
    public sealed class UIToggleHandle
    {
        public UIToggleHandle(GameObject root, Toggle toggle, Image box, Image check, UITextHandle label)
        {
            Root = root;
            Toggle = toggle;
            Box = box;
            Check = check;
            Label = label;
        }

        public GameObject Root { get; }
        public Toggle Toggle { get; }
        public Image Box { get; }
        public Image Check { get; }
        public UITextHandle Label { get; }
    }

    /// <summary>
    /// Handle for a radio-style selection control. The library does not force grouping rules
    /// here; callers can decide how to coordinate selection state across multiple radios.
    /// </summary>
    public sealed class UIRadioHandle
    {
        public UIRadioHandle(GameObject root, Button button, Image ring, Image dot, UITextHandle label, RadioOptions options)
        {
            Root = root;
            Button = button;
            Ring = ring;
            Dot = dot;
            Label = label;
            Options = options;
        }

        public GameObject Root { get; }
        public Button Button { get; }
        public Image Ring { get; }
        public Image Dot { get; }
        public UITextHandle Label { get; }
        public RadioOptions Options { get; }
    }

    /// <summary>
    /// Handle for a standard single-value slider.
    /// </summary>
    public sealed class UISliderHandle
    {
        public UISliderHandle(GameObject root, Slider slider, Image track, Image fill, Image handle, UITextHandle? valueLabel)
        {
            Root = root;
            Slider = slider;
            Track = track;
            Fill = fill;
            Handle = handle;
            ValueLabel = valueLabel;
        }

        public GameObject Root { get; }
        public Slider Slider { get; }
        public Image Track { get; }
        public Image Fill { get; }
        public Image Handle { get; }
        public UITextHandle? ValueLabel { get; }
    }

    /// <summary>
    /// Handle for an input field and its surrounding visuals.
    /// </summary>
    public sealed class UIInputHandle
    {
        public UIInputHandle(GameObject root, InputField input, Image background, UITextHandle valueText, UITextHandle placeholder)
        {
            Root = root;
            Input = input;
            Background = background;
            ValueText = valueText;
            Placeholder = placeholder;
        }

        public GameObject Root { get; }
        public InputField Input { get; }
        public Image Background { get; }
        public UITextHandle ValueText { get; }
        public UITextHandle Placeholder { get; }
    }

    /// <summary>
    /// Handle for a progress bar created by the library.
    /// </summary>
    public sealed class UIProgressBarHandle
    {
        public UIProgressBarHandle(GameObject root, Image background, Image fill, UITextHandle overlay)
        {
            Root = root;
            Background = background;
            Fill = fill;
            Overlay = overlay;
        }

        public GameObject Root { get; }
        public Image Background { get; }
        public Image Fill { get; }
        public UITextHandle Overlay { get; }
    }

    /// <summary>
    /// Handle for a foldout section. The header is always visible; the content container is what
    /// gets shown or hidden when the foldout changes state.
    /// </summary>
    public sealed class UIFoldoutHandle
    {
        public UIFoldoutHandle(GameObject root, Button headerButton, UITextHandle headerLabel, GameObject content, string title, FoldoutOptions options, bool open)
        {
            Root = root;
            HeaderButton = headerButton;
            HeaderLabel = headerLabel;
            Content = content;
            Title = title;
            Options = options;
            IsOpen = open;
        }

        public GameObject Root { get; }
        public Button HeaderButton { get; }
        public UITextHandle HeaderLabel { get; }
        public GameObject Content { get; }
        public string Title { get; }
        public FoldoutOptions Options { get; }
        public bool IsOpen { get; private set; }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            IsOpen = open;
            Content.SetActive(open);
            HeaderLabel.SetText((open ? Options.OpenPrefix : Options.ClosedPrefix) + Title);
        }
    }

    /// <summary>
    /// Handle for a tab bar plus its page container. Tabs are driven by the library, but the page
    /// GameObjects remain ordinary layout containers so modders can populate them however they want.
    /// </summary>
    public sealed class UITabBarHandle
    {
        public UITabBarHandle(GameObject root, RectTransform headerRow, RectTransform contentRoot, TabBarOptions options)
        {
            Root = root;
            HeaderRow = headerRow;
            ContentRoot = contentRoot;
            Options = options;
            Tabs = new List<UIButtonHandle>();
            Pages = new List<GameObject>();
            Labels = new List<string>();
            SelectedIndex = -1;
        }

        public GameObject Root { get; }
        public RectTransform HeaderRow { get; }
        public RectTransform ContentRoot { get; }
        public TabBarOptions Options { get; }
        public List<UIButtonHandle> Tabs { get; }
        public List<GameObject> Pages { get; }
        public List<string> Labels { get; }
        public int SelectedIndex { get; set; }
        public Action<int, string>? OnTabChanged { get; set; }
    }

    /// <summary>
    /// Handle for a dropdown / combo-style widget.
    /// </summary>
    public sealed class UIDropdownHandle
    {
        public UIDropdownHandle(GameObject root, Button button, Image background, UITextHandle previewLabel, UITextHandle arrowLabel, DropdownOptions options)
        {
            Root = root;
            Button = button;
            Background = background;
            PreviewLabel = previewLabel;
            ArrowLabel = arrowLabel;
            Options = options;
            Items = new List<string>();
            ItemButtons = new List<UIButtonHandle>();
            SelectedIndex = -1;
        }

        public GameObject Root { get; }
        public Button Button { get; }
        public Image Background { get; }
        public UITextHandle PreviewLabel { get; }
        public UITextHandle ArrowLabel { get; }
        public DropdownOptions Options { get; }
        public GameObject? PopupRoot { get; set; }
        public GameObject? Blocker { get; set; }
        public List<string> Items { get; }
        public List<UIButtonHandle> ItemButtons { get; }
        public int SelectedIndex { get; set; }
        public bool IsOpen => PopupRoot != null;
        public Action<int, string>? OnChanged { get; set; }
    }

    /// <summary>
    /// Handle for a two-handle range slider.
    /// </summary>
    public sealed class UIRangeSliderHandle
    {
        public UIRangeSliderHandle(GameObject root, RectTransform track, Image trackImage, Image fill, RectTransform lowerHandleRect, Image lowerHandle, RectTransform upperHandleRect, Image upperHandle, UITextHandle? valueLabel, RangeSliderOptions options)
        {
            Root = root;
            Track = track;
            TrackImage = trackImage;
            Fill = fill;
            LowerHandleRect = lowerHandleRect;
            LowerHandle = lowerHandle;
            UpperHandleRect = upperHandleRect;
            UpperHandle = upperHandle;
            ValueLabel = valueLabel;
            Options = options;
        }

        public GameObject Root { get; }
        public RectTransform Track { get; }
        public Image TrackImage { get; }
        public Image Fill { get; }
        public RectTransform LowerHandleRect { get; }
        public Image LowerHandle { get; }
        public RectTransform UpperHandleRect { get; }
        public Image UpperHandle { get; }
        public UITextHandle? ValueLabel { get; }
        public RangeSliderOptions Options { get; }
        public float MinLimit { get; set; }
        public float MaxLimit { get; set; }
        public float LowerValue { get; set; }
        public float UpperValue { get; set; }
        public Action<float, float>? OnChanged { get; set; }
    }

    /// <summary>
    /// Handle for a tree node. Each node owns its own header row and a child content container
    /// that can hold nested nodes or any other widgets.
    /// </summary>
    public sealed class UITreeNodeHandle
    {
        public UITreeNodeHandle(GameObject root, Button headerButton, Image headerBackground, UITextHandle headerLabel, GameObject content, string title, int depth, bool isLeaf, TreeNodeOptions options, bool open, bool selected)
        {
            Root = root;
            HeaderButton = headerButton;
            HeaderBackground = headerBackground;
            HeaderLabel = headerLabel;
            Content = content;
            Title = title;
            Depth = depth;
            IsLeaf = isLeaf;
            Options = options;
            IsOpen = open;
            IsSelected = selected;
        }

        public GameObject Root { get; }
        public Button HeaderButton { get; }
        public Image HeaderBackground { get; }
        public UITextHandle HeaderLabel { get; }
        public GameObject Content { get; }
        public string Title { get; }
        public int Depth { get; }
        public bool IsLeaf { get; }
        public TreeNodeOptions Options { get; }
        public bool IsOpen { get; set; }
        public bool IsSelected { get; set; }
    }

    /// <summary>
    /// Data-only description of a single context menu row.
    /// </summary>
    public sealed class UIContextMenuItem
    {
        public string Label { get; set; } = string.Empty;
        public Action? OnClick { get; set; }
        public bool Enabled { get; set; } = true;
        public bool CloseOnSelect { get; set; } = true;
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Handle for a floating context menu. The blocker sits behind the menu and is responsible for
    /// swallowing outside clicks so the menu can close cleanly.
    /// </summary>
    public sealed class UIContextMenuHandle
    {
        public UIContextMenuHandle(GameObject root, VerticalLayoutGroup layout, ContextMenuOptions options)
        {
            Root = root;
            Layout = layout;
            Options = options;
            Items = new List<UIContextMenuItem>();
            Buttons = new List<UIButtonHandle>();
        }

        public GameObject Root { get; }
        public VerticalLayoutGroup Layout { get; }
        public ContextMenuOptions Options { get; }
        public GameObject? PopupRoot { get; set; }
        public GameObject? Blocker { get; set; }
        public List<UIContextMenuItem> Items { get; }
        public List<UIButtonHandle> Buttons { get; }
        public bool IsOpen => PopupRoot != null;
    }

    /// <summary>
    /// Describes a button shown at the bottom of a modal dialog.
    /// </summary>
    public sealed class UIModalAction
    {
        public string Text { get; set; } = "OK";
        public Action? OnClick { get; set; }
        public bool CloseOnClick { get; set; } = true;
        public ButtonOptions? ButtonOptions { get; set; }
    }

    /// <summary>
    /// Handle for an active modal dialog and its overlay blocker.
    /// </summary>
    public sealed class UIModalHandle
    {
        public UIModalHandle(GameObject blocker, GameObject panel, UITextHandle titleLabel, UITextHandle messageLabel, HorizontalLayoutGroup buttonRow, ModalOptions options)
        {
            Blocker = blocker;
            Panel = panel;
            TitleLabel = titleLabel;
            MessageLabel = messageLabel;
            ButtonRow = buttonRow;
            Options = options;
            Buttons = new List<UIButtonHandle>();
        }

        public GameObject Blocker { get; }
        public GameObject Panel { get; }
        public UITextHandle TitleLabel { get; }
        public UITextHandle MessageLabel { get; }
        public HorizontalLayoutGroup ButtonRow { get; }
        public ModalOptions Options { get; }
        public List<UIButtonHandle> Buttons { get; }
    }

    /// <summary>
    /// Shared construction options for top-level windows.
    /// The library leans on option objects heavily so common styling changes do not require
    /// another overload every time a widget gains a new knob.
    /// </summary>
    public sealed class WindowOptions
    {
        public string Name { get; set; } = "Window";
        public string Title { get; set; } = "NativeUGUI Window";
        public Vector2 Size { get; set; } = new Vector2(770f, 520f);
        public Vector2 MinSize { get; set; } = new Vector2(360f, 260f);
        public Vector2 AnchorMin { get; set; } = new Vector2(0f, 1f);
        public Vector2 AnchorMax { get; set; } = new Vector2(0f, 1f);
        public Vector2 Pivot { get; set; } = new Vector2(0f, 1f);
        public Vector2 AnchoredPosition { get; set; } = new Vector2(8f, -8f);
        public Color PanelColor { get; set; } = new Color(0.10f, 0.10f, 0.10f, 0.94f);
        public Sprite? BackgroundSprite { get; set; }
        public Color HeaderColor { get; set; } = new Color(0.05f, 0.05f, 0.05f, 1f);
        public Sprite? HeaderSprite { get; set; }
        public Color TitleColor { get; set; } = Color.white;
        public float HeaderHeight { get; set; } = 24f;
        public int TitleFontSize { get; set; } = 14;
        public bool DraggableFromHeader { get; set; } = true;
        public bool DraggableFromBackground { get; set; } = true;
        public bool Collapsible { get; set; } = true;
        public bool Resizable { get; set; } = true;
        public bool ShowMinimizeButton { get; set; } = true;
        public bool ShowCloseButton { get; set; } = true;
        public string MinimizeButtonText { get; set; } = "-";
        public string CloseButtonText { get; set; } = "x";
        public Color MinimizeButtonColor { get; set; } = new Color(0.15f, 0.35f, 0.85f, 1f);
        public Color CloseButtonColor { get; set; } = new Color(0.75f, 0.15f, 0.15f, 1f);
        public Color HeaderButtonTextColor { get; set; } = Color.white;
        public float HeaderButtonWidth { get; set; } = 22f;
        public float HeaderButtonHeight { get; set; } = 18f;
        public int HeaderButtonFontSize { get; set; } = 14;
        public float HeaderButtonSpacing { get; set; } = 2f;
        public float BodyPaddingLeft { get; set; } = 8f;
        public float BodyPaddingRight { get; set; } = 8f;
        public float BodyPaddingBottom { get; set; } = 8f;
        public float BodyOffsetFromHeader { get; set; } = 30f;
        public float ScrollbarWidth { get; set; } = 10f;
        public float ScrollbarTopReserve { get; set; } = 4f;
        public float ScrollSensitivity { get; set; } = 20f;
        public bool AutoHideScrollbar { get; set; } = true;
        public float ResizeHandleSize { get; set; } = 12f;
        public Color ResizeHandleColor { get; set; } = new Color(0.75f, 0.75f, 0.75f, 1f);
        public float ResizeHandleBottomReserve { get; set; } = 10f;
    }

    /// <summary>
    /// Text creation options used by labels, headers, and helper text.
    /// </summary>
    public sealed class TextOptions
    {
        public string Name { get; set; } = "Text";
        public string Text { get; set; } = string.Empty;
        public Font? Font { get; set; }
        public int FontSize { get; set; } = 14;
        public Color Color { get; set; } = Color.white;
        public float Opacity { get; set; } = 1f;
        public bool Bold { get; set; }
        public bool Italic { get; set; }
        public bool Underline { get; set; }
        public bool RichText { get; set; } = true;
        public bool Wrap { get; set; } = true;
        public bool AutoHeight { get; set; }
        public bool RaycastTarget { get; set; } = true;
        public float MinHeight { get; set; } = 24f;
        public float MinWidth { get; set; } = 40f;
        public float PreferredWidth { get; set; } = 120f;
        public float FlexibleWidth { get; set; } = 1f;
        public TextAnchor Alignment { get; set; } = TextAnchor.MiddleLeft;
        public TextAnchor WrapAlignment { get; set; } = TextAnchor.UpperLeft;
        public bool StretchToParent { get; set; }
        public bool RemoveLayoutElement { get; set; }
        public Vector2 OffsetMin { get; set; } = Vector2.zero;
        public Vector2 OffsetMax { get; set; } = Vector2.zero;
    }

    /// <summary>
    /// Button construction options. This is intentionally reused by a few other systems
    /// (tabs, modal actions, etc.) so button styling stays consistent.
    /// </summary>
    public class ButtonOptions
    {
        public string Name { get; set; } = "Button";
        public float Height { get; set; } = 30f;
        public float MinWidth { get; set; } = 60f;
        public float PreferredWidth { get; set; } = 80f;
        public float FlexibleWidth { get; set; } = 1f;
        public int FontSize { get; set; } = 14;
        public bool Bold { get; set; }
        public bool Italic { get; set; }
        public bool AutoWidthToText { get; set; }
        public float HorizontalPadding { get; set; } = 12f;
        public Color BackgroundColor { get; set; } = new Color(0.25f, 0.25f, 0.25f, 1f);
        public Sprite? BackgroundSprite { get; set; }
        public Color TextColor { get; set; } = Color.white;
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for checkbox-style toggles.
    /// </summary>
    public sealed class ToggleOptions
    {
        public string Name { get; set; } = "Toggle";
        public float Height { get; set; } = 24f;
        public float BoxSize { get; set; } = 16f;
        public float LeftPadding { get; set; } = 0f;
        public float TextGap { get; set; } = 6f;
        public int FontSize { get; set; } = 14;
        public Color TextColor { get; set; } = Color.white;
        public Color CheckedTextColor { get; set; } = new Color(0.95f, 1f, 1f, 1f);
        public Color UncheckedBackground { get; set; } = Color.black;
        public Color CheckedBackground { get; set; } = new Color(0.04f, 0.18f, 0.18f, 1f);
        public Sprite? BoxSprite { get; set; }
        public Color CheckColor { get; set; } = new Color(0.1f, 0.95f, 0.95f, 1f);
        public Sprite? CheckSprite { get; set; }
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for radio-style controls.
    /// </summary>
    public sealed class RadioOptions
    {
        public string Name { get; set; } = "Radio";
        public float Height { get; set; } = 22f;
        public float RingSize { get; set; } = 14f;
        public float LeftPadding { get; set; } = 1f;
        public float TextGap { get; set; } = 8f;
        public int FontSize { get; set; } = 14;
        public Color TextColor { get; set; } = Color.white;
        public Color SelectedTextColor { get; set; } = new Color(1f, 0.95f, 0.75f, 1f);

        // Changed to dark grey backgrounds so the yellow dot pops visually like a real radio button
        public Color UnselectedRingColor { get; set; } = new Color(0.15f, 0.15f, 0.15f, 1f);
        public Color SelectedRingColor { get; set; } = new Color(0.15f, 0.15f, 0.15f, 1f);
        public Sprite? RingSprite { get; set; }

        public Color DotColor { get; set; } = new Color(0.95f, 0.85f, 0.4f, 1f);
        public Sprite? DotSprite { get; set; }
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Base options for a standard slider.
    /// </summary>
    public class SliderOptions
    {
        public string Name { get; set; } = "Slider";
        public float Height { get; set; } = 22f;
        public float TrackThickness { get; set; } = 4f;
        public float HandleWidth { get; set; } = 12f;
        public float HandleHeight { get; set; } = 18f;
        public Color TrackColor { get; set; } = Color.black;
        public Sprite? TrackSprite { get; set; }
        public Color FillColor { get; set; } = new Color(0.25f, 0.5f, 1f, 1f);
        public Sprite? FillSprite { get; set; }
        public Color HandleColor { get; set; } = new Color(0.85f, 0.85f, 0.85f, 1f);
        public Sprite? HandleSprite { get; set; }
        public bool WholeNumbers { get; set; }
        public bool ShowValueLabel { get; set; }
        public int ValueFontSize { get; set; } = 12;
        public Color ValueTextColor { get; set; } = Color.white;
        public string? ValueFormat { get; set; } = "0.00";
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Extra options layered on top of a normal slider when a left-side label is part of the widget.
    /// </summary>
    public sealed class LabeledSliderOptions
    {
        public string Name { get; set; } = "LabeledSlider";
        public float Height { get; set; } = 22f;
        public float LabelWidth { get; set; } = 18f;
        public int LabelFontSize { get; set; } = 14;
        public bool LabelBold { get; set; } = true;
        public Color LabelColor { get; set; } = Color.white;
        public float Spacing { get; set; } = 8f;
        public bool ShowValueLabel { get; set; }
        public string? ValueFormat { get; set; } = "0.00";
        public SliderOptions? SliderOptions { get; set; }
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for text entry fields.
    /// </summary>
    public sealed class InputOptions
    {
        public string Name { get; set; } = "InputField";
        public float Height { get; set; } = 30f;
        public int FontSize { get; set; } = 14;
        public Color BackgroundColor { get; set; } = new Color(0.20f, 0.20f, 0.20f, 1f);
        public Sprite? BackgroundSprite { get; set; }
        public Color TextColor { get; set; } = Color.white;
        public Color PlaceholderColor { get; set; } = Color.gray;
        public float HorizontalPadding { get; set; } = 8f;
        public float VerticalPadding { get; set; } = 2f;
        public int CaretWidth { get; set; } = 1;
        public int CharacterLimit { get; set; }
        public bool Multiline { get; set; }
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for progress bars.
    /// </summary>
    public sealed class ProgressBarOptions
    {
        public string Name { get; set; } = "ProgressBar";
        public float Height { get; set; } = 22f;
        public float Value { get; set; } = 0.5f;
        public Color BackgroundColor { get; set; } = new Color(0.05f, 0.05f, 0.05f, 1f);
        public Sprite? BackgroundSprite { get; set; }
        public Color FillColor { get; set; } = new Color(0.35f, 0.8f, 1f, 1f);
        public Sprite? FillSprite { get; set; }
        public string? OverlayText { get; set; }
        public int OverlayFontSize { get; set; } = 12;
        public Color OverlayTextColor { get; set; } = Color.white;
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for simple table-like cells. This is intentionally lightweight and layout-driven;
    /// it is not pretending to be a full data grid.
    /// </summary>
    public sealed class TableCellOptions
    {
        public string Name { get; set; } = "TableCell";
        public float Height { get; set; } = 22f;
        public float MinWidth { get; set; } = 40f;
        public float PreferredWidth { get; set; } = 120f;
        public float FlexibleWidth { get; set; } = 1f;
        public int FontSize { get; set; } = 13;
        public bool Bold { get; set; }
        public Color TextColor { get; set; } = Color.white;
        public Color BackgroundColor { get; set; } = new Color(0.16f, 0.16f, 0.16f, 1f);
        public Sprite? BackgroundSprite { get; set; }
        public TextAnchor Alignment { get; set; } = TextAnchor.MiddleCenter;
        public float HorizontalPadding { get; set; } = 6f;

        // Table cells are still layout-driven, but these extra knobs let the cell grow vertically
        // when content wraps instead of pretending every row is a single fixed line tall.
        public float VerticalPadding { get; set; } = 3f;
        public bool Wrap { get; set; } = true;
        public bool AutoHeight { get; set; } = true;
    }

    /// <summary>
    /// Options for foldout sections.
    /// </summary>
    public sealed class FoldoutOptions
    {
        public string Name { get; set; } = "Foldout";
        public float HeaderHeight { get; set; } = 24f;
        public int HeaderFontSize { get; set; } = 14;
        public Color HeaderColor { get; set; } = new Color(0.22f, 0.22f, 0.22f, 1f);
        public Color HeaderTextColor { get; set; } = Color.white;
        public int LeftIndent { get; set; } = 12;
        public int TopPadding { get; set; } = 6;
        public int BottomPadding { get; set; } = 6;
        public float ContentSpacing { get; set; } = 6f;
        public string OpenPrefix { get; set; } = "▼ ";
        public string ClosedPrefix { get; set; } = "▶ ";
    }

    /// <summary>
    /// Options for scroll views.
    /// </summary>
    public sealed class ScrollViewOptions
    {
        public string Name { get; set; } = "ScrollView";
        public float ScrollSensitivity { get; set; } = 20f;
        public bool Inertia { get; set; } = true;
        public bool AutoHideScrollbar { get; set; } = true;
        public float ScrollbarWidth { get; set; } = 10f;
        public float ScrollbarSpacing { get; set; } = 2f;
        public float ScrollbarBottomReserve { get; set; } = 22f;
        public float ScrollbarTopReserve { get; set; } = 4f;
        public float ViewportPaddingLeft { get; set; } = 2f;
        public float ViewportPaddingRight { get; set; } = 4f;
        public float ViewportPaddingTop { get; set; } = 2f;
        public float ViewportPaddingBottom { get; set; } = 2f;
        public float ContentSpacing { get; set; } = 4f;
        public Color ScrollbarBackgroundColor { get; set; } = new Color(0.12f, 0.12f, 0.12f, 1f);
        public Color ScrollbarHandleColor { get; set; } = new Color(0.86f, 0.86f, 0.86f, 1f);
    }

    /// <summary>
    /// Options for tab bar headers and the shared page container.
    /// </summary>
    public sealed class TabBarOptions
    {
        public string Name { get; set; } = "TabBar";
        public float HeaderHeight { get; set; } = 30f;
        public float ContentMinHeight { get; set; } = 80f;
        public float HeaderSpacing { get; set; } = 4f;
        public float ContentSpacing { get; set; } = 6f;
        public float TabHorizontalPadding { get; set; } = 12f;
        public bool AutoSizeTabsToText { get; set; } = true;
        public int HeaderFontSize { get; set; } = 14;
        public Color HeaderBackgroundColor { get; set; } = new Color(0.14f, 0.14f, 0.14f, 1f);
        public Color ContentBackgroundColor { get; set; } = new Color(0.10f, 0.10f, 0.10f, 0.45f);
        public SelectionColors SelectionColors { get; set; } = new SelectionColors
        {
            SelectedBackground = new Color(0.24f, 0.40f, 0.68f, 1f),
            UnselectedBackground = new Color(0.22f, 0.22f, 0.22f, 1f),
            SelectedText = Color.white,
            UnselectedText = new Color(0.88f, 0.88f, 0.88f, 1f)
        };
        public ButtonOptions? ButtonOptions { get; set; }
    }

    /// <summary>
    /// Options for dropdown / combo widgets.
    /// </summary>
    public sealed class DropdownOptions
    {
        public string Name { get; set; } = "Dropdown";
        public float Height { get; set; } = 30f;
        public float MinWidth { get; set; } = 120f;
        public float PreferredWidth { get; set; } = 180f;
        public float FlexibleWidth { get; set; } = 1f;
        public int FontSize { get; set; } = 14;
        public Color BackgroundColor { get; set; } = new Color(0.20f, 0.20f, 0.20f, 1f);
        public Color TextColor { get; set; } = Color.white;
        public Color PlaceholderColor { get; set; } = new Color(0.72f, 0.72f, 0.72f, 1f);
        public Color PopupBackgroundColor { get; set; } = new Color(0.12f, 0.12f, 0.12f, 0.98f);
        public Color ItemBackgroundColor { get; set; } = new Color(0.22f, 0.22f, 0.22f, 1f);
        public Color SelectedItemBackgroundColor { get; set; } = new Color(0.24f, 0.40f, 0.68f, 1f);
        public Color ItemTextColor { get; set; } = Color.white;
        public Color SelectedItemTextColor { get; set; } = Color.white;
        public float ItemHeight { get; set; } = 28f;
        public int MaxVisibleItems { get; set; } = 8;
        public float PopupOffsetY { get; set; } = 2f;
        public bool AnchorPopupToControl { get; set; } = true;
        public bool PopupAutoWidthToContent { get; set; } = true;
        public bool PopupMinWidthMatchesControl { get; set; } = true;
        public bool KeepPopupOnScreen { get; set; } = true;
        public float PopupMaxWidth { get; set; } = 420f;
        public float PopupHorizontalPadding { get; set; } = 12f;
        public string ArrowText { get; set; } = "▼";
        public string EmptyText { get; set; } = "<None>";
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for the two-handle range slider.
    /// </summary>
    public sealed class RangeSliderOptions
    {
        public string Name { get; set; } = "RangeSlider";
        public float Height { get; set; } = 28f;
        public float TrackThickness { get; set; } = 4f;
        public float HandleWidth { get; set; } = 12f;
        public float HandleHeight { get; set; } = 20f;
        public Color TrackColor { get; set; } = Color.black;
        public Color FillColor { get; set; } = new Color(0.25f, 0.5f, 1f, 1f);
        public Color LowerHandleColor { get; set; } = new Color(0.85f, 0.85f, 0.85f, 1f);
        public Color UpperHandleColor { get; set; } = new Color(0.95f, 0.85f, 0.45f, 1f);
        public bool WholeNumbers { get; set; }
        public bool ShowValueLabel { get; set; } = true;
        public int ValueFontSize { get; set; } = 12;
        public Color ValueTextColor { get; set; } = Color.white;
        public string ValueSeparator { get; set; } = " - ";
        public string? ValueFormat { get; set; } = "0.00";
        public float MinGap { get; set; } = 0f;
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for tree nodes. These focus mostly on spacing, indentation, and selected-state styling.
    /// </summary>
    public sealed class TreeNodeOptions
    {
        public string Name { get; set; } = "TreeNode";
        public float HeaderHeight { get; set; } = 22f;
        public int HeaderFontSize { get; set; } = 13;
        public int BaseIndent { get; set; } = 8;
        public int DepthIndent { get; set; } = 14;
        public int ChildIndentOffset { get; set; } = 14;
        public int TopPadding { get; set; } = 2;
        public int BottomPadding { get; set; } = 2;
        public float ContentSpacing { get; set; } = 4f;
        public Color HeaderColor { get; set; } = new Color(0.18f, 0.18f, 0.18f, 1f);
        public Color SelectedHeaderColor { get; set; } = new Color(0.24f, 0.40f, 0.68f, 1f);
        public Color HeaderTextColor { get; set; } = Color.white;
        public Color SelectedTextColor { get; set; } = Color.white;
        public string OpenPrefix { get; set; } = "▼ ";
        public string ClosedPrefix { get; set; } = "▶ ";
        public string LeafPrefix { get; set; } = "• ";
        public bool SelectOnClick { get; set; } = true;
        public string? Tooltip { get; set; }
    }

    /// <summary>
    /// Options for floating context menus.
    /// </summary>
    public sealed class ContextMenuOptions
    {
        public string Name { get; set; } = "ContextMenu";
        public float MinWidth { get; set; } = 140f;
        public float ItemHeight { get; set; } = 28f;
        public float ItemSpacing { get; set; } = 2f;
        public int FontSize { get; set; } = 14;
        public Color BackgroundColor { get; set; } = new Color(0.10f, 0.10f, 0.10f, 0.98f);
        public Color ItemBackgroundColor { get; set; } = new Color(0.22f, 0.22f, 0.22f, 1f);
        public Color DisabledItemBackgroundColor { get; set; } = new Color(0.16f, 0.16f, 0.16f, 1f);
        public Color TextColor { get; set; } = Color.white;
        public Color DisabledTextColor { get; set; } = new Color(0.55f, 0.55f, 0.55f, 1f);
        public Vector2 Offset { get; set; } = new Vector2(2f, -2f);
        public bool AutoWidthToContent { get; set; } = true;
        public float MaxWidth { get; set; } = 420f;
        public float HorizontalPadding { get; set; } = 12f;
        public bool KeepOnScreen { get; set; } = true;
    }

    /// <summary>
    /// Options for modal dialogs and their overlay.
    /// </summary>
    public sealed class ModalOptions
    {
        public string Name { get; set; } = "Modal";
        public Vector2 Size { get; set; } = new Vector2(420f, 200f);
        public bool AutoHeight { get; set; } = true;
        public float MinHeight { get; set; } = 0f;
        public Color OverlayColor { get; set; } = new Color(0f, 0f, 0f, 0.70f);
        public Color PanelColor { get; set; } = new Color(0.10f, 0.10f, 0.10f, 0.98f);
        public Color TitleColor { get; set; } = Color.white;
        public Color MessageColor { get; set; } = new Color(0.92f, 0.92f, 0.92f, 1f);
        public int TitleFontSize { get; set; } = 18;
        public int MessageFontSize { get; set; } = 14;
        public int Padding { get; set; } = 14;
        public float ButtonHeight { get; set; } = 30f;
        public float ButtonSpacing { get; set; } = 8f;
        public bool CloseOnOverlayClick { get; set; }
    }

    /// <summary>
    /// Shared selected-state colors for widgets that need a pressed / active visual.
    /// </summary>
    public sealed class SelectionColors
    {
        public static SelectionColors Default { get; } = new SelectionColors();
        public Color SelectedBackground { get; set; } = new Color(0.22f, 0.36f, 0.60f, 1f);
        public Color UnselectedBackground { get; set; } = new Color(0.25f, 0.25f, 0.25f, 1f);
        public Color SelectedText { get; set; } = new Color(1f, 0.95f, 0.75f, 1f);
        public Color UnselectedText { get; set; } = Color.white;
    }

    /// <summary>
    /// Main entry point for the library.
    /// Static helpers are used here on purpose: most mod UIs are built once and then updated in place,
    /// so a global toolkit is simpler for callers than a stateful builder object.
    /// </summary>
    public static class UI
    {
        private static Font? _defaultFont;
        private static GameObject? _tooltipObj;
        private static UITextHandle? _tooltipText;
        private static Sprite? _defaultCircleSprite;

        /// <summary>
        /// Lazily resolved built-in font used when the caller does not supply one.
        /// </summary>
        public static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                {
                    _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (_defaultFont == null)
                    {
                        Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
                        if (fonts.Length > 0) _defaultFont = fonts[0];
                    }
                }
                return _defaultFont!;
            }
        }

        // Taps into Unity's built in core sprite memory to fetch a perfect circle
        /// <summary>
        /// Small helper sprite used by controls that need a circular graphic, such as radio buttons.
        /// </summary>
        public static Sprite DefaultCircleSprite
        {
            get
            {
                if (_defaultCircleSprite == null)
                {
                    _defaultCircleSprite = Resources.GetBuiltinResource<Sprite>("Knob.png");
                }
                return _defaultCircleSprite!;
            }
        }

        /// <summary>
        /// Makes sure there is an EventSystem in the scene so pointer and keyboard events work.
        /// Call this before building UI if the game does not already guarantee one exists.
        /// </summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject eventSystem = new("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(eventSystem);
        }

        /// <summary>
        /// Creates an overlay canvas suitable for mod UI.
        /// The default sorting order is intentionally high so the mod canvas stays above most in-game UI.
        /// </summary>
        public static Canvas CreateCanvas(string name = "NativeUGUI_Canvas", int sortingOrder = 9999)
        {
            GameObject canvasObj = new(name);
            UnityEngine.Object.DontDestroyOnLoad(canvasObj);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasObj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Creates a draggable top-level window with a header, scrollable body, and optional close/minimize/resize behavior.
        /// This is the usual starting point for a standalone mod menu.
        /// </summary>
        public static UIWindow CreateWindow(Transform parent, WindowOptions? options = null, Action? onClose = null)
        {
            options ??= new WindowOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            root.anchorMin = options.AnchorMin;
            root.anchorMax = options.AnchorMax;
            root.pivot = options.Pivot;
            root.anchoredPosition = options.AnchoredPosition;
            root.sizeDelta = options.Size;

            Image rootImg = root.gameObject.AddComponent<Image>();
            rootImg.color = options.PanelColor;
            TryApplySprite(rootImg, options.BackgroundSprite);

            AddEventTrigger(root.gameObject, EventTriggerType.PointerDown, _ => root.SetAsLastSibling());

            RectTransform header = CreateUIObj("Header", root.transform);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.offsetMin = new Vector2(0f, -options.HeaderHeight);
            header.offsetMax = new Vector2(0f, 0f);

            Image headerImg = header.gameObject.AddComponent<Image>();
            headerImg.color = options.HeaderColor;
            TryApplySprite(headerImg, options.HeaderSprite);

            AddEventTrigger(header.gameObject, EventTriggerType.PointerDown, _ => root.SetAsLastSibling());

            // Reserve the right side of the title row based on whichever header buttons are enabled.
            // This keeps the title from sliding underneath the minimize / close controls as those sizes change.
            float reservedHeaderRight = 8f;
            if (options.ShowCloseButton)
                reservedHeaderRight += options.HeaderButtonWidth + 4f;
            if (options.ShowMinimizeButton)
                reservedHeaderRight += options.HeaderButtonWidth + options.HeaderButtonSpacing;

            UITextHandle title = CreateText(header, new TextOptions
            {
                Name = "Title",
                Text = options.Title,
                FontSize = options.TitleFontSize,
                Bold = true,
                Color = options.TitleColor,
                Wrap = false,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(8f, 0f),
                OffsetMax = new Vector2(-reservedHeaderRight, 0f)
            });

            // The tiny window controls are easier to keep visually stable if they bypass the generic
            // button layout path and use a fixed-size rect with a text child centered edge-to-edge.
            // That avoids odd label drift when a narrow header button inherits padding meant for normal buttons.
            UIButtonHandle? minimizeButton = null;
            if (options.ShowMinimizeButton)
            {
                minimizeButton = CreateHeaderButton(header, "MinimizeButton", options.MinimizeButtonText, null, options.MinimizeButtonColor, options.HeaderButtonTextColor, options.HeaderButtonWidth, options.HeaderButtonHeight, options.HeaderButtonFontSize);
                RectTransform minRect = minimizeButton.Root.GetComponent<RectTransform>();
                minRect.anchorMin = new Vector2(1f, 0.5f);
                minRect.anchorMax = new Vector2(1f, 0.5f);
                minRect.pivot = new Vector2(1f, 0.5f);
                minRect.sizeDelta = new Vector2(options.HeaderButtonWidth, options.HeaderButtonHeight);
                minRect.anchoredPosition = new Vector2(-(options.HeaderButtonWidth + options.HeaderButtonSpacing + 4f), 0f);
            }

            UIButtonHandle? closeButton = null;
            if (options.ShowCloseButton)
            {
                closeButton = CreateHeaderButton(header, "CloseButton", options.CloseButtonText, onClose, options.CloseButtonColor, options.HeaderButtonTextColor, options.HeaderButtonWidth, options.HeaderButtonHeight, options.HeaderButtonFontSize);
                RectTransform closeRect = closeButton.Root.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(1f, 0.5f);
                closeRect.anchorMax = new Vector2(1f, 0.5f);
                closeRect.pivot = new Vector2(1f, 0.5f);
                closeRect.sizeDelta = new Vector2(options.HeaderButtonWidth, options.HeaderButtonHeight);
                closeRect.anchoredPosition = new Vector2(-4f, 0f);
            }

            UIScrollViewHandle scrollView = CreateScrollView(root, new ScrollViewOptions
            {
                Name = "ScrollView",
                ScrollSensitivity = options.ScrollSensitivity,
                ScrollbarWidth = options.ScrollbarWidth,
                ScrollbarTopReserve = options.ScrollbarTopReserve,
                ScrollbarBottomReserve = options.ResizeHandleSize + options.ResizeHandleBottomReserve,
                AutoHideScrollbar = options.AutoHideScrollbar
            });
            RectTransform body = scrollView.Root.GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 0f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(options.BodyPaddingLeft, options.BodyPaddingBottom);
            body.offsetMax = new Vector2(-options.BodyPaddingRight, -options.BodyOffsetFromHeader);

            RectTransform? resizeHandle = null;
            if (options.Resizable)
            {
                resizeHandle = CreateUIObj("ResizeHandle", root.transform);
                resizeHandle.anchorMin = new Vector2(1f, 0f);
                resizeHandle.anchorMax = new Vector2(1f, 0f);
                resizeHandle.pivot = new Vector2(1f, 0f);
                resizeHandle.sizeDelta = new Vector2(options.ResizeHandleSize, options.ResizeHandleSize);
                resizeHandle.anchoredPosition = Vector2.zero;
                resizeHandle.gameObject.AddComponent<Image>().color = options.ResizeHandleColor;
                AddEventTrigger(resizeHandle.gameObject, EventTriggerType.Drag, data =>
                {
                    PointerEventData ped = data.Cast<PointerEventData>();
                    Canvas canvas = root.GetComponentInParent<Canvas>();
                    float scale = canvas != null ? canvas.scaleFactor : 1f;
                    Vector2 newSize = root.sizeDelta + new Vector2(ped.delta.x, -ped.delta.y) / scale;
                    root.sizeDelta = new Vector2(Mathf.Max(options.MinSize.x, newSize.x), Mathf.Max(options.MinSize.y, newSize.y));
                });
            }

            UIWindow window = new(root, header, title, body, scrollView, minimizeButton, closeButton, resizeHandle, options);

            // If a saved/default anchored position would place the new window mostly off-screen,
            // pull it back into view immediately so the user always has at least a small grab area.
            ClampPanelToVisibleCanvasArea(root, 50f, 50f);

            if (options.DraggableFromHeader) AddDragBehavior(header.gameObject, root);
            if (options.DraggableFromBackground) AddDragBehavior(root.gameObject, root, true);
            if (options.Collapsible)
            {
                AddEventTrigger(header.gameObject, EventTriggerType.PointerClick, data =>
                {
                    PointerEventData ped = data.Cast<PointerEventData>();
                    if (ped.button == PointerEventData.InputButton.Right) window.ToggleCollapsed();
                    else if (ped.button == PointerEventData.InputButton.Left && ped.clickCount >= 2) window.ToggleCollapsed();
                });
                if (minimizeButton != null)
                {
                    minimizeButton.Button.onClick.RemoveAllListeners();
                    minimizeButton.Button.onClick.AddListener((UnityAction)window.ToggleCollapsed);
                }
            }

            return window;
        }

        /// <summary>
        /// Creates a text label under the supplied parent.
        /// </summary>
        public static UITextHandle CreateText(Transform parent, TextOptions? options = null)
        {
            options ??= new TextOptions();
            RectTransform rect = CreateUIObj(options.Name, parent);
            SetupLayoutForParent(rect, options.MinHeight, options.MinWidth, options.PreferredWidth, options.FlexibleWidth);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = options.Font ?? DefaultFont;
            text.fontSize = options.FontSize;
            text.color = WithOpacity(options.Color, options.Opacity);
            text.alignment = options.Alignment;
            text.supportRichText = options.RichText;
            text.horizontalOverflow = options.Wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = options.Wrap ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
            text.raycastTarget = options.RaycastTarget;
            text.text = ApplyTextMarkup(options.Text, options.Bold, options.Italic, options.RichText);

            // Wrapped text in a vertical layout almost always needs to advertise its preferred height,
            // otherwise the glyphs will wrap visually but neighboring controls will still behave as if
            // the label only consumed a single line. Stretch-to-parent text is the exception because the
            // parent is intentionally controlling that rect directly.
            bool needsAutoHeight = options.AutoHeight || options.Text.Contains('\n') || (options.Wrap && !options.StretchToParent);
            if (needsAutoHeight)
            {
                LayoutElement le = EnsureLayoutElement(rect.gameObject);
                le.preferredHeight = -1f;
                le.flexibleHeight = 0f;
                ContentSizeFitter fitter = rect.gameObject.GetComponent<ContentSizeFitter>() ?? rect.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                text.alignment = options.WrapAlignment;
            }

            if (options.StretchToParent)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = options.OffsetMin;
                rect.offsetMax = options.OffsetMax;
            }

            Image? underline = null;
            if (options.Underline)
            {
                RectTransform underlineRect = CreateUIObj("Underline", rect.transform);
                underlineRect.anchorMin = new Vector2(0f, 0f);
                underlineRect.anchorMax = new Vector2(1f, 0f);
                underlineRect.offsetMin = new Vector2(0f, 1f);
                underlineRect.offsetMax = new Vector2(0f, 3f);
                underline = underlineRect.gameObject.AddComponent<Image>();
                underline.color = WithOpacity(options.Color, options.Opacity);
                underline.raycastTarget = false;
            }

            if (options.RemoveLayoutElement)
            {
                LayoutElement existing = rect.gameObject.GetComponent<LayoutElement>();
                if (existing != null) UnityEngine.Object.Destroy(existing);
            }

            return new UITextHandle(rect.gameObject, text, underline);
        }

        /// <summary>
        /// Creates a button with library-managed styling and sizing defaults.
        /// </summary>
        public static UIButtonHandle CreateButton(Transform parent, string text, Action? onClick = null, ButtonOptions? options = null)
        {
            options ??= new ButtonOptions();
            RectTransform rect = CreateUIObj(options.Name, parent);
            SetupLayoutForParent(rect, options.Height, options.MinWidth, options.PreferredWidth, options.FlexibleWidth);

            if (options.AutoWidthToText)
            {
                float preferredTextWidth = GetPreferredTextWidth(text, options.FontSize, options.Bold, options.Italic);
                float paddedWidth = Mathf.Ceil(preferredTextWidth + (options.HorizontalPadding * 2f));
                LayoutElement le = EnsureLayoutElement(rect.gameObject);
                float resolvedWidth = Mathf.Max(options.MinWidth, paddedWidth);
                le.minWidth = resolvedWidth;
                le.preferredWidth = resolvedWidth;
                le.flexibleWidth = 0f;
            }

            Image bg = rect.gameObject.AddComponent<Image>();
            bg.color = options.BackgroundColor;
            TryApplySprite(bg, options.BackgroundSprite);

            Button button = rect.gameObject.AddComponent<Button>();
            if (onClick != null) button.onClick.AddListener((UnityAction)onClick.Invoke);

            UITextHandle label = CreateText(rect, new TextOptions
            {
                Name = "Label",
                Text = text,
                FontSize = options.FontSize,
                Color = options.TextColor,
                Bold = options.Bold,
                Italic = options.Italic,
                Wrap = false,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                Alignment = TextAnchor.MiddleCenter,
                OffsetMin = new Vector2(options.HorizontalPadding, 0f),
                OffsetMax = new Vector2(-options.HorizontalPadding, 0f)
            });

            AttachTooltip(rect.gameObject, options.Tooltip);
            return new UIButtonHandle(rect.gameObject, button, bg, label);
        }

        /// <summary>
        /// Creates a checkbox-style toggle with label.
        /// </summary>
        public static UIToggleHandle CreateToggle(Transform parent, string label, bool defaultValue, Action<bool>? onChanged = null, ToggleOptions? options = null)
        {
            options ??= new ToggleOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            SetupLayoutForParent(root, options.Height, 40f, 120f, 1f);

            // Intentionally NO Image component so the empty row space ignores clicks

            RectTransform box = CreateUIObj("Box", root.transform);
            box.anchorMin = new Vector2(0f, 0.5f);
            box.anchorMax = new Vector2(0f, 0.5f);
            box.pivot = new Vector2(0f, 0.5f);
            box.sizeDelta = new Vector2(options.BoxSize, options.BoxSize);
            box.anchoredPosition = new Vector2(options.LeftPadding, 0f);
            Image boxImage = box.gameObject.AddComponent<Image>();
            boxImage.color = defaultValue ? options.CheckedBackground : options.UncheckedBackground;
            TryApplySprite(boxImage, options.BoxSprite);

            RectTransform check = CreateUIObj("Check", box.transform);
            check.anchorMin = new Vector2(0.15f, 0.15f);
            check.anchorMax = new Vector2(0.85f, 0.85f);
            check.offsetMin = Vector2.zero;
            check.offsetMax = Vector2.zero;
            Image checkImage = check.gameObject.AddComponent<Image>();
            checkImage.color = options.CheckColor;
            checkImage.enabled = defaultValue;
            TryApplySprite(checkImage, options.CheckSprite);

            UITextHandle text = CreateText(root, new TextOptions
            {
                Name = "Label",
                Text = label,
                FontSize = options.FontSize,
                Color = defaultValue ? options.CheckedTextColor : options.TextColor,
                Wrap = false,
                Alignment = TextAnchor.MiddleLeft,
                StretchToParent = false,
                RemoveLayoutElement = true,
                RaycastTarget = true
            });

            RectTransform labelRect = text.Root.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            float leftPadding = options.BoxSize + options.LeftPadding + options.TextGap;
            labelRect.offsetMin = new Vector2(leftPadding, 0f);
            labelRect.offsetMax = new Vector2(leftPadding, 0f);

            ContentSizeFitter csf = labelRect.gameObject.GetComponent<ContentSizeFitter>() ?? labelRect.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            Toggle toggle = root.gameObject.AddComponent<Toggle>();
            toggle.isOn = defaultValue;
            toggle.targetGraphic = boxImage;
            toggle.graphic = checkImage;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.onValueChanged.AddListener((UnityAction<bool>)(value =>
            {
                checkImage.enabled = value;
                boxImage.color = value ? options.CheckedBackground : options.UncheckedBackground;
                text.Text.color = value ? options.CheckedTextColor : options.TextColor;
                onChanged?.Invoke(value);
            }));

            AttachTooltip(root.gameObject, options.Tooltip);
            return new UIToggleHandle(root.gameObject, toggle, boxImage, checkImage, text);
        }

        /// <summary>
        /// Creates a radio-style button. Selection coordination is left to the caller on purpose.
        /// That keeps the control flexible for custom groups and mixed selection rules.
        /// </summary>
        public static UIRadioHandle CreateRadioButton(Transform parent, string label, bool selected, Action? onClick = null, RadioOptions? options = null)
        {
            options ??= new RadioOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            SetupLayoutForParent(root, options.Height, 40f, 120f, 1f);

            // Intentionally NO Image component so the empty row space ignores clicks

            Button button = root.gameObject.AddComponent<Button>();
            if (onClick != null) button.onClick.AddListener((UnityAction)onClick.Invoke);

            RectTransform ring = CreateUIObj("Ring", root.transform);
            ring.anchorMin = new Vector2(0f, 0.5f);
            ring.anchorMax = new Vector2(0f, 0.5f);
            ring.pivot = new Vector2(0f, 0.5f);
            ring.sizeDelta = new Vector2(options.RingSize, options.RingSize);
            ring.anchoredPosition = new Vector2(options.LeftPadding, 0f);
            Image ringImage = ring.gameObject.AddComponent<Image>();
            ringImage.color = selected ? options.SelectedRingColor : options.UnselectedRingColor;

            // FIX: Applies unity's built-in circular sprite to the radio container
            TryApplySprite(ringImage, options.RingSprite ?? DefaultCircleSprite, Image.Type.Simple);

            RectTransform dot = CreateUIObj("Dot", ring.transform);
            // 0.25 to 0.75 gives the inner dot exactly 50% scale of the outer ring
            dot.anchorMin = new Vector2(0.25f, 0.25f);
            dot.anchorMax = new Vector2(0.75f, 0.75f);
            dot.offsetMin = Vector2.zero;
            dot.offsetMax = Vector2.zero;
            Image dotImage = dot.gameObject.AddComponent<Image>();
            dotImage.color = options.DotColor;
            dotImage.enabled = selected;

            // FIX: Applies unity's built in circular sprite to the active dot
            TryApplySprite(dotImage, options.DotSprite ?? DefaultCircleSprite, Image.Type.Simple);

            UITextHandle text = CreateText(root, new TextOptions
            {
                Name = "Label",
                Text = label,
                FontSize = options.FontSize,
                Color = selected ? options.SelectedTextColor : options.TextColor,
                Bold = selected,
                Wrap = false,
                Alignment = TextAnchor.MiddleLeft,
                StretchToParent = false,
                RemoveLayoutElement = true,
                RaycastTarget = true
            });

            RectTransform labelRect = text.Root.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            float leftPadding = options.RingSize + options.LeftPadding + options.TextGap;
            labelRect.offsetMin = new Vector2(leftPadding, 0f);
            labelRect.offsetMax = new Vector2(leftPadding, 0f);

            ContentSizeFitter csf = labelRect.gameObject.GetComponent<ContentSizeFitter>() ?? labelRect.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            AttachTooltip(root.gameObject, options.Tooltip);
            return new UIRadioHandle(root.gameObject, button, ringImage, dotImage, text, options);
        }

        /// <summary>
        /// Updates only the visual selected state for a radio handle.
        /// Useful when the actual selection rule lives elsewhere.
        /// </summary>
        public static void SetRadioSelectedVisual(UIRadioHandle? radio, bool selected)
        {
            if (radio == null) return;
            radio.Ring.color = selected ? radio.Options.SelectedRingColor : radio.Options.UnselectedRingColor;
            radio.Dot.enabled = selected;
            radio.Label.Text.color = selected ? radio.Options.SelectedTextColor : radio.Options.TextColor;
            radio.Label.Text.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }

        /// <summary>
        /// Applies a selected / unselected visual to a button without changing its click behavior.
        /// This is handy for button-driven tab rows or other pseudo-toggle states.
        /// </summary>
        public static void SetButtonSelectedVisual(UIButtonHandle? button, bool selected, SelectionColors? colors = null)
        {
            if (button == null) return;
            colors ??= SelectionColors.Default;
            button.Background.color = selected ? colors.SelectedBackground : colors.UnselectedBackground;
            button.Label.Text.color = selected ? colors.SelectedText : colors.UnselectedText;
            button.Label.Text.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }

        /// <summary>
        /// Creates a standard one-dimensional slider.
        /// </summary>
        public static UISliderHandle CreateSlider(Transform parent, float min, float max, float value, Action<float>? onChanged = null, SliderOptions? options = null)
        {
            options ??= new SliderOptions();

            RectTransform host = CreateUIObj(options.Name + "_Host", parent);
            SetupLayoutForParent(host, options.Height, 100f, 100f, 1f);

            RectTransform root = CreateUIObj("SliderRoot", host.transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            float halfTrack = options.TrackThickness * 0.5f;
            float halfHandle = options.HandleWidth * 0.5f;

            // --- TRACK ---
            RectTransform track = CreateUIObj("Track", root.transform);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(0f, -halfTrack);
            track.offsetMax = new Vector2(0f, halfTrack);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = options.TrackColor;
            TryApplySprite(trackImage, options.TrackSprite);

            // --- FILL AREA ---
            RectTransform fillArea = CreateUIObj("FillArea", root.transform);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(0f, -halfTrack);
            fillArea.offsetMax = new Vector2(-halfHandle, halfTrack);

            // --- FILL ---
            RectTransform fill = CreateUIObj("Fill", fillArea.transform);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(1f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            fill.pivot = new Vector2(0f, 0.5f);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = options.FillColor;
            TryApplySprite(fillImage, options.FillSprite);

            // --- HANDLE AREA ---
            RectTransform handleArea = CreateUIObj("HandleArea", root.transform);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(0f, 0f);
            handleArea.offsetMax = new Vector2(-halfHandle, 0f);

            // --- HANDLE ---
            RectTransform handle = CreateUIObj("Handle", handleArea.transform);
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.sizeDelta = new Vector2(options.HandleWidth, options.HandleHeight);
            handle.anchoredPosition = Vector2.zero;
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = options.HandleColor;
            TryApplySprite(handleImage, options.HandleSprite);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.wholeNumbers = options.WholeNumbers;
            slider.value = value;
            slider.onValueChanged.AddListener((UnityAction<float>)(v => onChanged?.Invoke(v)));

            UITextHandle? valueLabel = null;
            if (options.ShowValueLabel)
            {
                valueLabel = CreateText(host, new TextOptions
                {
                    Name = "ValueLabel",
                    Text = FormatValue(value, options.ValueFormat),
                    FontSize = options.ValueFontSize,
                    Color = options.ValueTextColor,
                    StretchToParent = true,
                    RemoveLayoutElement = true,
                    RaycastTarget = false,
                    Alignment = TextAnchor.MiddleRight,
                    OffsetMin = new Vector2(0f, 0f),
                    OffsetMax = new Vector2(-4f, 0f)
                });
                slider.onValueChanged.AddListener((UnityAction<float>)(v => valueLabel.SetText(FormatValue(v, options.ValueFormat))));
            }

            AttachTooltip(host.gameObject, options.Tooltip);
            return new UISliderHandle(host.gameObject, slider, trackImage, fillImage, handleImage, valueLabel);
        }

        /// <summary>
        /// Creates a slider with a fixed label row, suitable for RGB channels, settings values, and similar editor-style controls.
        /// </summary>
        public static UISliderHandle CreateLabeledSlider(Transform parent, string label, Color fillColor, float min, float max, float value, Action<float>? onChanged = null, LabeledSliderOptions? options = null)
        {
            options ??= new LabeledSliderOptions();
            RectTransform row = CreateUIObj(options.Name, parent);
            SetupVerticalChild(row, options.Height);

            HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childControlHeight = true;
            h.childControlWidth = true;
            h.childForceExpandHeight = true;
            h.childForceExpandWidth = false;
            h.spacing = options.Spacing;
            h.childAlignment = TextAnchor.MiddleLeft;

            CreateText(row, new TextOptions
            {
                Name = "Label",
                Text = label,
                FontSize = options.LabelFontSize,
                Color = options.LabelColor,
                Bold = options.LabelBold,
                Wrap = false,
                MinWidth = options.LabelWidth,
                PreferredWidth = options.LabelWidth,
                FlexibleWidth = 0f
            });

            SliderOptions sliderOptions = options.SliderOptions ?? new SliderOptions();
            sliderOptions.FillColor = fillColor;
            sliderOptions.ShowValueLabel = options.ShowValueLabel;
            sliderOptions.ValueFormat ??= options.ValueFormat;
            sliderOptions.Height = options.Height;

            UISliderHandle handle = CreateSlider(row.transform, min, max, value, onChanged, sliderOptions);
            AttachTooltip(row.gameObject, options.Tooltip);
            return handle;
        }

        /// <summary>
        /// Creates a text input field.
        /// </summary>
        public static UIInputHandle CreateInputField(Transform parent, string defaultValue, string placeholder, Action<string>? onChanged = null, InputOptions? options = null)
        {
            options ??= new InputOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            SetupVerticalChild(root, options.Height);

            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = options.BackgroundColor;
            TryApplySprite(bg, options.BackgroundSprite);

            RectTransform area = CreateUIObj("TextArea", root.transform);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(options.HorizontalPadding, options.VerticalPadding);
            area.offsetMax = new Vector2(-options.HorizontalPadding, -options.VerticalPadding);
            area.gameObject.AddComponent<RectMask2D>();

            UITextHandle placeholderText = CreateText(area, new TextOptions
            {
                Name = "Placeholder",
                Text = placeholder,
                FontSize = options.FontSize,
                Color = options.PlaceholderColor,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(2f, 0f),
                OffsetMax = new Vector2(-2f, 0f)
            });

            UITextHandle valueText = CreateText(area, new TextOptions
            {
                Name = "ValueText",
                Text = defaultValue,
                FontSize = options.FontSize,
                Color = options.TextColor,
                RichText = false,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(2f, 0f),
                OffsetMax = new Vector2(-2f, 0f)
            });

            InputField input = root.gameObject.AddComponent<InputField>();
            input.textComponent = valueText.Text;
            input.placeholder = placeholderText.Text;
            input.text = defaultValue;
            input.lineType = options.Multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            input.caretWidth = options.CaretWidth;
            input.characterLimit = options.CharacterLimit;
            input.onValueChanged.AddListener((UnityAction<string>)(v => onChanged?.Invoke(v)));

            AttachTooltip(root.gameObject, options.Tooltip);
            return new UIInputHandle(root.gameObject, input, bg, valueText, placeholderText);
        }

        /// <summary>
        /// Creates a progress bar with an overlay label.
        /// </summary>
        public static UIProgressBarHandle CreateProgressBar(Transform parent, ProgressBarOptions? options = null)
        {
            options ??= new ProgressBarOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            SetupLayoutForParent(root, options.Height, 60f, 120f, 1f);

            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = options.BackgroundColor;
            TryApplySprite(bg, options.BackgroundSprite);

            RectTransform fill = CreateUIObj("Fill", root.transform);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(Mathf.Clamp01(options.Value), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = options.FillColor;
            TryApplySprite(fillImage, options.FillSprite);

            UITextHandle overlay = CreateText(root, new TextOptions
            {
                Name = "Overlay",
                Text = options.OverlayText ?? $"{Mathf.RoundToInt(options.Value * 100f)}%",
                FontSize = options.OverlayFontSize,
                Color = options.OverlayTextColor,
                Wrap = false,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                Alignment = TextAnchor.MiddleCenter
            });

            AttachTooltip(root.gameObject, options.Tooltip);
            return new UIProgressBarHandle(root.gameObject, bg, fillImage, overlay);
        }

        /// <summary>
        /// Updates the fill amount and optional overlay text on an existing progress bar.
        /// </summary>
        public static void SetProgressBarValue(UIProgressBarHandle bar, float value, string? overlayText = null)
        {
            float v = Mathf.Clamp01(value);
            bar.Fill.rectTransform.anchorMax = new Vector2(v, 1f);
            bar.Overlay.SetText(overlayText ?? $"{Mathf.RoundToInt(v * 100f)}%");
        }

        /// <summary>
        /// Creates a collapsible section with a header row and a child content container.
        /// Foldouts are used heavily throughout the demo to keep the window readable.
        /// </summary>
        public static UIFoldoutHandle CreateFoldout(Transform parent, string title, bool defaultOpen = false, FoldoutOptions? options = null)
        {
            options ??= new FoldoutOptions();
            RectTransform wrapper = CreateUIObj(options.Name, parent);
            VerticalLayoutGroup wrapperLayout = wrapper.gameObject.AddComponent<VerticalLayoutGroup>();
            wrapperLayout.childControlHeight = true;
            wrapperLayout.childControlWidth = true;
            wrapperLayout.childForceExpandHeight = false;
            wrapperLayout.childForceExpandWidth = true;
            wrapperLayout.spacing = 0f;
            wrapperLayout.childAlignment = TextAnchor.UpperLeft;
            wrapper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform header = CreateUIObj("FoldoutHeader", wrapper.transform);
            SetupVerticalChild(header, options.HeaderHeight);
            header.gameObject.AddComponent<Image>().color = options.HeaderColor;
            Button button = header.gameObject.AddComponent<Button>();

            UITextHandle headerLabel = CreateText(header, new TextOptions
            {
                Name = "HeaderLabel",
                Text = (defaultOpen ? options.OpenPrefix : options.ClosedPrefix) + title,
                FontSize = options.HeaderFontSize,
                Color = options.HeaderTextColor,
                Bold = true,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(8f, 0f),
                OffsetMax = Vector2.zero
            });

            RectTransform content = CreateUIObj("FoldoutContent", wrapper.transform);
            VerticalLayoutGroup contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.childForceExpandWidth = true;
            contentLayout.spacing = options.ContentSpacing;
            contentLayout.padding = new RectOffset(options.LeftIndent, 0, options.TopPadding, options.BottomPadding);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            content.gameObject.SetActive(defaultOpen);

            UIFoldoutHandle foldout = new(wrapper.gameObject, button, headerLabel, content.gameObject, title, options, defaultOpen);
            button.onClick.AddListener((UnityAction)foldout.Toggle);
            return foldout;
        }

        /// <summary>
        /// Creates a vertical scroll view with a dedicated content transform.
        /// </summary>
        public static UIScrollViewHandle CreateScrollView(Transform parent, ScrollViewOptions? options = null)
        {
            options ??= new ScrollViewOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            ScrollRect scrollRect = root.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = options.ScrollSensitivity;
            scrollRect.inertia = options.Inertia;

            RectTransform viewport = CreateUIObj("Viewport", root.transform);
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(options.ViewportPaddingLeft, options.ViewportPaddingBottom);
            viewport.offsetMax = new Vector2(-(options.ScrollbarWidth + options.ViewportPaddingRight), -options.ViewportPaddingTop);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateUIObj("Content", viewport.transform);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            v.childForceExpandWidth = true;
            v.spacing = options.ContentSpacing;
            v.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            RectTransform scrollbarRect = CreateUIObj("Scrollbar", root.transform);
            scrollbarRect.anchorMin = new Vector2(1f, 0f);
            scrollbarRect.anchorMax = new Vector2(1f, 1f);
            scrollbarRect.offsetMin = new Vector2(-options.ScrollbarWidth, options.ScrollbarBottomReserve);
            scrollbarRect.offsetMax = new Vector2(0f, -options.ScrollbarTopReserve);
            scrollbarRect.gameObject.AddComponent<Image>().color = options.ScrollbarBackgroundColor;

            Scrollbar scrollbar = scrollbarRect.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            RectTransform slidingArea = CreateUIObj("SlidingArea", scrollbarRect.transform);
            slidingArea.anchorMin = Vector2.zero;
            slidingArea.anchorMax = Vector2.one;
            slidingArea.offsetMin = new Vector2(1f, 1f);
            slidingArea.offsetMax = new Vector2(-1f, -1f);

            RectTransform handle = CreateUIObj("Handle", slidingArea.transform);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(1f, 1f);
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = options.ScrollbarHandleColor;

            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;

            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = options.AutoHideScrollbar ? ScrollRect.ScrollbarVisibility.AutoHide : ScrollRect.ScrollbarVisibility.Permanent;
            scrollRect.verticalScrollbarSpacing = options.ScrollbarSpacing;

            return new UIScrollViewHandle(root.gameObject, scrollRect, viewport, content, scrollbar, scrollbarRect.gameObject);
        }

        /// <summary>
        /// Creates a simple table-like cell for layout-driven rows.
        /// This is meant for lightweight dashboards, not a full-featured virtualized grid.
        /// </summary>
        public static GameObject CreateTableCell(Transform parent, string text, TableCellOptions? options = null)
        {
            options ??= new TableCellOptions();
            RectTransform rect = CreateUIObj(options.Name, parent);
            SetupHorizontalChild(rect, options.Height, options.MinWidth, options.PreferredWidth, options.FlexibleWidth);

            // Keep a minimum row height for compact dashboards, but allow the cell to report a taller
            // preferred height when wrapped content needs more room.
            LayoutElement cellLayout = EnsureLayoutElement(rect.gameObject);
            cellLayout.minHeight = options.Height;
            if (options.AutoHeight)
                cellLayout.preferredHeight = -1f;

            Image bg = rect.gameObject.AddComponent<Image>();
            bg.color = options.BackgroundColor;
            TryApplySprite(bg, options.BackgroundSprite);

            VerticalLayoutGroup layout = rect.gameObject.GetComponent<VerticalLayoutGroup>() ?? rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = options.Alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset((int)options.HorizontalPadding, (int)options.HorizontalPadding, (int)options.VerticalPadding, (int)options.VerticalPadding);
            layout.spacing = 0;

            ContentSizeFitter fitter = rect.gameObject.GetComponent<ContentSizeFitter>() ?? rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = options.AutoHeight ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;

            CreateText(rect, new TextOptions
            {
                Name = "Text",
                Text = text,
                FontSize = options.FontSize,
                Bold = options.Bold,
                Color = options.TextColor,
                Wrap = options.Wrap,
                AutoHeight = options.AutoHeight,
                RemoveLayoutElement = false,
                RaycastTarget = false,
                Alignment = options.Alignment,
                WrapAlignment = options.Alignment,
                MinHeight = 0f,
                MinWidth = 0f,
                PreferredWidth = 0f,
                FlexibleWidth = 1f
            });
            return rect.gameObject;
        }

        /// <summary>
        /// Shows the shared tooltip near the current pointer position.
        /// </summary>
        public static void ShowTooltip(string text, PointerEventData ped)
        {
            if (_tooltipObj == null || _tooltipText == null) CreateTooltipUI();

            _tooltipText!.SetText(text);
            _tooltipObj!.SetActive(true);
            _tooltipObj.transform.SetAsLastSibling();

            RectTransform rt = _tooltipObj.GetComponent<RectTransform>();
            rt.position = ped.position + new Vector2(15f, -15f);

            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        /// <summary>
        /// Hides the shared tooltip if one is active.
        /// </summary>
        public static void HideTooltip()
        {
            _tooltipObj?.SetActive(false);
        }

        private static void CreateTooltipUI()
        {
            Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            if (canvas == null) return;

            _tooltipObj = new GameObject("NativeUGUI_Tooltip");
            RectTransform rt = _tooltipObj.AddComponent<RectTransform>();

            Vector3 pos = rt.localPosition;
            Quaternion rot = rt.localRotation;
            Vector3 scale = rt.localScale;
            Vector2 aMin = rt.anchorMin;
            Vector2 aMax = rt.anchorMax;
            Vector2 sDelta = rt.sizeDelta;
            Vector2 aPos = rt.anchoredPosition;

            rt.parent = canvas.transform;
            rt.localPosition = pos;
            rt.localRotation = rot;
            rt.localScale = scale;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.sizeDelta = sDelta;
            rt.anchoredPosition = aPos;
            rt.pivot = new Vector2(0, 1);

            Image bg = _tooltipObj.AddComponent<Image>();
            bg.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
            bg.raycastTarget = false;

            HorizontalLayoutGroup layout = _tooltipObj.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 16, 6, 6);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            ContentSizeFitter fitter = _tooltipObj.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _tooltipText = CreateText(rt, new TextOptions
            {
                Name = "Text",
                Text = "",
                FontSize = 14,
                Color = Color.white,
                RaycastTarget = false,
                Wrap = false,
                RemoveLayoutElement = true
            });

            _tooltipObj.SetActive(false);
        }

        /// <summary>
        /// Attaches tooltip handlers to a target object.
        /// </summary>
        public static void AttachTooltip(GameObject target, string? tooltipText)
        {
            if (string.IsNullOrEmpty(tooltipText)) return;

            AddEventTrigger(target, EventTriggerType.PointerEnter, data => {
                PointerEventData ped = data.Cast<PointerEventData>();
                ShowTooltip(tooltipText!, ped);
            });
            AddEventTrigger(target, EventTriggerType.PointerExit, _ => HideTooltip());
        }

        /// <summary>
        /// Adds simple drag behavior to a target so it can reposition a panel.
        /// This is primarily used by windows and floating panels.
        /// </summary>
        public static void AddDragBehavior(GameObject targetObject, RectTransform panel, bool ignoreInteractiveChildren = false)
        {
            AddEventTrigger(targetObject, EventTriggerType.Drag, data =>
            {
                PointerEventData ped = data.Cast<PointerEventData>();
                if (ignoreInteractiveChildren && ped.pointerEnter != null && ped.pointerEnter != targetObject)
                {
                    if (ped.pointerEnter.GetComponent<Button>() != null || ped.pointerEnter.GetComponent<Toggle>() != null || ped.pointerEnter.GetComponent<Slider>() != null || ped.pointerEnter.GetComponent<InputField>() != null || ped.pointerEnter.GetComponent<Scrollbar>() != null) return;
                }
                Canvas canvas = panel.GetComponentInParent<Canvas>();
                float scale = canvas != null ? canvas.scaleFactor : 1f;
                panel.anchoredPosition += ped.delta / scale;

                // Keep enough of the panel inside the canvas that it can always be grabbed again.
                // This prevents draggable windows from being lost completely off-screen.
                ClampPanelToVisibleCanvasArea(panel, 50f, 50f);
            });
        }

        /// <summary>
        /// Clamps a floating panel so at least a small amount remains visible inside its parent canvas.
        /// This is mainly used as a safety net for draggable windows so they cannot be dragged fully off-screen.
        /// </summary>
        private static void ClampPanelToVisibleCanvasArea(RectTransform panel, float minVisibleWidth, float minVisibleHeight)
        {
            Canvas? canvas = panel.GetComponentInParent<Canvas>();
            RectTransform? canvasRect = canvas?.transform as RectTransform;
            if (canvasRect == null)
                return;

            Vector2 panelSize = panel.rect.size;
            float visibleWidth = Mathf.Clamp(minVisibleWidth, 0f, panelSize.x);
            float visibleHeight = Mathf.Clamp(minVisibleHeight, 0f, panelSize.y);

            float minX = -canvasRect.rect.width * panel.pivot.x + visibleWidth - panelSize.x;
            float maxX = canvasRect.rect.width * (1f - panel.pivot.x) - visibleWidth;
            float minY = -canvasRect.rect.height * panel.pivot.y + visibleHeight - panelSize.y;
            float maxY = canvasRect.rect.height * (1f - panel.pivot.y) - visibleHeight;

            Vector2 anchored = panel.anchoredPosition;
            anchored.x = Mathf.Clamp(anchored.x, minX, maxX);
            anchored.y = Mathf.Clamp(anchored.y, minY, maxY);
            panel.anchoredPosition = anchored;
        }

        private static void AddEventTrigger(GameObject target, EventTriggerType eventType, Action<BaseEventData> callback)
        {
            EventTrigger trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();

            trigger.triggers ??= new Il2CppSystem.Collections.Generic.List<EventTrigger.Entry>();

            EventTrigger.Entry entry = new() { eventID = eventType, callback = new EventTrigger.TriggerEvent() };
            entry.callback.AddListener((UnityAction<BaseEventData>)callback.Invoke);
            trigger.triggers.Add(entry);
        }

        // Method Overloading used here so older runtime environments don't throw optional-parameter errors
        private static void TryApplySprite(Image image, Sprite? sprite)
        {
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
        }

        private static void TryApplySprite(Image image, Sprite? sprite, Image.Type type)
        {
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = type;
            }
        }

        private static string ApplyTextMarkup(string value, bool bold, bool italic, bool richText)
        {
            if (!richText) return value;
            string result = value;
            if (bold) result = $"<b>{result}</b>";
            if (italic) result = $"<i>{result}</i>";
            return result;
        }

        private static string FormatValue(float value, string? format) => string.IsNullOrWhiteSpace(format) ? value.ToString("0.00") : value.ToString(format);
        private static Color WithOpacity(Color color, float opacity) { color.a *= Mathf.Clamp01(opacity); return color; }

        // Centralized parenting helper used throughout the library.
        // This keeps hierarchy setup consistent and avoids the stripped Transform.SetParent overload
        // that can throw in some Il2Cpp mod environments.
        private static void SafeSetParent(Transform child, Transform parent)
        {
            if (child == null || parent == null)
                return;

            child.parent = parent;
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;

            if (child is RectTransform rect)
            {
                rect.anchoredPosition3D = Vector3.zero;
            }
        }

        /// <summary>
        /// Safe parenting helper exposed for callers building their own helper objects.
        /// This intentionally avoids Transform.SetParent(parent, false), which can fail in some stripped Il2Cpp builds.
        /// </summary>
        public static void SetParentSafe(Transform child, Transform parent) => SafeSetParent(child, parent);

        private static float GetPreferredTextWidth(string text, int fontSize, bool bold, bool italic)
        {
            TextGenerationSettings settings = new()
            {
                textAnchor = TextAnchor.MiddleCenter,
                color = Color.white,
                generationExtents = new Vector2(4096f, Mathf.Max(1f, fontSize * 2f)),
                pivot = Vector2.zero,
                richText = true,
                lineSpacing = 1f,
                font = DefaultFont,
                fontSize = fontSize,
                fontStyle = ResolveFontStyle(bold, italic),
                scaleFactor = 1f,
                resizeTextForBestFit = false,
                updateBounds = true,
                horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow
            };

            TextGenerator generator = new();
            return generator.GetPreferredWidth(ApplyTextMarkup(text, bold, italic, true), settings);
        }

        private static float ResolveDropdownPopupWidth(UIDropdownHandle handle)
        {
            float width = handle.Options.MinWidth;

            if (handle.Options.PopupMinWidthMatchesControl)
                width = Mathf.Max(width, handle.Root.GetComponent<RectTransform>().rect.width);

            if (handle.Options.PopupAutoWidthToContent)
            {
                float maxItemWidth = 0f;
                for (int i = 0; i < handle.Items.Count; i++)
                    maxItemWidth = Mathf.Max(maxItemWidth, GetPreferredTextWidth(handle.Items[i], handle.Options.FontSize, false, false));

                // Give dropdown rows a little extra breathing room beyond the raw text width.
                // In practice the immediate text measurement can come in slightly tight once the
                // button padding, popup frame, and font rendering are all combined in-game.
                float frameAndSafetyPadding = 24f;
                float paddedWidth = Mathf.Ceil(maxItemWidth + (handle.Options.PopupHorizontalPadding * 2f) + frameAndSafetyPadding);
                width = Mathf.Max(width, paddedWidth);
            }

            return Mathf.Min(width, Mathf.Max(handle.Options.MinWidth, handle.Options.PopupMaxWidth));
        }

        private static float ResolveContextMenuWidth(ContextMenuOptions options, IList<UIContextMenuItem> items)
        {
            float width = options.MinWidth;
            if (options.AutoWidthToContent)
            {
                float maxItemWidth = 0f;
                for (int i = 0; i < items.Count; i++)
                    maxItemWidth = Mathf.Max(maxItemWidth, GetPreferredTextWidth(items[i].Label, options.FontSize, false, false));

                // Match the dropdown sizing approach so generic popup menus and combo lists feel consistent.
                float frameAndSafetyPadding = 24f;
                float paddedWidth = Mathf.Ceil(maxItemWidth + (options.HorizontalPadding * 2f) + frameAndSafetyPadding);
                width = Mathf.Max(width, paddedWidth);
            }

            return Mathf.Min(width, Mathf.Max(options.MinWidth, options.MaxWidth));
        }

        private static FontStyle ResolveFontStyle(bool bold, bool italic)
        {
            if (bold && italic)
                return FontStyle.BoldAndItalic;
            if (bold)
                return FontStyle.Bold;
            if (italic)
                return FontStyle.Italic;
            return FontStyle.Normal;
        }

        private static RectTransform CreateUIObj(string name, Transform parent)
        {
            GameObject obj = new(name);
            RectTransform rect = obj.AddComponent<RectTransform>();

            Vector3 localPos = rect.localPosition;
            Quaternion localRot = rect.localRotation;
            Vector3 localScale = rect.localScale;
            Vector2 anchorMin = rect.anchorMin;
            Vector2 anchorMax = rect.anchorMax;
            Vector2 sizeDelta = rect.sizeDelta;
            Vector2 anchoredPos = rect.anchoredPosition;
            Vector2 pivot = rect.pivot;

            SafeSetParent(rect, parent);

            rect.localPosition = localPos;
            rect.localRotation = localRot;
            rect.localScale = localScale;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition = anchoredPos;
            rect.pivot = pivot;

            return rect;
        }

        private static void SetupLayoutForParent(RectTransform rect, float minHeight, float minWidth, float preferredWidth, float flexibleWidth)
        {
            if (rect.parent?.GetComponent<HorizontalLayoutGroup>() != null) SetupHorizontalChild(rect, minHeight, minWidth, preferredWidth, flexibleWidth);
            else SetupVerticalChild(rect, minHeight);
        }

        private static void SetupVerticalChild(RectTransform rect, float minHeight)
        {
            LayoutElement le = EnsureLayoutElement(rect.gameObject);
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 1f;
            le.minWidth = 0f;
        }

        private static void SetupHorizontalChild(RectTransform rect, float minHeight, float minWidth, float preferredWidth, float flexibleWidth)
        {
            LayoutElement le = EnsureLayoutElement(rect.gameObject);
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;
            le.flexibleHeight = 0f;
            le.minWidth = minWidth;
            le.preferredWidth = preferredWidth;
            le.flexibleWidth = flexibleWidth;
        }

        /// <summary>
        /// Creates a tab bar and its shared page container.
        /// Pages are added afterward with <see cref="CreateTabPage"/>.
        /// </summary>
        public static UITabBarHandle CreateTabBar(Transform parent, TabBarOptions? options = null)
        {
            options ??= new TabBarOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            SetupVerticalChild(root, options.HeaderHeight + options.ContentMinHeight);
            EnsureLayoutElement(root.gameObject).preferredHeight = -1f;

            VerticalLayoutGroup layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            RectTransform headerRow = CreateUIObj("TabHeaderRow", root.transform);
            SetupVerticalChild(headerRow, options.HeaderHeight);
            headerRow.gameObject.AddComponent<Image>().color = options.HeaderBackgroundColor;

            HorizontalLayoutGroup headerLayout = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.spacing = options.HeaderSpacing;
            headerLayout.padding = new RectOffset(4, 4, 4, 4);
            headerLayout.childAlignment = TextAnchor.MiddleLeft;

            RectTransform contentRoot = CreateUIObj("TabContentRoot", root.transform);
            SetupVerticalChild(contentRoot, options.ContentMinHeight);
            EnsureLayoutElement(contentRoot.gameObject).preferredHeight = -1f;
            contentRoot.gameObject.AddComponent<Image>().color = options.ContentBackgroundColor;

            VerticalLayoutGroup contentLayout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.childForceExpandWidth = true;
            contentLayout.spacing = options.ContentSpacing;
            contentLayout.padding = new RectOffset(8, 8, 8, 8);
            contentLayout.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter contentFitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            return new UITabBarHandle(root.gameObject, headerRow, contentRoot, options);
        }

        /// <summary>
        /// Adds a tab button and a matching page container to an existing tab bar.
        /// The returned GameObject is the page root the caller should populate.
        /// </summary>
        public static GameObject CreateTabPage(UITabBarHandle tabBar, string label, bool selectAfterAdd = false)
        {
            ButtonOptions baseButtonOptions = tabBar.Options.ButtonOptions ?? new ButtonOptions();
            UIButtonHandle tabButton = CreateButton(tabBar.HeaderRow, label, null, new ButtonOptions
            {
                Name = "TabButton",
                Height = tabBar.Options.HeaderHeight - 8f,
                MinWidth = baseButtonOptions.MinWidth,
                PreferredWidth = baseButtonOptions.PreferredWidth,
                FlexibleWidth = 0f,
                FontSize = baseButtonOptions.FontSize > 0 ? baseButtonOptions.FontSize : tabBar.Options.HeaderFontSize,
                Bold = true,
                AutoWidthToText = tabBar.Options.AutoSizeTabsToText,
                HorizontalPadding = tabBar.Options.TabHorizontalPadding,
                BackgroundColor = tabBar.Options.SelectionColors.UnselectedBackground,
                TextColor = tabBar.Options.SelectionColors.UnselectedText,
                Tooltip = baseButtonOptions.Tooltip
            });

            RectTransform page = CreateUIObj(label.Replace(" ", string.Empty) + "Page", tabBar.ContentRoot);
            SetupVerticalChild(page, tabBar.Options.ContentMinHeight);
            EnsureLayoutElement(page.gameObject).preferredHeight = -1f;
            VerticalLayoutGroup pageLayout = page.gameObject.AddComponent<VerticalLayoutGroup>();
            pageLayout.childControlHeight = true;
            pageLayout.childControlWidth = true;
            pageLayout.childForceExpandHeight = false;
            pageLayout.childForceExpandWidth = true;
            pageLayout.spacing = tabBar.Options.ContentSpacing;
            pageLayout.childAlignment = TextAnchor.UpperLeft;
            page.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            page.gameObject.SetActive(false);

            int index = tabBar.Tabs.Count;
            tabBar.Tabs.Add(tabButton);
            tabBar.Pages.Add(page.gameObject);
            tabBar.Labels.Add(label);
            tabButton.Button.onClick.AddListener((UnityAction)(() => SetTabSelectedIndex(tabBar, index)));

            if (tabBar.SelectedIndex < 0 || selectAfterAdd)
                SetTabSelectedIndex(tabBar, index);
            else
                RefreshTabBarVisuals(tabBar);

            return page.gameObject;
        }

        /// <summary>
        /// Switches the active page on a tab bar and updates button visuals.
        /// </summary>
        public static void SetTabSelectedIndex(UITabBarHandle tabBar, int index)
        {
            if (index < 0 || index >= tabBar.Tabs.Count)
                return;

            tabBar.SelectedIndex = index;
            RefreshTabBarVisuals(tabBar);
            tabBar.OnTabChanged?.Invoke(index, tabBar.Labels[index]);
        }

        /// <summary>
        /// Creates a dropdown / combo widget backed by Unity's Dropdown component but styled and wired by the library.
        /// </summary>
        public static UIDropdownHandle CreateDropdown(Transform parent, IList<string> items, int selectedIndex = 0, Action<int, string>? onChanged = null, DropdownOptions? options = null)
        {
            options ??= new DropdownOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            SetupLayoutForParent(root, options.Height, options.MinWidth, options.PreferredWidth, options.FlexibleWidth);

            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = options.BackgroundColor;
            Button button = root.gameObject.AddComponent<Button>();

            UITextHandle preview = CreateText(root, new TextOptions
            {
                Name = "Preview",
                Text = options.EmptyText,
                FontSize = options.FontSize,
                Color = options.PlaceholderColor,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(8f, 0f),
                OffsetMax = new Vector2(-24f, 0f),
                Alignment = TextAnchor.MiddleLeft,
                Wrap = false
            });

            UITextHandle arrow = CreateText(root, new TextOptions
            {
                Name = "Arrow",
                Text = options.ArrowText,
                FontSize = options.FontSize,
                Color = options.TextColor,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(0f, 0f),
                OffsetMax = new Vector2(-8f, 0f),
                Alignment = TextAnchor.MiddleRight,
                Wrap = false
            });

            UIDropdownHandle handle = new(root.gameObject, button, bg, preview, arrow, options)
            {
                OnChanged = onChanged
            };

            SetDropdownItems(handle, items, false);
            SetDropdownSelectedIndex(handle, selectedIndex, false);
            button.onClick.AddListener((UnityAction)(() => ToggleDropdownPopup(handle)));
            AttachTooltip(root.gameObject, options.Tooltip);
            return handle;
        }

        /// <summary>
        /// Replaces the item list on an existing dropdown.
        /// </summary>
        public static void SetDropdownItems(UIDropdownHandle handle, IList<string> items, bool preserveSelection = true)
        {
            int oldSelected = handle.SelectedIndex;
            handle.Items.Clear();
            for (int i = 0; i < items.Count; i++)
                handle.Items.Add(items[i]);

            int newIndex = preserveSelection ? Mathf.Clamp(oldSelected, 0, Mathf.Max(0, handle.Items.Count - 1)) : 0;
            if (handle.Items.Count == 0)
                newIndex = -1;

            SetDropdownSelectedIndex(handle, newIndex, false);

            if (handle.IsOpen)
            {
                HideDropdownPopup(handle);
                ShowDropdownPopup(handle);
            }
        }

        /// <summary>
        /// Updates the selected index on a dropdown and optionally forwards the change callback.
        /// </summary>
        public static void SetDropdownSelectedIndex(UIDropdownHandle handle, int selectedIndex, bool invokeCallback = true)
        {
            if (handle.Items.Count == 0)
            {
                handle.SelectedIndex = -1;
                handle.PreviewLabel.SetText(handle.Options.EmptyText);
                handle.PreviewLabel.Text.color = handle.Options.PlaceholderColor;
                return;
            }

            int clamped = Mathf.Clamp(selectedIndex, 0, handle.Items.Count - 1);
            handle.SelectedIndex = clamped;
            handle.PreviewLabel.SetText(handle.Items[clamped]);
            handle.PreviewLabel.Text.color = handle.Options.TextColor;

            for (int i = 0; i < handle.ItemButtons.Count; i++)
            {
                bool isSelected = i == clamped;
                handle.ItemButtons[i].Background.color = isSelected ? handle.Options.SelectedItemBackgroundColor : handle.Options.ItemBackgroundColor;
                handle.ItemButtons[i].Label.Text.color = isSelected ? handle.Options.SelectedItemTextColor : handle.Options.ItemTextColor;
                handle.ItemButtons[i].Label.Text.fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal;
            }

            if (invokeCallback)
                handle.OnChanged?.Invoke(clamped, handle.Items[clamped]);
        }

        /// <summary>
        /// Creates a two-handle slider for selecting a min/max range.
        /// </summary>
        public static UIRangeSliderHandle CreateRangeSlider(Transform parent, float min, float max, float lowerValue, float upperValue, Action<float, float>? onChanged = null, RangeSliderOptions? options = null)
        {
            options ??= new RangeSliderOptions();
            RectTransform host = CreateUIObj(options.Name + "_Host", parent);
            SetupLayoutForParent(host, options.Height, 120f, 120f, 1f);

            RectTransform root = CreateUIObj("RangeSliderRoot", host.transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            float halfTrack = options.TrackThickness * 0.5f;
            RectTransform track = CreateUIObj("Track", root.transform);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(0f, -halfTrack);
            track.offsetMax = new Vector2(0f, halfTrack);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = options.TrackColor;

            RectTransform fill = CreateUIObj("Fill", track.transform);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(1f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = options.FillColor;

            RectTransform lowerHandleRect = CreateUIObj("LowerHandle", root.transform);
            lowerHandleRect.anchorMin = new Vector2(0f, 0.5f);
            lowerHandleRect.anchorMax = new Vector2(0f, 0.5f);
            lowerHandleRect.pivot = new Vector2(0.5f, 0.5f);
            lowerHandleRect.sizeDelta = new Vector2(options.HandleWidth, options.HandleHeight);
            Image lowerHandle = lowerHandleRect.gameObject.AddComponent<Image>();
            lowerHandle.color = options.LowerHandleColor;

            RectTransform upperHandleRect = CreateUIObj("UpperHandle", root.transform);
            upperHandleRect.anchorMin = new Vector2(1f, 0.5f);
            upperHandleRect.anchorMax = new Vector2(1f, 0.5f);
            upperHandleRect.pivot = new Vector2(0.5f, 0.5f);
            upperHandleRect.sizeDelta = new Vector2(options.HandleWidth, options.HandleHeight);
            Image upperHandle = upperHandleRect.gameObject.AddComponent<Image>();
            upperHandle.color = options.UpperHandleColor;

            UITextHandle? valueLabel = null;
            if (options.ShowValueLabel)
            {
                valueLabel = CreateText(root, new TextOptions
                {
                    Name = "ValueLabel",
                    Text = string.Empty,
                    FontSize = options.ValueFontSize,
                    Color = options.ValueTextColor,
                    Wrap = false,
                    StretchToParent = true,
                    RemoveLayoutElement = true,
                    RaycastTarget = false,
                    Alignment = TextAnchor.UpperCenter,
                    OffsetMin = new Vector2(0f, 0f),
                    OffsetMax = new Vector2(0f, -options.Height)
                });
            }

            UIRangeSliderHandle handle = new(host.gameObject, track, trackImage, fillImage, lowerHandleRect, lowerHandle, upperHandleRect, upperHandle, valueLabel, options)
            {
                MinLimit = min,
                MaxLimit = max,
                OnChanged = onChanged
            };

            AddEventTrigger(lowerHandleRect.gameObject, EventTriggerType.Drag, data => DragRangeSliderHandle(handle, true, data.Cast<PointerEventData>()));
            AddEventTrigger(upperHandleRect.gameObject, EventTriggerType.Drag, data => DragRangeSliderHandle(handle, false, data.Cast<PointerEventData>()));
            AddEventTrigger(track.gameObject, EventTriggerType.PointerDown, data => MoveNearestRangeSliderHandle(handle, data.Cast<PointerEventData>()));

            SetRangeSliderValues(handle, lowerValue, upperValue, false);
            AttachTooltip(host.gameObject, options.Tooltip);
            return handle;
        }

        /// <summary>
        /// Updates the current low/high values on a range slider, enforcing ordering and min-gap rules.
        /// </summary>
        public static void SetRangeSliderValues(UIRangeSliderHandle handle, float lowerValue, float upperValue, bool invokeCallback = true)
        {
            float min = Mathf.Min(handle.MinLimit, handle.MaxLimit);
            float max = Mathf.Max(handle.MinLimit, handle.MaxLimit);
            float minGap = Mathf.Max(0f, handle.Options.MinGap);

            float lower = Mathf.Clamp(lowerValue, min, max);
            float upper = Mathf.Clamp(upperValue, min, max);
            if (handle.Options.WholeNumbers)
            {
                lower = Mathf.Round(lower);
                upper = Mathf.Round(upper);
                minGap = Mathf.Round(minGap);
            }

            if (upper < lower + minGap)
                upper = Mathf.Min(max, lower + minGap);
            if (lower > upper - minGap)
                lower = Mathf.Max(min, upper - minGap);

            handle.LowerValue = lower;
            handle.UpperValue = upper;
            RefreshRangeSliderVisuals(handle);

            if (invokeCallback)
                handle.OnChanged?.Invoke(lower, upper);
        }

        /// <summary>
        /// Creates a single tree node with indentation, selection support, and an optional child container.
        /// </summary>
        public static UITreeNodeHandle CreateTreeNode(Transform parent, string title, int depth = 0, bool defaultOpen = false, bool selected = false, bool isLeaf = false, Action<UITreeNodeHandle>? onClick = null, TreeNodeOptions? options = null)
        {
            options ??= new TreeNodeOptions();
            RectTransform wrapper = CreateUIObj(options.Name, parent);
            VerticalLayoutGroup wrapperLayout = wrapper.gameObject.AddComponent<VerticalLayoutGroup>();
            wrapperLayout.childControlHeight = true;
            wrapperLayout.childControlWidth = true;
            wrapperLayout.childForceExpandHeight = false;
            wrapperLayout.childForceExpandWidth = true;
            wrapperLayout.spacing = 0f;
            wrapperLayout.childAlignment = TextAnchor.UpperLeft;
            wrapper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform header = CreateUIObj("TreeNodeHeader", wrapper.transform);
            SetupVerticalChild(header, options.HeaderHeight);
            Image headerBg = header.gameObject.AddComponent<Image>();
            Button button = header.gameObject.AddComponent<Button>();

            UITextHandle headerLabel = CreateText(header, new TextOptions
            {
                Name = "HeaderLabel",
                Text = string.Empty,
                FontSize = options.HeaderFontSize,
                Color = selected ? options.SelectedTextColor : options.HeaderTextColor,
                Bold = selected,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                OffsetMin = new Vector2(options.BaseIndent + depth * options.DepthIndent, 0f),
                OffsetMax = Vector2.zero,
                Wrap = false,
                Alignment = TextAnchor.MiddleLeft
            });

            RectTransform content = CreateUIObj("TreeNodeContent", wrapper.transform);
            VerticalLayoutGroup contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.childForceExpandWidth = true;
            contentLayout.spacing = options.ContentSpacing;
            contentLayout.padding = new RectOffset(options.BaseIndent + (depth + 1) * options.DepthIndent + options.ChildIndentOffset, 0, options.TopPadding, options.BottomPadding);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            content.gameObject.SetActive(defaultOpen && !isLeaf);

            UITreeNodeHandle handle = new(wrapper.gameObject, button, headerBg, headerLabel, content.gameObject, title, depth, isLeaf, options, defaultOpen, selected);
            RefreshTreeNodeVisuals(handle);
            button.onClick.AddListener((UnityAction)(() =>
            {
                if (!handle.IsLeaf)
                    handle.IsOpen = !handle.IsOpen;
                if (handle.Options.SelectOnClick)
                    handle.IsSelected = true;
                RefreshTreeNodeVisuals(handle);
                onClick?.Invoke(handle);
            }));
            AttachTooltip(wrapper.gameObject, options.Tooltip);
            return handle;
        }
        /// <summary>
        /// Opens or closes an existing tree node.
        /// </summary>
        public static void SetTreeNodeOpen(UITreeNodeHandle handle, bool open)
        {
            if (handle.IsLeaf)
                open = false;
            handle.IsOpen = open;
            RefreshTreeNodeVisuals(handle);
        }

        /// <summary>
        /// Applies the selected visual state to a tree node.
        /// </summary>
        public static void SetTreeNodeSelected(UITreeNodeHandle handle, bool selected)
        {
            handle.IsSelected = selected;
            RefreshTreeNodeVisuals(handle);
        }

        /// <summary>
        /// Creates a floating context menu plus its full-screen blocker.
        /// Menus are hidden by default and shown later at a screen position.
        /// </summary>
        public static UIContextMenuHandle CreateContextMenu(Transform parent, IList<UIContextMenuItem> items, ContextMenuOptions? options = null)
        {
            options ??= new ContextMenuOptions();
            RectTransform root = CreateUIObj(options.Name, parent);
            VerticalLayoutGroup layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = options.ItemSpacing;
            layout.padding = new RectOffset(4, 4, 4, 4);
            root.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            root.gameObject.AddComponent<Image>().color = options.BackgroundColor;
            root.gameObject.SetActive(false);

            UIContextMenuHandle handle = new(root.gameObject, layout, options);
            SetContextMenuItems(handle, items);
            return handle;
        }

        /// <summary>
        /// Rebuilds the rows inside an existing context menu.
        /// </summary>
        public static void SetContextMenuItems(UIContextMenuHandle handle, IList<UIContextMenuItem> items)
        {
            handle.Items.Clear();
            handle.Buttons.Clear();

            for (int i = handle.Root.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(handle.Root.transform.GetChild(i).gameObject);

            float resolvedWidth = ResolveContextMenuWidth(handle.Options, items);
            RectTransform rootRect = handle.Root.GetComponent<RectTransform>();
            rootRect?.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, resolvedWidth);

            for (int i = 0; i < items.Count; i++)
            {
                UIContextMenuItem item = items[i];
                handle.Items.Add(item);
                UIButtonHandle button = CreateButton(handle.Root.transform, item.Label, null, new ButtonOptions
                {
                    Name = "ContextItem",
                    Height = handle.Options.ItemHeight,
                    MinWidth = resolvedWidth,
                    PreferredWidth = resolvedWidth,
                    FlexibleWidth = 1f,
                    FontSize = handle.Options.FontSize,
                    BackgroundColor = item.Enabled ? handle.Options.ItemBackgroundColor : handle.Options.DisabledItemBackgroundColor,
                    TextColor = item.Enabled ? handle.Options.TextColor : handle.Options.DisabledTextColor,
                    HorizontalPadding = handle.Options.HorizontalPadding,
                    Tooltip = item.Tooltip
                });
                button.Button.interactable = item.Enabled;
                if (item.Enabled)
                {
                    button.Button.onClick.AddListener((UnityAction)(() =>
                    {
                        item.OnClick?.Invoke();
                        if (item.CloseOnSelect)
                            HideContextMenu(handle);
                    }));
                }
                RectTransform buttonRect = button.Root.GetComponent<RectTransform>();
                buttonRect?.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, resolvedWidth);
                handle.Buttons.Add(button);
            }
        }

        /// <summary>
        /// Hooks a right-click context menu up to an existing target object.
        /// </summary>
        public static void AttachContextMenu(GameObject target, IList<UIContextMenuItem> items, ContextMenuOptions? options = null)
        {
            AddEventTrigger(target, EventTriggerType.PointerClick, data =>
            {
                PointerEventData ped = data.Cast<PointerEventData>();
                if (ped.button != PointerEventData.InputButton.Right)
                    return;

                Canvas canvas = target.GetComponentInParent<Canvas>() ?? UnityEngine.Object.FindObjectOfType<Canvas>();
                if (canvas == null)
                    return;

                UIContextMenuHandle menu = CreateContextMenu(canvas.transform, items, options);
                ShowContextMenu(menu, ped.position);
            });
        }

        /// <summary>
        /// Shows a context menu at the supplied screen position.
        /// </summary>
        public static void ShowContextMenu(UIContextMenuHandle handle, Vector2 screenPosition)
        {
            HideContextMenu(handle);
            Canvas canvas = handle.Root.GetComponentInParent<Canvas>() ?? UnityEngine.Object.FindObjectOfType<Canvas>();
            if (canvas == null)
                return;

            handle.Blocker = CreateOverlayBlocker(canvas.transform, new Color(0f, 0f, 0f, 0f), () => HideContextMenu(handle));
            handle.PopupRoot = handle.Root;
            SafeSetParent(handle.Root.transform, canvas.transform);
            handle.Root.SetActive(true);
            handle.Root.transform.SetAsLastSibling();
            PreparePopupForLayout(handle.Root.GetComponent<RectTransform>());
            PositionPopupAtScreenPoint(handle.Root.GetComponent<RectTransform>(), canvas, screenPosition + handle.Options.Offset, handle.Options.KeepOnScreen);
        }

        /// <summary>
        /// Hides a context menu and its blocker.
        /// </summary>
        public static void HideContextMenu(UIContextMenuHandle handle)
        {
            if (handle.Blocker != null)
            {
                UnityEngine.Object.Destroy(handle.Blocker);
                handle.Blocker = null;
            }
            if (handle.PopupRoot != null)
            {
                UnityEngine.Object.Destroy(handle.PopupRoot);
                handle.PopupRoot = null;
            }
        }

        /// <summary>
        /// Creates and shows a modal dialog with a blocking overlay.
        /// The overlay intentionally intercepts clicks so the background UI cannot be interacted with until the modal resolves.
        /// </summary>
        public static UIModalHandle CreateModal(Transform parent, string title, string message, IList<UIModalAction> actions, ModalOptions? options = null)
        {
            options ??= new ModalOptions();
            Canvas canvas = parent.GetComponentInParent<Canvas>()
                ?? UnityEngine.Object.FindObjectOfType<Canvas>()
                ?? throw new InvalidOperationException("CreateModal requires a Canvas parent or an active Canvas in the scene.");

            GameObject blocker = CreateOverlayBlocker(canvas.transform, options.OverlayColor, null);
            RectTransform panel = CreateUIObj(options.Name, blocker.transform);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = options.Size;
            panel.anchoredPosition = Vector2.zero;
            LayoutElement panelLayout = EnsureLayoutElement(panel.gameObject);
            panelLayout.minWidth = options.Size.x;
            panelLayout.preferredWidth = options.Size.x;
            if (options.AutoHeight)
            {
                float minHeight = options.MinHeight > 0f ? options.MinHeight : options.ButtonHeight + (options.Padding * 2f);
                panelLayout.minHeight = minHeight;
                panelLayout.preferredHeight = -1f;
                ContentSizeFitter panelFitter = panel.gameObject.GetComponent<ContentSizeFitter>() ?? panel.gameObject.AddComponent<ContentSizeFitter>();
                panelFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                panelFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            else
            {
                panelLayout.minHeight = options.Size.y;
                panelLayout.preferredHeight = options.Size.y;
            }
            panel.gameObject.AddComponent<Image>().color = options.PanelColor;

            VerticalLayoutGroup layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 10f;
            layout.padding = new RectOffset(options.Padding, options.Padding, options.Padding, options.Padding);
            layout.childAlignment = TextAnchor.UpperLeft;

            UITextHandle titleLabel = CreateText(panel, new TextOptions
            {
                Name = "ModalTitle",
                Text = title,
                FontSize = options.TitleFontSize,
                Color = options.TitleColor,
                Bold = true,
                MinHeight = 28f,
                Wrap = false
            });

            UITextHandle messageLabel = CreateText(panel, new TextOptions
            {
                Name = "ModalMessage",
                Text = message,
                FontSize = options.MessageFontSize,
                Color = options.MessageColor,
                AutoHeight = true,
                MinHeight = 0f,
                Wrap = true
            });

            RectTransform buttonRowRect = CreateUIObj("ModalButtons", panel.transform);
            SetupVerticalChild(buttonRowRect, options.ButtonHeight);
            HorizontalLayoutGroup buttonRow = buttonRowRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            buttonRow.childControlHeight = true;
            buttonRow.childControlWidth = true;
            buttonRow.childForceExpandHeight = true;
            buttonRow.childForceExpandWidth = false;
            buttonRow.spacing = options.ButtonSpacing;
            buttonRow.childAlignment = TextAnchor.MiddleRight;

            UIModalHandle handle = new(blocker, panel.gameObject, titleLabel, messageLabel, buttonRow, options);

            if (options.CloseOnOverlayClick)
            {
                Button blockerButton = blocker.GetComponent<Button>();
                blockerButton.onClick.AddListener((UnityAction)(() => CloseModal(handle)));
            }

            for (int i = 0; i < actions.Count; i++)
            {
                UIModalAction action = actions[i];
                ButtonOptions buttonOptions = action.ButtonOptions ?? new ButtonOptions
                {
                    Height = options.ButtonHeight,
                    MinWidth = 84f,
                    PreferredWidth = 96f,
                    FlexibleWidth = 0f
                };
                UIButtonHandle button = CreateButton(buttonRowRect, action.Text, null, buttonOptions);
                button.Button.onClick.AddListener((UnityAction)(() =>
                {
                    action.OnClick?.Invoke();
                    if (action.CloseOnClick)
                        CloseModal(handle);
                }));
                handle.Buttons.Add(button);
            }

            blocker.transform.SetAsLastSibling();
            return handle;
        }

        /// <summary>
        /// Closes and destroys a modal dialog.
        /// </summary>
        public static void CloseModal(UIModalHandle handle)
        {
            if (handle.Blocker != null)
                UnityEngine.Object.Destroy(handle.Blocker);
        }

        private static void RefreshTabBarVisuals(UITabBarHandle tabBar)
        {
            for (int i = 0; i < tabBar.Tabs.Count; i++)
            {
                bool isSelected = i == tabBar.SelectedIndex;
                SetButtonSelectedVisual(tabBar.Tabs[i], isSelected, tabBar.Options.SelectionColors);
                if (i < tabBar.Pages.Count && tabBar.Pages[i] != null)
                    tabBar.Pages[i].SetActive(isSelected);
            }
        }

        private static void ToggleDropdownPopup(UIDropdownHandle handle)
        {
            if (handle.IsOpen) HideDropdownPopup(handle); else ShowDropdownPopup(handle);
        }

        private static void ShowDropdownPopup(UIDropdownHandle handle)
        {
            if (handle.Items.Count == 0)
                return;

            Canvas canvas = handle.Root.GetComponentInParent<Canvas>() ?? UnityEngine.Object.FindObjectOfType<Canvas>();
            if (canvas == null)
                return;

            // Dropdowns open from a left-click, so using a normal Button overlay here can consume
            // the same release event that opened the popup and instantly close it again. A lightweight
            // pointer-down blocker avoids that race and still lets outside clicks dismiss the list.
            handle.Blocker = CreateDismissBlocker(canvas.transform, () => HideDropdownPopup(handle));
            RectTransform popup = CreateUIObj(handle.Options.Name + "_Popup", canvas.transform);
            popup.pivot = new Vector2(0f, 1f);
            popup.gameObject.AddComponent<Image>().color = handle.Options.PopupBackgroundColor;

            VerticalLayoutGroup layout = popup.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 2f;
            layout.padding = new RectOffset(4, 4, 4, 4);

            ContentSizeFitter popupFitter = popup.gameObject.AddComponent<ContentSizeFitter>();
            popupFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            popupFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            LayoutElement popupLe = EnsureLayoutElement(popup.gameObject);
            float width = ResolveDropdownPopupWidth(handle);
            popupLe.minWidth = width;
            popupLe.preferredWidth = width;
            popupLe.flexibleWidth = 0f;

            // This popup sits directly under the canvas instead of inside another layout group,
            // so its own LayoutElement does not size the RectTransform for us. Set an explicit
            // width up front, then let the later content pass widen it further if needed.
            popup.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);

            handle.ItemButtons.Clear();
            for (int i = 0; i < handle.Items.Count; i++)
            {
                int captureIndex = i;
                UIButtonHandle itemButton = CreateButton(popup, handle.Items[i], null, new ButtonOptions
                {
                    Name = "DropdownItem",
                    Height = handle.Options.ItemHeight,
                    MinWidth = width,
                    PreferredWidth = width,
                    FlexibleWidth = 1f,
                    FontSize = handle.Options.FontSize,
                    BackgroundColor = i == handle.SelectedIndex ? handle.Options.SelectedItemBackgroundColor : handle.Options.ItemBackgroundColor,
                    TextColor = i == handle.SelectedIndex ? handle.Options.SelectedItemTextColor : handle.Options.ItemTextColor,
                    HorizontalPadding = handle.Options.PopupHorizontalPadding
                });
                itemButton.Button.onClick.AddListener((UnityAction)(() =>
                {
                    SetDropdownSelectedIndex(handle, captureIndex, true);
                    HideDropdownPopup(handle);
                }));
                handle.ItemButtons.Add(itemButton);
            }

            // Measure the actual Text components after they exist and widen the popup if the
            // optimistic text-only estimate came in a little tight. This keeps longer item names
            // from clipping against the right edge once Unity's font metrics, padding, and layout
            // rounding all interact in-game.
            float resolvedPopupWidth = width;
            float popupFrameAndSafetyPadding = 28f;
            for (int i = 0; i < handle.ItemButtons.Count; i++)
            {
                Text itemText = handle.ItemButtons[i].Label.Text;
                if (itemText == null)
                    continue;

                itemText.horizontalOverflow = HorizontalWrapMode.Overflow;
                itemText.verticalOverflow = VerticalWrapMode.Overflow;
                float measuredWidth = LayoutUtility.GetPreferredWidth(itemText.rectTransform);
                if (measuredWidth <= 0f)
                    measuredWidth = itemText.preferredWidth;

                float paddedWidth = Mathf.Ceil(measuredWidth + (handle.Options.PopupHorizontalPadding * 2f) + popupFrameAndSafetyPadding);
                resolvedPopupWidth = Mathf.Max(resolvedPopupWidth, paddedWidth);
            }

            resolvedPopupWidth = Mathf.Min(resolvedPopupWidth, Mathf.Max(handle.Options.MinWidth, handle.Options.PopupMaxWidth));

            popupLe.minWidth = resolvedPopupWidth;
            popupLe.preferredWidth = resolvedPopupWidth;
            popup.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, resolvedPopupWidth);

            for (int i = 0; i < handle.ItemButtons.Count; i++)
            {
                LayoutElement itemLe = EnsureLayoutElement(handle.ItemButtons[i].Root);
                itemLe.minWidth = resolvedPopupWidth;
                itemLe.preferredWidth = resolvedPopupWidth;
                itemLe.flexibleWidth = 1f;

                RectTransform itemRect = handle.ItemButtons[i].Root.GetComponent<RectTransform>();
                itemRect?.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, resolvedPopupWidth);
            }

            handle.PopupRoot = popup.gameObject;
            popup.transform.SetAsLastSibling();
            PreparePopupForLayout(popup);

            RectTransform dropdownRect = handle.Root.GetComponent<RectTransform>();
            Camera? eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : (Camera?)canvas.worldCamera;
            Vector2 screenPoint;
            if (handle.Options.AnchorPopupToControl)
            {
                Vector3[] corners = new Vector3[4];
                dropdownRect.GetWorldCorners(corners);

                // corners[0] is bottom-left in world space, which is the natural anchor for a dropdown list.
                // Falling back to the current cursor keeps the control usable even if the rect is in an odd state
                // during the first layout pass.
                screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
                if (screenPoint == Vector2.zero)
                    screenPoint = Input.mousePosition;

                screenPoint += new Vector2(0f, -handle.Options.PopupOffsetY);
            }
            else
            {
                screenPoint = Input.mousePosition;
            }

            PositionPopupAtScreenPoint(popup, canvas, screenPoint, handle.Options.KeepPopupOnScreen);
            popup.transform.SetAsLastSibling();
        }

        private static void HideDropdownPopup(UIDropdownHandle handle)
        {
            if (handle.PopupRoot != null)
            {
                UnityEngine.Object.Destroy(handle.PopupRoot);
                handle.PopupRoot = null;
            }
            if (handle.Blocker != null)
            {
                UnityEngine.Object.Destroy(handle.Blocker);
                handle.Blocker = null;
            }
            handle.ItemButtons.Clear();
        }

        // Drag callback for one of the two range slider handles.
        // This converts pointer position back into value space and lets SetRangeSliderValues
        // enforce clamping and min-gap rules in one place.
        private static void DragRangeSliderHandle(UIRangeSliderHandle handle, bool isLower, PointerEventData ped)
        {
            float value = ScreenPointToSliderValue(handle, ped.position, ped.pressEventCamera);
            if (isLower) SetRangeSliderValues(handle, value, handle.UpperValue); else SetRangeSliderValues(handle, handle.LowerValue, value);
        }

        // Pointer-down callback for the track itself.
        // Clicking the bar moves whichever handle is closer to the click point, which feels natural
        // for quick adjustments without forcing the user to aim for a small handle first.
        private static void MoveNearestRangeSliderHandle(UIRangeSliderHandle handle, PointerEventData ped)
        {
            float value = ScreenPointToSliderValue(handle, ped.position, ped.pressEventCamera);
            float distToLower = Mathf.Abs(value - handle.LowerValue);
            float distToUpper = Mathf.Abs(value - handle.UpperValue);
            if (distToLower <= distToUpper) SetRangeSliderValues(handle, value, handle.UpperValue); else SetRangeSliderValues(handle, handle.LowerValue, value);
        }

        // Shared conversion from screen position into slider value space.
        // Both drag and click behaviors use the same math so the control stays consistent.
        private static float ScreenPointToSliderValue(UIRangeSliderHandle handle, Vector2 screenPoint, Camera? eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(handle.Track, screenPoint, eventCamera, out Vector2 localPoint);
            float width = handle.Track.rect.width;
            if (width <= 0f)
                return handle.LowerValue;
            float t = Mathf.InverseLerp(-width * 0.5f, width * 0.5f, localPoint.x);
            float value = Mathf.Lerp(handle.MinLimit, handle.MaxLimit, t);
            return handle.Options.WholeNumbers ? Mathf.Round(value) : value;
        }

        // Repositions both range handles, updates the fill span, and refreshes the optional value label.
        // Any code path that changes values funnels back through here so the widget cannot drift out of sync.
        private static void RefreshRangeSliderVisuals(UIRangeSliderHandle handle)
        {
            float range = handle.MaxLimit - handle.MinLimit;
            if (Mathf.Abs(range) <= 0.0001f)
                range = 1f;

            float tLower = Mathf.Clamp01((handle.LowerValue - handle.MinLimit) / range);
            float tUpper = Mathf.Clamp01((handle.UpperValue - handle.MinLimit) / range);
            handle.LowerHandleRect.anchorMin = new Vector2(tLower, 0.5f);
            handle.LowerHandleRect.anchorMax = new Vector2(tLower, 0.5f);
            handle.LowerHandleRect.anchoredPosition = Vector2.zero;
            handle.UpperHandleRect.anchorMin = new Vector2(tUpper, 0.5f);
            handle.UpperHandleRect.anchorMax = new Vector2(tUpper, 0.5f);
            handle.UpperHandleRect.anchoredPosition = Vector2.zero;
            handle.Fill.rectTransform.anchorMin = new Vector2(tLower, 0f);
            handle.Fill.rectTransform.anchorMax = new Vector2(tUpper, 1f);
            handle.Fill.rectTransform.offsetMin = Vector2.zero;
            handle.Fill.rectTransform.offsetMax = Vector2.zero;

            handle.ValueLabel?.SetText(FormatValue(handle.LowerValue, handle.Options.ValueFormat) + handle.Options.ValueSeparator + FormatValue(handle.UpperValue, handle.Options.ValueFormat));
        }

        private static void RefreshTreeNodeVisuals(UITreeNodeHandle handle)
        {
            string prefix = handle.IsLeaf ? handle.Options.LeafPrefix : (handle.IsOpen ? handle.Options.OpenPrefix : handle.Options.ClosedPrefix);
            handle.HeaderLabel.SetText(prefix + handle.Title);
            handle.HeaderBackground.color = handle.IsSelected ? handle.Options.SelectedHeaderColor : handle.Options.HeaderColor;
            handle.HeaderLabel.Text.color = handle.IsSelected ? handle.Options.SelectedTextColor : handle.Options.HeaderTextColor;
            handle.HeaderLabel.Text.fontStyle = handle.IsSelected ? FontStyle.Bold : FontStyle.Normal;
            handle.Content.SetActive(!handle.IsLeaf && handle.IsOpen);
        }

        private static UIButtonHandle CreateHeaderButton(Transform parent, string name, string text, Action? onClick, Color backgroundColor, Color textColor, float width, float height, int fontSize)
        {
            RectTransform rect = CreateUIObj(name, parent);
            Image bg = rect.gameObject.AddComponent<Image>();
            bg.color = backgroundColor;

            Button button = rect.gameObject.AddComponent<Button>();
            if (onClick != null)
                button.onClick.AddListener((UnityAction)onClick.Invoke);

            UITextHandle label = CreateText(rect, new TextOptions
            {
                Name = "Label",
                Text = text,
                FontSize = fontSize,
                Color = textColor,
                Bold = true,
                Wrap = false,
                StretchToParent = true,
                RemoveLayoutElement = true,
                RaycastTarget = false,
                Alignment = TextAnchor.MiddleCenter,
                OffsetMin = Vector2.zero,
                OffsetMax = Vector2.zero
            });

            Text labelText = label.Text;
            labelText.alignByGeometry = true;
            labelText.raycastTarget = false;

            RectTransform labelRect = label.Root.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            labelRect.anchoredPosition = Vector2.zero;

            LayoutElement le = EnsureLayoutElement(rect.gameObject);
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0f;
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            return new UIButtonHandle(rect.gameObject, button, bg, label);
        }

        private static GameObject CreateDismissBlocker(Transform parent, Action onClick)
        {
            RectTransform blocker = CreateUIObj("PopupDismissBlocker", parent);
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = Vector2.zero;
            blocker.offsetMax = Vector2.zero;

            Image image = blocker.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;

            AddEventTrigger(blocker.gameObject, EventTriggerType.PointerDown, _ => onClick.Invoke());
            return blocker.gameObject;
        }

        private static GameObject CreateOverlayBlocker(Transform parent, Color color, Action? onClick)
        {
            RectTransform blocker = CreateUIObj("OverlayBlocker", parent);
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = Vector2.zero;
            blocker.offsetMax = Vector2.zero;
            blocker.gameObject.AddComponent<Image>().color = color;
            Button button = blocker.gameObject.AddComponent<Button>();
            if (onClick != null)
                button.onClick.AddListener((UnityAction)onClick.Invoke);
            return blocker.gameObject;
        }

        private static void PreparePopupForLayout(RectTransform popup)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(popup);
            Canvas.ForceUpdateCanvases();
        }

        private static void PositionPopupAtScreenPoint(RectTransform popup, Canvas canvas, Vector2 screenPoint, bool keepOnScreen = true)
        {
            popup.anchorMin = new Vector2(0f, 1f);
            popup.anchorMax = new Vector2(0f, 1f);
            popup.pivot = new Vector2(0f, 1f);

            RectTransform? canvasRect = canvas.transform as RectTransform;
            Camera? eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : (Camera?)canvas.worldCamera;
            if (canvasRect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, eventCamera, out Vector2 localPoint))
            {
                popup.position = screenPoint;
                return;
            }

            float canvasWidth = canvasRect.rect.width;
            float canvasHeight = canvasRect.rect.height;
            float popupWidth = popup.rect.width;
            float popupHeight = popup.rect.height;

            float topLeftX = localPoint.x - canvasRect.rect.xMin;
            float topLeftY = canvasRect.rect.yMax - localPoint.y;

            if (keepOnScreen)
            {
                topLeftX = Mathf.Clamp(topLeftX, 0f, Mathf.Max(0f, canvasWidth - popupWidth));
                topLeftY = Mathf.Clamp(topLeftY, 0f, Mathf.Max(0f, canvasHeight - popupHeight));
            }

            popup.anchoredPosition = new Vector2(topLeftX, -topLeftY);
        }

        private static LayoutElement EnsureLayoutElement(GameObject go) => go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
    }
}