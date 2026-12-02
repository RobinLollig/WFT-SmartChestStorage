# SmartChestStorage

Makes Valheim Plus Stack All recognize ChestItemFilter assignments, including empty chests.

## Required mods

- BepInExPack Valheim **5.4.2360**
- Grantapher Valheim Plus **10.4.0**
- ChestItemFilter **1.1.2**

Built for Valheim **1.0.32**. Other dependency versions require an updated compatibility build.

## Installation

Install SmartChestStorage on every depositing client. Install ChestItemFilter on clients **and** the server. Your mod manager installs the listed dependencies.

## How it works

1. Assign items through ChestItemFilter's existing interface.
2. Open a chest and press the existing **Stack All** button.
3. The open chest fills first. Remaining items go to nearby assigned chests, then normal V+ destinations.

Chest filters, V+ range, exclusions and access rules still apply. No new buttons or hotkeys.

## Food ingredients

Keep V+ **Ignore Food** enabled. Raw ingredients such as vegetables, berries, mushrooms, raw meat and raw fish can still be deposited. Cooked meals and meads stay excluded; food in hotbar and quick slots stays protected. Edit the ingredient list under `[Food]` if needed.

## Settings

`BepInEx/config/wft.SmartChestStorage.cfg`

| Setting | Default |
|---|---|
| Enabled | true |
| PrioritizeFilteredChests | true |
| RespectUnfilteredChestBehavior | true |
| DebugLogging | false |
| AllowFoodIngredients | true |
| FoodIngredientPrefabs | Raw ingredient prefab IDs |

## Source

[Source and build instructions](https://github.com/RobinLollig/WFT-SmartChestStorage). AGPL-3.0-or-later.
Developed with AI assistance.
