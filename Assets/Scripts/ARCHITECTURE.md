# Architektura

Tahová strategie (civ-like) nad Voronoi mapou. Cíl: logika hry oddělená od Unity, rychlé základní operace
a rozšiřování novými funkcemi bez přepisování existujícího kódu.

## Tři pravidla

1. **Core neví nic o scéně.** `Game.Core` nesmí obsahovat `MonoBehaviour`, `GameObject`, `Transform`, `Renderer`
   (smí používat matematické typy `Vector2`, `Mathf`...). Díky tomu jde testovat, ukládat, přehrávat a spustit na serveru.
2. **Stav se mění jen příkazem.** Hráč, AI i síť posílají `ICommand` do `CommandProcessor`. Nikdo nesahá do stavu přímo.
3. **Core mluví ven událostmi.** Views, HUD a zvuk poslouchají `GameEvents`, nikdy se Core neptá pohledů.

```
 Vstup (GameInput) ──► PlayerController ──► ICommand ──► CommandProcessor ──► GameState (Core)
                                                                                  │
 Views (UnitViewManager, WorldView, PathView, HUD) ◄── GameEvents ◄───────────────┘
```

## Struktura

```
Scripts/
  Core/                         asmdef Game.Core  (čistá logika)
    World/        WorldData (Cell, Corner, World, WorldSettings), SpatialIndex
      Generation/ VoronoiBuilder, WorldGenerator
    Pathfinding/  Pathfinder (A*), MinHeap, MovementProfiles
    Units/        Unit, UnitType (+registr), UnitRegistry
    Game/         GameState, GameEvents, MovementSystem
    Commands/     ICommand + CommandProcessor, MoveUnitCommand, EndTurnCommand
  Client/                       asmdef Game.Client  (Unity vrstva, závisí na Core)
    Bootstrap/    GameBootstrap  (composition root)
    Input/        GameInput
    Camera/       StrategyCameraRig
    Views/        WorldView, TerrainSurface, UnitView, UnitViewManager, PathView
    Controllers/  PlayerController, SelectionModel
    UI/           DebugHud
  Shaders/        VertexColorUnlit, Outline
```

Závislosti míří jen jedním směrem: `Client -> Core`. `Core` nezná `Client`.

## Co je optimalizované

| Oblast | Řešení |
|---|---|
| Hledání buňky pod bodem | `SpatialIndex` (mřížka), průměrně O(1) místo průchodu všemi buňkami |
| Hledání cesty | A* s binární haldou, znovupoužité buffery s verzovacími razítky, bez alokací při hledání |
| Picking myší | Ray-march po terénu (`TerrainSurface.Raycast`) a screen-space výběr jednotek; žádný MeshCollider ani fyzika |
| Mesh světa | Chunky 25×25 (frustum culling po částech), `Color32`, sdílené buffery, `UInt16` indexy, žádné stíny |
| Jednotky na buňce | `UnitRegistry.At(cell)` je slovník, O(1) |
| Animace | `UnitView` je vypnutý, když stojí (žádný Update); logika nečeká na animaci |
| HUD | `GUIStyle` se vyrábí jednou; události místo pollingu |

## Jak rozšiřovat

**Nový typ jednotky.** `UnitTypeRegistry.CreateDefault()` přidej `new UnitType("archer", "Lučištník", MoveType.Land, 2f)`
a v inspektoru `UnitViewManager` přidej záznam s `typeId = "archer"` (prefab, měřítko, barva). Hotovo.

**Nový způsob pohybu (loď).** Přidej hodnotu do `MoveType`, třídu `WaterProfile : IMovementProfile` v `MovementProfiles`
a větev v `For(...)`. Pathfinder ani příkazy se nemění.

**Nová akce (útok, založení města, stavba).** Napiš `class AttackCommand : ICommand` s `Validate` a `Execute`,
případně přidej událost do `GameEvents`. Ovladač hráče ji jen vytvoří a pošle do `CommandProcessor.Submit`.

**Města a budovy.** Přidej `CityRegistry` do `GameState` (data: buňky, budovy, vlastník), příkazy
`FoundCityCommand` / `BuildCommand` a události `CityFounded`, `BuildingBuilt`. Vizuál: `CityViewManager`
podle vzoru `UnitViewManager`. Po změně území zavolej `WorldView.RefreshCell(cell)`: přestaví se jen jeden chunk.

**AI hráč.** Třída, která čte `GameState` a posílá `ICommand` stejným `CommandProcessor`em. Nepotřebuje scénu ani myš.

**Ukládání hry.** Uloží se seed + `CommandProcessor.History` (přehrání od začátku) nebo přímo `GameState` (jednotky: typ, vlastník,
id buňky, HP, cesta). Cell id jsou stabilní pro stejný seed.

**Multiplayer.** Příkazy jsou malé datové objekty, stačí je serializovat. Server drží `GameState`, klienti jen `Client` vrstvu.

**Testy.** Core nepotřebuje scénu: v EditMode testech vytvoř `WorldGenerator.Generate(settings)`,
`new GameState(world)` a ověř příkazy (`Pathfinder`, `MoveUnitCommand`, `EndTurnCommand`).

## Zapojení do scény

1. Prázdný GameObject `Game` s komponentou `GameBootstrap`. Pomocné děti (World, Units, Path, Player, Hud) si vyrobí samo.
2. `CameraRig` (prázdný objekt) s `StrategyCameraRig`; Cinemachine kamera jako jeho potomek bez Follow/Aim
   (Position/Rotation Control = None). Pole *Camera Holder* ukazuje na tuto Cinemachine kameru.
3. Na `GameBootstrap` přetáhni `CameraRig` do pole *Camera Rig*. Hlavní kamera má tag `MainCamera`.
4. *Project Settings → Player → Active Input Handling* = Input System Package (nebo Both).
5. Shadery `VertexColorUnlit` a `Outline` musí být v projektu (případně do *Always Included Shaders* kvůli buildu,
   nebo přiřaď materiály do polí `WorldView.material` / `UnitViewManager.outlineMaterial`).

## Staré soubory, které se mažou

`CameraMovement.cs`, `Player.cs`, `InputHandler.cs`, `GameManager.cs`, `UnitController.cs`, `UnitRef.cs`, starý `WorldView.cs`,
starý `Unit.cs`, `Pathfinder.cs`, `WorldData.cs`, `StrategyCameraRig.cs`, `WorldGenerator.cs`, `VoronoiBuilder.cs`
(nahrazeny verzemi v nových složkách). Asset `Resources/InputSystem_Actions` už skript nepotřebuje.

## Co záměrně chybí

- Stackování a nepřátelé: pravidla "kdo smí na buňku" patří do `IMovementProfile` / příkazů, ne do pohledů.
- Pool objektů pro views: při stovkách jednotek přidat do `UnitViewManager`.
- Picking jednotek je O(n) přes všechny views; při tisících jednotek použít prostorový index.
- `TerrainSurface.Raycast` bere povrch jako ploché vršky buněk (stačí pro výběr buňky, ne pro přesný zásah svahu).
