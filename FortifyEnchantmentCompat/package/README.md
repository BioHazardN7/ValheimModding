<div style="text-align: center">
<h1><b>FortifyEnchantmentCompat</b></h1>
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/FEC_Screen_01.jpg" alt="Screen"><hr>
</div>

<details style="text-align: justify; padding: 10px; margin: 5px; border: 3px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/12pxflag_ukr.png" alt="Українська">&nbsp;Українська</b></summary>

Патч сумісності між **FortifySkillsRedux** і **Valheim Enchantment System**. Він змушує Fortify захищати навик зачарування (`kg_Enchantment`) від втрати при смерті так само, як і будь-який інший навик. Без цього патча Fortify цей навик не захищає.

---

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>❓&nbsp;У ЧОМУ ПРОБЛЕМА І ЯК ЦЕ ПРАЦЮЄ</b></summary>

Fortify веде для кожного навика другий, «захищений» рівень. Він росте разом з основним навиком, а при смерті основний навик опускається не нижче за нього. Облік XP для захищеного рівня та множник XP активного навика Fortify застосовує в `Skills.Skill.Raise`.

Valheim Enchantment System **не викликає `Skills.Skill.Raise`** для навика зачарування: досвід нараховує його власний метод `Utils.IncreaseSkillEXP`, який напряму змінює рівень і накопичений XP. Тому Fortify не бачить жодного приросту:
* якщо навик отримано в поточній сесії, захищеного рівня просто немає;
* після перезаходу Fortify створює запис на 95% від рівня на момент завантаження, і далі він не росте;
* при смерті навик втрачається за власним параметром `Skill Loss` мода зачарування або опускається до застарілого значення.

**Що робить патч.** Перед тим як Enchantment System додасть XP, патч робить для навика зачарування те саме, що Fortify робить для інших навиків:
1. Нараховує XP у захищений рівень, викликаючи власну логіку Fortify.
2. Множить XP навика на `Active Skill XP Multiplier` з конфігу Fortify.

Усе інше (збереження, відновлення рівня при смерті, повідомлення про підвищення захищеного рівня) робить сам Fortify.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📥&nbsp;ВСТАНОВЛЕННЯ</b></summary>

**Вимоги:**
- BepInExPack Valheim
- Valheim Enchantment System (sighsorry)
- FortifySkillsRedux (Searica; Jotunn, потрібний йому, встановиться разом з ним)

**Встановлення:**
1. Покладіть `FortifyEnchantmentCompat.dll` у `BepInEx/plugins/`.
2. Мод працює **на клієнті** (прокачка навиків відбувається локально) і **не потребує встановлення на сервері**. Якщо Fortify встановлено на сервері, його налаштування синхронізуються з клієнтами самим Fortify, зокрема й ті, що стосуються навика зачарування.
3. Запустіть гру. У `BepInEx/LogOutput.log` має з'явитися рядок `Patched Utils.IncreaseSkillEXP: kg_Enchantment XP now also feeds FortifySkillsRedux.`

Якщо хоча б одного з двох модів немає, плагін нічого не робить і лише пише про це в лог.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>🛠️&nbsp;НАЛАШТУВАННЯ</b></summary>

У мода **немає власного конфігу**. Для навика зачарування діють налаштування FortifySkillsRedux (`BepInEx/config/Searica.Valheim.FortifySkillsRedux.cfg`):
* якщо `Use Individual Settings = false` – секція `[Mechanics]` (спільна для всіх навиків);
* якщо `Use Individual Settings = true` – секція `[Modded Skill Settings]` (спільна для всіх навиків, доданих модами).

| Параметр Fortify | Тип | За замовчуванням | Що робить для навика зачарування |
|:--|:--:|:--:|:--|
| Active Skill XP Multiplier | float | 1.5 | Множник XP самого навика зачарування. 1 – як у Enchantment System, 1.5 – на 50% більше, 0.8 – на 20% менше. На XP захищеного рівня не впливає |
| Max Fortify Skill XP Rate | float | 0.8 | Максимальна частка XP, яку отримує захищений рівень, відносно XP активного. Менше 1 – захищений рівень росте повільніше |
| Fortify Skill XP Per Level | float | 0.1 | На скільки зростає частка XP за кожен рівень, на який активний навик вищий за захищений (до межі `Max Fortify Skill XP Rate`) |

**Зверніть увагу:** у Fortify `Active Skill XP Multiplier` за замовчуванням дорівнює **1.5**. З цим патчем він застосовується й до навика зачарування, тобто той прокачується на 50% швидше, ніж без Fortify. Щоб залишити швидкість Enchantment System, поставте **1.0** у відповідній секції конфігу Fortify.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>⛓️&nbsp;СУМІСНІСТЬ</b></summary>

Перевірено для:
* *Valheim Enchantment System* від sighsorry, версія **1.9.18** (`kg.ValheimEnchantmentSystem`).
* *FortifySkillsRedux* від Searica, версія **1.7.1** (`Searica.Valheim.FortifySkillsRedux`).

Патч звертається до внутрішніх методів обох модів. Якщо в іншій версії їхні назви змінилися, плагін напише причину в лог і вимкнеться, нічого не зламавши.

Форк *FortifySkillsReborn* (інший GUID) не підтримується і не перевірявся.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📜&nbsp;АВТОРИ ТА ПОДЯКИ</b></summary>

Цей мод лише взаємодіє з іншими модами під час роботи гри і не містить їхнього коду чи ресурсів:
* **kg** – оригінальний мод Valheim Enchantment System; **sighsorry** – підтримка його поточної версії.
* **Searica** – [FortifySkillsRedux](https://github.com/searica/FortifySkillsRedux).

Щира подяка авторам!

Код і документація створені за допомогою ШІ (Claude).

### Ліцензія

[PolyForm Noncommercial License 1.0.0](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/FortifyEnchantmentCompat/LICENSE). Required Notice: Copyright (c) 2026 BioHazardN7. (https://github.com/BioHazardN7/ValheimModding/)

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📝&nbsp;СПИСОК ЗМІН</b></summary>

## 1.0.0

- Перший випуск.

</details>

</details>

<details style="text-align: justify; padding: 10px; margin: 5px; border: 3px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/12pxflag_usa.png" alt="English">&nbsp;English</b></summary>

A compatibility patch between **FortifySkillsRedux** and **Valheim Enchantment System**. It makes Fortify protect the Enchantment skill (`kg_Enchantment`) from being lost on death, just like any other skill. Without this patch Fortify does not protect that skill.

---

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>❓&nbsp;THE PROBLEM AND HOW IT WORKS</b></summary>

Fortify keeps a second, "fortified" level for every skill. It grows together with the active skill, and on death the active skill is lowered no further than that level. Fortify tracks the fortified level XP and applies the active skill XP multiplier in `Skills.Skill.Raise`.

Valheim Enchantment System **never calls `Skills.Skill.Raise`** for the Enchantment skill: XP is added by its own `Utils.IncreaseSkillEXP` method, which changes the level and the accumulated XP directly. So Fortify sees no XP gain at all:
* if the skill was obtained in the current session, there is no fortified level at all;
* after relogging Fortify creates an entry at 95% of the level at load time, and it never grows afterwards;
* on death the skill is lost according to the Enchantment mod's own `Skill Loss` setting, or drops to the stale value.

**What the patch does.** Before Enchantment System adds XP, the patch does for the Enchantment skill what Fortify does for other skills:
1. Raises the fortified level by calling Fortify's own logic.
2. Multiplies the skill's XP by `Active Skill XP Multiplier` from the Fortify config.

Everything else (saving, restoring the level on death, level-up messages for the fortified level) is still done by Fortify itself.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📥&nbsp;INSTALLATION</b></summary>

**Requirements:**
- BepInExPack Valheim
- Valheim Enchantment System (sighsorry)
- FortifySkillsRedux (Searica; the Jotunn it needs is installed together with it)

**Installation:**
1. Put `FortifyEnchantmentCompat.dll` into `BepInEx/plugins/`.
2. The mod works **on the client** (skill progression is local) and **does not need to be installed on the server**. If Fortify is installed on the server, its settings are synchronized to clients by Fortify itself, including the ones that affect the Enchantment skill.
3. Start the game. `BepInEx/LogOutput.log` should contain `Patched Utils.IncreaseSkillEXP: kg_Enchantment XP now also feeds FortifySkillsRedux.`

If either of the two mods is missing, the plugin does nothing and only writes a message to the log.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>🛠️&nbsp;CONFIGURATION</b></summary>

The mod has **no config of its own**. The Enchantment skill uses the settings of FortifySkillsRedux (`BepInEx/config/Searica.Valheim.FortifySkillsRedux.cfg`):
* if `Use Individual Settings = false` – the `[Mechanics]` section (shared by all skills);
* if `Use Individual Settings = true` – the `[Modded Skill Settings]` section (shared by all skills added by mods).

| Fortify option | Type | Default | What it does for the Enchantment skill |
|:--|:--:|:--:|:--|
| Active Skill XP Multiplier | float | 1.5 | Multiplier for the XP of the Enchantment skill itself. 1 = Enchantment System XP, 1.5 = 50% bonus XP, 0.8 = 20% less XP. Does not affect fortified level XP |
| Max Fortify Skill XP Rate | float | 0.8 | Maximum share of the active skill's XP that the fortified level receives. Below 1 = the fortified level grows slower |
| Fortify Skill XP Per Level | float | 0.1 | How much the XP share grows for every level the active skill is above the fortified level (up to `Max Fortify Skill XP Rate`) |

**Please note:** Fortify's default `Active Skill XP Multiplier` is **1.5**. With this patch it is applied to the Enchantment skill as well, so it levels up 50% faster than without Fortify. To keep the speed of Enchantment System, set **1.0** in the corresponding section of the Fortify config.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>⛓️&nbsp;COMPATIBILITY</b></summary>

Tested with:
* *Valheim Enchantment System* by sighsorry, version **1.9.18** (`kg.ValheimEnchantmentSystem`).
* *FortifySkillsRedux* by Searica, version **1.7.1** (`Searica.Valheim.FortifySkillsRedux`).

The patch uses internal methods of both mods. If their names differ in another version, the plugin writes the reason to the log and disables itself without breaking anything.

The *FortifySkillsReborn* fork (different GUID) is not supported and has not been tested.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📜&nbsp;CREDITS</b></summary>

This mod only interacts with other mods at runtime and contains no code or assets from them:
* **kg** – the original Valheim Enchantment System mod; **sighsorry** – maintenance of its current version.
* **Searica** – [FortifySkillsRedux](https://github.com/searica/FortifySkillsRedux).

Many thanks to the authors!

The code and documentation were created with the help of AI (Claude).

### License

[PolyForm Noncommercial License 1.0.0](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/FortifyEnchantmentCompat/LICENSE). Required Notice: Copyright (c) 2026 BioHazardN7. (https://github.com/BioHazardN7/ValheimModding/)

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b>📝&nbsp;CHANGELOG</b></summary>

## 1.0.0

- Initial release.

</details>

</details>

---

<table width=100%><tr>
<td style="text-align: center; padding: 10px; margin: 5px;" ><b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord">&nbsp;Discord</a></b></td>
<td style="text-align: center; padding: 10px; margin: 5px;" ><b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub">&nbsp;GitHub</a></b></td>
</tr></table>