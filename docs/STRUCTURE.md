# Estructura del Proyecto — Módulo 236 FICCT

Mapa actual de carpetas del repositorio.

## Raíz

- `Assets/` — Scripts, escena, materiales, prefabs y packs del proyecto Unity.
- `Packages/` — Manifiesto (`manifest.json`) y lockfile de Unity Package Manager.
- `ProjectSettings/` — Configuración de Unity (URP, Input System, Physics, TimeManager, etc.).
- `docs/` — Documentación oficial (`ASSETS.md`, `STRUCTURE.md`).
- `Screenshots/demo/` — Capturas mostradas en el README (`ficct.png`, `godzilla.png`).
- `Builds/` — Ejecutables compilados (`Linux/`, `Windows/`, ignorados en Git).
- `Logs/` — Logs de Unity Editor (ignorado en Git).
- `README.md` — Presentación, controles, estado de requerimientos y entregables.
- `CONTRIBUTING.md` — Flujo de ramas, commits y PRs.
- `play.sh` — Lanzador para el ejecutable Linux.

## `Assets/`

- `Assets/Scripts/Architecture/` — Generación procedural del edificio y entorno (`Builders/`, `Materials/`, `Environment/`, `Core/`).
- `Assets/Scripts/Interaction/` — Lógica de juego en runtime:
  - `Player/` — Controlador 1.ª/3.ª persona, locomoción, cámara, salud e interacción.
  - `Vehicles/` — Camionetas manejables (`EzerealDriveableVehicle`).
  - `Inventory/` — Inventario de 4 espacios y herramientas (extintor, lanzallamas, detonador, etc.).
  - `Destruction/` — Destrucción modular, fractura `EzySlice`, fuego/humo y simulacro.
  - `NPC/` — NPCs humanos sobre NavMesh, cocodrilo, jaula y escombros.
  - `World/` — Puertas, ascensores, director de Godzilla (`GodzillaFicctDirector`) y binder de escena.
  - `UI/` — `PlayerHUD`, `VehicleHUD` y `HealthHUDView`.
  - `Input/` — `UnifiedInputProvider` (New Input System).
- `Assets/Scripts/Editor/` — Herramientas de editor, validación y generación de escena.
- `Assets/Scenes/` — Escena principal (`Modulo236_FICCT.unity`).
- `Assets/GodzillaDemo/` — Secuencia, rig de cola, materiales y assets de Godzilla.
- `Assets/Resources/` — Assets cargados en runtime (`PyroURP/`, `PBR/`, `CampusAssets/`, `VehicleVisuals/`).
- `Assets/Generated/` — Materiales y texturas generadas.
- `Assets/Settings/` y `Assets/Shaders/` — Configuración URP y shaders personalizados.
- `Assets/Art/External/` — Packs externos de terceros (ver `docs/ASSETS.md`).
