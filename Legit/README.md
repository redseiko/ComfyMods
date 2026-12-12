# Legit

*Goods made legitimate.*

## Features

  * Removes existing cheated flags from normal-damage items when their `ItemData` is loaded, saved or stacked.
  * Prevents newly created, crafted, purchased, harvested and looted items from being flagged as cheated.
  * Prevents cheated flags from spreading via stations, dismantled pieces, chests, traders and item stacking.
  * Preserves Valheim's `> 10000f` damage check so tampered items still display the *Cheated item* tooltip.

## Configuration

`[_Global]`

  * `isModEnabled`
    * Globally enable or disable this mod.
    * Default: `true`

`[Cheats]`

  * `removeExistingItemCheatedFlag`
    * Removes the cheated flag from existing items when their `ItemData` is loaded, saved or stacked.
    * Default: `true`
  * `preventZDOCheatedFlag`
    * Prevents `CheatUtils.SetCheated()` from setting `ZDOVars.s_cheated` on ZDOs.
    * Default: `true`
  * `preventItemCheatedFlag`
    * Prevents newly created `ItemDrop`, `CharacterDrop` and `Inventory` items from being flagged as cheated.
    * Default: `true`
  * `preventCheatPropagation`
    * Prevents cheated flags from propagating via stations, piece drops, default chests and stack merging.
    * Default: `true`

## Notes

  * See source at: [GitHub/ComfyMods](https://github.com/redseiko/ComfyMods/tree/main/Legit).
  * Looking for a chill Valheim server? [Comfy Valheim Discord](https://discord.gg/ameHJz5PFk)
