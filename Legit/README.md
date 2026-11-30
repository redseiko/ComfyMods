# Legit

*Goods made legitimate.*

## Features

  * Prevents world objects, `nocost` build pieces and `fly`/`god`/`ghost` targets from being flagged as cheated.
  * Prevents newly spawned, crafted, harvested and looted items from being flagged as cheated.
  * Prevents cheated flags from spreading via stations, dismantled build pieces, chests and inventory stack merging.
  * Keeps the *Cheated item* tooltip visible when inspecting items that were already cheated.

## Configuration

`[_Global]`

  * `isModEnabled`
    * Globally enable or disable this mod.
    * Default: `true`

`[Cheats]`

  * `preventZDOCheatedFlag`
    * Prevents `CheatUtils.SetCheated()` from setting `ZDOVars.s_cheated` on ZDOs.
    * Default: `true`
  * `preventItemCheatedFlag`
    * Prevents newly created `ItemDrop`, `CharacterDrop` and `Inventory` items from being flagged as cheated.
    * Default: `true`
  * `preventCheatPropagation`
    * Prevents cheated flags from propagating via stations, piece drops, default chests and stack merging.
    * Default: `true`
