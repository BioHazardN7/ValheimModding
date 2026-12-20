# Changelog

### 1.1.0 – Beehive & Birds Nest

* The mod is renamed to **Beehive & Birds Nest**; new plugin GUID: `BioHazardN7.BeehiveAndBirdsNest` (settings of the previous versions are not transferred).
* Declared incompatibility with the original mods (`smallo.mods.beehiveutilities` and `mennowar.mods.beehiveutilities_revived`).
* Updated for Valheim 1.0.32 (Deep North), Jotunn 2.30.3 and BepInExPack 5.4.2360.
* Added snap points: `$hud_snappoint_bottom` for the beehive and `$hud_snappoint_top` for the birds' nest.
* The config was reworked: `1 - Global`, `2 - Beehive` and `3 - Bird Nest`. The birds' nest (`piece_birdnest`) has exactly the same options and logic as the beehive. Typos in the names were fixed (`Remove Biome Check`).
* Default values changed: `Max Honey` / `Max Feathers` and `Time Per Creation` are 0 (disabled), `Remove Biome Check` is false.
* `Minutes Per Creation` was replaced with `Time Per Creation` in **seconds** (the game's default is 1200 = 20 minutes).
* **0 disables** the amount and time settings: the mod does not change the value. This is done for compatibility with other mods that also change beehives and nests.
* New option `Merge To Stack`: honey / feathers are given as stacks instead of many single items, taking the maximum stack size into account.
* The mod no longer changes the bee effect. Before, the mod turned it off at night; now the effect and the "bees are sleeping" text are fully controlled by the game. Honey and feathers are produced both day and night, as in the game.
* Changes of the settings (including the ones sent by the server) are applied to the existing beehives and nests at once.

### Earlier versions (by MenNoWar)

* 1.0.3 - Updated Jotunn to 2.23.2.
* 1.0.2 - Added Jotunn as a dependency, because the configuration is now synchronized between client and server.
* 1.0.1 - First release with updated dependencies.

### Original mod (by Smallo)

* 1.1.0 – `Minutes Per Creation` became a fractional number; added settings for the biome check and the honey spawn position (in the original also rain/night and the hover status).
* 1.0.1 – readme update.
* 1.0.0 – first release.