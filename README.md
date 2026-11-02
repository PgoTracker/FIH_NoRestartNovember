# No Restart November (NRN)

A BepInEx (IL2CPP) plugin for Flipping is Hard: once you start a run you have to finish
it. No restarting, no going back to the main menu, and closing the game doesn't get you
out of it.

## Rules

A run is a game in a local save slot. From the moment it is being played until the game
marks it as ended (the end of the map, when the end screen and credits come):

- **No restarting.** The pause menu's restart button is hidden, and the quick restart and
  every other restart request are refused.
- **No main menu.** The pause menu's **Save and exit** is hidden and refused.
- **Closing the game doesn't help.** When the game opens again it goes straight into the
  run: the mod selects its save slot on the main menu and starts it, the same as clicking
  the slot and the start button.

The pause menu's **Unstuck** still works: it gets you out of the geometry, it doesn't
restart anything. Once the run has ended, restarting and the main menu work as usual. A
restart from the end screen starts a new run in the same slot, which is locked again.

Online sessions are left alone: joining someone's lobby, and the online world slot. A
local slot is locked even if friends join it.

## The lock

The locked run's save slot is kept in `NRN.cfg`, next to the dll (`[Run] LockedSlot`, -1
when there is none). It is saved as soon as it changes. A slot that is empty or already
ended when the game opens has no run left to resume, so the lock is dropped and the menu
is shown.

## Install

Copy `NRN.dll` to `Flipping is Hard\BepInEx\plugins\NRN\`. Requires BepInEx 6 (IL2CPP).

## Build

Copy the game's interop assemblies listed in `NRN.csproj` from
`Flipping is Hard\BepInEx\interop\` into `lib\`, then run `build.bat` (builds and copies
the DLL into the game's plugins folder).
