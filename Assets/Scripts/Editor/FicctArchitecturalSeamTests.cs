using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Automated regression tests for critical architectural seams:
    /// 1. Anchor-to-gameplay binding (SceneGameplayBinder)
    /// 2. Polymorphic interaction dispatch (IInteractable & PlayerInteraction)
    /// 3. Player & Vehicle control behavior (Locomotion, View clamping, Vehicle physics)
    /// </summary>
    public static class FicctArchitecturalSeamTests
    {
        [MenuItem("FICCT/Run Architectural Seam Tests (P3)")]
        public static void RunAllSeamTests()
        {
            Debug.Log("[SEAM-TEST] === Starting Automated Architectural Seam Verification ===");

            // Seam 1: Anchor to gameplay binding
            TestDoorAnchorBinding();
            TestElevatorAnchorBinding();
            TestVehicleAnchorBinding();

            // Seam 2: Interactable dispatch
            TestPolymorphicInteractableDispatch();
            TestPlayerInteractionTriggerDecoupling();

            // Seam 3: Control behavior
            TestPlayerLocomotionPhysicsSeam();
            TestPlayerViewPitchClampSeam();
            TestVehicleArcadePhysicsSeam();
            TestCanvasHudMigrationSeam();
            TestFirstPersonControllerInputBoundarySeam();
            TestUrpPipelineAndMaterialsSeam();

            Debug.Log("[SEAM-TEST] === ALL ARCHITECTURAL SEAM TESTS PASSED WITH ZERO DEFECTS! ===");
        }

        #region Seam 1: Anchor Binding Tests

        public static void TestDoorAnchorBinding()
        {
            var root = new GameObject("TestDoorRoot");
            try
            {
                var anchor = root.AddComponent<DoorHingeAnchor>();
                anchor.openAngle = 88.5f;

                SceneGameplayBinder.BindDoors(root);

                if (root.GetComponent<DoorHingeAnchor>() != null)
                    throw new Exception("[SEAM FAIL] DoorHingeAnchor was not consumed and destroyed during binding.");

                var door = root.GetComponent<DoorController>();
                if (door == null)
                    throw new Exception("[SEAM FAIL] DoorController component was not attached during binding.");

                Debug.Log("[SEAM-TEST] PASSED: Door anchor binding seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static void TestElevatorAnchorBinding()
        {
            var root = new GameObject("TestElevatorRoot");
            try
            {
                var anchor = root.AddComponent<ElevatorShaftAnchor>();
                anchor.elevatorIndex = 0;
                anchor.cab = new GameObject("TestCab").transform;
                anchor.cab.SetParent(root.transform);
                anchor.cabDoorL = new GameObject("CabDoorL").transform;
                anchor.cabDoorL.SetParent(anchor.cab);
                anchor.cabDoorR = new GameObject("CabDoorR").transform;
                anchor.cabDoorR.SetParent(anchor.cab);

                anchor.cabButtonPanel = new GameObject("CabPanel");
                anchor.cabButtonPanel.transform.SetParent(anchor.cab);

                var callPanel = new GameObject("CallPanel");
                callPanel.transform.SetParent(root.transform);
                anchor.callPanels = new List<FloorButtonAnchor>
                {
                    new FloorButtonAnchor { floor = 0, buttonPanel = callPanel }
                };

                SceneGameplayBinder.BindElevators(root);

                if (root.GetComponent<ElevatorShaftAnchor>() != null)
                    throw new Exception("[SEAM FAIL] ElevatorShaftAnchor was not consumed and destroyed during binding.");

                var controller = root.GetComponent<ElevatorController>();
                if (controller == null)
                    throw new Exception("[SEAM FAIL] ElevatorController component was not attached during binding.");

                var cabButton = anchor.cabButtonPanel.GetComponent<ElevatorButtonInteractable>();
                if (cabButton == null)
                    throw new Exception("[SEAM FAIL] ElevatorButtonInteractable missing from cab panel.");

                var callButton = callPanel.GetComponent<ElevatorButtonInteractable>();
                if (callButton == null)
                    throw new Exception("[SEAM FAIL] ElevatorButtonInteractable missing from call panel.");

                Debug.Log("[SEAM-TEST] PASSED: Elevator anchor binding seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static void TestVehicleAnchorBinding()
        {
            var root = new GameObject("TestVehicleRoot");
            try
            {
                var anchor = root.AddComponent<VehicleAssemblyAnchor>();
                anchor.vehicleName = "TestSedan";
                anchor.bodyType = VehicleBodyType.Car;
                anchor.wheelFL = new GameObject("WFL").transform;
                anchor.wheelFR = new GameObject("WFR").transform;
                anchor.wheelRL = new GameObject("WRL").transform;
                anchor.wheelRR = new GameObject("WRR").transform;

                SceneGameplayBinder.BindVehicles(root);

                if (root.GetComponent<VehicleAssemblyAnchor>() != null)
                    throw new Exception("[SEAM FAIL] VehicleAssemblyAnchor was not consumed and destroyed during binding.");

                var vehicle = root.GetComponent<DriveableVehicle>();
                if (vehicle == null)
                    throw new Exception("[SEAM FAIL] DriveableVehicle component was not attached during binding.");

                if (!vehicle.PromptLabel.Contains("TestSedan"))
                    throw new Exception($"[SEAM FAIL] Vehicle prompt label does not contain vehicle name: {vehicle.PromptLabel}");

                Debug.Log("[SEAM-TEST] PASSED: Vehicle anchor binding seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        #endregion

        #region Seam 2: Interactable Dispatch Tests

        private class DummyInteractable : MonoBehaviour, IInteractable
        {
            public bool Interacted { get; private set; }
            public GameObject LastInteractor { get; private set; }
            public string PromptLabel => "<b>[E] Dummy Interact</b>";

            public void Interact(GameObject interactor)
            {
                Interacted = true;
                LastInteractor = interactor;
            }
        }

        public static void TestPolymorphicInteractableDispatch()
        {
            var doorObj = new GameObject("TestDoorObj");
            var btnObj = new GameObject("TestBtnObj");
            var vehObj = new GameObject("TestVehObj");
            var interactorObj = new GameObject("TestInteractor");

            try
            {
                var door = doorObj.AddComponent<DoorController>();
                door.Configure(90f);
                var btn = btnObj.AddComponent<ElevatorButtonInteractable>();
                var veh = vehObj.AddComponent<DriveableVehicle>();

                // Polymorphic list of interactables
                var interactables = new List<IInteractable> { door, btn, veh };

                foreach (var item in interactables)
                {
                    if (string.IsNullOrEmpty(item.PromptLabel))
                        throw new Exception($"[SEAM FAIL] IInteractable {item.GetType().Name} has empty prompt label.");

                    // Verify polymorphic call does not throw
                    item.Interact(interactorObj);
                }

                Debug.Log("[SEAM-TEST] PASSED: Polymorphic IInteractable dispatch seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(doorObj);
                UnityEngine.Object.DestroyImmediate(btnObj);
                UnityEngine.Object.DestroyImmediate(vehObj);
                UnityEngine.Object.DestroyImmediate(interactorObj);
            }
        }

        public static void TestPlayerInteractionTriggerDecoupling()
        {
            var playerObj = new GameObject("TestPlayerInteraction");
            var targetObj = new GameObject("TestTarget");
            var camObj = new GameObject("TestCamera");

            try
            {
                var interaction = playerObj.AddComponent<PlayerInteraction>();
                var target = targetObj.AddComponent<DummyInteractable>();
                var col = targetObj.AddComponent<BoxCollider>();
                col.size = new Vector3(2f, 2f, 2f);

                var cam = camObj.AddComponent<Camera>();
                cam.transform.position = Vector3.zero;
                cam.transform.forward = Vector3.forward;
                targetObj.transform.position = new Vector3(0f, 0f, 2f);

                // Step 1: Update without interactTriggered -> Should detect target but NOT trigger Interact()
                interaction.UpdateInteraction(cam, false, 0f, interactTriggered: false);
                if (target.Interacted)
                    throw new Exception("[SEAM FAIL] PlayerInteraction triggered Interact() when interactTriggered was false.");

                if (string.IsNullOrEmpty(interaction.ActivePrompt))
                    throw new Exception("[SEAM FAIL] PlayerInteraction failed to detect target in line of sight.");

                // Step 2: Update with interactTriggered: true -> Should trigger Interact()
                interaction.UpdateInteraction(cam, false, 0f, interactTriggered: true);
                if (!target.Interacted || target.LastInteractor != playerObj)
                    throw new Exception("[SEAM FAIL] PlayerInteraction failed to trigger Interact() when interactTriggered was true.");

                Debug.Log("[SEAM-TEST] PASSED: PlayerInteraction trigger decoupling seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
                UnityEngine.Object.DestroyImmediate(targetObj);
                UnityEngine.Object.DestroyImmediate(camObj);
            }
        }

        #endregion

        #region Seam 3: Control Behavior Tests

        public static void TestPlayerLocomotionPhysicsSeam()
        {
            var playerObj = new GameObject("TestLocomotionPlayer");
            try
            {
                var cc = playerObj.AddComponent<CharacterController>();
                var loco = playerObj.AddComponent<PlayerLocomotion>();
                loco.Initialize(cc);

                // Standing height test
                if (Mathf.Abs(loco.Height - 1.75f) > 0.05f)
                    throw new Exception($"[SEAM FAIL] Initial standing height is {loco.Height}, expected 1.75f");

                // Crouch input processing
                loco.ProcessMovement(Vector2.zero, false, crouch: true, false, null, false);
                if (!loco.IsCrouching)
                    throw new Exception("[SEAM FAIL] PlayerLocomotion failed to register crouching state.");

                // Teleportation seam
                Vector3 dest = new Vector3(12f, 4f, -18f);
                loco.Teleport(dest);
                if (Vector3.Distance(playerObj.transform.position, dest) > 0.05f)
                    throw new Exception($"[SEAM FAIL] PlayerLocomotion Teleport failed. Expected {dest}, got {playerObj.transform.position}");

                Debug.Log("[SEAM-TEST] PASSED: Player locomotion physics seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
            }
        }

        public static void TestPlayerViewPitchClampSeam()
        {
            var viewObj = new GameObject("TestViewPlayer");
            var camObj = new GameObject("TestViewCam");
            try
            {
                var cam = camObj.AddComponent<Camera>();
                var view = viewObj.AddComponent<PlayerViewController>();
                view.Initialize(cam);

                // 1st-Person Pitch clamp test (min -80, max 80)
                view.SetPerspective(false);
                view.ProcessLook(new Vector2(0f, 100f));
                if (view.Pitch > 80f)
                    throw new Exception($"[SEAM FAIL] 1st-Person pitch exceeded maximum: {view.Pitch}");

                view.ProcessLook(new Vector2(0f, -200f));
                if (view.Pitch < -80f)
                    throw new Exception($"[SEAM FAIL] 1st-Person pitch exceeded minimum: {view.Pitch}");

                // 3rd-Person Pitch clamp test (min -35, max 65)
                view.SetPerspective(true);
                view.ProcessLook(new Vector2(0f, 100f));
                if (view.Pitch > 65f)
                    throw new Exception($"[SEAM FAIL] 3rd-Person pitch exceeded maximum: {view.Pitch}");

                view.ProcessLook(new Vector2(0f, -150f));
                if (view.Pitch < -35f)
                    throw new Exception($"[SEAM FAIL] 3rd-Person pitch exceeded minimum: {view.Pitch}");

                // Perspective toggle test
                bool was3rd = view.IsThirdPerson;
                view.TogglePerspective();
                if (view.IsThirdPerson == was3rd)
                    throw new Exception("[SEAM FAIL] TogglePerspective failed to toggle view mode.");

                Debug.Log("[SEAM-TEST] PASSED: Player view pitch clamp and perspective seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(viewObj);
                UnityEngine.Object.DestroyImmediate(camObj);
            }
        }

        private class MockVehicleSeamInput : IVehicleInputProvider
        {
            public VehicleInputState State;
            public VehicleInputState GetVehicleInput() => State;
        }

        public static void TestVehicleArcadePhysicsSeam()
        {
            var vehObj = new GameObject("TestVehPhysics");
            try
            {
                var vehicle = vehObj.AddComponent<DriveableVehicle>();
                var mockInput = new MockVehicleSeamInput();
                vehicle.SetInputProvider(mockInput);
                vehicle.SetBeingDrivenForTesting(true);

                // Test Gear when Handbrake is on
                mockInput.State = new VehicleInputState { Handbrake = true };
                var updateMethod = typeof(DriveableVehicle).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (updateMethod != null) updateMethod.Invoke(vehicle, null);

                if (vehicle.CurrentGear != "P")
                    throw new Exception($"[SEAM FAIL] Vehicle gear should be 'P' when handbrake is engaged, got '{vehicle.CurrentGear}'");

                // Test Gear when Driving forward
                mockInput.State = new VehicleInputState { Throttle = 1f, Handbrake = false };
                if (updateMethod != null) updateMethod.Invoke(vehicle, null);

                if (vehicle.CurrentGear != "D")
                    throw new Exception($"[SEAM FAIL] Vehicle gear should be 'D' when throttle is engaged, got '{vehicle.CurrentGear}'");

                Debug.Log("[SEAM-TEST] PASSED: Vehicle arcade physics and input seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(vehObj);
            }
        }

        public static void TestCanvasHudMigrationSeam()
        {
            var playerObj = new GameObject("TestHudPlayer");
            var vehObj = new GameObject("TestHudVehicle");

            try
            {
                // 1. PlayerHUD Canvas verification
                playerObj.AddComponent<FirstPersonController>();
                var playerHud = playerObj.GetComponent<PlayerHUD>();
                playerHud.EnsureUI();

                if (playerHud.HudCanvas == null || playerHud.HudCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    throw new Exception("[SEAM FAIL] PlayerHUD did not create ScreenSpaceOverlay Canvas.");

                bool initialHelp = playerHud.ShowHelp;
                playerHud.ToggleHelp();
                if (playerHud.ShowHelp == initialHelp)
                    throw new Exception("[SEAM FAIL] PlayerHUD ToggleHelp did not change ShowHelp state.");

                var lateUpdatePlayer = typeof(PlayerHUD).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                lateUpdatePlayer?.Invoke(playerHud, null);
                if (!playerHud.HeaderLabel.Contains("Módulo 236 - FICCT"))
                    throw new Exception($"[SEAM FAIL] PlayerHUD header label missing title: {playerHud.HeaderLabel}");

                // 2. VehicleHUD Canvas verification
                var vehicle = vehObj.AddComponent<DriveableVehicle>();
                var vehicleHud = vehObj.GetComponent<VehicleHUD>();
                vehicleHud.EnsureUI();

                if (vehicleHud.HudCanvas == null || vehicleHud.HudCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    throw new Exception("[SEAM FAIL] VehicleHUD did not create ScreenSpaceOverlay Canvas.");

                if (vehicleHud.HudCanvas.gameObject.activeSelf)
                    throw new Exception("[SEAM FAIL] VehicleHUD Canvas should be inactive when vehicle is not being driven.");

                vehicle.SetBeingDrivenForTesting(true);
                var lateUpdateVeh = typeof(VehicleHUD).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                lateUpdateVeh?.Invoke(vehicleHud, null);

                if (!vehicleHud.HudCanvas.gameObject.activeSelf)
                    throw new Exception("[SEAM FAIL] VehicleHUD Canvas did not activate when vehicle is being driven.");

                if (!vehicleHud.SpeedLabel.Contains("KM/H"))
                    throw new Exception($"[SEAM FAIL] VehicleHUD speed label missing KM/H: {vehicleHud.SpeedLabel}");

                Debug.Log("[SEAM-TEST] PASSED: Canvas HUD migration seam verified for PlayerHUD and VehicleHUD.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
                UnityEngine.Object.DestroyImmediate(vehObj);
            }
        }

        private class MockPlayerSeamInput : IPlayerInputProvider
        {
            public PlayerInputState State;
            public PlayerInputState GetPlayerInput() => State;
        }

        public static void TestFirstPersonControllerInputBoundarySeam()
        {
            var playerObj = new GameObject("TestFpcInputSeam");
            try
            {
                var fpc = playerObj.AddComponent<FirstPersonController>();
                var mockInput = new MockPlayerSeamInput();
                fpc.SetInputProvider(mockInput);

                var awake = typeof(FirstPersonController).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var update = typeof(FirstPersonController).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                awake?.Invoke(fpc, null);

                var hud = playerObj.GetComponent<PlayerHUD>();
                bool initialHelp = hud.ShowHelp;

                mockInput.State = new PlayerInputState
                {
                    ToggleHelp = true,
                    HasTeleportRequest = true,
                    TeleportFloor = 5
                };
                update?.Invoke(fpc, null);

                if (hud.ShowHelp == initialHelp)
                    throw new Exception("[SEAM FAIL] FirstPersonController did not route ToggleHelp through IPlayerInputProvider.");

                if (Vector3.Distance(playerObj.transform.position, new Vector3(0f, 0.2f, -9.5f)) > 0.05f)
                    throw new Exception($"[SEAM FAIL] FirstPersonController did not route TeleportFloor through IPlayerInputProvider. Pos: {playerObj.transform.position}");

                Debug.Log("[SEAM-TEST] PASSED: FirstPersonController input boundary zero-leak seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
            }
        }

        public static void TestUrpPipelineAndMaterialsSeam()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset))
                throw new Exception("[SEAM FAIL] Active render pipeline is not UniversalRenderPipelineAsset.");

            if (!urpAsset.supportsHDR)
                throw new Exception("[SEAM FAIL] URP asset should have HDR enabled for ACES/Bloom.");

            // Verify MaterialLibrary produces URP/Lit materials (opaque, transparent, emissive, textured)
            var mats = new MaterialLibrary();
            Material[] samples = { mats.WhiteConcrete, mats.ClearGlass, mats.FluorescentGlow, mats.RedBrickPlaza, mats.AccordionGrille };
            foreach (var mat in samples)
            {
                if (mat == null || mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit")
                    throw new Exception($"[SEAM FAIL] Material {mat?.name} is not using Universal Render Pipeline/Lit (found {mat?.shader?.name}).");
            }

            if (!mats.ClearGlass.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))
                throw new Exception("[SEAM FAIL] ClearGlass does not have _SURFACE_TYPE_TRANSPARENT enabled for URP.");

            // Verify all generated .mat assets in Assets/Generated/Materials use URP/Lit
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Generated/Materials" });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null && m.shader != null && m.shader.name != "Universal Render Pipeline/Lit")
                    throw new Exception($"[SEAM FAIL] Persisted material {path} still uses shader '{m.shader.name}' instead of URP/Lit.");
            }

            Debug.Log($"[SEAM-TEST] PASSED: URP pipeline and {matGuids.Length} persisted materials verified on Universal Render Pipeline/Lit.");
        }

        #endregion
    }
}
