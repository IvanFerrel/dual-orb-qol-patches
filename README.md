# Dual Orb (SNES) – Patcher

A small Windows program that adds quality of life improvements to **Dual Orb: Seirei Tama Densetsu** (I'MAX, 1993).
Tick the ones you want and it creates a patched copy of your ROM. It works with the original Japanese game and with both English fan translations.

| The patcher | Dual Orb |
|---|---|
| ![The patcher window](screenshots/02_patcher.png) | ![Title screen](screenshots/01_title.png) |

> [!WARNING]
> **Game-breaking bug: Story Cutscene Warning (both Walking patches)**
>
> **Keep running OFF during the Resisty Home / Sealed Shrine escape leading into the Underground World, or the cutscene can hang.**
>
> *Why this happens:* During that escape sequence, **Teresa** leads the party in single file toward the cutscene trigger point at a fixed walking speed. If you run, Ralph moves ahead and overtakes Teresa, so the trigger point never fires.
>
> - **Hold R to Run:** simply **do not hold R** during this cutscene.
> - **R Turns Running On and Off:** turn running OFF before entering, or press **R and a direction** during the sequence itself to go back to normal speed.

## Patches

⭐ = ticked by the **Recommended** button. When a patch has several options, you pick one.

| Patch | Option | What it does |
|---|---|---|
| **Battle EXP** | Full (100%) ⭐ | Every surviving hero gets all the EXP from a battle instead of a split share. |
| **Battle EXP** | Half (50%) | Every surviving hero always gets half of the EXP. |
| **Battle EXP** | Quarter (25%) | Every surviving hero always gets a quarter of the EXP, even when fewer than four are alive. |
| **Battle EXP** | Third (33%) | Every surviving hero always gets a third of the EXP. |
| **Chests** | Open with 99 Items ⭐ | A chest opens even if you already carry 99 of what is inside. The extra item is lost. |
| **Critical Hits** | 25% | One in four physical attacks is a critical hit. The original chance is 1 in 128. |
| **Critical Hits** | 50% | Half of the physical attacks are critical hits. The original chance is 1 in 128. |
| **Critical Hits** | Always | Every physical attack is a critical hit. |
| **Demete and Sun Shard** | 2x Longer | The Demete spell and the Sun Shard keep random battles away for twice as long. |
| **Demete and Sun Shard** | 4x Longer | The Demete spell and the Sun Shard keep random battles away for four times as long. |
| **Encounters** | 20 Free Steps | No random battles in the first 20 steps after each one, and fewer after that. |
| **Encounters** | 30 Free Steps | No random battles in the first 30 steps after each one, and fewer after that. |
| **Encounters** | 40 Free Steps | No random battles in the first 40 steps after each one, and fewer after that. |
| **Encounters** | L for Fewer ⭐ | Press L and take a step to switch between fewer battles (none in the first 20 steps) and the original rate. It starts with fewer. A sound tells you it changed. |
| **Encounters** | L for None | Press L and take a step to turn random battles off or back on. Bosses and story battles still happen. A sound tells you it changed. |
| **Inn** | Free | Sleeping at an inn costs nothing. |
| **Inn** | Price for One | You pay for one person, no matter how many are in the party. |
| **Inn** | Price for Three | You always pay for three people. |
| **Inn** | Price for Two | You always pay for two people. |
| **Luck** | Always +4 | Every level up gives +4 Luck. In the original game it is random: 0, 2 or 4. |
| **Luck** | Stops at 99 ⭐ | Fixes a bug: Luck could go past 99 and show as 02, 03 and so on. |
| **Moon Shard** | 2x Longer | The Moon Shard, which attracts battles, lasts twice as long. Good for leveling up. |
| **Shops** | More Items ⭐ | All item shops sell Topaz Dust, which restores MP. The ones in World 2 also sell Wind of Life (revive), Sylph Bracelet, Troll Eye and Sun Shard. |
| **Walking** | Hold R to Run ⭐ | Hold R to walk twice as fast. Do NOT hold it while Teresa leads you out of the Sealed Shrine, or the scene can freeze. |
| **Walking** | R Turns Running On and Off | Press R and a direction to start or stop running. Turn it OFF while Teresa leads you out of the Sealed Shrine, or the scene can freeze. |

| Run around towns and dungeons with R | More Items: Topaz Dust in every item shop |
|---|---|
| ![The party in Tyrios Town](screenshots/03_town.png) | ![Topaz Dust in an item shop](screenshots/04_shop.png) |
| **Luck past 99 in the original game: it shows 1** | **Luck - Stops at 99** |
| ![Luck shown as 1](screenshots/05_luck_before.png) | ![Luck shown as 99](screenshots/06_luck_after.png) |
| **Critical Hits - Always** | **Battle EXP - Full: everyone gets it all** |
| ![Ralph dealt a crushing blow](screenshots/07_critical.png) | ![A battle with the four heroes](screenshots/08_battle.png) |

## How to use it

1. Download the zip from [Releases](../../releases) and extract it. No game is provided.
2. Open `DualOrbPatcher.exe` and choose your ROM. A green line means it is a right one.
3. Tick the patches you want and press **Create patched ROM**. Your original ROM is never changed.

To change your choice later, run the program again on the **original** ROM with the new ticks.

It needs Windows 10 or 11 and nothing to install. The program is not signed, so Windows may show a warning the first time
you open it. The full source code is in the `source` folder. On other systems you can apply the `.ips` files from the
`patches` folder with any IPS patcher.

**Saved games:** emulators match the save to the ROM by file name. To keep yours, copy the .srm file and give it the same
name as the new ROM. Keep a backup of it.

## ROMs that work

| ROM | Size | CRC32 |
|---|---|---|
| Dual Orb - Seirei Tama Densetsu (Japan).sfc (No-Intro) | 1,572,864 | 9D7BD920 |
| [English translation by minhnhattonthat](https://github.com/minhnhattonthat/dual-orb-seirei-tama-densetsu-en/releases), v1.5 | 2,097,152 | A1B429E9 |
| [English translation by gametranslate.us](https://gametranslate.us/), v1.0.3 | 2,097,152 | BB01A078 |

Japanese ROM: MD5 `ba4b6f2c3195df69497f1f32fe697746`, SHA-1 `25fe4c1af89a7d09ffefab7d568d15865f153467`.
A 512-byte copier header is removed automatically.

## Extras

- **Growth tables:** the stats of the four heroes from level 1 to 99, in [`docs`](docs/Dual_Orb_Level_1_to_99_Stats.md).
- **Free field magic:** a trick in the original game that still works with the patches. Outside battle, try to cast a
  healing spell on someone who doesn't need it, so you hear the error beep, and leave the menu with B. Demete, Telepia and
  Telepiam then cost 0 MP, until you cast a spell that does use MP.
- **Source code of the patches:** in `source_asm`, for the Asar assembler.

## Known issues

- **Not tested on a real console.** If you try it on one, please open an [issue](../../issues) and say how it went.

## Legal

Unofficial, free, non-commercial fan project, not affiliated with I'MAX or the current owners of the game. Dual Orb: Seirei Tama Densetsu is (c) 1993 I'MAX, and its names and characters belong to their owners. The game is not included: you need your own copy. Please don't sell these patches and don't share patched ROMs.
