# Changelog

## 2.0.1

### New: Armory (Therzie) compatibility

- The smelter `Armory_TW` now smelts **Low-Grade Gold Ore** (`GoldOreLowGrade`) into **Gold Ore** (`PureGoldOre`), with the same ratio, processing time and rules as the vanilla Smelter.
- `Armory_TW` does not smelt Gold Ore into Gold Ingots; that remains a job for the Blast Furnace.
- Armory is optional and not a required dependency.

### Bug Fixes

- **The odd piece of ore could be lost**: with an odd number of pieces (for example, 5), the Smelter consumed the last one and waited for another, and that piece was lost if the Smelter was destroyed. Now an incomplete set is not started: the piece waits in the queue and no coal is used.
- Other ores in the same queue are smelted as usual, ahead of the waiting piece.
- Destroying or dismantling a station also returns the pieces already consumed for an unfinished result, including those left over from version 2.0.0.
- These rules follow the ratios set in the config, so they also apply to Gold Ore in the Blast Furnace if it takes more than 1 piece per ingot.

## 2.0.0

### New: Multi-stage Gold Processing

- The old behavior where **1 Gold Ore in a Smelter produced 20 Coins** has been removed. It has been replaced with a multi-stage gold processing system (see below).
- **Gold Deposits** (`MineRock_Gold`) now drop a new item: **Low-Grade Gold Ore** (`GoldOreLowGrade`). Default drop amount: 1–2.
- In a **Smelter**, Low-Grade Gold Ore is smelted into **Gold Ore** (`PureGoldOre`). Default output: 2 pieces. If there is not enough ore to complete the smelting process, the Smelter remembers the remaining amount, so no resources are lost.
- In a **Blast Furnace**, Gold Ore is smelted into a **Gold Ingot** (`PureGold`). The amount of Gold Ore required per ingot is configurable (`Gold ore per Gold ingot`, default: 1), as is the amount of Low-Grade Gold Ore required to produce Gold Ore in the Smelter.
- At the **Black Forge** (level 3 by default), one Gold Ingot can be used to craft 100 Coins (default).
- **Gold Ingot Stack** is a new build piece (`bar_puregold_stack`). It is crafted from Gold Ingots (30 Gold Ingots required, matching the cost of all other metal stacks).
- Low-Grade Gold Ore, Gold Ore, and Gold Ingots **cannot be teleported**.
- Low-Grade Gold Ore, Gold Ore, and Gold Ingots **can be sold to traders**.
- New configuration sections: `2 - Gold processing` and `3 - Trader prices` (processing ratios, coins per ingot, crafting station level, processing time, and selling prices). All settings are admin-only and synchronized with the server.
- New configuration section: `4 - Burial depth`. Each deposit can be buried at a random depth below the ground at the location where the game originally placed it (minimum and maximum depth in meters). Depth is measured from the ground surface at that location, not from sea level. This is applied only once to each newly generated deposit (a small component stores this information in the deposit data, ensuring that a deposit is never displaced twice). Defaults: Gold 0.75 / 1.5, Iron 0.25 / 0.75, Silver 0.75 / 2, Black Metal 0.5 / 1, Coal 0.25 / 0.5 (0 / 0 = original game placement).
- New configuration section: `5 - Wishbone`. A separate toggle for each deposit determines whether the Wishbone can detect it. Uses the vanilla Wishbone detection range (taken from the vanilla Silver Vein). Enabled for Gold and Silver, disabled for all other deposits.
- New configuration section: `6 - Pickaxe tier`. Defines the minimum pickaxe tier required for each deposit (0 Antler, 1 Bronze, 2 Iron, 3 Black Metal). Each deposit has its own setting. Defaults: Gold 1, Iron 2, Silver 2, Black Metal 3, Coal 0.
- Iron Deposits now drop `IronOre` instead of `IronScrap` (configurable via `IronOre Drop Min / Max`).

### Prefab Names

- Deposit prefabs have been renamed to match vanilla naming conventions: `MineRock_Gold`, `MineRock_Iron_Small`, `MineRock_Silver_Small`, `MineRock_Blackmetal`, `MineRock_Coal`. The Iron Deposit was renamed to `MineRock_Iron_Small` because the game already has a `MineRock_Iron` prefab, and the vanilla one is the one that appears on the map.
- Item prefabs have been renamed: `PureGold` (Gold Ingot), `PureGoldOre` (Gold Ore), `GoldOreLowGrade` (Low-Grade Gold Ore), and the build piece `bar_puregold_stack`. These names do not conflict with any items or build pieces in Valheim 1.0.
- The `vegetation_reset` command in the README now uses the new names.

### Translations

- The translation system has been rewritten. English is now the fallback language: every game language first receives the English text, followed by its own translation embedded in the DLL, and finally any external translation file. This ensures that missing keys always display in English instead of showing a raw token or text from another language. The log now displays the current game language.
- Token names have been changed from `<Name>_warp` to `MODR_<Name>`. Override files for version 1.4.x must be updated.
- Translation files are now embedded in the DLL and named `MoreOreDepositsRework.LANG.json`. A file with the same name placed next to the DLL (or in a `translations` folder next to it) overrides the embedded translations by key and can also add languages that are not included in the embedded files. Only files starting with `MoreOreDepositsRework.` (or the legacy `MoreOreDeposits.` prefix) are loaded, so JSON files belonging to other mods are ignored.
- The author's Ukrainian translation is now the source text, and all other translations have been updated based on it.
- New languages: Croatian, Georgian, Greek, and Serbian (Cyrillic). **All translations except Ukrainian, English, and Russian were AI-generated (Claude)** and may contain errors; this is also mentioned in the README. Abenaki is a supported Valheim language but has not yet been translated (English is displayed instead). The loader already supports `MoreOreDepositsRework.Abenaki.json`.

### Bug Fixes

- **Ukrainian (and other non-English) translations were not displayed**: Translation strings were passed to Jotunn after the game had already initialized its language settings, resulting in only English being displayed. The mod now inserts its translations directly into the game's localization system at startup and every time the language is initialized or changed. The log entry `Translations: ... Game language: ...` shows the current game language and the number of loaded files.
- **Mining skill mod (SmoothBrain)**: the original mod did not work together with the Mining skill. The deposits are now compatible with Mining: mining them gives skill experience (checked in game). A deposit is built as a `Destructible` that takes pickaxe damage only and is immune to chopping, which is exactly what the Mining mod treats as a mining target. If both mods are installed, this mod loads after Mining and writes to the log that Mining was detected.
- **Drop settings**: Values are now integers with a fixed range (0–100) instead of unrestricted input. Minimum and maximum values are automatically swapped if entered in reverse order.
- **VNEI**: Output quantities are no longer multiplied by a Harmony patch. The number of Coins is now stored directly in the recipe, allowing VNEI to display the correct amount. The Smelter and Blast Furnace processing ratios ("N ore -> 1") are still invisible to VNEI, which displays them as 1:1.

### Notes

- Existing worlds: deposits generated with version 1.4.x use the old prefab names and will disappear. Recreate them using the `vegetation_reset` command described in the README.
- Incompatibility with the original *More Ore Deposits* (GUID `com.bepinex.MoreOreDeposits`): the mod is declared incompatible, so it does not load when both are installed (BepInEx writes this to the log). Keep only one of the two mods.

## 1.4.1

- Restored the original mod page icon from version 1.3.5. No gameplay changes.

## 1.4.0

- Updated for Valheim 1.0. Renamed the custom gold ore prefab to avoid a collision with Valheim's new GoldOre item. Corrected coal, silver and gold output documentation. Added release package checks.

## 1.1.0

- Added gold ore item, added localization for all 36 Valheim languages, improved asset bundles.

## 0.0.1

- Initial Release