using MelonLoader;
using NativeUGUI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[assembly: MelonInfo(typeof(UGUIDemo.DemoMod), "Native UGUI Demo", "1.0.0", "KalilaViolette")]
[assembly: MelonGame("Moon Studios", "NoRestForTheWicked")]

namespace UGUIDemo
{
    // This demo is intentionally written as a guided tour of the library rather than a minimal test.
    // The idea is that another modder can open this file, jump to the section they care about,
    // and copy a working pattern into their own project with very little cleanup.


    /// <summary>
    /// Sample MelonMod that builds a single showcase window and then keeps a few widgets updated at runtime.
    /// </summary>
    public class DemoMod : MelonMod
    {
        // Top-level demo objects and a few cached references used while the window is alive.
        // Most of the widget handles below exist so the demo can update status text or selection visuals later.

        private UIWindow? demoWindow;
        private Canvas? modCanvas;
        private float targetScrollPos = 1f;

        private UITextHandle? counterLabel;
        private int clickCount;

        private float colorR = 1f;
        private float colorG;
        private float colorB = 1f;
        private Image? colorPreviewImage;

        private UIProgressBarHandle? demoProgressA;
        private UIProgressBarHandle? demoProgressB;

        private int selectedMode;
        private bool optionFlagA = true;
        private bool optionFlagB;

        private UIButtonHandle? modeEasyBtn;
        private UIButtonHandle? modeNormalBtn;
        private UIButtonHandle? modeHardBtn;
        private UIRadioHandle? radioEasy;
        private UIRadioHandle? radioNormal;
        private UIRadioHandle? radioHard;

        private UITextHandle? dropdownStatusLabel;
        private UITextHandle? rangeStatusLabel;
        private UITextHandle? tabStatusLabel;
        private UITextHandle? treeStatusLabel;
        private UITextHandle? contextStatusLabel;
        private UITextHandle? modalStatusLabel;
        private UITreeNodeHandle? selectedTreeNode;

        private Il2CppMoon.Forsaken.PlayerOverlayUI.PlayerOverlay? cachedPlayerOverlay;

        /// <summary>
        /// One-time mod init. We only log here; the actual UI is built lazily on first toggle.
        /// </summary>
        public override void OnInitializeMelon()
        {
            MelonLogger.Msg("Native UGUI Demo Initialized! Press F12 in-game to toggle the UI.");
        }

        /// <summary>
        /// Handles the demo hotkey, smooth scroll behavior, animated widgets, and input blocking
        /// while the pointer is over the custom UI.
        /// </summary>
        public override void OnUpdate()
        {
            if (Input.GetKeyDown(KeyCode.F12))
            {
                if (modCanvas == null)
                    CreateDemoUI();
                else
                    modCanvas.gameObject.SetActive(!modCanvas.gameObject.activeSelf);
            }

            if (modCanvas == null || !modCanvas.gameObject.activeInHierarchy)
                return;

            if (demoWindow != null && !demoWindow.IsCollapsed)
            {
                // The demo uses manual smoothing instead of the stock scroll sensitivity so wheel input
                // feels a little less abrupt inside the showcase window.
                ScrollRect sr = demoWindow.ScrollView.ScrollRect;
                sr.scrollSensitivity = 0f;

                if (Input.GetMouseButton(0))
                {
                    targetScrollPos = sr.verticalNormalizedPosition;
                }
                else
                {
                    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    {
                        float scroll = Input.mouseScrollDelta.y;
                        if (Mathf.Abs(scroll) > 0f)
                        {
                            float contentH = demoWindow.ScrollView.Content.rect.height;
                            float viewH = demoWindow.ScrollView.Viewport.rect.height;
                            if (contentH > viewH)
                            {
                                float stepSize = 65f / (contentH - viewH);
                                targetScrollPos = Mathf.Clamp01(targetScrollPos + (scroll * stepSize));
                            }
                        }
                    }

                    if (Mathf.Abs(sr.verticalNormalizedPosition - targetScrollPos) > 0.0001f)
                        sr.verticalNormalizedPosition = Mathf.Lerp(sr.verticalNormalizedPosition, targetScrollPos, Time.unscaledDeltaTime * 14f);
                }
            }

            if (demoProgressA != null || demoProgressB != null)
            {
                // Drive a couple of simple animated bars so the progress widgets feel "alive" in the demo.
                float t = Time.unscaledTime;
                float a = 0.5f + 0.5f * Mathf.Sin(t * 0.8f);
                float b = Mathf.PingPong(t * 0.17f, 1f);

                if (demoProgressA != null)
                    UI.SetProgressBarValue(demoProgressA, a, $"Animated Progress {(int)(a * 100f)}%");

                if (demoProgressB != null)
                    UI.SetProgressBarValue(demoProgressB, b, $"CPU Sim {(int)(b * 100f)}%");
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                // Wicked's overlay still wants input while our pointer is on top of custom UI,
                // so explicitly block the frame when the EventSystem says we're hovering the mod canvas.
                cachedPlayerOverlay ??= UnityEngine.Object.FindObjectOfType<Il2CppMoon.Forsaken.PlayerOverlayUI.PlayerOverlay>();
                cachedPlayerOverlay?.BlockInputThisFrame();
            }
        }

        /// <summary>
        /// Builds the main showcase window and all section content.
        /// The window is created once, then shown/hidden on demand.
        /// </summary>
        private void CreateDemoUI()
        {
            UI.EnsureEventSystem();
            modCanvas = UI.CreateCanvas("DemoCanvas");

            demoWindow = UI.CreateWindow(modCanvas.transform, new WindowOptions
            {
                Title = "Native UGUI Showcase",
                Size = new Vector2(820f, 620f),
                AnchoredPosition = new Vector2(8f, -8f)
            }, () => modCanvas.gameObject.SetActive(false));

            Transform contentArea = demoWindow.ScrollView.Content.transform;
            BuildBasicWidgetsSection(contentArea);
            BuildLayoutSection(contentArea);
            BuildSelectionAndStateSection(contentArea);
            BuildAdvancedWidgetsSection(contentArea);
            BuildTabsSection(contentArea);
            BuildTreeSection(contentArea);
            BuildOverlaySection(contentArea);
            BuildTablesSection(contentArea);
            BuildProgressSection(contentArea);
            BuildInteractiveSection(contentArea);

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(demoWindow.Root);
        }

        /// <summary>
        /// Covers the simplest controls: text, buttons, toggles, and input.
        /// This is the easiest section to copy from when starting a new menu.
        /// </summary>
        private void BuildBasicWidgetsSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Basic Widgets", true);
            Transform content = foldout.Content.transform;

            counterLabel = UI.CreateText(content, new TextOptions { Text = "Button Clicks: 0", FontSize = 24, Color = new Color(1f, 0.8f, 0.2f) });
            UI.CreateButton(content, "Click Me!", () =>
            {
                clickCount++;
                counterLabel?.SetText($"Button Clicks: {clickCount}");
            }, new ButtonOptions { Tooltip = "Increments the counter above." });

            CreateSpace(content, 4f);
            UI.CreateToggle(content, "Enable God Mode", false, isOn => MelonLogger.Msg($"God Mode: {isOn}"));
            CreateSpace(content, 4f);
            UI.CreateInputField(content, "Cerim", "Enter Name...", text => MelonLogger.Msg($"Name: {text}"));
        }

        /// <summary>
        /// Shows how the library plays with ordinary Unity layout groups when you need a custom row.
        /// </summary>
        private static void BuildLayoutSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Layouts & Alignment", false);
            Transform content = foldout.Content.transform;

            UI.CreateText(content, new TextOptions { Text = "Side-by-side elements using HorizontalLayoutGroup:", FontSize = 24 });
            GameObject row = CreateHorizontalLayout(content, "Row1", 30f);
            UI.CreateButton(row.transform, "Save", () => MelonLogger.Msg("Save"));
            UI.CreateButton(row.transform, "Load", () => MelonLogger.Msg("Load"));
            UI.CreateButton(row.transform, "Delete", () => MelonLogger.Msg("Delete"));
        }

        /// <summary>
        /// Demonstrates two common patterns for "current mode" UI:
        /// button-driven selection visuals and radio-style controls.
        /// </summary>
        private void BuildSelectionAndStateSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Selection & State (Existing Patterns)", false);
            Transform content = foldout.Content.transform;

            UI.CreateText(content, new TextOptions { Text = "Checkboxes / radio-style buttons / wrapped text:", FontSize = 24 });
            UI.CreateToggle(content, "Demo Flag A", optionFlagA, v => optionFlagA = v);
            UI.CreateToggle(content, "Demo Flag B", optionFlagB, v => optionFlagB = v);

            CreateSpace(content, 4f);
            UI.CreateText(content, new TextOptions { Text = "Mode selector (button-style tabs):", FontSize = 22 });
            GameObject modeRow = CreateHorizontalLayout(content, "ModeRow", 30f);
            modeEasyBtn = UI.CreateButton(modeRow.transform, "Easy", () => { selectedMode = 0; RefreshSelectionStateVisuals(); });
            modeNormalBtn = UI.CreateButton(modeRow.transform, "Normal", () => { selectedMode = 1; RefreshSelectionStateVisuals(); });
            modeHardBtn = UI.CreateButton(modeRow.transform, "Hard", () => { selectedMode = 2; RefreshSelectionStateVisuals(); });

            CreateSpace(content, 4f);
            UI.CreateText(content, new TextOptions { Text = "Mode selector (radio buttons):", FontSize = 22 });
            radioEasy = UI.CreateRadioButton(content, "Easy", selectedMode == 0, () => { selectedMode = 0; RefreshSelectionStateVisuals(); });
            radioNormal = UI.CreateRadioButton(content, "Normal", selectedMode == 1, () => { selectedMode = 1; RefreshSelectionStateVisuals(); });
            radioHard = UI.CreateRadioButton(content, "Hard", selectedMode == 2, () => { selectedMode = 2; RefreshSelectionStateVisuals(); });

            RefreshSelectionStateVisuals();
        }

        /// <summary>
        /// Demo for the more editor-like widgets added to close some of the gap with ImGui:
        /// dropdowns and range sliders.
        /// </summary>
        private void BuildAdvancedWidgetsSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Advanced Widgets & Inputs", false);
            Transform content = foldout.Content.transform;

            UI.CreateText(content, new TextOptions { Text = "Dropdown / combo style selection:", FontSize = 22 });
            UIDropdownHandle dropdown = UI.CreateDropdown(content,
                new List<string> { "Falstead Blade", "Plague Hood", "Health Draught", "Fallen Ember", "Moonstone Key" },
                0,
                (index, value) => dropdownStatusLabel?.SetText($"Selected item [{index}]: {value}"),
                new DropdownOptions
                {
                    PreferredWidth = 240f,
                    // The popup now anchors from the control by default and can widen itself
                    // to fit longer item labels without forcing the button itself to become huge.
                    Tooltip = "Library-backed combo/dropdown widget."
                });

            dropdownStatusLabel = UI.CreateText(content, new TextOptions
            {
                Text = "Selected item [0]: Falstead Blade",
                FontSize = 13,
                Color = new Color(0.85f, 0.85f, 0.85f)
            });

            CreateSpace(content, 8f);
            UI.CreateText(content, new TextOptions { Text = "Two-handle range slider:", FontSize = 22 });
            UIRangeSliderHandle rangeSlider = UI.CreateRangeSlider(content, 1f, 50f, 8f, 25f,
                (minValue, maxValue) => rangeStatusLabel?.SetText($"Allowed level range: {Mathf.RoundToInt(minValue)} - {Mathf.RoundToInt(maxValue)}"),
                new RangeSliderOptions
                {
                    WholeNumbers = true,
                    MinGap = 2f,
                    ValueFormat = "0",
                    Tooltip = "Range slider with two draggable handles."
                });

            rangeStatusLabel = UI.CreateText(content, new TextOptions
            {
                Text = $"Allowed level range: {Mathf.RoundToInt(rangeSlider.LowerValue)} - {Mathf.RoundToInt(rangeSlider.UpperValue)}",
                FontSize = 13,
                Color = new Color(0.85f, 0.85f, 0.85f)
            });
        }

        /// <summary>
        /// Demonstrates page-based layout using the library tab bar helpers.
        /// Each page is just a normal layout container, which keeps tabs easy to extend.
        /// </summary>
        private void BuildTabsSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Tabs & Tab Bars", false);
            Transform content = foldout.Content.transform;

            // The tab bar returns a handle for the shared header row and page container.
            // Each call to CreateTabPage adds both a tab button and a matching page root.
            UITabBarHandle tabBar = UI.CreateTabBar(content, new TabBarOptions
            {
                HeaderHeight = 34f,
                ContentMinHeight = 140f
            });
            tabBar.OnTabChanged = (index, label) => tabStatusLabel?.SetText($"Active tab [{index}]: {label}");

            GameObject gearPage = UI.CreateTabPage(tabBar, "Gear", true);
            GameObject consumablesPage = UI.CreateTabPage(tabBar, "Consumables");
            GameObject debugPage = UI.CreateTabPage(tabBar, "Debug");

            UI.CreateText(gearPage.transform, new TextOptions { Text = "Gear page", FontSize = 20, Bold = true });
            UI.CreateText(gearPage.transform, new TextOptions { Text = "Use this page for build configuration, equipment toggles, and character tuning.", AutoHeight = true });
            UI.CreateButton(gearPage.transform, "Equip Falstead Blade", () => tabStatusLabel?.SetText("Equipped Falstead Blade from Gear tab."));

            UI.CreateText(consumablesPage.transform, new TextOptions { Text = "Consumables page", FontSize = 20, Bold = true });
            UI.CreateText(consumablesPage.transform, new TextOptions { Text = "Put potion lists, filters, quick-use slots, or crafting materials here.", AutoHeight = true });
            UI.CreateToggle(consumablesPage.transform, "Auto-restock healing items", true, _ => { });

            UI.CreateText(debugPage.transform, new TextOptions { Text = "Debug page", FontSize = 20, Bold = true });
            UI.CreateText(debugPage.transform, new TextOptions { Text = "This mirrors the kind of dense, page-based tooling modders usually reach for tabs to build.", AutoHeight = true });
            UI.CreateButton(debugPage.transform, "Force refresh cache", () => tabStatusLabel?.SetText("Debug refresh executed."));

            tabStatusLabel = UI.CreateText(content, new TextOptions
            {
                Text = "Active tab [0]: Gear",
                FontSize = 13,
                Color = new Color(0.85f, 0.85f, 0.85f)
            });
        }

        /// <summary>
        /// Shows how to build nested tree content and manage selected-state visuals yourself.
        /// </summary>
        private void BuildTreeSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Tree Nodes / Hierarchies", false);
            Transform content = foldout.Content.transform;

            // Reuse one options object across the whole sample tree so indentation and selected colors stay consistent.
            TreeNodeOptions options = new();
            UITreeNodeHandle world = UI.CreateTreeNode(content, "World", depth: 0, defaultOpen: true, selected: true, options: options, onClick: SelectTreeNode);
            selectedTreeNode = world;

            UITreeNodeHandle town = UI.CreateTreeNode(world.Content.transform, "Sacrament", depth: 1, defaultOpen: true, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(town.Content.transform, "Blacksmith", depth: 2, isLeaf: true, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(town.Content.transform, "Apothecary", depth: 2, isLeaf: true, options: options, onClick: SelectTreeNode);

            UITreeNodeHandle wilderness = UI.CreateTreeNode(world.Content.transform, "Wilderness", depth: 1, defaultOpen: true, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(wilderness.Content.transform, "Shallow Ruins", depth: 2, isLeaf: true, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(wilderness.Content.transform, "Sunken Path", depth: 2, isLeaf: true, options: options, onClick: SelectTreeNode);

            UITreeNodeHandle systems = UI.CreateTreeNode(content, "Systems", depth: 0, defaultOpen: false, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(systems.Content.transform, "Combat", depth: 1, isLeaf: true, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(systems.Content.transform, "Loot", depth: 1, isLeaf: true, options: options, onClick: SelectTreeNode);
            UI.CreateTreeNode(systems.Content.transform, "NPC Dialogue", depth: 1, isLeaf: true, options: options, onClick: SelectTreeNode);

            treeStatusLabel = UI.CreateText(content, new TextOptions
            {
                Text = "Selected tree node: World",
                FontSize = 13,
                Color = new Color(0.85f, 0.85f, 0.85f)
            });
        }

        /// <summary>
        /// Demonstrates floating UI that temporarily sits above the main window:
        /// right-click context menus and true blocking modals.
        /// </summary>
        private void BuildOverlaySection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Popups, Context Menus & Modals", false);
            Transform content = foldout.Content.transform;

            UIButtonHandle contextTarget = UI.CreateButton(content, "Right-click this button", () => { }, new ButtonOptions
            {
                Tooltip = "Right-click to open a context menu."
            });

            // AttachContextMenu handles the right-click trigger and creates the floating menu on demand.
            IList<UIContextMenuItem> contextMenuItems = new List<UIContextMenuItem>
            {
                new() { Label = "Inspect", OnClick = () => contextStatusLabel?.SetText("Context action: Inspect") },
                new() { Label = "Duplicate", OnClick = () => contextStatusLabel?.SetText("Context action: Duplicate") },
                new() { Label = "Delete", OnClick = () => contextStatusLabel?.SetText("Context action: Delete") },
                new() { Label = "Disabled Item", Enabled = false }
            };
            UI.AttachContextMenu(contextTarget.Root, contextMenuItems);

            contextStatusLabel = UI.CreateText(content, new TextOptions
            {
                Text = "Context action: none yet",
                FontSize = 13,
                Color = new Color(0.85f, 0.85f, 0.85f)
            });

            CreateSpace(content, 8f);
            UI.CreateButton(content, "Open confirmation modal", () =>
            {
                if (modCanvas == null)
                    return;

                IList<UIModalAction> modalActions = new List<UIModalAction>
                {
                    new()
                    {
                        Text = "Cancel",
                        OnClick = () => modalStatusLabel?.SetText("Modal result: Cancel")
                    },
                    new()
                    {
                        Text = "Delete",
                        OnClick = () => modalStatusLabel?.SetText("Modal result: Delete confirmed"),
                        ButtonOptions = new ButtonOptions
                        {
                            Height = 30f,
                            MinWidth = 90f,
                            PreferredWidth = 100f,
                            FlexibleWidth = 0f,
                            BackgroundColor = new Color(0.72f, 0.18f, 0.18f, 1f)
                        }
                    }
                };

                UI.CreateModal(modCanvas.transform,
                    "Delete test save?",
                    "This demonstrates a true modal overlay with a blocker behind it. The background UI is frozen until a button resolves the dialog.",
                    modalActions,
                    new ModalOptions
                    {
                        Size = new Vector2(470f, 220f),
                        AutoHeight = true,
                        CloseOnOverlayClick = false
                    });
            });

            modalStatusLabel = UI.CreateText(content, new TextOptions
            {
                Text = "Modal result: none yet",
                FontSize = 13,
                Color = new Color(0.85f, 0.85f, 0.85f)
            });
        }

        /// <summary>
        /// Example of the library's lightweight table-cell helper approach.
        /// Good enough for small dashboards, intentionally not pretending to be a full data grid.
        /// </summary>
        private static void BuildTablesSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Tables & Columns", false);
            Transform content = foldout.Content.transform;

            UI.CreateText(content, new TextOptions { Text = "Simple inventory-style table (ImGui Tables-inspired):", FontSize = 24, AutoHeight = true });
            GameObject headerRow = CreateHorizontalLayout(content, "TblHeader", 24f);
            TableCellOptions headerOpts = new() { Bold = true, BackgroundColor = new Color(0.26f, 0.26f, 0.26f), AutoHeight = true };
            UI.CreateTableCell(headerRow.transform, "Item", headerOpts);
            UI.CreateTableCell(headerRow.transform, "Type", headerOpts);
            UI.CreateTableCell(headerRow.transform, "Lvl", headerOpts);
            UI.CreateTableCell(headerRow.transform, "Value", headerOpts);

            string[,] rows =
            {
                { "Falstead Blade", "Weapon", "12", "1,240" },
                { "Plague Hood", "Armor", "8", "860" },
                { "Fallen Ember", "Material", "-", "95" },
                { "Health Draught", "Consumable", "-", "45" }
            };

            for (int r = 0; r < rows.GetLength(0); r++)
            {
                GameObject row = CreateHorizontalLayout(content, "TblRow" + r, 22f);
                UI.CreateTableCell(row.transform, rows[r, 0]);
                UI.CreateTableCell(row.transform, rows[r, 1]);
                UI.CreateTableCell(row.transform, rows[r, 2]);
                UI.CreateTableCell(row.transform, rows[r, 3]);
            }
        }

        /// <summary>
        /// Demonstrates progress bars that get driven from OnUpdate.
        /// </summary>
        private void BuildProgressSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Progress Bars & Status", false);
            Transform content = foldout.Content.transform;

            UI.CreateText(content, new TextOptions { Text = "Animated bars similar to ImGui ProgressBar examples:", FontSize = 24, AutoHeight = true });
            demoProgressA = UI.CreateProgressBar(content, new ProgressBarOptions { Height = 22f, FillColor = new Color(0.35f, 0.8f, 1f, 1f), Tooltip = "Sine wave animation" });
            demoProgressB = UI.CreateProgressBar(content, new ProgressBarOptions { Height = 22f, FillColor = new Color(0.95f, 0.7f, 0.25f, 1f), Tooltip = "Ping-pong animation" });
        }

        /// <summary>
        /// Small interactive example built from existing widgets instead of a dedicated color-picker control.
        /// Useful as a reminder that the library pieces can be combined into higher-level tools easily.
        /// </summary>
        private void BuildInteractiveSection(Transform parent)
        {
            UIFoldoutHandle foldout = UI.CreateFoldout(parent, "Interactive: RGB Color Picker", false);
            Transform content = foldout.Content.transform;

            // Build the preview box manually to show how library widgets and raw Unity objects can be mixed freely.
            GameObject previewObj = new("ColorPreview");
            UI.SetParentSafe(previewObj.transform, content);
            LayoutElement le = previewObj.AddComponent<LayoutElement>();
            le.minHeight = 58f;
            le.preferredHeight = 58f;
            colorPreviewImage = previewObj.AddComponent<Image>();
            colorPreviewImage.color = new Color(colorR, colorG, colorB, 1f);

            void UpdateColor()
            {
                if (colorPreviewImage != null)
                    colorPreviewImage.color = new Color(colorR, colorG, colorB, 1f);
            }

            CreateSpace(content, 4f);
            UI.CreateLabeledSlider(content, "R", new Color(0.95f, 0.2f, 0.2f, 1f), 0f, 1f, colorR, val => { colorR = val; UpdateColor(); });
            UI.CreateLabeledSlider(content, "G", new Color(0.2f, 0.95f, 0.2f, 1f), 0f, 1f, colorG, val => { colorG = val; UpdateColor(); });
            UI.CreateLabeledSlider(content, "B", new Color(0.25f, 0.5f, 1f, 1f), 0f, 1f, colorB, val => { colorB = val; UpdateColor(); });
        }

        /// <summary>
        /// Keeps tree node selection exclusive for the demo and updates the status text.
        /// </summary>
        private void SelectTreeNode(UITreeNodeHandle node)
        {
            if (selectedTreeNode != null && selectedTreeNode != node)
                UI.SetTreeNodeSelected(selectedTreeNode, false);

            selectedTreeNode = node;
            UI.SetTreeNodeSelected(node, true);
            treeStatusLabel?.SetText($"Selected tree node: {node.Title}");
        }

        /// <summary>
        /// Central place for keeping the button-style and radio-style mode selectors in sync.
        /// </summary>
        private void RefreshSelectionStateVisuals()
        {
            UI.SetButtonSelectedVisual(modeEasyBtn, selectedMode == 0);
            UI.SetButtonSelectedVisual(modeNormalBtn, selectedMode == 1);
            UI.SetButtonSelectedVisual(modeHardBtn, selectedMode == 2);
            UI.SetRadioSelectedVisual(radioEasy, selectedMode == 0);
            UI.SetRadioSelectedVisual(radioNormal, selectedMode == 1);
            UI.SetRadioSelectedVisual(radioHard, selectedMode == 2);
        }

        /// <summary>
        /// Tiny utility spacer used throughout the demo to separate groups without creating a custom widget.
        /// </summary>
        private static void CreateSpace(Transform parent, float height)
        {
            GameObject space = new("Space");
            UI.SetParentSafe(space.transform, parent);
            LayoutElement le = space.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;
        }

        /// <summary>
        /// Convenience helper for one-off horizontal rows in the demo.
        /// This shows the intended way to mix the library with raw Unity layout when needed.
        /// </summary>
        private static GameObject CreateHorizontalLayout(Transform parent, string name, float height)
        {
            GameObject row = new(name);
            UI.SetParentSafe(row.transform, parent);

            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = -1f;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 1f;

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlHeight = true;
            hlg.childControlWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            // Rows in the demo keep a compact minimum height, but they are allowed to grow if one
            // of the children reports a taller preferred height after wrapping.
            ContentSizeFitter fitter = row.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return row;
        }
    }
}
