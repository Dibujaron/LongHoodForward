# Long Hood Forward

A Railroader mod that adds a per-locomotive **designated front**. Real road-switcher diesels often ran long-hood forward, and some railroads (Southern, N&W) officially made the long hood the front. This mod lets you do the same without turning the engine. For steam locomotives the same toggle means running tender-first.

## What it does
Find the toggle in the car inspector's **Car** tab, under Cut Out / MU. It reads **Run long-hood forward** for diesels, **Run tender-first** for tender steam engines, and **Run bunker-first** for tank engines. When it's on:

- **AE direction (Road and Yard):** "F" means toward the designated front.
- **AE waypoint orientation:** "front of train on the mark" uses the designated front. This covers the waypoint picker, the waypoint preview, and mods that use the game's waypoint pose API. Waypoint Queue routes recorded front-first will run long-hood forward with no changes to the route.
- **Map icon:** points toward the designated front.

What doesn't change: the physical reverser and cab controls, headlights, and the AE's internal orders. Internally, "forward" still means the physical F end. Only the UI and the waypoint idea of "front" are swapped.

The setting is stored on the locomotive, so it's saved with the game and synced in multiplayer. Every player needs the mod installed.

## How it works
- The game decides a loco's front in `PosedWaypoint.FrontEnd`. That method is tiny and may be inlined by the JIT, so besides a prefix on it, the mod scans the game and every loaded mod assembly that references `Railroader.dll`. Each method that calls `FrontEnd` gets a transpiler that redirects the call to `DesignatedFront.FrontEnd`.
- The AE Road and Yard controls get patches that invert the direction label, the slider, and the slider's input.
- `Car.UpdateMapIconPosition` gets a postfix that turns the icon 180°.
- `CarInspector.PopulateCarPanel` gets a transpiler that inserts the toggle before the panel's spacer.

## Building
Copy `Paths.user.example` to `Paths.user`, then run `dotnet build LongHoodForward/LongHoodForward.csproj`. The mod folder is assembled in `build/Mods/LongHoodForward`. Copy that folder into `<Railroader>/Mods/`.
