using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Specialized builder responsible for vertical circulation: dual elevators (with interior cabs,
    /// button panels, call panels, and signs) and double-flight granite staircases with guardrails.
    /// </summary>
    public sealed class CirculationBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        public CirculationBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildElevators(Transform parent)
        {
            GameObject elevGroup = MeshHelper.CreateGroup("ElevatorCore", parent);
            float totalH = BuildingSpec.FloorCount * BuildingSpec.FloorHeight;
            float shaftZ0 = 3.80f;
            float shaftZ1 = 11.40f;
            float shaftLen = shaftZ1 - shaftZ0;
            float shaftMidZ = (shaftZ0 + shaftZ1) * 0.5f;

            // Back & side charcoal enclosure of the 2-elevator shaft
            MeshHelper.CreateBox("ShaftBackWall", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth, totalH * 0.5f, shaftMidZ),
                new Vector3(0.20f, totalH, shaftLen), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Front", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftZ0),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Rear", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftZ1),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftDivider", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, 6.80f),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.16f), _mats.CharcoalGray);

            // Corridor transition walls
            float transW = 2.25f - 1.70f;
            float transX = -1.975f;
            MeshHelper.CreateBox("ElevCorridorTransition_Front", elevGroup.transform,
                new Vector3(transX, totalH * 0.5f, shaftZ0),
                new Vector3(transW, totalH, 0.20f), _mats.CharcoalGray);
            MeshHelper.CreateBox("ElevCorridorTransition_Rear", elevGroup.transform,
                new Vector3(transX, totalH * 0.5f, shaftZ1),
                new Vector3(transW, totalH, 0.20f), _mats.CharcoalGray);

            for (int idx = 0; idx < BuildingSpec.ElevatorCentersZ.Length; idx++)
            {
                float cz = BuildingSpec.ElevatorCentersZ[idx];
                GameObject ctrlObj = MeshHelper.CreateGroup($"Elevator_{idx + 1}", elevGroup.transform);
                var anchor = ctrlObj.AddComponent<ElevatorShaftAnchor>();
                anchor.elevatorIndex = idx;

                // Elevator Cab (matching photo 40: stainless steel panels, rubber floor, handrail)
                GameObject cab = MeshHelper.CreateGroup("Cab", ctrlObj.transform,
                    new Vector3(BuildingSpec.ElevatorWallX - 1.05f, 0f, cz));
                MeshHelper.CreateBox("CabFloor", cab.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.DarkMetal);
                MeshHelper.CreateBox("CabCeiling", cab.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.CeilingWhite);
                MeshHelper.CreateBox("CabLight", cab.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.80f, 0.04f, 0.80f), _mats.FluorescentGlow, false);
                MeshHelper.CreateBox("CabWallBack", cab.transform, new Vector3(-0.85f, 1.25f, 0f), new Vector3(0.08f, 2.50f, 1.85f), _mats.ElevatorInterior);
                MeshHelper.CreateBox("CabMirror", cab.transform, new Vector3(-0.80f, 1.52f, 0f), new Vector3(0.02f, 1.15f, 1.25f), _mats.Mirror, false);
                MeshHelper.CreateBox("CabMirrorFrame", cab.transform, new Vector3(-0.805f, 1.52f, 0f), new Vector3(0.02f, 1.21f, 1.31f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox("CabWallLeft", cab.transform, new Vector3(0f, 1.25f, -0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.ElevatorInterior);
                MeshHelper.CreateBox("CabWallRight", cab.transform, new Vector3(0f, 1.25f, 0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.ElevatorInterior);

                // Horizontal cab handrail (photo 40)
                MeshHelper.CreateBox("CabHandrail", cab.transform,
                    new Vector3(0f, 0.95f, -0.82f), new Vector3(1.70f, 0.05f, 0.05f), _mats.AluminumMetal, false);

                GameObject cabDoorL = MeshHelper.CreateBox("CabDoor_L", cab.transform,
                    new Vector3(0.86f, 1.12f, -0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);
                GameObject cabDoorR = MeshHelper.CreateBox("CabDoor_R", cab.transform,
                    new Vector3(0.86f, 1.12f, 0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);

                // Inside button panel with floor indicators (photo 43)
                GameObject cabPanel = MeshHelper.CreateBox("CabButtonPanel", cab.transform,
                    new Vector3(0.75f, 1.20f, 0.78f), new Vector3(0.18f, 0.52f, 0.06f), _mats.ElevatorButtons);
                anchor.cabButtonPanel = cabPanel;

                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    BuildElevatorDoorWall(ctrlObj.transform, fy, cz, out Transform sL, out Transform sR);
                    anchor.shaftDoors.Add(new ShaftDoorPair { left = sL, right = sR });

                    // Call button panel on dark charcoal wall (photo 21)
                    float panelZ = idx == 0 ? 6.66f : 6.94f;
                    GameObject callBtn = MeshHelper.CreateBox($"CallPanel_F{f}", ctrlObj.transform,
                        new Vector3(BuildingSpec.ElevatorWallX + 0.12f, fy + 1.15f, panelZ),
                        new Vector3(0.04f, 0.26f, 0.16f), _mats.AluminumMetal);
                    anchor.callPanels.Add(new FloorButtonAnchor { floor = f, buttonPanel = callBtn });

                    if (idx == 0)
                    {
                        // "ASCENSOR" blue sign clearly visible between doors (photo 21)
                        MeshHelper.CreateTextSign($"CareSign_F{f}", ctrlObj.transform,
                            new Vector3(BuildingSpec.ElevatorWallX + 0.115f, fy + 1.58f, 6.80f),
                            new Vector3(0f, -90f, 0f),
                            "ASCENSOR", _mats, new Color(0.12f, 0.34f, 0.72f), Color.white, 0.48f, 0.24f);

                        // "BIENESTAR ESTUDIANTIL" signage on landing wall (photo 21)
                        if (f == 1)
                        {
                            MeshHelper.CreateTextSign("BienestarSign", ctrlObj.transform,
                                new Vector3(BuildingSpec.ElevatorWallX + 0.115f, fy + 2.45f, 6.80f),
                                new Vector3(0f, -90f, 0f),
                                "BIENESTAR ESTUDIANTIL", _mats, new Color(0.08f, 0.45f, 0.22f), Color.white, 1.4f, 0.28f);
                        }
                    }
                }

                anchor.cab = cab.transform;
                anchor.cabDoorL = cabDoorL.transform;
                anchor.cabDoorR = cabDoorR.transform;
            }

            // Continuous seamless charcoal wall segments
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"CoreGapFront_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 4.35f),
                    new Vector3(0.20f, _clearHeight, 1.10f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapMid_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 6.80f),
                    new Vector3(0.20f, _clearHeight, 1.60f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapRear_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 10.05f),
                    new Vector3(0.20f, _clearHeight, 2.70f), _mats.CharcoalGray);
            }
        }

        private void BuildElevatorDoorWall(Transform parent, float fy, float cz, out Transform doorL, out Transform doorR)
        {
            float wx = BuildingSpec.ElevatorWallX;
            float topH = _clearHeight - BuildingSpec.ElevatorDoorHeight;
            int floorIndex = Mathf.RoundToInt(fy / BuildingSpec.FloorHeight);
            GameObject portal = MeshHelper.CreateGroup($"ShaftPortal_F{floorIndex}", parent, new Vector3(wx, fy, cz));

            MeshHelper.CreateBox($"ElevHeader_{floorIndex}", portal.transform,
                new Vector3(0f, BuildingSpec.ElevatorDoorHeight + topH * 0.5f, 0f),
                new Vector3(0.20f, topH, BuildingSpec.ElevatorDoorWidth), _mats.CharcoalGray);

            MeshHelper.CreateBox($"ElevJambL_{floorIndex}", portal.transform,
                new Vector3(0.08f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevJambR_{floorIndex}", portal.transform,
                new Vector3(0.08f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);

            GameObject dL = MeshHelper.CreateBox($"ShaftDoorL_{floorIndex}", portal.transform,
                new Vector3(-0.02f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            GameObject dR = MeshHelper.CreateBox($"ShaftDoorR_{floorIndex}", portal.transform,
                new Vector3(-0.02f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            doorL = dL.transform;
            doorR = dR.transform;
        }

        public void BuildStaircases(Transform parent)
        {
            GameObject stairs = MeshHelper.CreateGroup("Staircases", parent);

            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                BuildStairFlightPair(stairs.transform, $"MainStair_F{f}",
                    BuildingSpec.FloorY(f),
                    BuildingSpec.MainStairMinX, BuildingSpec.MainStairMaxX,
                    BuildingSpec.MainStairMinZ, BuildingSpec.MainStairMaxZ);
            }
        }

        private void BuildStairFlightPair(Transform parent, string name, float baseY, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup(name, parent);
            float midY = baseY + BuildingSpec.FloorHeight * 0.5f;
            float topY = baseY + BuildingSpec.FloorHeight;
            float widthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float flightW = widthX * 0.5f;
            float landingDepth = 1.45f;
            float runLength = lengthZ - landingDepth;

            // Stairwell outer and rear perimeter walls
            MeshHelper.CreateBox("StairOuterWall", group.transform,
                new Vector3(maxX, baseY + BuildingSpec.FloorHeight * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, lengthZ), _mats.WarmWall);

            MeshHelper.CreateBox("StairRearWall", group.transform,
                new Vector3((minX + maxX) * 0.5f, baseY + BuildingSpec.FloorHeight * 0.5f, maxZ),
                new Vector3(widthX, BuildingSpec.FloorHeight, BuildingSpec.WallThickness), _mats.WarmWall);

            // Corridor dividing wall with open portal for side entrance
            float portalW = 2.40f;
            float solidWallLen = lengthZ - portalW;
            MeshHelper.CreateBox("StairCorrWall", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight * 0.5f, minZ + portalW + solidWallLen * 0.5f),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, solidWallLen), _mats.WarmWall);
            MeshHelper.CreateBox("StairPortalHeader", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.35f, minZ + portalW * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.70f, portalW), _mats.WarmWall);

            // Galvanized metal security roll-up shutter at stairwell portal (photo 14)
            MeshHelper.CreateBox("StairShutterBox", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.20f, minZ + portalW * 0.5f),
                new Vector3(0.25f, 0.25f, portalW + 0.10f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("StairShutterRoll", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.45f, minZ + portalW * 0.5f),
                new Vector3(0.05f, 0.28f, portalW), _mats.MetalGrate, false);

            // Intermediate mid-flight resting landing with polished speckled granite (photos 14, 19)
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY - 0.10f, maxZ - landingDepth * 0.5f),
                new Vector3(widthX, 0.20f, landingDepth), _mats.GraniteSpeckled);

            // Notice board on landing wall (photo 19, 31)
            MeshHelper.CreateBox("LandingNoticeBoard", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY + 1.25f, maxZ - 0.06f),
                new Vector3(1.80f, 1.10f, 0.04f), _mats.CorkBoard, false);

            int stepsPerFlight = 10;
            float stepRise = (BuildingSpec.FloorHeight * 0.5f) / stepsPerFlight;
            float stepRun = runLength / stepsPerFlight;

            float flightAngle = Mathf.Atan2(BuildingSpec.FloorHeight * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow(BuildingSpec.FloorHeight * 0.5f, 2) + runLength * runLength);

            // Flight 1: Upward flight from minZ to maxZ (-flightAngle tilts +Z upward in Unity left-handed coords)
            float lane1X = minX + flightW * 0.5f;
            GameObject rampUp = MeshHelper.CreateSlopedPanel("SmoothRampUp", group.transform,
                new Vector3(lane1X, baseY + BuildingSpec.FloorHeight * 0.25f, minZ + runLength * 0.5f),
                new Vector3(flightW - 0.05f, 0.08f, flightHyp),
                new Vector3(-flightAngle, 0f, 0f), _mats.GraniteSpeckled);
            var rendUp = rampUp.GetComponent<MeshRenderer>();
            if (rendUp != null) rendUp.enabled = false; // Invisible smooth slope collider (no Z-fighting)

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = baseY + (s + 0.5f) * stepRise;
                float sz = minZ + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepUp_{s}", group.transform,
                    new Vector3(lane1X, sy, sz), new Vector3(flightW - 0.04f, stepRise, stepRun + 0.04f), _mats.GraniteSpeckled, false);
            }

            // Flight 2: Return flight from maxZ to minZ (+flightAngle tilts -Z upward)
            float lane2X = maxX - flightW * 0.5f;
            GameObject rampRet = MeshHelper.CreateSlopedPanel("SmoothRampReturn", group.transform,
                new Vector3(lane2X, midY + BuildingSpec.FloorHeight * 0.25f, (maxZ - landingDepth) - runLength * 0.5f),
                new Vector3(flightW - 0.05f, 0.08f, flightHyp),
                new Vector3(flightAngle, 0f, 0f), _mats.GraniteSpeckled);
            var rendRet = rampRet.GetComponent<MeshRenderer>();
            if (rendRet != null) rendRet.enabled = false; // Invisible smooth slope collider (no Z-fighting)

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sz = (maxZ - landingDepth) - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepReturn_{s}", group.transform,
                    new Vector3(lane2X, sy, sz), new Vector3(flightW - 0.04f, stepRise, stepRun + 0.04f), _mats.GraniteSpeckled, false);
            }

            // Central divider rail with varnished wood top cap (photos 14, 29)
            float midX = (minX + maxX) * 0.5f;
            MeshHelper.CreateBox("CenterDividerRail", group.transform,
                new Vector3(midX, midY + 0.45f, minZ + runLength * 0.5f),
                new Vector3(0.08f, 1.0f, runLength), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("CenterWoodCap", group.transform,
                new Vector3(midX, midY + 0.98f, minZ + runLength * 0.5f),
                new Vector3(0.14f, 0.06f, runLength), _mats.WoodBrown, false);

            // Solid safety guardrail at topY guarding the Flight 1 opening ONLY (X = minX to midX)
            // Leaves Flight 2 (X = midX to maxX) 100% open so students can walk smoothly off the stairs!
            MeshHelper.CreateBox("UpperFlight1GuardRail", group.transform,
                new Vector3((minX + midX) * 0.5f, topY + 0.52f, minZ),
                new Vector3(flightW, 1.05f, 0.08f), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("UpperFlight1WoodCap", group.transform,
                new Vector3((minX + midX) * 0.5f, topY + 1.06f, minZ),
                new Vector3(flightW, 0.06f, 0.12f), _mats.WoodBrown, false);

            // Wall under Flight 2 on ground/base level with student lockers (matching photo 19)
            MeshHelper.CreateBox("BaseUnderStairsWall", group.transform,
                new Vector3(lane2X, baseY + 1.15f, minZ + 0.08f),
                new Vector3(flightW, 2.30f, 0.16f), _mats.WarmWall);
            MeshHelper.CreateBox("StudentLockers", group.transform,
                new Vector3(lane2X, baseY + 1.05f, minZ - 0.06f),
                new Vector3(flightW - 0.20f, 1.95f, 0.35f), _mats.RoyalBlue);
        }
    }
}
