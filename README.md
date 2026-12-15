# TERROR EN LA FICCT — Simulacro de Incendio en el Módulo 236 (UAGRM)

Proyecto desarrollado en **Unity `6000.6.7f1` (URP)** que modela el **Módulo 236 (FICCT)** de la Universidad Autónoma Gabriel René Moreno y lo adapta como simulacro de incendio y evacuación jugable en primera y tercera persona, con NPCs sobre NavMesh, misiones de rescate, propagación de fuego, extintor y eventos dinámicos en el campus.

![Módulo 236 FICCT](Screenshots/demo/ficct.png)

---

## Cómo jugarlo (sin abrir Unity)

Descarga la versión compilada desde **[Release v1.0.0](https://github.com/SCANDAL9/disaster-ficct-history/releases/tag/v1.0.0)**:

- **Windows:**
  1. Descarga **[FICCT_Modulo236_Windows.zip](https://github.com/SCANDAL9/disaster-ficct-history/releases/download/v1.0.0/FICCT_Modulo236_Windows.zip)**.
  2. Descomprime el archivo `.zip` completo en una carpeta (no saques el `.exe` suelto, porque necesita `FICCT_Modulo236_Data/`, `UnityPlayer.dll` y `MonoBleedingEdge/`).
  3. Abre la carpeta extraída y ejecuta **`Windows/FICCT_Modulo236.exe`** con doble clic.
- **Linux:**
  1. Descarga **[FICCT_Modulo236_Linux.tar.gz](https://github.com/SCANDAL9/disaster-ficct-history/releases/download/v1.0.0/FICCT_Modulo236_Linux.tar.gz)**.
  2. Descomprime y ejecuta desde terminal:
     ```bash
     tar -xzf FICCT_Modulo236_Linux.tar.gz
     cd Linux && ./play.sh
     ```
     *(Si usas NixOS, `play.sh` detecta el entorno FHS automáticamente).*

### Desde Unity Editor
1. Abre el proyecto con **Unity `6000.6.7f1`**.
2. Abre `Assets/Scenes/Modulo236_FICCT.unity` y presiona **Play (▶)**.

---

## Controles

| Acción | Tecla / Mando |
| :--- | :--- |
| Moverse | `WASD` / Flechas / Stick Izq |
| Correr / Saltar | `Shift` / `Espacio` |
| Mirar | `Mouse` / Stick Der |
| Agacharse | `C` / `Ctrl` |
| Cambiar vista (1.ª / 3.ª persona) | `V` |
| Interactuar (alarma, puertas, ascensores, rescatar NPCs) | `E` |
| Subir / bajar de vehículo | `F` (cerca de una camioneta) |
| Recoger / Soltar objeto | `F` / `Q` |
| Usar objeto equipado (extintor, lanzallamas, detonador, etc.) | `Clic Izquierdo` |
| Cambiar espacio de inventario (4 slots) | `1`–`4` / Rueda del ratón |
| Mostrar / Ocultar controles en pantalla | `H` |
| Menú de pausa / Opciones | `ESC` |
| Atajos de pisos (PB y Pisos 1–4 / Entrada) | `Shift + 0..4` / `Shift + 5` |
| Reinicio completo de escena | `R` |

---

## Misiones del simulacro

1. **Activar la alarma de incendio (`E`):** interactúa con `Alarma_Simulacro_Incendio` para iniciar el simulacro y disparar la evacuación.
2. **Rescatar y guiar personas (`E`):** encuentra a los NPCs atrapados o heridos dentro del edificio (incluido el Decano bajo escombros en el Piso 1) e interactúa con `E` para que te sigan hasta el punto de encuentro (`SafeEvacuationZone`).
3. **Apagar focos pequeños y evacuar:** recoge el extintor (`F`) y úsalo con `Clic Izquierdo` para controlar fuegos pequeños mientras evacuas hacia la zona segura.

---

## Estado de requerimientos (`Sí` / `No`)

### 1. Ambiente de la FICCT
| Requerimiento | Hecho | Dónde está implementado |
| :--- | :---: | :--- |
| Edificio de 4+ pisos, aulas, laboratorios, escaleras y patio/punto de encuentro | **Sí** | `Assets/Scripts/Architecture/Builders/ExteriorBuilder.cs`, `InteriorBuilder.cs`, `FacilityInteriorBuilder.cs`, `CampusSiteBuilder.cs`, `Assets/Scenes/Modulo236_FICCT.unity` |
| Al menos dos salidas (principal y trasera/emergencia) | **Sí** | `Assets/Scripts/Architecture/Builders/ExteriorBuilder.cs`, `FacilityInteriorBuilder.cs`, `Assets/Scripts/Interaction/World/DoorController.cs` |
| Colisiones coherentes (no atravesar paredes ni salir del escenario) | **Sí** | Colliders del edificio + `MapPerimeterBarriers` en `Assets/Scenes/Modulo236_FICCT.unity` |

### 2. Más personas en movimiento (NavMesh)
| Requerimiento | Hecho | Dónde está implementado |
| :--- | :---: | :--- |
| 20+ personas repartidas en aulas y pisos con NavMesh | **No** | — |
| Actividad propia previa a la alarma y evacuación al activarla | **No** | — |
| Variar velocidad/ruta y al menos una persona desorientada/quieta hasta guiarla | **No** | — |

### 3. Misiones extra
| Requerimiento | Hecho | Dónde está implementado |
| :--- | :---: | :--- |
| Salvar al menos 3 personas atrapadas/heridas (`E` para seguir hasta la salida) | **No** | — |
| Al menos una misión adicional (activar alarma / despejar escombros) | **No** | — |
| Pantalla final de resultados (tiempo, salvados, misiones, éxito/fracaso y reinicio) | **No** | — |

### 4. Nuevas implementaciones
| Requerimiento | Hecho | Dónde está implementado |
| :--- | :---: | :--- |
| Extintor con raycast y partículas para apagar fuegos | **Sí** | `Assets/Scripts/Interaction/Inventory/FireExtinguisherTool.cs`, `FireExtinguisherVisual.cs` |
| Fuegos grandes que no se apagan con el extintor | **No** | — |
| Propagación del fuego y del humo por temporizadores/corrutinas | **Sí** | `Assets/Scripts/Interaction/Destruction/InteractiveFireHazard.cs`, `DestructionVfxController.cs` |
| En el humo, perder vida más rápido de pie que agachado | **No** | — |
| Ruta bloqueada con recálculo NavMesh (`NavMeshObstacle` con `carving`) | **Sí** | `DoorController.cs`, `DestructionDebrisManager.cs`, `EzerealDriveableVehicle.cs`, `AlligatorCageController.cs` |
| Señalización de salida en Shader Graph que cambie/parpadee según estado | **No** | — |
| Corte automático de luces normales dejando solo luces de emergencia | **No** | — |

---

## Extras implementados en el proyecto

![Evento Godzilla en la FICCT](Screenshots/demo/godzilla.png)

- **Evento Godzilla:** emerge de la laguna El Curichi, camina hacia el campus, carga energía con brillo azul en placas dorsales y ojos, perfora la fachada del Módulo 236 con su aliento atómico, provoca el colapso completo del edificio y persigue al jugador (`GodzillaFicctDirector.cs`, `GodzillaDemoSequence.cs`).
- **Carros / Camionetas manejables:** vehículos eléctricos estacionados en el campus que se pueden conducir (`WASD`, freno con `Espacio`, cambio de cámara con `V`, cámara orbital estilo GTA sin reinicio forzado al detenerse o girar manualmente) (`EzerealDriveableVehicle.cs`, `EzerealCameraController.cs`).
- **Laguna El Curichi:** laguna ovalada con agua animada (`CurichiOvalWaterDisc.asset`, `Assets/WebGpuWater/`).
- **Carreteras y entorno del campus:** red vial completa con rotondas alrededor del campus (`EasyRoads3D`), terreno con montañas y vegetación (`CampusTerrain`, `Assets/Pine Trees/`).
- **Clima dinámico y rayos:** transición de cielo despejado a tormenta con lluvia, audio ambiental y relámpagos (`Assets/DynamicWeatherSystem/`, `Assets/LightningBolt/`).
- **Cocodrilo interactivo y destrucción modular:** jaula interactiva con cocodrilo sobre NavMesh (`AlligatorController.cs`, `AlligatorCageController.cs`), detonador remoto, lanzallamas y fractura de mallas en tiempo real con `EzySlice` (`BuildingDestructionController.cs`, `EzySliceFractureBridge.cs`).

---

## Entregables

- **Repositorio Git:** historial completo de commits en este repositorio.
- **Ejecutables sin abrir Unity (Windows y Linux):** disponibles en **[Release v1.0.0](https://github.com/SCANDAL9/disaster-ficct-history/releases/tag/v1.0.0)** (`FICCT_Modulo236_Windows.zip` y `FICCT_Modulo236_Linux.tar.gz`).
- **Archivo README:** este documento (`README.md`).
- **Video corto (2–3 minutos):** [Ver en YouTube](https://youtu.be/Y83v6N0Y7lU)

[![Ver demostración en YouTube](https://img.youtube.com/vi/Y83v6N0Y7lU/maxresdefault.jpg)](https://youtu.be/Y83v6N0Y7lU)

---

## Documentación adicional

- [docs/STRUCTURE.md](docs/STRUCTURE.md) — Estructura de carpetas del proyecto.
- [CONTRIBUTING.md](CONTRIBUTING.md) — Convenciones y flujo de trabajo.
- [docs/ASSETS.md](docs/ASSETS.md) — Inventario de assets externos en uso.
