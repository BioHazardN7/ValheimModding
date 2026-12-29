<h1 align="center"><b>More Ore Deposits Rework</b></h1>
<p align="center"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_09.jpg" alt="Poster" width="50%"></p><hr>

<details style="text-align: justify; padding: 10px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/Flag_UK_512.png" alt="Українська" width="23">&nbsp;Українська</b></summary>

Додає у світ невеликі поклади руди та багатоетапну переробку золота.<br>
Засновано на <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/More_Ore_Deposits/">More Ore Deposits</a></b> v1.4.1 автора <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/">warpalicious</a></b>.

---

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📖&nbsp;ДЕТАЛЬНИЙ ОПИС</b></summary>

- Під час генерації світу з'являються невеликі поклади золота в Чорному лісі, заліза й вугілля на болотах, срібла в горах, чорного металу на рівнинах. Поклади видобуваються кайлом.
- Кожен поклад отримує випадкове значення глибини розміщення при генерації.
- **Вилочка** (Wishbone) реагує на поклади золота й срібла поблизу; для кожного покладу це налаштовується.
- Для видобутку руди необхідна кирка відповідного рівня.
- Багатоетапна переробка золота (всі числа налаштовуються):
  - **Поклад золота** дає **низькопробну золоту руду**;
  - **Плавильня**: 2 шт. низькопробної золотої руди -> 1 од. **золотої руди**;
  - **Доменна піч**: 1 од. золотої руди -> 1 **золотий злиток**;
  - **Чорна кузня** (рівень 3): 1 золотий злиток -> 100 **монет**;
  - **Стос золота** - прикраса в меню молотка (як і стоси інших металів);
  - Низькопробну золоту руду, золоту руду та золоті злитки можна **продати торговцям**;
  - Низькопробну золоту руду, золоту руду та золоті злитки **не можна телепортувати**.
- Працює разом із модом на навичку **Mining** від SmoothBrain: за видобуток покладів нараховується досвід навички, а її бонуси діють за правилами мода Mining.
- Сумісний з **Armory** від *Therzie* (не обов'язковий): плавильня `Armory_TW` переплавляє низькопробну золоту руду на золоту руду так само, як звичайна плавильня (золоту руду на злитки не переплавляє).

## Поклади

| Префаб | Біом | Рівень кирки | Покладів на зону | Випадає руди за замовчуванням |
|---|---|---|---|---|
| `MineRock_Gold` | Чорний ліс | 1 (бронзове кайло) | 0 - 2 | 1 - 2 низькопробної золотої руди |
| `MineRock_Iron_Small` | Болото | 2 (залізне кайло) | 0 - 2 | 2 - 3 залізної руди |
| `MineRock_Silver_Small` | Гори | 2 (залізне кайло) | 0 - 1 | 2 - 3 срібної руди |
| `MineRock_Blackmetal` | Рівнини | 3 (кайло з чорного металу) | 0 - 2 | 2 - 3 брухту чорного металу |
| `MineRock_Coal` | Болото | 0 (кайло з оленячого рогу) | 0 - 2 | 2 - 4 вугілля |

**Поклад заліза** дає *залізну руду* замість *металобрухту* (як було в оригінальній версії).

## Переклад

Тексти мода **вбудовані в DLL**.
- Українська, англійська та російська — перекладені автором.
- **Усі інші мови — це переклади ШІ** (створені за допомогою `Claude`), у них можуть бути помилки чи неприродні формулювання. Виправлення вітаються: відредагуйте файл своєї мови та надайте мені (<b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord"> Discord</a></b> або <b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub"> GitHub</a></b>).
- Abenaki поки не перекладена (показується англійська).
- Мови, перекладені за допомогою ШІ: Bulgarian, Chinese, Chinese_Trad, Croatian, Czech, Danish, Dutch, Finnish, French, Georgian, German, Greek, Hindi, Hungarian, Icelandic, Italian, Japanese, Korean, Lithuanian, Macedonian, Norwegian, Polish, Portuguese_Brazilian, Portuguese_European, Romanian, Serbian, Slovak, Spanish, Swedish, Thai, Turkish.

**Заміна перекладу.** Покладіть поруч із DLL файл із такою самою назвою (`MoreOreDepositsRework.LANGUAGE.json`): його тексти замінять вбудовані, а ключ, якого в ньому немає, лишається вбудованим. Так само можна додати мову: назва файлу має містити точну назву мови Valheim (з великої літери, як у списку мов гри); скопіюйте `MoreOreDepositsRework.English.json`, перейменуйте й перекладіть значення.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📥&nbsp;ВСТАНОВЛЕННЯ</b></summary>

**Вимоги:**
- BepInExPack Valheim
- Jotunn

**Встановлення:**
1. Покладіть `MoreOreDepositsRework.dll` у `BepInEx/plugins/`.
2. Мод **повинен бути встановлений** на **сервері** та у кожного **клієнта** однакової версії.
3. Запустіть гру один раз. Буде створено файл `BepInEx/config/BioHazardN7.MoreOreDepositsRework.cfg`.

**Новий світ**:
- поклади з'являться під час генерації (нічого робити не треба).

**Наявний світ**
- поклади з'являються лише в не згенерованих зонах. Встановіть **Upgrade World** від **JereKuusela**, відкрийте консоль (F5) і виконайте:
`vegetation_reset MineRock_Gold,MineRock_Iron_Small,MineRock_Silver_Small,MineRock_Blackmetal,MineRock_Coal biomes=BlackForest,Swamp,Mountain,Plains start`
- Повідомлення `## skipped by having wrong biomes` нормальні.

> **Оновлення з *More Ore Deposits* 1.4.x:** префаби перейменовано, GUID плагіна змінився, тому старі поклади в уже згенерованих зонах зникнуть, а старий файл конфігурації не використовується. Виконайте команду вище, щоб створити нові поклади.

> **Несумісність з оригінальним *More Ore Deposits*:** цей мод замінює оригінал (GUID `com.bepinex.MoreOreDeposits`) і **не завантажиться**, якщо оригінал встановлений: BepInEx напише помилку про несумісність у `LogOutput.log`, а працюватиме лише старий мод. Залиште лише один з них. Золота руда зі старої версії (`MoreOreDeposits_GoldOre`) після переходу зникне з інвентарів, скринь і землі, тож використайте її заздалегідь.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>🛠️&nbsp;НАЛАШТУВАННЯ</b></summary>

Файл: `BepInEx/config/BioHazardN7.MoreOreDepositsRework.cfg`, створюється при першому запуску. Усі параметри синхронізуються з сервером.

| Секція | Параметр | За замовчуванням | Примітка |
|---|---|---|---|
| 1 - Ore drops | `<руда> Drop Min` / `Drop Max` | золото 1 / 2, залізо 2 / 3, срібло 2 / 3, чорний метал 2 / 3, вугілля 2 / 4 | Цілі числа 0-100. Якщо min > max, вони міняються місцями автоматично |
| 2 - Gold processing | `Low-grade ore per Gold ore` | 2 | Плавильня: скільки низькопробної золотої руди йде на одну золоту руду, діє одразу |
| 2 - Gold processing | `Gold ore per Gold ingot` | 1 | Доменна піч: скільки золотої руди йде на один злиток, діє одразу |
| 2 - Gold processing | `Coins per Gold ingot` | 100 | Скільки монет буде виготовлено з одного золотого злитка |
| 2 - Gold processing | `Black forge level for coins` | 3 | Мінімальний рівень станції (1-6, найвищий рівень у грі), діє одразу |
| 2 - Gold processing | `Smelter time per low-grade ore (seconds)` | 30 | Час на переплавку, інші руди не змінюються |
| 2 - Gold processing | `Blast furnace time per gold ore (seconds)` | 30 | див. вище |
| 2 - Gold processing | `Black forge time for coins (seconds)` | 2 | Час кування за рецептом монет (смужка прогресу), інші рецепти не змінюються |
| 3 - Trader prices | `Low-grade gold ore sell value` | 15 | Монет за предмет, 0 = не продається |
| 3 - Trader prices | `Gold ore sell value` | 50 | див. вище |
| 3 - Trader prices | `Gold ingot sell value` | 75 | див. вище |
| 4 - Burial depth | `<поклад> burial depth min (m)` / `max (m)` | золото 0,75 / 1,5, залізо 0,25 / 0,75, срібло 0,75 / 2, чорний метал 0,5 / 1, вугілля 0,25 / 0,5 | Додаткова глибина під землею в точці, де з'являється поклад; кожен поклад отримує випадкове значення між min і max. 0 / 0 = як розмістила гра. Враховується при генерації зони |
| 5 - Wishbone | `<поклад> reacts to Wishbone` | золото й срібло увімкнено, інші вимкнено | Прапорець: Wishbone реагує на поклад або ні. Використовується ванільна дальність Wishbone. Діє на поклади, створені після зміни |
| 6 - Pickaxe tier | `<поклад> pickaxe tier` | золото 1, залізо 2, срібло 2, чорний метал 3, вугілля 0 | Мінімальна кирка: 0 Antler, 1 Bronze, 2 Iron, 3 Black Metal (чотири ванільні кирки). Діє на поклади, створені після зміни |

*Змінені значення випадіння стосуються покладів, створених або завантажених після зміни. Уже завантажені поклади зберігають старі значення до перезавантаження зони.*

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>🔧&nbsp;ВИПРАВЛЕННЯ ПОМИЛОК</b></summary>

- <b>Навичка <a href="https://valheim.hexium.gg/mods/Smoothbrain/Mining">Mining</a> (<a href="https://valheim.hexium.gg/teams/Smoothbrain">SmoothBrain</a>):</b> в оригінальному моді її робота з покладами не підтримувалася. Тепер поклади сумісні з навичкою: за видобуток нараховується досвід (перевірено в грі). Поклад є звичайним об'єктом, який руйнується лише кайлом, а саме такі об'єкти мод Mining вважає ціллю добування.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📜&nbsp;АВТОРИ ТА ПОДЯКИ</b></summary>

Даний мод заснований на <b><a href="https://github.com/jneb802/More-Ore-Deposits">вихідному коді</a></b> мода <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/More_Ore_Deposits/">More Ore Deposits</a></b> v1.4.1 автора <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/">warpalicious</a></b>. Деякі механіки були доопрацьовані, розширені та перероблені за допомогою ШІ (<b><a href="https://claude.ai/">Claude</a></b>).

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📝&nbsp;СПИСОК ЗМІН</b></summary>

## 2.0.1

### Нове: сумісність з Armory (Therzie)

- Плавильня `Armory_TW` тепер переплавляє **низькопробну золоту руду** (`GoldOreLowGrade`) на **золоту руду** (`PureGoldOre`) з тим самим співвідношенням, часом переробки й правилами, що й звичайна плавильня.
- `Armory_TW` не переплавляє золоту руду на золоті злитки: це, як і раніше, робота доменної печі.
- Armory не є обов'язковою залежністю.

### Виправлені помилки

- **Непарний шматок руди міг пропасти**: за непарної кількості шматків (наприклад, 5) плавильня споживала останній і чекала на ще один, а якщо її зламати, цей шматок губився. Тепер неповний набір не починається: шматок чекає в черзі, вугілля не витрачається.
- Інші руди з тієї самої черги переплавляються як зазвичай, попереду шматка, що чекає.
- Якщо зруйнувати або розібрати піч, повертаються й шматки, вже спожиті для незавершеного результату, зокрема ті, що залишилися з версії 2.0.0.
- Правила враховують співвідношення з конфігу, тож діють і для золотої руди в доменній печі, якщо на злиток потрібно більше 1 шматка.

## 2.0.0

### Нове: багатоетапна переробка золота

- Стару поведінку "1 золота руда в плавильні дає 20 монет" прибрано. Натомість запроваджено багатоетапну переробку золота (див. нижче).
- З **покладу золота** (`MineRock_Gold`) добувається новий предмет **низькопробна золота руда** (`GoldOreLowGrade`). Випадіння за замовчуванням 1 - 2.
- У **плавильні** низькопробна золота руда переплавляється на **золоту руду** (`PureGoldOre`). За замовчуванням потрібно 2 шматки. Якщо шматків не вистачає на повний набір, плавильня їх запам'ятовує, тож нічого не губиться.
- У **доменній печі** золота руда переплавляється на **золотий злиток** (`PureGold`). Кількість золотої руди на один злиток налаштовується (`Gold ore per Gold ingot`, за замовчуванням 1), так само як кількість низькопробної золотої руди на золоту руду в плавильні.
- У **чорній кузні** (за замовчуванням рівень 3) можна виготовити 100 монет з одного золотого злитка (за замовчуванням).
- **Стос золота** - новий елемент будівництва (`bar_puregold_stack`). Будується із золотих злитків (вартість 30 золотих злитків, як у всіх стосів металів).
- Низькопробну золоту руду, золоту руду й золоті злитки **не можна телепортувати**.
- Низькопробну золоту руду, золоту руду й золоті злитки **можна продати торговцям**.
- Нові секції конфігу `2 - Gold processing` та `3 - Trader prices` (співвідношення, монет за злиток, рівень станції, час переробки, ціни продажу). Усі параметри лише для адміністратора й синхронізуються з сервером.
- Нова секція конфігу `4 - Burial depth`: кожен поклад можна заглибити на випадкову відстань під землю в точці, де його розмістила гра (мінімальна й максимальна глибина в метрах). Глибина відраховується від землі в цій точці, а не від рівня моря. Застосовується один раз до новоствореного покладу (маленький компонент зберігає це в даних покладу, тож поклад ніколи не зсувається двічі). За замовчуванням: золото 0,75 / 1,5, залізо 0,25 / 0,75, срібло 0,75 / 2, чорний метал 0,5 / 1, вугілля 0,25 / 0,5 (0 / 0 = як розмістила гра).
- Нова секція конфігу `5 - Wishbone`: прапорець для кожного покладу, Wishbone реагує на нього чи ні. Використовується ванільна дальність Wishbone (береться з ванільної срібної жили). Увімкнено для золота й срібла, вимкнено для решти.
- Нова секція конфігу `6 - Pickaxe tier`: мінімальна кирка кожного покладу (0 Antler, 1 Bronze, 2 Iron, 3 Black Metal). Рівень заданий для кожного покладу. За замовчуванням: золото 1, залізо 2, срібло 2, чорний метал 3, вугілля 0.
- Залізний поклад тепер дає `IronOre` замість `IronScrap` (параметри конфігу `IronOre Drop Min / Max`).

### Назви префабів

- Поклади перейменовано та приведено до вигляду ванільних: `MineRock_Gold`, `MineRock_Iron_Small`, `MineRock_Silver_Small`, `MineRock_Blackmetal`, `MineRock_Coal`. Поклад заліза перейменовано на `MineRock_Iron_Small`, оскільки в грі вже є `MineRock_Iron` і на карті з'являється саме ванільний.
- Префаби предметів перейменовано: `PureGold` (золотий злиток), `PureGoldOre` (золота руда), `GoldOreLowGrade` (низькопробна золота руда), елемент будівництва `bar_puregold_stack`. Вони не конфліктують з предметами й елементами Valheim 1.0.
- Команда `vegetation_reset` у README використовує нові назви.

### Переклади

- Модуль перекладу переписано. Основа — англійська: кожна мова гри отримує англійський текст, потім власний вбудований в DLL файл перекладу, потім файл перекладу поряд з DLL, тож відсутній ключ завжди показує англійську, а не сирий токен чи текст іншої мови. Лог показує поточну мову гри.
- Назви токенів змінено з `<Name>_warp` на `MODR_<Name>`. Файли-перевизначення для 1.4.x треба оновити.
- Файли перекладу зашито в DLL і названо `MoreOreDepositsRework.LANG.json`. Файл з такою самою назвою поруч із DLL (або в папці `translations` поруч) замінює вбудовані тексти по ключах і може додати мову, якої немає у вбудованих. Читаються лише файли, що починаються з `MoreOreDepositsRework.` (або старого `MoreOreDeposits.`), тому JSON інших модів ігноруються.
- Український текст (автора) взято за основу, а всі інші переклади оновлено з нього.
- Нові мови: Croatian, Georgian, Greek і Serbian (кирилицею). **Усі переклади, крім українського, англійського та російського згенеровано ШІ (Claude)** і вони можуть містити помилки; про це сказано в README. Abenaki є мовою Valheim, але поки не перекладена (показується англійська); завантажувач уже приймає `MoreOreDepositsRework.Abenaki.json`.

### Виправлені помилки

- **Український (і будь-який неанглійський) текст не показувався**: тексти передавалися в Jotunn уже після того, як гра налаштувала мову, тому з'являлася лише англійська. Тепер мод кладе свої тексти прямо в локалізацію гри, на старті й щоразу, коли мова налаштовується чи змінюється. Рядок логу `Translations: ... Game language: ...` показує поточну мову гри й кількість завантажених файлів.
- **Навичка Mining (SmoothBrain)**: в оригінальному моді вона не працювала разом із цим модом. Тепер поклади сумісні з Mining: за видобуток нараховується досвід навички (перевірено в грі). Поклад побудований як `Destructible`, що приймає шкоду лише від кайла й має імунітет до рубання, — саме такі об'єкти мод Mining вважає ціллю добування. Якщо обидва моди встановлені, цей мод завантажується після Mining і пише в лог, що Mining виявлено.
- **Налаштування випадіння**: значення — цілі числа з фіксованим діапазоном (0 - 100) замість довільного вводу. Min і max, введені навпаки, міняються місцями автоматично.
- **VNEI**: вихід більше не множиться патчем Harmony. Кількість монет зберігається в рецепті, тож VNEI показує справжнє число. Невидимими для VNEI лишаються співвідношення плавильні та доменної печі («N руди -> 1»), він показує 1 : 1.

### Примітки

- Наявні світи: поклади, створені версією 1.4.x, мають старі назви префабів і зникають. Створіть їх знову командою `vegetation_reset` з README.
- Несумісність з оригінальним *More Ore Deposits* (GUID `com.bepinex.MoreOreDeposits`): мод позначено як несумісний, тож при одночасній установці він не завантажується (BepInEx пише про це в лог). Залиште лише один мод.

## 1.4.1

- Повернуто оригінальну іконку сторінки мода з версії 1.3.5. Без змін геймплею.

## 1.4.0

- Оновлено для Valheim 1.0. Префаб власної золотої руди перейменовано, щоб не конфліктувати з новим предметом GoldOre з гри. Виправлено документацію випадіння вугілля, срібла й золота. Додано перевірки пакета релізу.

## 1.1.0

- Додано предмет золота руда, локалізацію для всіх 36 мов Valheim, покращено бандли ассетів.

## 0.0.1

- Перший реліз.

</details>

</details>

<details style="text-align: justify; padding: 10px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/Flag_US_512.png" alt="English" width="23">&nbsp;English</b></summary>

Adds small ore deposits to the world and a multi-stage gold processing chain.<br>
Based on <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/More_Ore_Deposits/">More Ore Deposits</a></b> v1.4.1 by <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/">warpalicious</a></b>.

---

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📖&nbsp;DETAILED DESCRIPTION</b></summary>

- During world generation, small deposits appear: gold in the Black Forest, iron and coal in the swamps, silver in the mountains, and black metal on the plains. These deposits are mined using a pickaxe.
- Each deposit is assigned a random depth value upon generation.
- The **Wishbone** reacts to nearby gold and silver deposits; this can be changed for every deposit.
- A pickaxe of the appropriate level is required to mine ore.
- Multi-stage gold processing (all numbers are configurable):
  - **Gold deposit** drops **Low-grade gold ore**;
  - **Smelter**: 2 Low-grade gold ore -> 1 **gold ore**;
  - **Blast furnace**: 1 gold ore -> 1 **gold ingot**;
  - **Black forge** (level 3): 1 gold ingot -> 100 **coins**;
  - **Gold stack** - a decoration for the Hammer menu (as well as piles of other metals);
  - Low-grade gold ore, gold ore and gold ingots can be **sold to traders**;
  - Low-grade gold ore, gold ore and gold ingots **cannot be teleported**;
- Works together with SmoothBrain's **Mining** skill mod: mining the deposits gives skill experience, and the skill bonuses follow the rules of the Mining mod.
- Compatible with **Armory** by *Therzie* (optional): the smelter `Armory_TW` smelts low-grade gold ore into gold ore just like the vanilla one (Dosn't smelt gold ore into ingots).

## Deposits

| Prefab | Biome | Pickaxe tier | Deposits per zone | Drops (default) |
|---|---|---|---|---|
| `MineRock_Gold` | Black Forest | 1 (bronze pickaxe) | 0 - 2 | 1 - 2 low-grade gold ore |
| `MineRock_Iron_Small` | Swamp | 2 (iron pickaxe) | 0 - 2 | 2 - 3 iron ore |
| `MineRock_Silver_Small` | Mountain | 2 (iron pickaxe) | 0 - 1 | 2 - 3 silver ore |
| `MineRock_Blackmetal` | Plains | 3 (black metal pickaxe) | 0 - 2 | 2 - 3 black metal scrap |
| `MineRock_Coal` | Swamp | 0 (antler pickaxe) | 0 - 2 | 2 - 4 coal |

The **iron deposit** drops *Iron Ore* instead of *Scrap Iron* (as was the case in the original version).

## Translations

The texts of the mod are **built into the DLL**.
- Ukrainian, English and Russian are written by the author.
- **All the other languages are AI translations** (made with `Claude`) and may contain mistakes or unnatural wording. Corrections are welcome: edit the file of your language and send it back (<b><a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_discord.png" alt="Discord"> Discord</a></b> or <b><a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/icon_github.png" alt="GitHub"> GitHub</a></b>).
- Abenaki is not translated yet (English is shown).
- AI-translated languages: Bulgarian, Chinese, Chinese_Trad, Croatian, Czech, Danish, Dutch, Finnish, French, Georgian, German, Greek, Hindi, Hungarian, Icelandic, Italian, Japanese, Korean, Lithuanian, Macedonian, Norwegian, Polish, Portuguese_Brazilian, Portuguese_European, Romanian, Serbian, Slovak, Spanish, Swedish, Thai, Turkish.

**Overriding a translation.** Put a file with the same name next to the DLL (`MoreOreDepositsRework.LANGUAGE.json`): its texts replace the built-in ones, while any keys it does not contain retain their built-in text. You can add a language in the same way: the file name must contain the exact Valheim language name (capitalised, as in the language list of the game); copy `MoreOreDepositsRework.English.json`, rename it and translate the values.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📥&nbsp;INSTALLATION</b></summary>

**Requirements:**
- BepInExPack Valheim
- Jotunn

**Installation:**
1. Put `MoreOreDepositsRework.dll` into `BepInEx/plugins/`.
2. The mod **must be installed** on the **server** and on every **client**. It must be the same version.
3. Start the game once. The config file `BepInEx/config/BioHazardN7.MoreOreDepositsRework.cfg` is created.

**New world**:
- deposits appear during world generation (nothing to do).

**Existing world**
- deposits only appear in zones that are not generated yet. Install **Upgrade World** by **JereKuusela**, open the console (F5) and run:
`vegetation_reset MineRock_Gold,MineRock_Iron_Small,MineRock_Silver_Small,MineRock_Blackmetal,MineRock_Coal biomes=BlackForest,Swamp,Mountain,Plains start`
- `## skipped by having wrong biomes` messages are expected.

> **Upgrading from *More Ore Deposits* 1.4.x:** the prefabs were renamed and the plugin GUID changed, so the old deposits in already generated zones disappear and the old config file is not used. Run the command above to spawn the new ones.

> **Incompatible with the original *More Ore Deposits*:** this mod replaces the original (GUID `com.bepinex.MoreOreDeposits`) and **will not load** when the original is installed: BepInEx writes an incompatibility error to `LogOutput.log` and only the old mod runs. Keep only one of them. Gold ore from the old version (`MoreOreDeposits_GoldOre`) disappears from inventories, chests and the ground after the switch, so use it beforehand.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>🛠️&nbsp;CONFIGURATION</b></summary>

File: `BepInEx/config/BioHazardN7.MoreOreDepositsRework.cfg`, created on the first launch. All entries are synchronised from the server.

| Section | Entry | Default | Notes |
|---|---|---|---|
| 1 - Ore drops | `<ore> Drop Min` / `Drop Max` | gold 1 / 2, iron 2 / 3, silver 2 / 3, black metal 2 / 3, coal 2 / 4 | Whole numbers 0-100. If min > max they are swapped automatically |
| 2 - Gold processing | `Low-grade ore per Gold ore` | 2 | Smelter: how many Low-grade gold ore make one Gold ore, applies immediately |
| 2 - Gold processing | `Gold ore per Gold ingot` | 1 | Blast furnace: how many gold ore make one ingot, applies immediately |
| 2 - Gold processing | `Coins per Gold ingot` | 100 | How many coins will be produced from a single gold ingot |
| 2 - Gold processing | `Black forge level for coins` | 3 | Minimum station level (1-6, the highest level in the game), applies immediately |
| 2 - Gold processing | `Smelter time per low-grade ore (seconds)` | 30 | Time for remelting, other ores are not affected |
| 2 - Gold processing | `Blast furnace time per gold ore (seconds)` | 30 | see above |
| 2 - Gold processing | `Black forge time for coins (seconds)` | 2 | Forging time of the coin recipe (the progress bar), other recipes are not affected |
| 3 - Trader prices | `Low-grade gold ore sell value` | 15 | Coins per item, 0 = cannot be sold |
| 3 - Trader prices | `Gold ore sell value` | 50 | see above |
| 3 - Trader prices | `Gold ingot sell value` | 75 | see above |
| 4 - Burial depth | `<deposit> burial depth min (m)` / `max (m)` | gold 0.75 / 1.5, iron 0.25 / 0.75, silver 0.75 / 2, black metal 0.5 / 1, coal 0.25 / 0.5 | Extra depth below the ground at the place where the deposit spawns; each deposit gets a random value between min and max. 0 / 0 = as placed by the game. Used when a zone is generated |
| 5 - Wishbone | `<deposit> reacts to Wishbone` | gold and silver on, others off | Checkbox: the Wishbone reacts to the deposit or not. The vanilla Wishbone range is used. Applies to deposits created afterwards |
| 6 - Pickaxe tier | `<deposit> pickaxe tier` | gold 1, iron 2, silver 2, black metal 3, coal 0 | Minimum pickaxe: 0 Antler, 1 Bronze, 2 Iron, 3 Black Metal (the four vanilla pickaxes). Applies to deposits created afterwards |

*Changed drops affect deposits created or loaded afterwards. Already loaded deposits keep their old values until the zone is reloaded.*

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>🔧&nbsp;BUG FIXES</b></summary>

- <b><a href="https://valheim.hexium.gg/mods/Smoothbrain/Mining">Mining</a> skill (<a href="https://valheim.hexium.gg/teams/Smoothbrain">SmoothBrain</a>):</b> the original mod was not supported by the Mining skill. The deposits are now compatible: mining them gives skill experience (checked in game). A deposit is a regular destructible object that only a pickaxe can destroy, which is exactly what the Mining mod treats as a mining target.

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📜&nbsp;CREDITS</b></summary>

This mod is based on the <b><a href="https://github.com/jneb802/More-Ore-Deposits">source code</a></b> of the <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/More_Ore_Deposits/">More Ore Deposits</a></b> v1.4.1 mod by <b><a href="https://thunderstore.io/c/valheim/p/warpalicious/">warpalicious</a></b>. Certain mechanics have been refined, expanded, and reworked with the help of AI (<b><a href="https://claude.ai/">Claude</a></b>).

</details>

<details style="text-align: justify; padding: 5px; margin: 5px; border: 1px solid; border-radius: 8px;">
<summary><b>📝&nbsp;CHANGELOG</b></summary>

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

</details>

</details>

<details style="padding: 10px; margin: 5px; border: 2px solid; border-radius: 8px;">
<summary><b><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/Icon_Wallpapers_512.jpg" alt="Screens" width="23">&nbsp;Скріншоти | Screens</b></summary>
<p align="center">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_01.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_02.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_03.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_04.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_05.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_06.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_07.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_08.jpg" alt="Screen">
<img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/MODR_Screen_09.jpg" alt="Screen">
</p>
</details>

---

<p align="center"><b>
<a href="https://discord.gg/8hdmpkCB6w"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/Icon_Discord_512.png" alt="Discord" width="12">&nbsp;Discord</a>&nbsp;&nbsp;&nbsp;|&nbsp;|&nbsp;&nbsp;&nbsp;<a href="https://github.com/BioHazardN7/ValheimModding"><img src="https://raw.githubusercontent.com/BioHazardN7/ValheimModding/refs/heads/main/ASSETS/WEB/Icon_GitHub_512.png" alt="GitHub" width="12">&nbsp;GitHub</a>
</b></P>