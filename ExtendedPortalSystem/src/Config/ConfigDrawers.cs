using BepInEx.Configuration;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Editors for two settings in the Configuration Manager, drawn instead of the plain text box.
    /// The settings stay ordinary text entries in the .cfg file and in the server sync; only the way they are
    /// edited is different.
    ///
    /// Crafting Station: a drop-down list (None, Workbench, Cauldron, Forge, ...). "Custom" shows a line for the name
    ///                   of any crafting station prefab. The entry holds the prefab name, empty for None.
    /// Building Cost:    one row per item: amount, item id, a "Recover" tick, "x" removes the row, "+" adds a row below.
    ///                   The entry holds "item,amount,refund|item,amount,refund".
    ///
    /// Text is applied when you press Enter or click somewhere else, so a half-typed name is never used.
    /// </summary>
    internal static class ConfigDrawers
    {
        // ---- Crafting Station -------------------------------------------------------------------

        /// <summary>One entry of the crafting station list: the text on the button and the prefab name it stands for.</summary>
        private sealed class Station
        {
            internal readonly string Label;
            internal readonly string Prefab;

            internal Station(string label, string prefab)
            {
                Label = label;
                Prefab = prefab;
            }
        }

        // The stations in the drop-down. Their prefab names are those of the game's crafting stations.
        private static readonly Station[] Stations =
        {
            new Station("None", ""),
            new Station("Workbench", "piece_workbench"),
            new Station("Cauldron", "piece_cauldron"),
            new Station("Forge", "forge"),
            new Station("Artisan Table", "piece_artisanstation"),
            new Station("Stone Cutter", "piece_stonecutter"),
            new Station("Mage Table", "piece_magetable"),
            new Station("Black Forge", "blackforge"),
            new Station("Food Preparation Table", "piece_preparationtable"),
            new Station("Mead Kettle", "piece_MeadCauldron"),
        };

        // The last entry of the list: any prefab name can be typed.
        private const string CustomLabel = "Custom";

        /// <summary>
        /// What the editor of one Crafting Station setting remembers between frames (the screen is redrawn every frame):
        /// whether the list is open, whether Custom was picked, and the text being typed.
        /// </summary>
        private sealed class StationState
        {
            internal bool Open;            // the list is shown
            internal bool CustomChosen;    // "Custom" was picked (the prefab line is shown)
            internal string Text = "";     // what is typed in the prefab line
            internal string LastValue;     // the value of the entry when it was last looked at
            internal bool WasFocused;
        }

        // The editors keep their state per setting, because the Configuration Manager redraws them every frame.
        private static readonly Dictionary<ConfigEntryBase, StationState> StationStates =
            new Dictionary<ConfigEntryBase, StationState>();

        /// <summary>
        /// Draws the Crafting Station setting: a button that opens the list of stations and, for Custom, a line for the prefab name.
        /// The setting holds the prefab name; empty means none.
        /// </summary>
        internal static void DrawStation(ConfigEntryBase entry)
        {
            string value = (entry.BoxedValue as string ?? string.Empty).Trim();

            if (!StationStates.TryGetValue(entry, out StationState state))
            {
                state = new StationState { Text = value, LastValue = value };
                StationStates[entry] = state;
            }
            else if (state.LastValue != value)
            {
                // Changed from outside (Reset, the server, the file): start again from the new value.
                state.LastValue = value;
                state.Text = value;
                state.CustomChosen = false;
            }

            Station preset = FindStation(value);
            bool custom = state.CustomChosen || preset == null;
            string label = custom ? CustomLabel : preset.Label;
            string control = "EPS_station_" + entry.Definition.Section;

            GUILayout.BeginVertical();

            if (GUILayout.Button(label, GUILayout.ExpandWidth(true))) { state.Open = !state.Open; }

            if (state.Open)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                foreach (Station station in Stations)
                {
                    if (!GUILayout.Button(station.Label)) { continue; }

                    state.Open = false;
                    state.CustomChosen = false;
                    SetStation(entry, state, station.Prefab);
                }
                if (GUILayout.Button(CustomLabel))
                {
                    state.Open = false;
                    state.CustomChosen = true;
                    state.Text = value;
                }
                GUILayout.EndVertical();
            }

            if (custom)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Prefab", GUILayout.Width(50));
                GUI.SetNextControlName(control);
                state.Text = GUILayout.TextField(state.Text, GUILayout.ExpandWidth(true));
                GUILayout.EndHorizontal();

                bool focused = GUI.GetNameOfFocusedControl() == control;
                if ((state.WasFocused && !focused) || (focused && EnterPressed()))
                {
                    SetStation(entry, state, state.Text.Trim());
                }
                state.WasFocused = focused;
            }
            else
            {
                state.WasFocused = false;
            }

            GUILayout.EndVertical();
        }

        /// <summary>The list entry for a prefab name (letter case ignored), or null when it is not one of the listed stations (that is, a custom one).</summary>
        private static Station FindStation(string prefab)
        {
            foreach (Station station in Stations)
            {
                if (string.Equals(station.Prefab, prefab, System.StringComparison.OrdinalIgnoreCase)) { return station; }
            }
            return null;
        }

        /// <summary>Writes a new station to the setting (only if it differs) and keeps the editor's memory in step with it.</summary>
        private static void SetStation(ConfigEntryBase entry, StationState state, string prefab)
        {
            state.LastValue = prefab;
            state.Text = prefab;
            if ((entry.BoxedValue as string ?? string.Empty) != prefab) { entry.BoxedValue = prefab; }
        }

        // ---- Building Cost ----------------------------------------------------------------------

        /// <summary>One row being edited in the Building Cost editor. The amount is kept as text, so that a half-typed number does not get lost.</summary>
        private sealed class CostRow
        {
            internal string Amount = "1";
            internal string Item = "";
            internal bool Refund = true;

            internal bool IsBlank => Item.Trim().Length == 0;

            internal bool IsValid =>
                int.TryParse(Amount.Trim(), out int amount) && amount > 0 &&
                Item.IndexOfAny(new[] { ',', '|' }) < 0;
        }

        /// <summary>What the editor of one Building Cost setting remembers between frames: the rows, the value they were read from or written to, and whether a text box had the focus.</summary>
        private sealed class CostState
        {
            internal List<CostRow> Rows = new List<CostRow>();
            internal string Applied;       // the value of the entry the rows were read from or written to
            internal bool WasFocused;
        }

        private static readonly Dictionary<ConfigEntryBase, CostState> CostStates =
            new Dictionary<ConfigEntryBase, CostState>();

        /// <summary>
        /// Draws the Building Cost setting as one row per item (amount, item, Recover, x, +). Changes are written to the setting when a tick or a button
        /// is used, and for text when Enter is pressed or the focus leaves the text boxes.
        /// </summary>
        internal static void DrawCost(ConfigEntryBase entry)
        {
            string value = entry.BoxedValue as string ?? string.Empty;

            if (!CostStates.TryGetValue(entry, out CostState state))
            {
                state = new CostState();
                CostStates[entry] = state;
            }
            if (state.Applied != value)
            {
                // First look, or changed from outside (Reset, the server, the file).
                state.Rows = ParseCost(value);
                state.Applied = value;
            }

            string prefix = "EPS_cost_" + entry.Definition.Section + "_";
            bool dirty = false;
            int remove = -1;
            int addAfter = -1;
            Color normal = GUI.color;

            GUILayout.BeginVertical();

            for (int i = 0; i < state.Rows.Count; i++)
            {
                CostRow row = state.Rows[i];
                GUILayout.BeginHorizontal();

                GUI.color = row.IsBlank || row.IsValid ? normal : new Color(1f, 0.55f, 0.55f);

                GUI.SetNextControlName(prefix + i + "_amount");
                row.Amount = GUILayout.TextField(row.Amount, GUILayout.Width(45));
                GUI.SetNextControlName(prefix + i + "_item");
                row.Item = GUILayout.TextField(row.Item, GUILayout.MinWidth(120), GUILayout.ExpandWidth(true));

                GUI.color = normal;

                bool refund = GUILayout.Toggle(row.Refund, "Recover", GUILayout.Width(80));
                if (refund != row.Refund)
                {
                    row.Refund = refund;
                    dirty = true;
                }

                if (GUILayout.Button("x", GUILayout.Width(24))) { remove = i; }
                if (GUILayout.Button("+", GUILayout.Width(24))) { addAfter = i; }

                GUILayout.EndHorizontal();
            }

            if (state.Rows.Count == 0)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+", GUILayout.Width(24))) { addAfter = -2; }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();

            if (remove >= 0)
            {
                state.Rows.RemoveAt(remove);
                dirty = true;
            }
            else if (addAfter != -1)
            {
                // A new row is empty, so it changes nothing until an item is typed.
                state.Rows.Insert(addAfter + 1, new CostRow());
            }

            // Text is applied on Enter or when the focus leaves the text boxes.
            string focusedName = GUI.GetNameOfFocusedControl();
            bool inField = !string.IsNullOrEmpty(focusedName) && focusedName.StartsWith(prefix);
            if ((state.WasFocused && !inField) || (inField && EnterPressed())) { dirty = true; }
            state.WasFocused = inField;

            if (dirty) { ApplyCost(entry, state); }
        }

        /// <summary>Reads the stored text "item,amount,refund|item,amount,refund" into rows; a part that is not understood is kept as a row so that it can be corrected.</summary>
        private static List<CostRow> ParseCost(string value)
        {
            List<CostRow> rows = new List<CostRow>();
            foreach (string part in value.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                string[] segments = part.Split(',');
                CostRow row = new CostRow { Item = segments[0].Trim() };
                if (segments.Length > 1) { row.Amount = segments[1].Trim(); }
                if (segments.Length > 2 && bool.TryParse(segments[2].Trim(), out bool refund)) { row.Refund = refund; }
                rows.Add(row);
            }
            return rows;
        }

        // Writes the rows to the entry, unless a row is half done (an item with an amount that is not a number).
        private static void ApplyCost(ConfigEntryBase entry, CostState state)
        {
            StringBuilder text = new StringBuilder();
            foreach (CostRow row in state.Rows)
            {
                if (row.IsBlank) { continue; }
                if (!row.IsValid) { return; }

                if (text.Length > 0) { text.Append('|'); }
                text.Append(row.Item.Trim()).Append(',').Append(int.Parse(row.Amount.Trim())).Append(',').Append(row.Refund ? "true" : "false");
            }

            string result = text.ToString();
            state.Applied = result;
            if ((entry.BoxedValue as string ?? string.Empty) != result) { entry.BoxedValue = result; }
        }

        // ---- Shared -----------------------------------------------------------------------------

        /// <summary>True in the frame in which Enter was pressed.</summary>
        private static bool EnterPressed()
        {
            Event current = Event.current;
            return current != null && current.type == EventType.KeyDown &&
                   (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
        }
    }
}
