# SmartChestStorage

Makes Valheim Plus Stack All recognize ChestItemFilter assignments, including empty chests.

## Required mods

- BepInExPack Valheim **5.4.2360**
- Grantapher Valheim Plus **10.4.0**
- ChestItemFilter **1.1.2**

Built for Valheim **1.0.32**. Other dependency versions require an updated compatibility build.

## Installation

Install SmartChestStorage and ChestItemFilter on clients **and** the server. The server enables filters on additional containers; depositing runs on clients. Your mod manager installs the listed dependencies.

## How it works

1. Assign items through ChestItemFilter's existing interface.
2. Open a chest and press the existing **Stack All** button.
3. The open chest fills first. Remaining items go to nearby assigned chests, then normal V+ destinations.

Within each nearby destination group, chests with compatible partial stacks are tried first. Set `PreferPartialStacks` to `false` to disable this.

Chest filters, V+ range, exclusions and access rules still apply. No new buttons or hotkeys.

## Additional storage

OdinArchitect bronze/iron storages, crates and barrels use the same filter interface. Other chest prefab IDs can be added under `[Containers]`. Keep this list the same on clients and server, then restart.

## Food ingredients

Keep V+ **Ignore Food** enabled. Raw ingredients such as vegetables, berries, mushrooms, raw meat and raw fish can still be deposited. Cooked meals and meads stay excluded; food in hotbar and quick slots stays protected. Edit the ingredient list under `[Food]` if needed.

## Settings

`BepInEx/config/wft.SmartChestStorage.cfg`

| Setting | Default |
|---|---|
| Enabled | true |
| PrioritizeFilteredChests | true |
| PreferPartialStacks | true |
| RespectUnfilteredChestBehavior | true |
| DebugLogging | false |
| AllowFoodIngredients | true |
| FoodIngredientPrefabs | Raw ingredient prefab IDs |
| AdditionalContainerPrefabs | OdinArchitect storage prefab IDs |

## Source

[Source and build instructions](https://github.com/RobinLollig/WFT-SmartChestStorage). AGPL-3.0-or-later.
Developed with AI assistance.
