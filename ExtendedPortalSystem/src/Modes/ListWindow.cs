using Jotunn.Managers;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// The window of list mode: the portal's name, the portal it leads to (chosen from a list of all
    /// the other portals), a "Default portal" tick and a button that shows the chosen portal on the map.
    /// </summary>
    internal sealed class ListWindow
    {
        // The one window of the mod (created on first use).
        internal static readonly ListWindow Instance = new ListWindow();

        private const float TextPadding = 60f;    // left padding + arrow/scroll bar: not available to a list caption
        private const float MinWidth = 700f;      // the window never gets narrower than this
        // Measures of the window, in canvas units.
        private const float Height = 285f;
        private const float Margin = 22f;
        private const float RowHeight = 34f;
        private const float LabelGap = 12f;       // space between a caption and the field next to it
        private const float MinFieldWidth = 360f; // the fields never get narrower than this
        private const float ButtonWidth = 190f;

        private float _listTextWidth;             // the width a destination caption may take
        private bool _closing;
        private GameObject _window;
        private InputField _nameField;
        private Dropdown _destinationList;
        private GameObject _mapButton;
        private Toggle _defaultTick;

        private PortalRecord _portal;
        private PortalRecord _destination;
        private readonly List<PortalRecord> _choices = new List<PortalRecord>(); // index 0 is "no destination"

        internal bool IsOpen => _window != null && _window.activeSelf;

        // ---- Opening, closing ----------------------------------------------------------------------

        /// <summary>Opens the window for a portal. False when there is no screen to show it on.</summary>
        internal bool Show(TeleportWorld portal)
        {
            // There is nothing to show on a dedicated server, or for a portal that has no network data yet.
            if (GUIManager.IsHeadless() || portal.m_nview == null || !portal.m_nview.IsValid()) { return false; }
            if (!Build()) { return false; }

            ZDO zdo = portal.m_nview.GetZDO();
            // The record of the portal from the list; a portal that is not in the list yet is described from its own data.
            _portal = PortalDirectory.At(zdo.GetPosition()) ?? new PortalRecord
            {
                Position = zdo.GetPosition(),
                Yaw = zdo.GetRotation().eulerAngles.y,
                PrefabHash = zdo.m_prefab,
                Name = zdo.GetString("tag")
            };
            ListMode.TryGetDestination(portal, out _destination);

            _nameField.text = _portal.Name;
            // 0 means no limit; 10 is the limit of the game.
            _nameField.characterLimit = GeneralSettings.RemoveNameLengthLimit.Value ? 0 : 10;
            _defaultTick.isOn = ListMode.IsDefault(_portal);

            FillList();
            SetOpen(true);
            return true;
        }

        /// <summary>Shows or hides the window. While it is open the game does not read the keyboard and mouse (GUIManager.BlockInput).</summary>
        private void SetOpen(bool open)
        {
            if (open) { _closing = false; }
            GUIManager.BlockInput(open);
            _window.SetActive(open);
            if (open) { ExtendedPortalSystemPlugin.Instance.StartCoroutine(FocusName()); }
        }

        /// <summary>Waits a frame (the window must be on screen first), then puts the cursor in the name box.</summary>
        private IEnumerator FocusName()
        {
            yield return null;
            if (_nameField != null) { _nameField.ActivateInputField(); }
        }

        // Closed a moment later, so the key that closed the window is not also read by the game.
        private void Close()
        {
            _closing = true;
            ExtendedPortalSystemPlugin.Instance.StartCoroutine(CloseSoon());
        }

        /// <summary>Hides the window after a short pause (see Close).</summary>
        private IEnumerator CloseSoon()
        {
            yield return new WaitForSeconds(0.1f);
            if (_window != null) { SetOpen(false); }
        }

        /// <summary>Called every frame by the plugin: Escape closes, Enter applies the changes and closes.</summary>
        internal void Tick()
        {
            if (!IsOpen || _closing) { return; }

            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); }
            else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                     && !IsDestinationListOpen())  // with the list open, Enter chooses the highlighted row
            {
                Confirm();
            }
        }

        // The drop-down creates a child object called "Dropdown List" while its rows are shown.
        private bool IsDestinationListOpen()
        {
            Transform shown = _destinationList != null ? _destinationList.transform.Find("Dropdown List") : null;
            return shown != null && shown.gameObject.activeInHierarchy;
        }

        // ---- What the buttons do -----------------------------------------------------------------------

        /// <summary>Apply: remembers whether this portal is the default one, tells the server the new name and destination, and closes the window.</summary>
        private void Confirm()
        {
            if (_defaultTick.isOn) { GeneralSettings.DefaultPortal.Value = _portal.Position; }
            else if (ListMode.IsDefault(_portal)) { GeneralSettings.DefaultPortal.Value = Vector3.zero; }

            PortalDirectory.RequestChange(
                _portal.Position,
                _nameField.text,
                _destination != null,
                _destination != null ? _destination.Position : Vector3.zero);
            Close();
        }

        /// <summary>Opens the map on the chosen destination (the "Show on map" button), then closes the window.</summary>
        private void ShowChosenOnMap()
        {
            if (_destination != null) { ListMode.ShowOnMap(_destination); }
            Close();
        }

        // ---- The list of destinations ---------------------------------------------------------------------

        /// <summary>
        /// Fills the drop-down with the other portals, sorted by name, each with its colour tag and distance; the first entry is "no destination".
        /// The row of the current destination is selected.
        /// </summary>
        private void FillList()
        {
            _destinationList.onValueChanged.RemoveAllListeners();
            _destinationList.ClearOptions();
            _choices.Clear();

            // The first choice is "no destination", which is a null record.
            _choices.Add(null);
            List<string> captions = new List<string> { Localization.instance.Localize("$EPS_portal_target_none") };

            int selected = 0;
            foreach (PortalRecord other in PortalDirectory.Records
                         // A portal cannot lead to itself, so it is left out of its own list.
                         .Where(r => (r.Position - _portal.Position).sqrMagnitude > 0.25f)
                         // Sorted by name, letter case ignored, in the language of the player.
                         .OrderBy(r => r.Name, System.StringComparer.CurrentCultureIgnoreCase))
            {
                // The current destination is the selected row.
                if (_destination != null && other == _destination) { selected = _choices.Count; }
                _choices.Add(other);
                captions.Add(FitCaption(ListMode.ColourTag(other), other.ShownName, DistanceText(other)));
            }

            _destinationList.AddOptions(captions);
            _destinationList.value = selected;
            _destinationList.RefreshShownValue();
            UpdateMapButton();

            _destinationList.onValueChanged.AddListener(index =>
            {
                _destination = index >= 0 && index < _choices.Count ? _choices[index] : null;
                UpdateMapButton();
            });
        }

        // A caption that is too long for the field loses the end of the name, never its distance:
        // "very long portal na... (8 m)".
        private string FitCaption(string prefix, string name, string suffix)
        {
            if (_listTextWidth <= 0f || MeasureWidth(prefix + name + suffix) <= _listTextWidth) { return prefix + name + suffix; }

            int kept = 0;
            int high = name.Length;
            while (kept < high)
            {
                int middle = (kept + high + 1) / 2;
                if (MeasureWidth(prefix + name.Substring(0, middle).TrimEnd() + "..." + suffix) <= _listTextWidth) { kept = middle; }
                else { high = middle - 1; }
            }
            return prefix + name.Substring(0, kept).TrimEnd() + "..." + suffix;
        }

        // The width of a caption in canvas units, as the drop-down's own text would draw it on one line.
        private float MeasureWidth(string markup)
        {
            Text sample = _destinationList.captionText;
            TextGenerationSettings settings = sample.GetGenerationSettings(Vector2.zero);
            settings.scaleFactor = 1f;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.generateOutOfBounds = true;
            return sample.cachedTextGeneratorForLayout.GetPreferredWidth(markup, settings);
        }

        /// <summary>The distance to another portal as text ("(150 m)", "(2.4 km)"); empty when the config hides distances.</summary>
        private string DistanceText(PortalRecord other)
        {
            if (GeneralSettings.HidePortalDistance.Value) { return ""; }

            float metres = Vector3.Distance(_portal.Position, other.Position);
            return metres >= 1000f ? $"  ({metres / 1000f:0.0} km)" : $"  ({(int)metres} m)";
        }

        /// <summary>The "Show on map" button is shown when a destination is chosen, the config allows it and the world has not switched the map off.</summary>
        private void UpdateMapButton()
        {
            bool allowed = _destination != null
                           && !GeneralSettings.PingMapDisabled.Value
                           && !ZoneSystem.instance.GetGlobalKey("nomap");
            _mapButton.SetActive(allowed);
        }

        // ---- Building the window --------------------------------------------------------------------------

        /// <summary>Creates the window and all its parts once (title, name box, destination list, tick, buttons). False when the game's interface layer is not there.</summary>
        private bool Build()
        {
            if (_window != null) { return true; }

            if (GUIManager.CustomGUIFront == null)
            {
                Log.Error("The game's front interface layer was not found; the portal window cannot be shown.");
                return false;
            }

            _window = GUIManager.Instance.CreateWoodpanel(
                parent: GUIManager.CustomGUIFront.transform,
                anchorMin: new Vector2(0.5f, 0.5f),
                anchorMax: new Vector2(0.5f, 0.5f),
                position: Vector2.zero,
                width: MinWidth,
                height: Height,
                draggable: false);
            _window.name = "ExtendedPortalSystem_Window";

            Text title = Label("$EPS_portal_title", 0f, -16f, MinWidth, 46f, 30, bold: true, centre: true);
            Text tagCaption = Label("$EPS_portal_tag", Margin, -70f, 100f, RowHeight, 18);
            Text targetCaption = Label("$EPS_portal_target", Margin, -114f, 100f, RowHeight, 18);
            Text defaultCaption = Label("$EPS_portal_default", Margin, -158f, 100f, RowHeight, 18);

            // Every field starts right after its own caption and is stretched to the window's right edge.
            // The window grows only if a caption is so wide (long translation) that its field would
            // get narrower than MinFieldWidth.
            float tagLeft = Margin + Mathf.Ceil(tagCaption.preferredWidth) + LabelGap;
            float targetLeft = Margin + Mathf.Ceil(targetCaption.preferredWidth) + LabelGap;
            float defaultLeft = Margin + Mathf.Ceil(defaultCaption.preferredWidth) + LabelGap;
            float windowWidth = Mathf.Max(MinWidth, Mathf.Max(tagLeft, targetLeft) + MinFieldWidth + Margin);

            _window.GetComponent<RectTransform>().sizeDelta = new Vector2(windowWidth, Height);
            _listTextWidth = windowWidth - targetLeft - Margin - TextPadding;
            Stretch(title.gameObject, 0f, -16f, 0f, 46f);
            FitWidth(tagCaption, tagLeft - Margin - LabelGap);
            FitWidth(targetCaption, targetLeft - Margin - LabelGap);
            FitWidth(defaultCaption, defaultLeft - Margin - LabelGap);

            GameObject name = GUIManager.Instance.CreateInputField(
                parent: _window.transform,
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                position: Vector2.zero,
                contentType: InputField.ContentType.Standard,
                placeholderText: Localization.instance.Localize("$chat_entertext"),
                fontSize: 18, width: MinFieldWidth, height: RowHeight);
            Stretch(name, tagLeft, -70f, Margin, RowHeight);
            _nameField = name.GetComponent<InputField>();

            GameObject list = GUIManager.Instance.CreateDropDown(
                parent: _window.transform,
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                position: Vector2.zero,
                fontSize: 18, width: MinFieldWidth, height: RowHeight);
            Stretch(list, targetLeft, -114f, Margin, RowHeight);
            _destinationList = list.GetComponent<Dropdown>();
            PrepareDropdownList(_destinationList);

            // The tick follows its caption; the map button is pinned to the right edge.
            GameObject tick = GUIManager.Instance.CreateToggle(parent: _window.transform, width: 26f, height: 26f);
            Place(tick, defaultLeft, -162f, 26f, 26f);
            _defaultTick = tick.GetComponent<Toggle>();

            _mapButton = GUIManager.Instance.CreateButton(
                text: Localization.instance.Localize("$EPS_portal_showonmap"),
                parent: _window.transform,
                anchorMin: new Vector2(1f, 1f), anchorMax: new Vector2(1f, 1f),
                position: Vector2.zero, width: ButtonWidth, height: RowHeight);
            RectTransform mapRect = _mapButton.GetComponent<RectTransform>();
            mapRect.anchorMin = mapRect.anchorMax = new Vector2(1f, 1f);
            mapRect.pivot = new Vector2(1f, 1f);
            mapRect.sizeDelta = new Vector2(ButtonWidth, RowHeight);
            mapRect.anchoredPosition = new Vector2(-Margin, -158f);
            _mapButton.GetComponent<Button>().onClick.AddListener(ShowChosenOnMap);

            AddBottomButton("$menu_ok", Margin, Confirm);
            AddBottomButton("$menu_cancel", Margin + 120f + 20f, Close);

            _window.SetActive(false);
            return true;
        }

        // "fromRight" is the distance from the window's right edge to the button's right edge.
        private void AddBottomButton(string token, float fromRight, UnityEngine.Events.UnityAction onClick)
        {
            GameObject button = GUIManager.Instance.CreateButton(
                text: Localization.instance.Localize(token),
                parent: _window.transform,
                anchorMin: new Vector2(1f, 0f), anchorMax: new Vector2(1f, 0f),
                position: Vector2.zero, width: 120f, height: 46f);

            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(120f, 46f);
            rect.anchoredPosition = new Vector2(-fromRight, Margin);
            button.GetComponent<Button>().onClick.AddListener(onClick);
        }

        /// <summary>Creates a text label of the window from a localization token: the game's orange serif font, with an outline, at the given place and size.</summary>
        private Text Label(string token, float left, float top, float width, float height, int size, bool bold = false, bool centre = false)
        {
            GameObject label = GUIManager.Instance.CreateText(
                text: Localization.instance.Localize(token),
                parent: _window.transform,
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                position: Vector2.zero,
                font: bold ? GUIManager.Instance.AveriaSerifBold : GUIManager.Instance.AveriaSerif,
                fontSize: size,
                color: GUIManager.Instance.ValheimOrange,
                outline: true, outlineColor: Color.black,
                width: width, height: height, addContentSizeFitter: false);

            Place(label, left, top, width, height);
            Text text = label.GetComponent<Text>();
            text.alignment = centre ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        // With many portals the drop-down list scrolls, and its rows must be clicked exactly where they
        // are drawn. A caption text that is taller than its row, or wraps onto a second line, would catch
        // clicks meant for the row above, so the captions stay on one line and take no clicks themselves;
        // the row (its own transparent area plus everything else in it) takes them instead.
        private static void PrepareDropdownList(Dropdown dropdown)
        {

            // The chosen caption shown in the closed list: one line, stretched over the whole field
            // (up to the arrow), so it follows the window width instead of the size the list was created with.
            if (dropdown.captionText != null)
            {
                Text caption = dropdown.captionText;
                caption.horizontalOverflow = HorizontalWrapMode.Wrap;
                caption.verticalOverflow = VerticalWrapMode.Truncate;
                caption.resizeTextForBestFit = false;

                RectTransform captionRect = caption.rectTransform;
                captionRect.anchorMin = Vector2.zero;
                captionRect.anchorMax = Vector2.one;
                captionRect.offsetMin = new Vector2(10f, 2f);   // left padding
                captionRect.offsetMax = new Vector2(-30f, -2f); // room for the arrow on the right
            }

            if (dropdown.itemText != null)
            {
                dropdown.itemText.raycastTarget = false;
                dropdown.itemText.horizontalOverflow = HorizontalWrapMode.Overflow;
                dropdown.itemText.verticalOverflow = VerticalWrapMode.Truncate;
                dropdown.itemText.resizeTextForBestFit = false;
            }

            if (dropdown.template == null) { return; }

            Toggle row = dropdown.template.GetComponentInChildren<Toggle>(true);
            if (row == null) { return; }

            // Clicks on anything inside the row reach the row's toggle; the caption is the only exception.
            foreach (Graphic graphic in row.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic != dropdown.itemText) { graphic.raycastTarget = true; }
            }

            // Make sure the whole row can be clicked even where no picture is drawn.
            if (row.GetComponent<Graphic>() == null)
            {
                Image area = row.gameObject.AddComponent<Image>();
                area.color = new Color(0f, 0f, 0f, 0f);
                area.raycastTarget = true;
            }
        }

        /// <summary>Sets the width of a caption, keeping its height.</summary>
        private static void FitWidth(Text caption, float width)
        {
            RectTransform rect = caption.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        }

        // Stretches an element across the window's width, "left" and "right" being its distances from the
        // window's edges; "top" is measured down from the window's top edge.
        private static void Stretch(GameObject element, float left, float top, float right, float height)
        {
            RectTransform rect = element.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, top - height);
            rect.offsetMax = new Vector2(-right, top);
        }

        // Puts an element by its top-left corner, measured from the top-left corner of the window.
        private static void Place(GameObject element, float left, float top, float width, float height)
        {
            RectTransform rect = element.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(left, top);
        }
    }
}
