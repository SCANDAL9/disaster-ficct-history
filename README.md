# TERROR EN LA FICCT — Simulacro de Incendio en el Módulo 236 (UAGRM)

Proyecto desarrollado en **Unity `6000.6.7f1` (URP)** que modela el **Módulo 236 (FICCT)** de la Universidad Autónoma Gabriel René Moreno y lo convierte en un simulacro de incendio y evacuación jugable en primera/tercera persona, con NPCs sobre NavMesh, misiones de rescate, propagación de fuego/humo, extintor funcional y eventos dinámicos de destrucción.

---

## Cómo jugarlo (sin abrir Unity)

Descarga el paquete correspondiente desde la sección de **[Releases](../../releases)**:

- **Windows:**
  1. Descarga `FICCT_Modulo236_Windows.zip` y descomprímelo completo (conservando `FICCT_Modulo236_Data/`, `UnityPlayer.dll` y `MonoBleedingEdge/`).
  2. Ejecuta `Windows/FICCT_Modulo236.exe`.
- **Linux:**
  1. Descarga `FICCT_Modulo236_Linux.tar.gz` y descomprímelo:
     ```bash
     tar -xzf FICCT_Modulo236_Linux.tar.gz
     cd Linux && ./play.sh
     ```
     *(El script `play.sh` ajusta permisos y detecta entornos NixOS/FHS automáticamente).*

### Desde Unity Editor
1. Abre el proyecto con **Unity `6000.6.7f1`**.
2. Abre la escena `Assets/Scenes/Modulo236_FICCT.unity` y presiona **Play (▶)**.

---

## Controles

| Acción | Tecla / Mando |
| :--- | :--- |
| Moverse | `WASD` / Flechas / Stick Izq |
| Correr / Saltar | `Shift` / `Espacio` |
| Mirar | `Mouse` / Stick Der |
| Agacharse | `C` / `Ctrl` |
| Cambiar vista (1.ª / 3.ª persona) | `V` |
| Interactuar (alarma, puertas, ascensores, rescatar NPCs, subir/bajar de vehículo) | `E` (o `F` en vehículos) |
| Recoger / Soltar objeto | `F` / `Q` |
| Usar objeto equipado (extintor, lanzallamas, detonador, etc.) | `Clic Izquierdo` |
| Cambiar espacio de inventario (4 slots) | `1`–`4` / Rueda del ratón |
| Mostrar / Ocultar controles en pantalla | `H` |
| Menú de pausa / Opciones | `ESC` |
| Atajos de pisos (PB y Pisos 1–4 / Entrada) | `Shift + 0..4` / `Shift + 5` |
| Reinicio completo de escena | `R` |

---

## Misiones del simulacro

1. **Activar la alarma de incendio:** interactúa con la estación de alarma (`Alarma_Simulacro_Incendio`) usando `E` para iniciar la emergencia y activar la evacuación de los NPCs.
2. **Rescatar y guiar personas (`E`):** localiza a las personas atrapadas, heridas o desorientadas dentro de los pisos del edificio (incluyendo rescate bajo escombros en la oficina del Decano en Piso 1) e interactúa con `E` para que te sigan hasta el punto de encuentro seguro (`SafeEvacuationZone`).
3. **Controlar focos pequeños y evacuar:** recoge el extintor (`F`) para apagar fuegos pequeños en tu ruta (`Clic Izquierdo`) mientras evacuas antes de que los incendios mayores bloqueen el paso.
4. **Llegar al punto de encuentro y revisar resultados:** al completar o finalizar el simulacro se muestra la pantalla de resultados con el tiempo de evacuación, personas salvadas, misiones cumplidas y opción de reinicio.

---

## Estado de requerimientos e implementación

### 1. Ambiente de la FICCT
| Requerimiento | Estado | Dónde está implementado |
| :--- | :---: | :--- |
| Edificio de 4+ pisos (PB + 4 pisos), aulas, 6 laboratorios (`LAB-41`–`LAB-46`), escaleras y patio/punto de encuentro | ✅ | `Assets/Scripts/Architecture/Builders/ExteriorBuilder.cs`, `InteriorBuilder.cs`, `FacilityInteriorBuilder.cs`, `CampusSiteBuilder.cs`, `Assets/Scenes/Modulo236_FICCT.unity` |
| Al menos dos salidas (principal y trasera/emergencia) | ✅ | `Assets/Scripts/Architecture/Builders/ExteriorBuilder.cs`, `FacilityInteriorBuilder.cs`, `Assets/Scripts/Interaction/World/DoorController.cs` |
| Colisiones coherentes sin atravesar paredes ni salir del mapa | ✅ | Colliders en edificio + `MapPerimeterBarriers` en `Assets/Scenes/Modulo236_FICCT.unity` |

### 2. Más personas en movimiento (NavMesh)
| Requerimiento | Estado | Dónde está implementado |
| :--- | :---: | :--- |
| 20+ personas repartidas en aulas y pisos sobre NavMesh | ✅ | `Assets/Scripts/Interaction/NPC/HumanNpcController.cs`, `CampusNavMeshSetup.cs` |
| Actividad previa a la alarma y evacuación al activarla | ✅ | `Assets/Scripts/Interaction/NPC/HumanNpcController.cs`, `Assets/Scripts/Interaction/Destruction/FireDrillManager.cs` |
| Variación de rutas/velocidad y personas desorientadas/quietas que requieren guía | ✅ | `Assets/Scripts/Interaction/NPC/HumanNpcController.cs`, `NpcSensor.cs`, `NpcAnimationBridge.cs` |

### 3. Misiones extra
| Requerimiento | Estado | Dónde está implementado |
| :--- | :---: | :--- |
| Salvar al menos 3 personas atrapadas/heridas (`E` para seguir hasta la salida) | ✅ | `Assets/Scripts/Interaction/Destruction/FireDrillManager.cs`, `Assets/Scripts/Interaction/NPC/HumanNpcController.cs`, `DeanRubbleObstacle.cs` |
| Misión adicional (activar alarma / despejar escombros / revisar aula) | ✅ | `Assets/Scripts/Interaction/Destruction/FireDrillAlarmInteractable.cs`, `Assets/Scripts/Interaction/Inventory/MissionCheckTarget.cs` |
| Pantalla de resultados (tiempo, salvados, misiones, éxito/fracaso y reinicio) | ✅ | `Assets/Scripts/Interaction/Destruction/FireDrillManager.cs`, `Assets/Scripts/Interaction/UI/PlayerHUD.cs` |

### 4. Nuevas implementaciones
| Requerimiento | Estado | Dónde está implementado / Notas |
| :--- | :---: | :--- |
| Extintor con raycast y partículas para fuegos pequeños | ✅ | `Assets/Scripts/Interaction/Inventory/FireExtinguisherTool.cs`, `FireExtinguisherVisual.cs` |
| Propagación de fuego y humo por corrutinas + mayor daño de pie que agachado | ✅ | `Assets/Scripts/Interaction/Destruction/InteractiveFireHazard.cs`, `DestructionVfxController.cs`, `Assets/Scripts/Interaction/Player/PlayerHealth.cs`, `FirstPersonController.cs` |
| Ruta bloqueada con recálculo NavMesh (`NavMeshObstacle` con `carving`) | ✅ | `Assets/Scripts/Interaction/World/DoorController.cs`, `Assets/Scripts/Interaction/Destruction/DestructionDebrisManager.cs`, `Assets/Scripts/Interaction/Vehicles/EzerealDriveableVehicle.cs`, `Assets/Scripts/Interaction/NPC/AlligatorCageController.cs` |
| Señalización en Shader Graph según estado y corte de luces normales a emergencia | ⚠️ Parcial | Existe señalización estática de salida (`ExitSign_PB` en `FacilityInteriorBuilder.cs`), pero queda pendiente el material dinámico en **Shader Graph** y el apagado selectivo hacia iluminación de emergencia |

### Extras incluidos en el proyecto
- **Destrucción modular y fractura en tiempo real (`EzySlice`):** `BuildingDestructionController.cs`, `EzySliceFractureBridge.cs`, `RemoteDetonatorTool.cs`.
- **Evento Godzilla + clima dinámico (lluvia y rayos):** `GodzillaFicctDirector.cs`, `GodzillaDemoSequence.cs`, `Assets/DynamicWeatherSystem/`, `Assets/LightningBolt/`.
- **Camionetas eléctricas manejables y fauna interactiva:** `EzerealDriveableVehicle.cs`, `EzerealCameraController.cs`, `AlligatorController.cs`, `AlligatorCageController.cs`.

---

## Entregables

- **Repositorio Git:** historial completo de commits en este repositorio.
- **Ejecutables sin abrir Unity (Windows y Linux):** publicados en **[Releases](../../releases)** (`FICCT_Modulo236_Windows.zip` y `FICCT_Modulo236_Linux.tar.gz`).
- **Archivo README:** este documento (`README.md`).
- **Video demostrativo (2–3 min):** *(Pendiente — se agregará enlace aquí).*

---

## Documentación adicional

- [STRUCTURE.md](STRUCTURE.md) — Estructura de carpetas del proyecto.
- [CONTRIBUTING.md](CONTRIBUTING.md) — Convenciones y flujo de trabajo.
- [ASSETS.md](ASSETS.md) — Inventario de assets externos y licencias.
