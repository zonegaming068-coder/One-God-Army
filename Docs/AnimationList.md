# ONE GOD ARMY: списък с анимации и герои

Списък за следващите арт пакети. С ★ са отбелязани нещата с най-голям ефект за играча, които е добре да се направят първи.

Формат (както при врага пакета): прозрачни PNG листове, 4 колони, кадрите отляво надясно и отгоре надолу. Обикновени фигури: 256×256 px на кадър. Големи фигури (митични и легендарни титани, дракони, Кракен, Левиатан): 512×512 px. Всички гледат надясно, с краката на една и съща линия.

---

## 1. Боговете (Зевс, Хадес, Посейдон)

Зевс вече има Idle, Attack, Hit и Death. Хадес и Посейдон още ползват процедурния модел и им трябва целият набор.

| Анимация | Кадри / fps | Кога се вижда |
|---|---|---|
| ★ Idle (дишане) | 8–12 / 8 | постоянно в битка и в менюто |
| ★ Attack | 8–14 / 12 | основната атака на бога |
| ★ Summon (призоваване) | 8 / 12 | всеки път, когато играчът спауне герой: жест с ръка към полето |
| ★ Active cast | 10–12 / 12 | Гръмотевица / Хватката на мъртвите / Приливна вълна |
| ★ Ultimate cast | 12–16 / 12 | Гневът на Олимп / Армия на прокълнатите / Маелстрьом (по-драматична поза, ръце нагоре) |
| Hit | 6 / 15 | при силен удар |
| Death | 8–12 / 10 | загуба на битката (задържа последния кадър) |
| Revive | 8 / 12 | благословията „Безсмъртие“ (става от земята) |
| Victory | 8 / 10 | екран за победа |
| Портрет за избор на бог | статичен + маска | като Epic портрета на Зевс |

## 2. Героите, които боговете спаунват (по 10 на бог)

Всеки герой има нужда от:

- ★ **Idle**, ★ **Walk** (летящите: Hover), ★ **Attack**, **Hit**, ★ **Death**
- ★ **Spawn**: 6 кадъра, появява се от портал или светкавица, вода или кости, според бога
- **Ability**: еднократна анимация за уменията, които се виждат (лечение, призоваване, изблик)
- **Merge / звезди**: може да е само ефект, без нови кадри от фигурата

### Зевс (мълния)

| # | Герой | Рядкост | Роля | Атака | Умение | Бележка за анимацията |
|---|---|---|---|---|---|---|
| 1 | Thunder Knight | Rare | Танк | меч, близък бой | Aegis Charge (щит на съюзници) | вдигнат щит при умението |
| 2 | Storm Archer | Rare | Стрелец | стрели | Volley (няколко стрели) | опъване на лък, impact кадър = пускане |
| 3 | Thunder Mage | Super Rare | Маг | лъч мълния | Arc Lightning (верига) | жезъл напред, задържане докато лъчът е активен |
| 4 | Storm Eagle | Super Rare | Убиец (летящ) | нокти | Dive Strike (скок напред) | Hover вместо Walk + Dive кадри |
| 5 | Lightning Golem | Epic | Танк | юмрук | Static Hull (отразяване) | тежка, бавна походка |
| 6 | Divine Guardian | Epic | Подкрепа | копие (хвърля) | Sacred Bulwark (щит) | хвърляне на копие |
| 7 | Thunder Hydra | Mythic | Маг | мълнии | Three Heads (3 изстрела) | 3 глави, атакуват поред |
| 8 | Sky Titan | Mythic | Танк | чук | Heaven Splitter (удар по площ) | 512 px, удар в земята |
| 9 | Storm Dragon | Legendary | Стрелец (летящ) | мълнии | Tempest Breath (по площ) | 512 px, дъх |
| 10 | Divine Phoenix | Legendary | Лечител (летящ) | огнени топки | Sunfire Mend (лечение) | 512 px, криле, лечебен жест |

### Хадес (мъртви)

| # | Герой | Рядкост | Роля | Атака | Умение | Бележка за анимацията |
|---|---|---|---|---|---|---|
| 1 | Skeleton Warrior | Rare | Боец | меч | Restless Bones (съживява се веднъж) | ★ разпадане и сглобяване |
| 2 | Soul Archer | Rare | Стрелец | костени стрели | Soul Mark (проклятие) | лък |
| 3 | Necromancer | Super Rare | Призовател | кълбо | Raise Dead (призовава) | ★ ръце нагоре при призоваване |
| 4 | Hellhound | Super Rare | Боец | захапка | Hellfire Bite (изгаряне) | бягане на четири крака |
| 5 | Shadow Reaper | Epic | Убиец | коса | Final Harvest (екзекуция) | широк замах |
| 6 | Death Knight | Epic | Танк | меч | Soul Drinker (кражба на живот) | тежка броня |
| 7 | Cerberus | Mythic | Боец | захапки | Three Jaws (по площ) | 3 глави, различна от боса Кербер |
| 8 | Bone Titan | Mythic | Танк | юмрук | Ossuary (призовава) | 512 px |
| 9 | Undead Dragon | Legendary | Стрелец (летящ) | кълбо | Plague Breath (по площ) | 512 px |
| 10 | Soul Emperor | Legendary | Призовател | лъч | Soul Chain (верига) | 512 px, задържан лъч |

### Посейдон (вода)

| # | Герой | Рядкост | Роля | Атака | Умение | Бележка за анимацията |
|---|---|---|---|---|---|---|
| 1 | Ocean Warrior | Rare | Боец | меч | Riptide Strike (отблъскване) | |
| 2 | Coral Archer | Rare | Стрелец | стрели | Coral Barbs (забавяне) | лък |
| 3 | Tide Mage | Super Rare | Лечител | водно кълбо | Healing Tide (лечение) | лечебен жест |
| 4 | Sea Serpent | Super Rare | Стрелец | водна струя | Pressure Jet (пробива) | пълзене / вълнообразно движение |
| 5 | Water Golem | Epic | Танк | юмрук | Undertow (провокира) | |
| 6 | Trident Guardian | Epic | Подкрепа | тризъбец | War Conch (аура за бързина) | надуване на раковина |
| 7 | Abyssal Hydra | Mythic | Маг | вода | Abyssal Heads (3 изстрела) | 3 глави |
| 8 | Leviathan | Mythic | Танк | захапка | Tidal Crush (по площ) | 512 px |
| 9 | Kraken | Legendary | Танк | пипала | Eight Arms (по площ) | 512 px, различен от боса Кракен |
| 10 | Ocean Emperor | Legendary | Подкрепа | вода | Abyssal Frost (замразяване) | 512 px |

### Бъдещи богове (засега „Coming soon“, без умения)

Тези са в играта само като имена. Арт е нужен чак когато боговете се отключат.

- **Ares:** Spartan Hoplite, Flame Slinger, War Priest, Blaze Hound, Bronze Colossus, Phalanx Captain, Fire Chimera, War Titan, Inferno Drake, Lord of Battle
- **Athena:** Shield Maiden, Owl Scout, Oracle, Sentinel Lion, Marble Guardian, Aegis Bearer, Wisdom Sphinx, Pallas Colossus, Golden Owl, Champion of Athens
- **Anubis:** Tomb Guard, Desert Archer, Hex Priest, Jackal Runner, Sand Golem, Mummy Lord, Scarab Swarm, Obelisk Titan, Sphinx Ancient, Pharaoh Eternal
- **Thor:** Viking Raider, Rune Thrower, Storm Skald, Thunder Goat, Iron Berserker, Shield Jarl, Frost Giant, Mountain Thane, Jormungandr Spawn, Hammer Lord
- **Loki:** Trickster, Mirror Archer, Illusionist, Shade Fox, Mask Golem, Twin Phantom, Chaos Wolf, Shapeshifter, Fenrir, King of Lies
- **Odin:** Einherjar, Raven Archer, Rune Seer, Sleipnir Rider, Valkyrie, Ancient Ent, Huginn and Muninn, Allfather Guard, Yggdrasil Wyrm, Grand Valkyrie
- **Kronos:** Hourglass Soldier, Chrono Archer, Time Weaver, Sand Runner, Clockwork Golem, Eon Guardian, Paradox Hydra, Titan of Ages, Epoch Dragon, Lord of Time

## 3. Врагове и босове (допълнения към сегашния пакет)

Сегашният пакет вече има Idle, Walk, Attack, Hit, Death и Special за босовете. Полезни допълнения:

- ★ **Отделен Special за всяка механика на боса:** удар в земята, призоваване на миньони, щурм, залп, регенерация, спиране на времето. Сега всички механики ползват един и същ Special.
- ★ **Влизане на боса (Entrance / рев):** 8–12 кадъра, при банера с името му
- **Enrage:** кратка трансформация, когато падне под 40% живот
- **Spawn за миньоните,** които босът призовава
- **Stun / Freeze поза** (може и само с ефект)
- **Стрелците:** кадри с правилната посока на лъка и точка за изстрела

## 4. Ефекти (VFX), които съпровождат анимациите

- ★ Умения на боговете: Thunderbolt, Wrath of Olympus, Grasp of the Dead, Army of the Damned, Tidal Wave, Maelstrom
- ★ Портал за спаун: различен за всеки бог (мълния, кости и дим, вода)
- ★ Удари според елемента: физически, мълния, мъртви, вода, огън, проклятие и т.н.
- Снаряди: стрела, мълния, кълбо, кост, водна струя, огнена топка, копие, перо
- Статуси: горене, замразяване, отрова, зашеметяване, проклятие, щит, лечение, ускорение
- Сливане (merge) и звезди 2★ и 3★, златна аура

## 5. Интерфейс

- ★ Отваряне на сандък (разклащане, отваряне, изскачаща награда според рядкостта)
- ★ Разкриване на карта с благословия
- ★ Екрани за победа и поражение (банер, звезди, награди)
- Ново ниво на играча, ъпгрейд на герой или бог
- Летящи монети и кристали към брояча
- Банер на боса, „Ще започне вълна“, преход между екрани
