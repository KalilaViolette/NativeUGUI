NativeUGUI API README
====================

This document is based on the current NativeUGUI.cs source attached in this chat.
It is meant to be a practical API reference for modders using the library in No Rest for the Wicked.

Overview
--------
NativeUGUI is a retained-mode wrapper around Unity UGUI. The goal is to hide the repetitive setup work
(parenting, layout groups, colors, event wiring, default sprites, helper images, and common widget plumbing)
so mod code can focus on behavior instead of raw UI setup.

The library follows a simple pattern:
- Create widgets through the static NativeUGUI.UI factory methods.
- Configure them with the corresponding *Options class.
- Keep the returned handle if you need to update the widget later.

Namespace
---------
All public types live under:

    using NativeUGUI;

Bootstrapping
-------------
In a typical mod, start by making sure an EventSystem exists, then create a canvas once.

Example:

    UI.EnsureEventSystem();
    Canvas canvas = UI.CreateCanvas();
    UIWindow window = UI.CreateWindow(canvas.transform, new WindowOptions
    {
        Title = "My Mod",
        Size = new Vector2(520f, 360f)
    });

Most widgets are then created under either:
- window.ScrollView.Content for vertically stacked window content
- another layout/container transform you created earlier

Core Design Notes
-----------------
- The library is retained-mode. Widgets are real Unity objects, not immediate-mode draw calls.
- Most factory methods return a handle type so you can keep references to the important runtime pieces.
- Most option classes expose safe defaults, so the simplest path is to override only what you actually need.
- The library tries to keep the common case short while still exposing the underlying components when you need them.

Public Handle Types
-------------------
These are the main runtime handles returned by the library.

UIWindow
- Top-level movable/resizable window.
- Important properties:
  - Root
  - Header
  - Title
  - Body
  - ScrollView
  - MinimizeButton
  - CloseButton
  - ResizeHandle
  - Options
  - IsCollapsed
  - ExpandedSize
- Important methods:
  - ToggleCollapsed()
  - SetCollapsed(bool collapsed)
  - Destroy()

UIScrollViewHandle
- Bundle for a scroll view created by the library.
- Exposes Root, ScrollRect, Viewport, Content, Scrollbar, and ScrollbarRoot.

UITextHandle
- Wraps a text object.
- Exposes Root, Text, and optional Underline.
- Convenience methods:
  - SetText(string value)
  - SetColor(Color color)

UIButtonHandle
- Exposes Root, Button, Background, and Label.

UIToggleHandle
- Exposes Root, Toggle, Box, Check, and Label.

UIRadioHandle
- Exposes Root, Button, Ring, Dot, Label, and Options.
- Note: the library does not force radio grouping rules. Group behavior is up to the caller.

UISliderHandle
- Exposes Root, Slider, Track, Fill, Handle, and optional ValueLabel.

UIInputHandle
- Exposes Root, Input, Background, ValueText, and Placeholder.

UIProgressBarHandle
- Exposes Root, Background, Fill, and Overlay.

UIFoldoutHandle
- Exposes Root, HeaderButton, HeaderLabel, Content, Title, Options, and IsOpen.
- Convenience methods:
  - Toggle()
  - SetOpen(bool open)

UITabBarHandle
- Handle for a tab bar plus its pages.
- Use with CreateTabBar, CreateTabPage, and SetTabSelectedIndex.

UIDropdownHandle
- Handle for the dropdown / combo-style widget.
- Use with CreateDropdown, SetDropdownItems, and SetDropdownSelectedIndex.

UIRangeSliderHandle
- Handle for the two-handle range slider.
- Use with CreateRangeSlider and SetRangeSliderValues.

UITreeNodeHandle
- Handle for a tree node / hierarchy entry.
- Use with CreateTreeNode, SetTreeNodeOpen, and SetTreeNodeSelected.

UIContextMenuItem
- Describes one menu item for a context menu.
- Used when creating or attaching context menus.

UIContextMenuHandle
- Handle for a context menu instance.
- Use with CreateContextMenu, SetContextMenuItems, ShowContextMenu, HideContextMenu, and AttachContextMenu.

UIModalAction
- Describes one button/action in a modal dialog.
- Used with CreateModal.

UIModalHandle
- Handle for a modal instance.
- Use with CreateModal and CloseModal.

Public Factory Methods
----------------------
Below is the public API exposed by the static UI class.

Infrastructure
~~~~~~~~~~~~~~

DefaultFont
- The font used by the library when no custom font is supplied.
- Falls back to Unity built-in Arial, then to any loaded font if needed.

DefaultCircleSprite
- Helper sprite used by circular controls such as radio buttons when no custom sprite is supplied.

void EnsureEventSystem()
- Ensures an EventSystem exists in the scene.
- Safe to call during UI initialization.

Canvas CreateCanvas(string name = "NativeUGUI_Canvas", int sortingOrder = 9999)
- Creates a screen-space overlay canvas with a GraphicRaycaster and CanvasScaler.

Layout / Windowing
~~~~~~~~~~~~~~~~~~

UIWindow CreateWindow(Transform parent, WindowOptions? options = null, Action? onClose = null)
- Creates a full library window with:
  - header
  - title
  - optional minimize button
  - optional close button
  - body area
  - built-in scroll view
  - optional resize handle
- The returned UIWindow is the usual root handle for a complete menu.

void AddDragBehavior(GameObject targetObject, RectTransform panel, bool ignoreInteractiveChildren = false)
- Adds drag behavior to a target object that moves a panel.

void SetParentSafe(Transform child, Transform parent)
- Safe wrapper for parenting in the current Il2Cpp/Unity environment.
- Use this instead of calling the stripped SetParent overload yourself.

Text / Buttons / Toggles
~~~~~~~~~~~~~~~~~~~~~~~~

UITextHandle CreateText(Transform parent, TextOptions? options = null)
- Creates a label or text block.
- Supports wrapped text, stretch-to-parent, auto height, underline, and alignment settings.

UIButtonHandle CreateButton(Transform parent, string text, Action? onClick = null, ButtonOptions? options = null)
- Creates a button with background image + label.

UIToggleHandle CreateToggle(Transform parent, string label, bool defaultValue, Action<bool>? onChanged = null, ToggleOptions? options = null)
- Creates a checkbox-style toggle.

UIRadioHandle CreateRadioButton(Transform parent, string label, bool selected, Action? onClick = null, RadioOptions? options = null)
- Creates a radio-style control.
- The library draws the ring/dot visuals for you.
- Selection coordination across multiple radios is still owned by the caller.

void SetRadioSelectedVisual(UIRadioHandle? radio, bool selected)
- Updates the visual selected state of a radio button handle.

void SetButtonSelectedVisual(UIButtonHandle? button, bool selected, SelectionColors? colors = null)
- Applies selected/unselected visuals to a button.
- Used heavily by tabs and similar stateful button rows.

Sliders / Input / Progress
~~~~~~~~~~~~~~~~~~~~~~~~~~

UISliderHandle CreateSlider(Transform parent, float min, float max, float value, Action<float>? onChanged = null, SliderOptions? options = null)
- Creates a standard single-value slider.

UISliderHandle CreateLabeledSlider(Transform parent, string label, Color fillColor, float min, float max, float value, Action<float>? onChanged = null, LabeledSliderOptions? options = null)
- Creates a row with a label plus a slider.

UIInputHandle CreateInputField(Transform parent, string defaultValue, string placeholder, Action<string>? onChanged = null, InputOptions? options = null)
- Creates a standard Unity InputField wrapped in library styling.

UIProgressBarHandle CreateProgressBar(Transform parent, ProgressBarOptions? options = null)
- Creates a progress bar with optional overlay text.

void SetProgressBarValue(UIProgressBarHandle bar, float value, string? overlayText = null)
- Updates fill amount and optional overlay label.

Foldouts / Scroll / Table Cells
~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

UIFoldoutHandle CreateFoldout(Transform parent, string title, bool defaultOpen = false, FoldoutOptions? options = null)
- Creates a foldout with a clickable header and a content container.

UIScrollViewHandle CreateScrollView(Transform parent, ScrollViewOptions? options = null)
- Creates a scroll view with viewport, content root, and scrollbar.

GameObject CreateTableCell(Transform parent, string text, TableCellOptions? options = null)
- Creates a styled table-like cell.
- Good for lightweight tables and structured rows.

Tooltips
~~~~~~~~

void ShowTooltip(string text, PointerEventData ped)
void HideTooltip()
void AttachTooltip(GameObject target, string? tooltipText)
- Simple built-in tooltip helpers.
- AttachTooltip is the normal entry point.

Tabs
~~~~

UITabBarHandle CreateTabBar(Transform parent, TabBarOptions? options = null)
- Creates a tab header row plus a content area.

GameObject CreateTabPage(UITabBarHandle tabBar, string label, bool selectAfterAdd = false)
- Adds a new tab page to a tab bar and returns the page object to build into.

void SetTabSelectedIndex(UITabBarHandle tabBar, int index)
- Switches the active tab.

Dropdown / Combo Widget
~~~~~~~~~~~~~~~~~~~~~~~

UIDropdownHandle CreateDropdown(Transform parent, IList<string> items, int selectedIndex = 0, Action<int, string>? onChanged = null, DropdownOptions? options = null)
- Creates a combo-style dropdown widget.
- Intended for selectable item lists where the user opens a popup and picks one item.

void SetDropdownItems(UIDropdownHandle handle, IList<string> items, bool preserveSelection = true)
- Replaces the item list at runtime.

void SetDropdownSelectedIndex(UIDropdownHandle handle, int selectedIndex, bool invokeCallback = true)
- Changes the selection programmatically.

Range Slider
~~~~~~~~~~~~

UIRangeSliderHandle CreateRangeSlider(Transform parent, float min, float max, float lowerValue, float upperValue, Action<float, float>? onChanged = null, RangeSliderOptions? options = null)
- Creates a two-handle range slider for min/max style selection.

void SetRangeSliderValues(UIRangeSliderHandle handle, float lowerValue, float upperValue, bool invokeCallback = true)
- Updates the lower and upper values programmatically.

Tree Nodes / Hierarchies
~~~~~~~~~~~~~~~~~~~~~~~~

UITreeNodeHandle CreateTreeNode(Transform parent, string title, int depth = 0, bool defaultOpen = false, bool selected = false, bool isLeaf = false, Action<UITreeNodeHandle>? onClick = null, TreeNodeOptions? options = null)
- Creates a tree node with indentation and optional leaf behavior.

void SetTreeNodeOpen(UITreeNodeHandle handle, bool open)
- Opens or closes a tree node.

void SetTreeNodeSelected(UITreeNodeHandle handle, bool selected)
- Updates tree selection visuals.

Context Menus / Popups
~~~~~~~~~~~~~~~~~~~~~~

UIContextMenuHandle CreateContextMenu(Transform parent, IList<UIContextMenuItem> items, ContextMenuOptions? options = null)
- Creates a context menu instance that can be shown on demand.

void SetContextMenuItems(UIContextMenuHandle handle, IList<UIContextMenuItem> items)
- Replaces context menu items at runtime.

void AttachContextMenu(GameObject target, IList<UIContextMenuItem> items, ContextMenuOptions? options = null)
- Wires a target object so it opens a context menu on interaction.

void ShowContextMenu(UIContextMenuHandle handle, Vector2 screenPosition)
- Shows an existing menu at a screen position.

void HideContextMenu(UIContextMenuHandle handle)
- Hides an existing menu.

Modals
~~~~~~

UIModalHandle CreateModal(Transform parent, string title, string message, IList<UIModalAction> actions, ModalOptions? options = null)
- Creates a blocking modal overlay with one or more action buttons.

void CloseModal(UIModalHandle handle)
- Closes an existing modal.

Option Classes
--------------
Each widget type has a matching options object. The options are where you control layout, color, text size,
sprites, spacing, and behavior. In most cases you can start with defaults and override only a handful of values.

WindowOptions
- Controls title, size, min size, anchor/pivot, initial position, panel colors, header colors, draggable behavior,
  collapse/resize support, header buttons, padding, scrollbar setup, and resize handle styling.

TextOptions
- Controls text content, font, size, color, opacity, bold/italic/underline, rich text, wrapping, auto height,
  alignment, stretch-to-parent behavior, and offsets.

ButtonOptions
- Controls button height, width rules, font styling, background color/sprite, text color, and tooltip.

ToggleOptions
- Controls row height, checkbox size, padding, gap, text colors, checked/unchecked colors, sprites, and tooltip.

RadioOptions
- Controls row height, ring size, padding, gap, text colors, selected colors, ring/dot sprites, and tooltip.

SliderOptions
- Controls track thickness, handle size, colors/sprites, whole-number mode, optional value label, format string,
  and tooltip.

LabeledSliderOptions
- Controls label width, label styling, spacing, optional value label, value format, nested SliderOptions, and tooltip.

InputOptions
- Controls height, font, background, text colors, placeholder color, padding, caret width, character limit,
  multiline mode, and tooltip.

ProgressBarOptions
- Controls bar height, default value, background/fill colors, overlay text and styling, and tooltip.

TableCellOptions
- Controls cell height, width rules, font, bold, text color, background, alignment, and horizontal padding.

FoldoutOptions
- Controls header height, font, header colors, indentation, padding, spacing, and the open/closed prefixes.

ScrollViewOptions
- Controls scroll sensitivity, inertia, scrollbar width/spacing, scrollbar reserves, viewport padding,
  content spacing, and scrollbar colors.

TabBarOptions
- Controls header height, content min height, spacing, font size, header/content background colors,
  selection colors, and optional ButtonOptions for tab buttons.

DropdownOptions
- Controls overall size, width rules, font size, text/background colors, popup background, item colors,
  selected item colors, and related dropdown presentation.

RangeSliderOptions
- Controls height, track thickness, handle sizes and colors, value label behavior, value formatting,
  min gap, whole-number mode, and tooltip.

TreeNodeOptions
- Controls header height, font size, base/depth indentation, child indent offset, padding, spacing,
  selected/unselected colors, prefixes, click-to-select behavior, and tooltip.

ContextMenuOptions
- Controls minimum width, item height, spacing, font size, colors for enabled/disabled states, and popup offset.

ModalOptions
- Controls modal size, overlay color, panel color, title/message colors, font sizes, padding, button height,
  button spacing, and whether clicking the overlay should close the modal.

SelectionColors
- Shared helper for selected vs unselected button-like visuals.
- Used by tabs and can also be reused anywhere you want selected-state button styling.

Usage Patterns
--------------
1) Build a basic window

    UI.EnsureEventSystem();
    Canvas canvas = UI.CreateCanvas();
    UIWindow window = UI.CreateWindow(canvas.transform, new WindowOptions
    {
        Title = "Example Menu",
        Size = new Vector2(560f, 420f)
    });

2) Add basic content to the window

    UI.CreateText(window.ScrollView.Content, new TextOptions
    {
        Text = "NativeUGUI quick start",
        FontSize = 18,
        Bold = true,
        Wrap = false
    });

    UI.CreateButton(window.ScrollView.Content, "Do Something", () =>
    {
        Debug.Log("Clicked");
    });

    UI.CreateToggle(window.ScrollView.Content, "Enable feature", true, value =>
    {
        Debug.Log($"Toggle: {value}");
    });

3) Build tabs

    UITabBarHandle tabs = UI.CreateTabBar(window.ScrollView.Content);
    GameObject generalPage = UI.CreateTabPage(tabs, "General", selectAfterAdd: true);
    GameObject advancedPage = UI.CreateTabPage(tabs, "Advanced");

    UI.CreateText(generalPage.transform, new TextOptions { Text = "General settings" });
    UI.CreateText(advancedPage.transform, new TextOptions { Text = "Advanced settings" });

4) Build a dropdown

    UIDropdownHandle dropdown = UI.CreateDropdown(
        window.ScrollView.Content,
        new List<string> { "Low", "Medium", "High" },
        selectedIndex: 1,
        onChanged: (index, item) => Debug.Log($"Selected: {index} / {item}")
    );

    UI.SetDropdownSelectedIndex(dropdown, 2);

5) Build a range slider

    UIRangeSliderHandle range = UI.CreateRangeSlider(
        window.ScrollView.Content,
        min: 1f,
        max: 50f,
        lowerValue: 10f,
        upperValue: 30f,
        onChanged: (low, high) => Debug.Log($"Range: {low} - {high}")
    );

6) Build a modal

    IList<UIModalAction> actions = new List<UIModalAction>
    {
        new UIModalAction("Cancel", null),
        new UIModalAction("Confirm", () => Debug.Log("Confirmed"))
    };

    UIModalHandle modal = UI.CreateModal(
        canvas.transform,
        "Delete save?",
        "This action cannot be undone.",
        actions
    );

7) Attach a context menu

    IList<UIContextMenuItem> menuItems = new List<UIContextMenuItem>
    {
        new UIContextMenuItem("Refresh", () => Debug.Log("Refresh")),
        new UIContextMenuItem("Delete", () => Debug.Log("Delete"))
    };

    UIButtonHandle button = UI.CreateButton(window.ScrollView.Content, "Right-click me");
    UI.AttachContextMenu(button.Root, menuItems);

Gotchas and Practical Notes
---------------------------
- Call EnsureEventSystem before relying on interactive UI if your scene may not already have one.
- CreateCanvas gives you a screen-space overlay canvas, which is usually the easiest path for mod UI.
- Use SetParentSafe instead of relying on stripped SetParent overloads directly in this environment.
- Radio buttons are visual controls only. If you want true single-selection radio groups, manage that in your own code.
- The returned handles are meant to be kept. Do not be afraid to store them on your mod class.
- For complete menus, build under window.ScrollView.Content unless you intentionally want custom container structure.
- Tooltips, context menus, and modals are all real runtime objects. They are not just visual styles layered on normal controls.
- If you only need lightweight table-like rows, CreateTableCell is usually enough. It is not meant to be a full data-grid replacement.

Suggested Workflow for Modders
------------------------------
- Start with a window.
- Add sections with text labels and foldouts.
- Add normal controls first: buttons, toggles, sliders, input fields.
- Add advanced controls where they actually help: tabs, dropdowns, context menus, range sliders, tree nodes, modals.
- Keep the handle references you need for runtime updates.
- Use the demo project as the quickest reference for practical widget composition.

At-a-Glance Feature List
------------------------
Current library surface includes:
- Windows with header, scroll body, minimize, close, and resize support
- Text labels and wrapped text blocks
- Buttons
- Checkboxes
- Radio buttons
- Standard sliders
- Labeled sliders
- Input fields
- Progress bars
- Foldouts
- Scroll views
- Lightweight table cells
- Tooltips
- Drag behavior helper
- Safe parenting helper
- Tabs and tab bars
- Dropdown / combo-style selection
- Two-handle range sliders
- Tree nodes / hierarchies
- Context menus
- Modal dialogs
- Selected/unselected visual helpers

End of document.
