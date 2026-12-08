<details>
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/12pxflag_ukr.png" alt="Українська"> Українська</b></summary>

# Extended Portal System

Мод додає 7 проходів до двох наявних у Valheim. Передбачено 3 режими роботи: Vanilla, XPortal і TargetPortal. Для кожного проходу можна налаштувати:
- глобальний ключ (наприклад, вимогу перемогти боса);
- рецепт будівництва;
- можливість транспортувати заборонені грою ресурси, приручених тварин та вози.

---

<details>
<summary><b>📖&nbsp;ДЕТАЛЬНИЙ ОПИС</b></summary>

- **Дев'ять проходів у меню будівництва** розташовані в такому порядку: Дерев'яний прохід, Прохід з міцної деревини, Прадавній прохід, Обсидіановий прохід, Прохід з чорного металу, Прохід з чорного мармуру, Вогнеметалевий прохід, Прохід із кровозлота та Кам'яний прохід. Дерев'яний і Кам'яний — це стандартні проходи гри, решта сім — клони моделі Дерев'яного проходу.
- **Однакові правила для кожного проходу.** Прохід пропускає все, що гра дозволяє телепортувати, а також предмети, які ви вказали для цього проходу (або взагалі все). Він може також вимагати один чи кілька *глобальних ключів*, наприклад `defeated_eikthyr`, тож роботу проходу можна закріпити за босом.
- **Повідомлення**, коли прохід вимкнено, предмет заборонено або не виконані умови *глобального ключа*.
- **Кожен прохід має власні налаштування:** дозволені предмети, потрібні ключі, станція крафту, вартість будівництва, супутники та колір іконки на мапі. Зміни в менеджері конфігурації діють і на вже збудовані проходи, перебудовувати нічого не треба. Вимкнений прохід зникає з меню будівництва, поки його не ввімкнуть знову. Вже збудований вимкнений прохід показуватиме повідомлення при спробі ним скористатися. Опис проходу в меню будівництва перелічує, що він пропускає та чого вимагає.
- **Три режими роботи:** **Vanilla** - використовується стандартний механізм зв'язування проходів; **XPortal** - пункт призначення вибирається зі списку; **TargetPortal** - пункт призначення вибирається на карті.
- **Супутники та візки *(експериментально)*.** Приручені тварини, що йдуть за вами та візки, які ви тягнете, можуть пройти з вами.
- **Автоматичні іконки на мапі.** При будівництві проходу на карті для всіх гравців створюється іконка певного кольору (для кожного проходу свій колір), при руйнуванні проходу - зникає. Гравці не можуть прибирати чи закреслювати ці іконки.
- **Кожен прохід має власний вигляд:** свою текстуру, свій колір ефекту проходу (частинки, світло, світіння рун) і свою іконку в меню будівництва.
- **Екран завантаження.** Під час подорожі через прохід вихор на екрані завантаження перефарбовується в колір самого проходу, в який ви зайшли (`Use Recoloured Loading Screen`). Додатково (`Use New Loading Backgrounds`) під час подорожі чорне тло заміняється на зображення біомів. На весь екран відображається картинка біому, з якого ви переміщаєтесь. Якщо прохід веде в інший біом, у центрі вихору кругла картинка біому призначення.
- **Точки прив'язки:** проходи припасовуються до інших елементів будівлі. Усього три точки: по центру, спереду та ззаду.
- Для кожного проходу використовуються різні **матеріали** (дерево, камінь, залізо та чорний мармур).
- **Багатомовна підтримка:** 33 мови вбудовано в DLL (українська, російська та англійська перекладені автором, решта — за допомогою ШІ). Файл поруч із DLL перекриває будь-який вбудований текст.
- Необов'язкове зняття обмеження гри на довжину імені проходу.

## Тип матеріалу та міцність

Кожен прохід має свій **тип матеріалу** та **міцність**. Тип матеріалу гра використовує для структурної опори будівель: скільки ваги витримує елемент і як далеко сягає його опора.

| Прохід | Матеріал | Міцність |
| --- | --- | --- |
| Дерев'яний прохід | Дерево (без змін) | 400 (без змін) |
| Прохід з міцної деревини | Дерево | 500 |
| Прадавній прохід | Дерево | 600 |
| Обсидіановий прохід | Камінь | 700 |
| Прохід з чорного металу | Метал | 800 |
| Прохід з чорного мармуру | Мармур | 900 |
| Вогнеметалевий прохід | Метал | 1000 |
| Прохід із кровозлота | Мармур | 1200 |
| Кам'яний прохід | Камінь (без змін) | 1000 (без змін) |

## Переклад

Тексти мода **вбудовані в DLL**.
- Українська, англійська та російська — перекладені автором.
- **Усі інші мови — це переклади ШІ** (створені за допомогою `Claude`), у них можуть бути помилки чи неприродні формулювання. Виправлення вітаються: відредагуйте файл своєї мови та надайте мені (<b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord"> Discord</a></b> або <b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub"> GitHub</a></b>).
- Мови, перекладені за допомогою ШІ: Bulgarian, Chinese, Chinese_Trad, Croatian, Czech, Danish, Dutch, Estonian, Finnish, French, Georgian, German, Greek, Hindi, Hungarian, Italian, Japanese, Korean, Lithuanian, Macedonian, Norwegian, Polish, Portuguese_Brazilian, Romanian, Serbian, Slovak, Spanish, Swedish, Thai, Turkish.
- Не перекладено: Abenaki. Для мови без файлу показуються англійські тексти.

**Заміна перекладу.** Покладіть поруч із DLL файл із такою самою назвою (`ExtendedPortalSystem.LANGUAGE.json`): його тексти замінять вбудовані, а ключ, якого в ньому немає, лишається вбудованим. Так само можна додати мову: назва файлу має містити назву мови Valheim; скопіюйте `ExtendedPortalSystem.English.json`, перейменуйте й перекладіть значення (ключі, що починаються з `$EPS_`, лишаються без змін).

</details>

<details>
<summary><b>📥&nbsp;ВСТАНОВЛЕННЯ</b></summary>

**Вимоги:**
- BepInExPack Valheim
- Jotunn

**Встановлення:**
1. Покладіть `ExtendedPortalSystem.dll` у `BepInEx/plugins/`.
2. Мод **повинен бути встановлений** на **сервері** та у кожного **клієнта** однаковвої версії.
3. Запустіть гру один раз. Буде створено файл `BepInEx/config/BioHazardN7.ExtendedPortalSystem.cfg`.

</details>

<details>
<summary><b>🛠️&nbsp;НАЛАШТУВАННЯ</b></summary>

Конфіг-файл: `BepInEx/config/BioHazardN7.ExtendedPortalSystem.cfg`, створюється при першому запуску.

### `[0 - General]`

| Налаштування | За замовч. | Значення |
| --- | --- | --- |
| `Operating Mode` | `XPortal` | `Vanilla`, `XPortal` або `TargetPortal` |
| `Remove Portal Name Length Limit` | увімк. | Знімає обмеження гри на довжину імені проходу. |
| `Companion Search Radius` | 15 | Радіус у метрах навколо вас, у якому приручених тварин беруть через прохід із ввімкненим *Teleport Tamed Animals*. |
| `Use Replaced Portal Map Icon` | увімк. | *Тільки для клієнта.* Мітка проходу на мапі використовує підміну іконки гри від іншого мода, якщо вона є. Діє при наступному перемальовуванні мапи. |
| `Use Recoloured Loading Screen` | увімк. | *Тільки для клієнта.* Під час подорожі перефарбовує ефект вихору на на колір ефекту самого проходу, в який ви зайшли. Вимк. - оригінальний ефект. Діє при наступній подорожі. |
| `Use New Loading Backgrounds` | вимк. | *Тільки для клієнта.* Заміняється чорний екран під час подорожі на зображення біомів. На весь екран відображається картинка біому, з якого ви переміщаєтесь. Якщо прохід веде в інший біом, у центрі вихору кругла картинка біому призначення. Вимк.: чорне тло гри. Діє при наступній подорожі. |
| `LogLevel` | `Warning` | *Тільки для клієнта.* `Error`, `Warning`, `Info` або `Debug`. |
| `PingMapDisabled` | вимк. | *XPortal.* Прибирає кнопку **Показати на карті** для гравців. |
| `DisplayPortalColour` | увімк. | *XPortal, тільки для клієнта.* Кольорова мітка `>>` перед іменем кожного проходу в списку. |
| `HidePortalDistance` | вимк. | *XPortal.* Не показує відстань у списку. |
| `DefaultPortal` | `(0, 0, 0)` | *XPortal, тільки для клієнта.* Прохід, до якого ведуть нові проходи. Задається прапорцем **Default portal** у вікні проходу (значення це позиція проходу, нуль означає «немає»). |
| `Hide map pins` | увімк. | *TargetPortal, тільки для клієнта.* Ховає інші мітки на мапі, поки ви обираєте пункт призначення. Мітки мода AutoMapPins теж ховаються. |

### `[1 - Wood Portal]` ... `[9 - Stone Portal]`

Одна секція на прохід, у порядку меню будівництва. Цифри зберігають порядок у файлі й входять лише в назву секції.

| Налаштування | Значення |
| --- | --- |
| `Enabled` | Вмикає чи вимикає прохід. Вимкнений прохід прихований із меню будівництва та не працює. |
| `Allow Everything` | Дозволяє перенести всі предмети; перекриває `Allowed Items`. |
| `Allowed Items` | Id предметів через кому, які можна проносити додатково до того, що дозволяє гра, наприклад `Copper,Tin,Bronze`. |
| `Require Global Keys` | Чи перевіряти ключі нижче. |
| `Required Global Keys` | Глобальні ключі через кому, наприклад `defeated_eikthyr,defeated_gdking`. |
| `Crafting Station` | Станція, яка має бути поруч, щоб збудувати прохід: ім'я префаба, порожньо означає «немає». У менеджері конфігурації редагується як випадаючий список. |
| `Building Cost` | Вартість будівництва: записи `item,amount,refund` через `\|`, наприклад `Wood,8,true\|LeatherScraps,4,false`. У менеджері конфігурації редагується по рядках. |
| `Teleport Tamed Animals` | Брати тварин-послідовників через цей прохід. |
| `Teleport Carts` | Брати ваш віз через цей прохід. |
| `Portal Colour` | `#RRGGBB`. Тонує іконку проходу на мапі й мітку `>>` у списку XPortal. |

Назви предметів, станцій і ключів не залежать від регістру. Id предметів: <https://valheim.fandom.com/wiki/Item_IDs>. Якщо у вартості вказано предмет, якого не існує, вартість не застосовується, лишається попередня; прохід без придатної вартості ніколи не можна збудувати безкоштовно.

</details>

<details>
<summary><b>⛓️&nbsp;СУМІСНІСТЬ</b></summary>

- **Не можна використовувати разом із** Advanced Portals (`randyknapp.mods.advancedportals`), XPortal (`yay.spikehimself.xportal`) чи TargetPortal (`org.bepinex.plugins.targetportal`). BepInEx не завантажує цей мод, якщо будь-який із них встановлено, оскільки цей мод робить те саме. *Робота з іншими модами на портали не перевірялась.*
- **AutoMapPins (Grandpa):** працює поряд із ним; у режимі TargetPortal його мітки ховаються разом з іншими мітками, коли ввімкнено `Hide map pins`. AutoMapPins малює власні іконки для проходів Wood і Stone: вимкніть його категорію `portals`, щоб на одному проході не було двох іконок.
- Моди, що підміняють іконку мітки проходу.
- Моди, що додають власні станції крафту, можна використати в *Crafting Station → Custom*.

</details>

<details>
<summary><b>📜&nbsp;АВТОРИ ТА ПОДЯКИ</b></summary>

**ExtendedPortalSystem** натхненний ідеями, реалізованими в:
- **AdvancedPortals** від **RandyKnapp**: портали з власними правилами предметів;
- **XPortal** від **SpikeHimself**: вибір пункту призначення кожного порталу зі списку;
- **TargetPortal** від **Smoothbrain**: вибір порталу призначення на карті.<br>
Вихідний код чи будь-які ресурси авторів оригінальних робіт в розробці моду **не використовувалися**.

</details>

<details>
<summary><b>📝&nbsp;СПИСОК ЗМІН</b></summary>

## 1.0.1

- **Виправлено:** мод порушував роботу авторизації адміністратора в Server Devcommands на виділених серверах.

## 1.0.0

- Перший випуск.

</details>

</details>

---

<details>
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/12pxflag_usa.png" alt="English"> English</b></summary>

# Extended Portal System

This mod adds 7 portals to the 2 already present in Valheim. It features 3 operating modes: Vanilla, XPortal, and TargetPortal. For all portals, you can configure:
- a global key (e.g., a requirement to defeat a specific boss);
- the construction recipe;
- the ability to transport game-restricted resources, tamed animals, and carts.

---

<details>
<summary><b>📖&nbsp;DETAILED DESCRIPTION</b></summary>

- **Nine portals in the build menu**, in this order: Wood, Corewood, Ancient, Obsidian, Black Metal, Black Marble, Flametal, Bloodgold and Stone. Wood and Stone are the game's own portals; the other seven are clones of the Wood Portal model.
- **The same rules for every portal.** A portal lets through everything the game allows to teleport and the items you list for that portal (or everything, if you allow it). It can also require one or more *global keys*, for example `defeated_eikthyr`, This lets you make portal access conditional on defeating a boss.
- **Messages** when a portal is turned off, when an item is not allowed, or when a *Global key* is missing.
- **Each portal has its own settings:** allowed items, required keys, crafting station, build cost, companions and colour. Changes made in the Configuration Manager are applied to portals that are already built, no rebuilding needed. A disabled portal disappears from the build menu until you enable it again. An already-built disabled portal displays a message if someone tries to use it. The portal's description in the build menu lists what it lets through and what it requires.
- **Three travel modes:** **Vanilla** – uses the standard portal-linking mechanism; **XPortal** – the destination is selected from a list; **TargetPortal** – the destination is selected on the map.
- **Companions and carts *(experimental)*.** Tamed animals that follow you and the carts you pull can go through with you, per portal.
- **Automatic map icons.** When a portal is built on the map, an icon of a specific colour is created for all players (each portal has a unique colour); when the portal is destroyed, the icon disappears. Players cannot remove or cross out these icons.
- **Each portal has its own look:** its own texture, its own colour of the portal effect (particles, light, glow of the runes), its own build menu icon.
- **Loading screen.** While you travel through a portal, the swirl on the loading screen takes the colour of the portal you entered (`Use Recoloured Loading Screen`). Optionally (`Use New Loading Backgrounds`) the black background can be replaced by pictures of the biomes: a random picture of the biome you leave fills the screen, and when the portal leads to another biome, a random picture of the destination biome shows in the middle of the swirl, as if through a window.
- **Snap points:** the portals snap to other build pieces. There are 3 points in total: Center, Front, and Back.
- Each portal uses different **materials** (wood, stone, iron, and black marble).
- **Multilingual support:** 33 languages ​​are built into the DLL (Ukrainian, Russian and English were translated by a human; the rest were translated by AI). A file placed next to the DLL will override any built-in text.
- Optional removal of the game's limit on the length of a portal's name.

## Material type and health

Every portal has a **material type** and **health**. The material type is what the game uses for the structural support of buildings: how much weight a piece can carry and how far its support reaches.

| Portal | Material | Health |
| --- | --- | --- |
| Wood | Wood | 400 (default) |
| Corewood | Wood | 500 |
| Ancient | Wood | 600 |
| Obsidian | Stone | 700 |
| Black Metal | Iron | 800 |
| Black Marble | Marble | 900 |
| Flametal | Iron | 1000 |
| Bloodgold | Marble | 1200 |
| Stone | Stone | 1000 (default) |

## Translations

The texts of the mod are **built into the DLL**.
- Ukrainian, English and Russian are written by the author.
- **All the other languages are AI translations** (made with `Claude`) and may contain mistakes or unnatural wording. Corrections are welcome: edit the file of your language and send it back (<b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord"> Discord</a></b> or <b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub"> GitHub</a></b>).
- AI-translated languages: Bulgarian, Chinese, Chinese_Trad, Croatian, Czech, Danish, Dutch, Estonian, Finnish, French, Georgian, German, Greek, Hindi, Hungarian, Italian, Japanese, Korean, Lithuanian, Macedonian, Norwegian, Polish, Portuguese_Brazilian, Romanian, Serbian, Slovak, Spanish, Swedish, Thai, Turkish.
- Not translated: Abenaki. A language that has no file shows the English texts.

**Overriding a translation.** Put a file with the same name next to the DLL (`ExtendedPortalSystem.LANGUAGE.json`): its texts replace the built-in ones, while any keys it does not contain retain their built-in text. You can add a language in the same way: the file name must contain a Valheim language name; copy `ExtendedPortalSystem.English.json`, rename it and translate the values (the keys that start with `$EPS_` stay as they are).

</details>

<details>
<summary><b>📥&nbsp;INSTALLATION</b></summary>

**Requirements:**
- BepInExPack Valheim
- Jotunn

**Installation:**
1. Put `ExtendedPortalSystem.dll` into `BepInEx/plugins/`.
2. The mod **must be installed** on the **server** and on every **client**. It must be the same version.
3. Start the game once. The config file `BepInEx/config/BioHazardN7.ExtendedPortalSystem.cfg` is created.

</details>

<details>
<summary><b>🛠️&nbsp;CONFIGURATION</b></summary>

The config file is `BepInEx/config/BioHazardN7.ExtendedPortalSystem.cfg`, created on the first launch.

### `[0 - General]`

| Setting | Default | Meaning |
| --- | --- | --- |
| `Operating Mode` | `XPortal` | `Vanilla`, `XPortal` or `TargetPortal`. |
| `Remove Portal Name Length Limit` | on | Lifts the game's limit on the length of a portal's name. |
| `Companion Search Radius` | 15 | Radius in metres around you in which tamed animals are taken through a portal that has *Teleport Tamed Animals* on. |
| `Use Replaced Portal Map Icon` | on | *Client only.* The portal pin on the map uses another mod's replacement of the game's icon, if there is one. Applies at the next map redraw. |
| `Use Recoloured Loading Screen` | on | *Client only.* The swirl on the loading screen takes the colour of the portal you entered. Off: the game's original loading screen. Applies to the next journey. |
| `Use New Loading Backgrounds` | off | *Client only.* Pictures of the biomes on the loading screen: a picture of the biome you leave on the whole screen and, when the portal leads to another biome, a round picture of that biome in the middle of the swirl. Off: the game's black background. Applies to the next journey. |
| `LogLevel` | `Warning` | *Client only.* `Error`, `Warning`, `Info` or `Debug`. |
| `PingMapDisabled` | off | *XPortal.* Removes the **Show on map** button, for players who play without a map. |
| `DisplayPortalColour` | on | *XPortal, client only.* The coloured `>>` tag in front of each portal's name in the list. |
| `HidePortalDistance` | off | *XPortal.* Leaves the distance out of the list. |
| `DefaultPortal` | `(0, 0, 0)` | *XPortal, client only.* The portal that new portals lead to; set it with the **Default portal** tick in the portal window (the value is that portal's position, zero means none). |
| `Hide map pins` | on | *TargetPortal, client only.* Hides other map pins while you pick a destination. Pins of the AutoMapPins mod are hidden too. |

### `[1 - Wood Portal]` ... `[9 - Stone Portal]`

One section per portal, in the order of the build menu. The numbers keep the order in the file; they are only part of the section name.

| Setting | Meaning |
| --- | --- |
| `Enabled` | Turns the portal on or off. A disabled portal is hidden from the build menu and does not work. |
| `Allow Everything` | Lets every item through; overrides `Allowed Items`. |
| `Allowed Items` | Comma separated item ids that may go through in addition to what the game allows, e.g. `Copper,Tin,Bronze`. |
| `Require Global Keys` | Whether the keys below are checked. |
| `Required Global Keys` | Comma separated global keys, e.g. `defeated_eikthyr,defeated_gdking`. |
| `Crafting Station` | The station that has to be near for the portal to be built: a prefab name, empty for none. Edited as a drop-down list in the Configuration Manager. |
| `Building Cost` | Cost to build: `item,amount,refund` entries separated by `\|`, e.g. `Wood,8,true\|LeatherScraps,4,false`. Edited row by row in the Configuration Manager. |
| `Teleport Tamed Animals` | Take followers through this portal. |
| `Teleport Carts` | Take your cart through this portal. |
| `Portal Colour` | `#RRGGBB`. Tints the portal's map icon and its `>>` tag in the XPortal list. |

Item, station and key names are not case sensitive. Item ids: <https://valheim.fandom.com/wiki/Item_IDs>. If a cost names an item that does not exist, the cost is not applied and the previous one stays; a portal that has no usable cost yet is never buildable for free.

</details>

<details>
<summary><b>⛓️&nbsp;COMPATIBILITY</b></summary>

- **Cannot be used together with** Advanced Portals (`randyknapp.mods.advancedportals`), XPortal (`yay.spikehimself.xportal`) or TargetPortal (`org.bepinex.plugins.targetportal`). BepInEx does not load this mod if any of them is installed, since this mod does the same thing. *Compatibility with other portal mods has not been tested.*
- **AutoMapPins (Grandpa):** works alongside it; in TargetPortal mode its pins are hidden together with the other pins when `Hide map pins` is on. AutoMapPins draws its own icons for the Wood and Stone portals: turn off its `portals` category to avoid two icons on one portal.
- Mods that replace the portal map pin's picture: see `Use Replaced Portal Map Icon`.
- Mods that add their own crafting stations can be used in *Crafting Station → Custom*.

</details>

<details>
<summary><b>📜&nbsp;CREDITS</b></summary>

**ExtendedPortalSystem** is inspired by ideas implemented in:
- **AdvancedPortals** by **RandyKnapp**: portals with their own item rules;
- **XPortal** by **SpikeHimself**: choosing the destination of each portal from a list;
- **TargetPortal** by **Smoothbrain**: choosing the destination portal on the map.<br>
Source code or any resources from the authors of the original works were **not used** in the development of the mod.

</details>

<details>
<summary><b>📝&nbsp;CHANGELOG</b></summary>

## 1.0.1

- **Fixed:** the mod broke the admin authorization of Server Devcommands on dedicated servers.

## 1.0.0

- Initial release.

</details>

</details>

---

<details>
<summary><b>🌄&nbsp;Screens</b></summary>

![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_01.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_02.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_03.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_04.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_05.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_06.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_07.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_08.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_09.jpg)
![ExtendedPortalSystem](https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/EPS_Screen_10.jpg)

</details>

| <b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord"> Discord</a></b> | <b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub"> GitHub</a></b> |
|----|----|