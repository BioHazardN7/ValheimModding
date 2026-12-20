<div style="text-align: center">
<h1><b>Beehive & Birds Nest</b></h1>
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_01.jpg" width="50%" alt="Poster"><hr>
</div>

<details style="text-align: justify; padding: 10px; margin: 5px; border: 3px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/12pxflag_ukr.png" alt="Українська">&nbsp;Українська</b></summary>

Декілька налаштувань для вуликів і пташиних гнізд: кількість меду / пір'я, час їх створення, вимкнення перевірки "потрібно більше відкритого простору", робота в будь-якому біомі, поява предметів перед об'єктом, видача предметів повними стаками та додаткова точка прив'язки (SnapPoint) для будівництва.

---

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📖&nbsp;ДЕ ЗНАХОДИТЬСЯ ПЕРЕД ВУЛИКА/ГНІЗДА</b></summary>
<div style="text-align: center;">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_04.jpg" alt="Front">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_05.jpg" alt="Front">
</div>
</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📥&nbsp;ВСТАНОВЛЕННЯ</b></summary>

**Вимоги:**
- BepInExPack Valheim
- Jotunn

**Встановлення:**
1. Покладіть `BeehiveAndBirdsNest.dll` у `BepInEx/plugins/`.
2. Мод **не обов'язково** встановлювати на **сервері**, але це **рекомендовано**: лише копія на сервері розсилає налаштування всім клієнтам (адміністратори можуть змінювати їх у грі). Без неї кожен клієнт використовує власний конфіг, тому в гравців можуть бути різні результати. На кожному **клієнті**, який має отримувати зміни, мод **повинен бути встановлений**, бажано однакової версії.
3. Запустіть гру один раз. Буде створено файл `BepInEx/config/BioHazardN7.BeehiveAndBirdsNest.cfg`.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>🛠️&nbsp;НАЛАШТУВАННЯ</b></summary>

Конфіг-файл: `BepInEx/config/BioHazardN7.BeehiveAndBirdsNest.cfg`, створюється при першому запуску.

**1 - Global**

| Параметр | Тип | За замовчуванням | Опис |
|:--|:--:|:--:|:--|
| Enable Debug | bool | false | Писати додаткову налагоджувальну інформацію в лог |
| Enable Mod | bool | true | Увімкнути або вимкнути мод |

**2 - Beehive** і **3 - Bird Nest** мають абсолютно однакові параметри та однакову логіку.

| Параметр | Тип | За замовчуванням | Опис |
|:--|:--:|:--:|:--|
| Disable Proximity Check | bool | true | Вимикає перевірку "потрібно більше відкритого простору" |
| Max Honey / Max Feathers | int | 0 | Максимальна кількість меду / пір'я, яку може створити об'єкт. **0 – вимкнути це налаштування** |
| Remove Biome Check | bool | false | Дозволяє об'єкту працювати в будь-якому біомі |
| Spawn Honey In Front / Spawn Feathers In Front | bool | true | Предмети з'являються перед об'єктом, а не на ньому |
| Merge To Stack | bool | true | Видає предмети повними стаками замість безлічі окремих |
| Time Per Creation | int | 0 | Кількість **секунд**, потрібна для створення 1 одиниці (1200 = 20 хвилин, як у грі за замовчуванням). **0 – вимкнути це налаштування** |

**0 для `Max Honey / Max Feathers` та `Time Per Creation`** означає, що мод не змінює це значення. Це зроблено для сумісності з іншими модами, які теж змінюють вулики або гнізда: вони можуть залишити свої значення. Якщо мод уже змінив значення, перемикання налаштування на 0 повертає оригінальне (якщо його за цей час не змінив інший мод). Зміни в конфігу або від адміністратора застосовуються до наявних вуликів і гнізд одразу, перезапуск не потрібен.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>⛓️&nbsp;СУМІСНІСТЬ</b></summary>

Не встановлюйте цей мод разом з оригінальними модами. Вони змінюють ті самі значення вуликів, і BepInEx не завантажить цей мод, поки встановлений хтось із них:
* *BeehiveUtilities* від Smallo (`smallo.mods.beehiveutilities`)
* *BeehiveUtils Revived* від MenNoWar (`mennowar.mods.beehiveutilities_revived`)

Робота з іншими модами на вулики та гнізда не перевірялась.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📜&nbsp;АВТОРИ ТА ПОДЯКИ</b></summary>

Цей мод створений на основі праці інших авторів:
* **Smallo** – оригінальний мод [BeehiveUtilities](https://github.com/smallo92/BeehiveUtilities).
* **MenNoWar** – [BeehiveUtils Revived](https://github.com/MenNoWar/BeeHiveUtils_Revived), відновлення мода Smallo для актуальних версій Valheim.

Щира подяка обом!

### Дозвіл

MenNoWar розчарований у Valheim і не робить для неї моди, тому надав дозвіл на будь-які зміни його коду [GitHub issue #3](https://github.com/MenNoWar/BeeHiveUtils_Revived/issues/3).

### Ліцензія

[PolyForm Noncommercial License 1.0.0](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/BeehiveAndBirdsNest/LICENSE). Required Notice: Copyright (c) 2026 BioHazardN7. (https://github.com/BioHazardN7/ValheimModding/)

Частини коду, що походять з оригінальних модів, залишаються працею їхніх авторів.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📝&nbsp;СПИСОК ЗМІН</b></summary>

### 1.1.0 – Beehive & Birds Nest

* Мод перейменовано на **Beehive & Birds Nest**; новий GUID плагіна: `BioHazardN7.BeehiveAndBirdsNest` (налаштування попередніх версій не переносяться).
* Вказано несумісність з оригінальними модами (`smallo.mods.beehiveutilities` та `mennowar.mods.beehiveutilities_revived`).
* Оновлено для Valheim 1.0.32 (Deep North), Jotunn 2.30.3 та BepInExPack 5.4.2360.
* Додано точки прив'язки: `$hud_snappoint_bottom` для вулика та `$hud_snappoint_top` для пташиного гнізда.
* Конфіг перероблено: `1 - Global`, `2 - Beehive` та `3 - Bird Nest`. Пташине гніздо (`piece_birdnest`) має абсолютно такі самі параметри та логіку, як вулик. Виправлено помилки в назвах (`Remove Biome Check`).
* Змінено значення за замовчуванням: `Max Honey` / `Max Feathers` та `Time Per Creation` дорівнюють 0 (вимкнено), `Remove Biome Check` – false.
* `Minutes Per Creation` замінено на `Time Per Creation` у **секундах** (у грі за замовчуванням 1200 = 20 хвилин).
* **0 вимикає** налаштування кількості та часу: мод не змінює значення. Це зроблено для сумісності з іншими модами, які теж змінюють вулики та гнізда.
* Нова опція `Merge To Stack`: мед / пір'я видаються стаками замість безлічі окремих предметів, з урахуванням максимального розміру стака.
* Мод більше не змінює ефект бджіл. Раніше мод вимикав його вночі; тепер ефект і текст «bees are sleeping» повністю керуються грою. Мед і пір'я виробляються і вдень, і вночі, як у грі.
* Зміни налаштувань (зокрема надіслані сервером) застосовуються до наявних вуликів і гнізд одразу.

### Попередні версії (автор MenNoWar)

* 1.0.3 - Оновлено Jotunn до 2.23.2.
* 1.0.2 - Додано Jotunn як залежність, бо конфігурація тепер синхронізується між клієнтом і сервером.
* 1.0.1 - Перший випуск з оновленими залежностями.

### Оригінальний мод (автор Smallo)

* 1.1.0 – `Minutes Per Creation` став дробовим числом; додано налаштування перевірки біому та місця появи меду (в оригіналі також дощ/ніч і статус на наведенні).
* 1.0.1 – оновлення readme.
* 1.0.0 – перший випуск.

</details>

</details>

<details style="text-align: justify; padding: 10px; margin: 5px; border: 3px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/12pxflag_usa.png" alt="English">&nbsp;English</b></summary>

A few options for beehives and birds' nests: the amount of honey / feathers, the time it takes to generate them, disabling the "bees need more space" check, working in any biome, spawning the items in front of the object, giving the items as full stacks, and an extra snap point (SnapPoint) for building.

---

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📖&nbsp;WHERE THE FRONT OF THE HIVE/NEST IS LOCATED</b></summary>
<div style="text-align: center;">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_04.jpg" alt="Front">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_05.jpg" alt="Front">
</div>
</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📥&nbsp;INSTALLATION</b></summary>

**Requirements:**
- BepInExPack Valheim
- Jotunn

**Installation:**
1. Put `BeehiveAndBirdsNest.dll` into `BepInEx/plugins/`.
2. The mod **does not have to be installed** on the **server**, but it is **recommended**: only the copy on the server sends the settings to all clients (admins can change them in game). Without it, every client uses its own config, so players may get different results. On every **client** that should get the changes, the mod **must be installed**, preferably of the same version.
3. Start the game once. The file `BepInEx/config/BioHazardN7.BeehiveAndBirdsNest.cfg` will be created.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>🛠️&nbsp;CONFIGURATION</b></summary>

Config file: `BepInEx/config/BioHazardN7.BeehiveAndBirdsNest.cfg`, created on the first launch.

**1 - Global**

| Option | Type | Default | Description |
|:--|:--:|:--:|:--|
| Enable Debug | bool | false | Write additional debug information to the log |
| Enable Mod | bool | true | Enable or disable the mod |

**2 - Beehive** and **3 - Bird Nest** have exactly the same options and the same logic.

| Option | Type | Default | Description |
|:--|:--:|:--:|:--|
| Disable Proximity Check | bool | true | Disables the "bees need more space" check |
| Max Honey / Max Feathers | int | 0 | The maximum amount of honey / feathers the object can generate. **0 – disable this setting** |
| Remove Biome Check | bool | false | Allows the object to work in any biome |
| Spawn Honey In Front / Spawn Feathers In Front | bool | true | The items appear in front of the object, not on top of it |
| Merge To Stack | bool | true | Gives the items as full stacks instead of many single items |
| Time Per Creation | int | 0 | The number of **seconds** needed to generate 1 piece (1200 = 20 minutes, the game's default). **0 – disable this setting** |

**0 for `Max Honey / Max Feathers` and `Time Per Creation`** means that the mod does not change this value. This is done for compatibility with other mods that also change beehives or nests: they can keep their own values. If the mod has already changed a value, switching the setting to 0 puts the original value back (unless another mod has changed it in the meantime). Changes made in the config or by an admin are applied to the existing beehives and nests at once, no restart is needed.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>⛓️&nbsp;COMPATIBILITY</b></summary>

Do not install this mod together with the original mods. They change the same beehive values, and BepInEx will not load this mod while one of them is installed:
* *BeehiveUtilities* by Smallo (`smallo.mods.beehiveutilities`)
* *BeehiveUtils Revived* by MenNoWar (`mennowar.mods.beehiveutilities_revived`)

Working together with other mods for beehives and nests has not been tested.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📜&nbsp;CREDITS</b></summary>

This mod is based on the work of other authors:
* **Smallo** – the original mod [BeehiveUtilities](https://github.com/smallo92/BeehiveUtilities).
* **MenNoWar** – [BeehiveUtils Revived](https://github.com/MenNoWar/BeeHiveUtils_Revived), the revival of Smallo's mod for the current Valheim versions.

Many thanks to both of them!

### Permission

MenNoWar is disappointed with Valheim and no longer makes mods for it, so he gave permission for any changes to his code: [GitHub issue #3](https://github.com/MenNoWar/BeeHiveUtils_Revived/issues/3).

### License

[PolyForm Noncommercial License 1.0.0](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/BeehiveAndBirdsNest/LICENSE). Required Notice: Copyright (c) 2026 BioHazardN7. (https://github.com/BioHazardN7/ValheimModding/)

The parts of the code that come from the original mods remain the work of their authors.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📝&nbsp;CHANGELOG</b></summary>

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

</details>

</details>

<details style="padding: 10px; margin: 5px; border: 3px solid; border-radius: 8px;">
<summary><b>🌄&nbsp;Скріншоти | Screens</b></summary>
<div style="text-align: center;">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_02.gif" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/BABN_Screen_03.gif" alt="Screen">
</div>
</details>

---

| <b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord"> Discord</a></b> | <b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub"> GitHub</a></b> |
|----|----|