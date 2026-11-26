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
            float shaftZ0 = 6.80f;
            float shaftZ1 = 12.30f;
            float shaftLen = shaftZ1 - shaftZ0;
            float shaftMidZ = (shaftZ0 + shaftZ1) * 0.5f; // 9.55f

            // Tightly trimmed charcoal enclosure of the 2-elevator shaft (right side of lobby, X > 0, photo 30)
            MeshHelper.CreateBox("ShaftBackWall", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX + BuildingSpec.ElevatorShaftDepth, totalH * 0.5f, shaftMidZ),
                new Vector3(0.20f, totalH, shaftLen), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Front", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX + BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftZ0),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Rear", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX + BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftZ1),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftDivider", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX + BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftMidZ),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.16f), _mats.CharcoalGray);

            for (int idx = 0; idx < BuildingSpec.ElevatorCentersZ.Length; idx++)
            {
                float cz = BuildingSpec.ElevatorCentersZ[idx];
                GameObject ctrlObj = MeshHelper.CreateGroup($"Elevator_{idx + 1}", elevGroup.transform);
                var anchor = ctrlObj.AddComponent<ElevatorShaftAnchor>();
                anchor.elevatorIndex = idx;

                // Elevator Cab (matching photo 40: stainless steel panels, rubber floor, handrail, mirror)
                GameObject cab = MeshHelper.CreateGroup("Cab", ctrlObj.transform,
                    new Vector3(BuildingSpec.ElevatorWallX + 1.05f, 0f, cz));
                MeshHelper.CreateBox("CabFloor", cab.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.DarkMetal);
                MeshHelper.CreateBox("CabCeiling", cab.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.CeilingWhite);
                MeshHelper.CreateBox("CabLight", cab.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.80f, 0.04f, 0.80f), _mats.FluorescentGlow, false);
                MeshHelper.CreateBox("CabWallBack", cab.transform, new Vector3(0.85f, 1.25f, 0f), new Vector3(0.08f, 2.50f, 1.85f), _mats.ElevatorInterior);
                MeshHelper.CreateBox("CabMirror", cab.transform, new Vector3(0.80f, 1.52f, 0f), new Vector3(0.02f, 1.15f, 1.25f), _mats.Mirror, false);
                MeshHelper.CreateBox("CabMirrorFrame", cab.transform, new Vector3(0.805f, 1.52f, 0f), new Vector3(0.02f, 1.21f, 1.31f), _mats.AluminumMetal, false);

                GameObject cabProbeGo = new GameObject("CabReflectionProbe");
                cabProbeGo.transform.SetParent(cab.transform, false);
                cabProbeGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                var cabProbe = cabProbeGo.AddComponent<ReflectionProbe>();
                cabProbe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                cabProbe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
                cabProbe.resolution = 128;
                cabProbe.boxProjection = true;
                cabProbe.size = new Vector3(2.2f, 2.8f, 2.2f);
                cabProbe.intensity = 1.0f;
                MeshHelper.CreateBox("CabWallLeft", cab.transform, new Vector3(0f, 1.25f, -0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.ElevatorInterior);
                MeshHelper.CreateBox("CabWallRight", cab.transform, new Vector3(0f, 1.25f, 0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.ElevatorInterior);

                // Horizontal cab handrail (photo 40)
                MeshHelper.CreateBox("CabHandrail", cab.transform,
                    new Vector3(0f, 0.95f, -0.82f), new Vector3(1.70f, 0.05f, 0.05f), _mats.AluminumMetal, false);

                GameObject cabDoorL = MeshHelper.CreateBox("CabDoor_L", cab.transform,
                    new Vector3(-0.86f, 1.12f, -0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);
                GameObject cabDoorR = MeshHelper.CreateBox("CabDoor_R", cab.transform,
                    new Vector3(-0.86f, 1.12f, 0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);

                // Inside button panel with floor indicators (photo 43)
                GameObject cabPanel = MeshHelper.CreateBox("CabButtonPanel", cab.transform,
                    new Vector3(-0.75f, 1.20f, 0.78f), new Vector3(0.18f, 0.52f, 0.06f), _mats.ElevatorButtons);
                anchor.cabButtonPanel = cabPanel;

                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    BuildElevatorDoorWall(ctrlObj.transform, fy, cz, out Transform sL, out Transform sR);
                    anchor.shaftDoors.Add(new ShaftDoorPair { left = sL, right = sR });

                    // Call button panel on dark charcoal wall (photo 21, facing -X into lobby)
                    float panelZ = idx == 0 ? 8.41f : 8.69f;
                    GameObject callBtn = MeshHelper.CreateBox($"CallPanel_F{f}", ctrlObj.transform,
                        new Vector3(BuildingSpec.ElevatorWallX - 0.12f, fy + 1.15f, panelZ),
                        new Vector3(0.04f, 0.26f, 0.16f), _mats.AluminumMetal);
                    anchor.callPanels.Add(new FloorButtonAnchor { floor = f, buttonPanel = callBtn });

                    if (idx == 0)
                    {
                        // "ASCENSOR" blue sign clearly visible between doors (photo 21)
                        MeshHelper.CreateTextSign($"CareSign_F{f}", ctrlObj.transform,
                            new Vector3(BuildingSpec.ElevatorWallX - 0.115f, fy + 1.58f, 8.55f),
                            new Vector3(0f, 90f, 0f),
                            "ASCENSOR", _mats, new Color(0.12f, 0.34f, 0.72f), Color.white, 0.48f, 0.24f);

                        // "BIENESTAR ESTUDIANTIL" signage on landing wall (photo 21)
                        if (f == 1)
                        {
                            MeshHelper.CreateTextSign("BienestarSign", ctrlObj.transform,
                                new Vector3(BuildingSpec.ElevatorWallX - 0.115f, fy + 2.45f, 8.55f),
                                new Vector3(0f, 90f, 0f),
                                "BIENESTAR ESTUDIANTIL", _mats, new Color(0.08f, 0.45f, 0.22f), Color.white, 1.4f, 0.28f);
                        }
                    }
                }

                anchor.cab = cab.transform;
                anchor.cabDoorL = cabDoorL.transform;
                anchor.cabDoorR = cabDoorR.transform;
            }

            // Tightly trimmed charcoal wall segments around the two elevator doors (5.80..11.30)
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"CoreGapFront_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 6.25f),
                    new Vector3(0.20f, _clearHeight, 0.90f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapMid_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 8.55f),
                    new Vector3(0.20f, _clearHeight, 1.50f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapRear_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 10.85f),
                    new Vector3(0.20f, _clearHeight, 0.90f), _mats.CharcoalGray);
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
                new Vector3(-0.08f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevJambR_{floorIndex}", portal.transform,
                new Vector3(-0.08f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);

            GameObject dL = MeshHelper.CreateBox($"ShaftDoorL_{floorIndex}", portal.transform,
                new Vector3(0.02f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            GameObject dR = MeshHelper.CreateBox($"ShaftDoorR_{floorIndex}", portal.transform,
                new Vector3(0.02f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.275f),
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
                    BuildingSpec.MainStairMinZ, BuildingSpec.MainStairMaxZ,
                    f == BuildingSpec.FloorCount - 2);
            }

            // Floor 4 to Roof access staircase with turn and rooftop caseta with interactive wooden door
            BuildRoofAccessStaircase(stairs.transform);
        }

        private void BuildStairFlightPair(Transform parent, string name, float baseY, float minX, float maxX, float minZ, float maxZ, bool isTopFlight)
        {
            GameObject group = MeshHelper.CreateGroup(name, parent);
            float midY = baseY + BuildingSpec.FloorHeight * 0.5f;
            float topY = baseY + BuildingSpec.FloorHeight;
            float widthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float laneW = lengthZ * 0.5f;
            float landingDepth = 1.45f;
            float runLength = widthX - landingDepth;
            float midZ = (minZ + maxZ) * 0.5f;
            float runMidX = (minX + landingDepth + maxX) * 0.5f;

            // Outer left landing wall with notice board (photos 14, 19, 29, 31)
            MeshHelper.CreateBox("StairOuterWall", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight * 0.5f, midZ),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, lengthZ), _mats.WarmWall);

            // Intermediate mid-flight resting landing on the left side (X = minX..minX+landingDepth)
            // Monolithic reinforced concrete landing slab with polished granite finish
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.10f, midZ),
                new Vector3(landingDepth, 0.20f, lengthZ), _mats.GraniteSpeckled);

            // Concrete underside soffit of intermediate landing
            MeshHelper.CreateBox("MidLanding_Soffit", group.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.22f, midZ),
                new Vector3(landingDepth, 0.04f, lengthZ), _mats.WhiteConcrete);

            // Structural concrete support columns under intermediate landing
            float colH = (midY - 0.24f) - baseY;
            float colCenterY = baseY + colH * 0.5f;
            if (colH > 0.30f)
            {
                MeshHelper.CreateBox("LandingColumn_Front", group.transform,
                    new Vector3(minX + 0.25f, colCenterY, minZ + 0.25f),
                    new Vector3(0.35f, colH, 0.35f), _mats.WhiteConcrete);
                MeshHelper.CreateBox("LandingColumn_Rear", group.transform,
                    new Vector3(minX + 0.25f, colCenterY, maxZ - 0.25f),
                    new Vector3(0.35f, colH, 0.35f), _mats.WhiteConcrete);
                MeshHelper.CreateBox("LandingColumn_Center", group.transform,
                    new Vector3(minX + landingDepth - 0.20f, colCenterY, midZ),
                    new Vector3(0.35f, colH, 0.35f), _mats.WhiteConcrete);
            }

            // Notice board on outer landing wall facing +X toward the corridor
            MeshHelper.CreateBox("LandingNoticeBoard", group.transform,
                new Vector3(minX + 0.11f, midY + 1.25f, midZ),
                new Vector3(0.04f, 1.10f, 1.80f), _mats.CorkBoard, false);

            int stepsPerFlight = 10;
            float stepRise = (BuildingSpec.FloorHeight * 0.5f) / stepsPerFlight;
            float stepRun = runLength / stepsPerFlight;

            float flightAngle = Mathf.Atan2(BuildingSpec.FloorHeight * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow(BuildingSpec.FloorHeight * 0.5f, 2) + runLength * runLength);

            // Flight 1: Upward flight from corridor (maxX) toward left landing (minX + landingDepth) on front lane
            float lane1Z = minZ + laneW * 0.5f;
            GameObject rampUp = MeshHelper.CreateSlopedPanel("SmoothRampUp", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f, lane1Z),
                new Vector3(laneW - 0.05f, 0.08f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var rendUp = rampUp.GetComponent<MeshRenderer>();
            if (rendUp != null) rendUp.enabled = false;

            // Monolithic reinforced concrete waist slab (intradós continuo de hormigón)
            MeshHelper.CreateSlopedPanel("Flight1Soffit", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f - 0.12f, lane1Z),
                new Vector3(laneW - 0.06f, 0.24f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.WhiteConcrete);

            // Concrete stringer beams (zancas macizas de hormigón) along Flight 1 edges
            MeshHelper.CreateSlopedPanel("Flight1_OuterStringer", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f + 0.04f, minZ + 0.08f),
                new Vector3(0.14f, 0.36f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.WhiteConcrete);
            MeshHelper.CreateSlopedPanel("Flight1_InnerStringer", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f + 0.04f, midZ - 0.08f),
                new Vector3(0.14f, 0.36f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = baseY + (s + 0.5f) * stepRise;
                float sx = maxX - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepUp_{s}", group.transform,
                    new Vector3(sx, sy, lane1Z), new Vector3(stepRun + 0.04f, stepRise, laneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Flight 2: Return flight from left landing (minX + landingDepth) back toward corridor/elevators (maxX)
            float lane2Z = maxZ - laneW * 0.5f;
            GameObject rampRet = MeshHelper.CreateSlopedPanel("SmoothRampReturn", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f, lane2Z),
                new Vector3(laneW - 0.05f, 0.08f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var rendRet = rampRet.GetComponent<MeshRenderer>();
            if (rendRet != null) rendRet.enabled = false;

            // Monolithic reinforced concrete waist slab (intradós continuo de hormigón)
            MeshHelper.CreateSlopedPanel("Flight2Soffit", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f - 0.12f, lane2Z),
                new Vector3(laneW - 0.06f, 0.24f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.WhiteConcrete);

            // Concrete stringer beams (zancas macizas de hormigón) along Flight 2 edges
            MeshHelper.CreateSlopedPanel("Flight2_InnerStringer", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f + 0.04f, midZ + 0.08f),
                new Vector3(0.14f, 0.36f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.WhiteConcrete);
            MeshHelper.CreateSlopedPanel("Flight2_OuterStringer", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f + 0.04f, maxZ - 0.08f),
                new Vector3(0.14f, 0.36f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sx = (minX + landingDepth) + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepReturn_{s}", group.transform,
                    new Vector3(sx, sy, lane2Z), new Vector3(stepRun + 0.04f, stepRise, laneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Sloped handrails with varnished wood caps & aluminum balusters along X flights
            BuildSlopedHandrailX(group.transform, "CenterRail_F1", runMidX, baseY + BuildingSpec.FloorHeight * 0.25f + 0.92f, midZ, flightHyp, -flightAngle);
            BuildSlopedHandrailX(group.transform, "CenterRail_F2", runMidX, midY + BuildingSpec.FloorHeight * 0.25f + 0.92f, midZ, flightHyp, flightAngle);
            BuildSlopedHandrailX(group.transform, "FrontRail_F1", runMidX, baseY + BuildingSpec.FloorHeight * 0.25f + 0.92f, minZ + 0.06f, flightHyp, -flightAngle);
            BuildSlopedHandrailX(group.transform, "RearRail_F2", runMidX, midY + BuildingSpec.FloorHeight * 0.25f + 0.92f, maxZ - 0.06f, flightHyp, flightAngle);

            for (int p = 0; p <= 3; p++)
            {
                float t = p / 3f;
                float px = Mathf.Lerp(maxX, minX + landingDepth, t);
                float py1 = Mathf.Lerp(baseY, midY, t) + 0.48f;
                float py2 = Mathf.Lerp(topY, midY, t) + 0.48f;
                MeshHelper.CreateBox($"PostC1_{p}", group.transform, new Vector3(px, py1, midZ), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"PostC2_{p}", group.transform, new Vector3(px, py2, midZ), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"PostF1_{p}", group.transform, new Vector3(px, py1, minZ + 0.06f), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"PostR2_{p}", group.transform, new Vector3(px, py2, maxZ - 0.06f), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
            }

            // Safety guardrail corner section along maxX on Floor 4, protecting the corner while leaving the passage into the roof stair clear
            if (isTopFlight)
            {
                MeshHelper.CreateBox("UpperFlight1GuardRail", group.transform,
                    new Vector3(maxX, topY + 0.52f, minZ + 0.35f),
                    new Vector3(0.08f, 1.05f, 0.70f), _mats.AluminumMetal, true);
                MeshHelper.CreateBox("UpperFlight1WoodCap", group.transform,
                    new Vector3(maxX, topY + 1.06f, minZ + 0.35f),
                    new Vector3(0.12f, 0.06f, 0.70f), _mats.WoodBrown, false);
            }
        }

        public void BuildRoofAccessStaircase(Transform parent)
        {
            GameObject roofStair = MeshHelper.CreateGroup("RoofAccessStaircase", parent);

            float f4Y = BuildingSpec.FloorY(4); // 15.20m
            float roofY = BuildingSpec.FloorY(5); // 19.00m
            float midY = f4Y + (roofY - f4Y) * 0.5f; // 17.10m
            float minX = BuildingSpec.MainStairMinX; // -7.45m
            float maxX = BuildingSpec.MainStairMaxX; // -2.65m
            float landingDepth = 1.40f;
            float landingX = minX + landingDepth; // -6.05m
            float runLength = Mathf.Abs(maxX - landingX); // 3.40m

            float stairLaneW = 1.10f; // Narrower service stair (user spec: "menos angosta que la usual")
            float lane1Z = 6.65f; // Center of Flight 1
            float lane2Z = 7.85f; // Center of Flight 2
            float landingMidZ = (lane1Z + lane2Z) * 0.5f; // 7.25f
            float landingLenZ = (lane2Z + stairLaneW * 0.5f) - (lane1Z - stairLaneW * 0.5f); // 2.30m

            int stepsPerFlight = 10;
            float stepRise = (roofY - f4Y) * 0.5f / stepsPerFlight; // 0.19m
            float stepRun = runLength / stepsPerFlight; // 0.34m
            float flightAngle = Mathf.Atan2((roofY - f4Y) * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow((roofY - f4Y) * 0.5f, 2) + runLength * runLength);
            float runMidX = (landingX + maxX) * 0.5f;

            // Intermediate resting landing with 180-degree turn ("da un giro") at Y = 17.10m
            MeshHelper.CreateBox("RoofStair_MidLanding", roofStair.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.10f, landingMidZ),
                new Vector3(landingDepth, 0.20f, landingLenZ + 0.20f), _mats.GraniteSpeckled);
            MeshHelper.CreateBox("RoofStair_MidLanding_Soffit", roofStair.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.22f, landingMidZ),
                new Vector3(landingDepth, 0.04f, landingLenZ + 0.20f), _mats.WhiteConcrete);

            // Concrete columns supporting intermediate landing
            float colH = midY - 0.24f - f4Y;
            MeshHelper.CreateBox("RoofStair_Col_Front", roofStair.transform,
                new Vector3(minX + 0.20f, f4Y + colH * 0.5f, lane1Z - stairLaneW * 0.5f + 0.20f),
                new Vector3(0.30f, colH, 0.30f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("RoofStair_Col_Rear", roofStair.transform,
                new Vector3(minX + 0.20f, f4Y + colH * 0.5f, lane2Z + stairLaneW * 0.5f - 0.20f),
                new Vector3(0.30f, colH, 0.30f), _mats.WhiteConcrete);

            // Flight 1: Upward from Floor 4 corridor (maxX = -2.65m) toward landing (minX + landingDepth)
            GameObject ramp1 = MeshHelper.CreateSlopedPanel("RoofStair_RampUp", roofStair.transform,
                new Vector3(runMidX, f4Y + (roofY - f4Y) * 0.25f, lane1Z),
                new Vector3(stairLaneW - 0.04f, 0.08f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var r1 = ramp1.GetComponent<MeshRenderer>();
            if (r1 != null) r1.enabled = false;

            MeshHelper.CreateSlopedPanel("RoofStair_Flight1_Soffit", roofStair.transform,
                new Vector3(runMidX, f4Y + (roofY - f4Y) * 0.25f - 0.12f, lane1Z),
                new Vector3(stairLaneW - 0.04f, 0.20f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = f4Y + (s + 0.5f) * stepRise;
                float sx = maxX - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"RoofStepUp_{s}", roofStair.transform,
                    new Vector3(sx, sy, lane1Z), new Vector3(stepRun + 0.03f, stepRise, stairLaneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Flight 2: Return flight from landing (minX + landingDepth) toward roof level (maxX)
            GameObject ramp2 = MeshHelper.CreateSlopedPanel("RoofStair_RampReturn", roofStair.transform,
                new Vector3(runMidX, midY + (roofY - f4Y) * 0.25f, lane2Z),
                new Vector3(stairLaneW - 0.04f, 0.08f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var r2 = ramp2.GetComponent<MeshRenderer>();
            if (r2 != null) r2.enabled = false;

            MeshHelper.CreateSlopedPanel("RoofStair_Flight2_Soffit", roofStair.transform,
                new Vector3(runMidX, midY + (roofY - f4Y) * 0.25f - 0.12f, lane2Z),
                new Vector3(stairLaneW - 0.04f, 0.20f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sx = landingX + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"RoofStepReturn_{s}", roofStair.transform,
                    new Vector3(sx, sy, lane2Z), new Vector3(stepRun + 0.03f, stepRise, stairLaneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Handrails for Flight 1 and Flight 2
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Flight1", runMidX, f4Y + (roofY - f4Y) * 0.25f + 0.90f, lane1Z - stairLaneW * 0.5f + 0.05f, flightHyp, -flightAngle);
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Flight2", runMidX, midY + (roofY - f4Y) * 0.25f + 0.90f, lane2Z + stairLaneW * 0.5f - 0.05f, flightHyp, flightAngle);
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Center1", runMidX, f4Y + (roofY - f4Y) * 0.25f + 0.90f, (lane1Z + lane2Z) * 0.5f, flightHyp, -flightAngle);
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Center2", runMidX, midY + (roofY - f4Y) * 0.25f + 0.90f, (lane1Z + lane2Z) * 0.5f, flightHyp, flightAngle);

            // Floor 4 approach walkway slab (connecting Floor 4 lobby to Flight 1)
            MeshHelper.CreateBox("RoofStair_F4_Walkway", roofStair.transform,
                new Vector3(maxX + 0.45f, f4Y - 0.08f, lane1Z),
                new Vector3(1.10f, 0.16f, stairLaneW + 0.20f), _mats.GraniteSpeckled);

            // Top arrival landing at roof level inside bulkhead (Y = 19.00m)
            float topLandingLenX = 1.80f;
            float topLandingCenterX = maxX + topLandingLenX * 0.5f; // -1.75f
            MeshHelper.CreateBox("RoofStair_TopLanding", roofStair.transform,
                new Vector3(topLandingCenterX, roofY - 0.10f, lane2Z),
                new Vector3(topLandingLenX, 0.20f, stairLaneW + 0.40f), _mats.GraniteSpeckled);

            // =========================================================================
            // ROOFTOP BULKHEAD CASETA WITH INTERACTIVE WOODEN DOOR (Tower_MainStairBulkhead)
            // =========================================================================
            GameObject bulkhead = MeshHelper.CreateGroup("Tower_MainStairBulkhead", roofStair.transform);
            float bhBaseY = roofY;
            float bhHeight = 2.80f;
            float bhMidY = bhBaseY + bhHeight * 0.5f;

            float bhMinX = minX - 0.15f; // -7.60m
            float bhMaxX = -0.75f;        // -0.75m
            float bhMinZ = BuildingSpec.MainStairMinZ - 0.15f; // 5.65m
            float bhMaxZ = BuildingSpec.MainStairMaxZ + 0.15f; // 11.45m
            float bhWidthX = bhMaxX - bhMinX;
            float bhLenZ = bhMaxZ - bhMinZ;
            float bhMidX = (bhMinX + bhMaxX) * 0.5f;
            float bhMidZ = (bhMinZ + bhMaxZ) * 0.5f;

            // Enclosure walls:
            MeshHelper.CreateBox("BH_Wall_West", bulkhead.transform,
                new Vector3(bhMinX, bhMidY, bhMidZ), new Vector3(0.25f, bhHeight, bhLenZ), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BH_Wall_South", bulkhead.transform,
                new Vector3(bhMidX, bhMidY, bhMinZ), new Vector3(bhWidthX, bhHeight, 0.25f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BH_Wall_North", bulkhead.transform,
                new Vector3(bhMidX, bhMidY, bhMaxZ), new Vector3(bhWidthX, bhHeight, 0.25f), _mats.WhiteConcrete);

            // East wall facing open roof deck - contains doorway at lane2Z
            float doorZ = lane2Z;
            float doorW = 1.05f;
            float doorH = 2.20f;
            float wallEastS_Len = (doorZ - doorW * 0.5f) - bhMinZ;
            float wallEastN_Len = bhMaxZ - (doorZ + doorW * 0.5f);

            MeshHelper.CreateBox("BH_Wall_East_S", bulkhead.transform,
                new Vector3(bhMaxX, bhMidY, bhMinZ + wallEastS_Len * 0.5f),
                new Vector3(0.25f, bhHeight, wallEastS_Len), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BH_Wall_East_N", bulkhead.transform,
                new Vector3(bhMaxX, bhMidY, bhMaxZ - wallEastN_Len * 0.5f),
                new Vector3(0.25f, bhHeight, wallEastN_Len), _mats.WhiteConcrete);

            float headH = bhHeight - doorH;
            MeshHelper.CreateBox("BH_Wall_East_Header", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH + headH * 0.5f, doorZ),
                new Vector3(0.25f, headH, doorW), _mats.WhiteConcrete);

            // Concrete roof cap slab with coping over caseta
            MeshHelper.CreateBox("BH_RoofCap", bulkhead.transform,
                new Vector3(bhMidX, bhBaseY + bhHeight + 0.10f, bhMidZ),
                new Vector3(bhWidthX + 0.35f, 0.20f, bhLenZ + 0.35f), _mats.PorticoGray);

            // Door frame reveals
            MeshHelper.CreateBox("RoofDoor_FrameL", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH * 0.5f, doorZ - doorW * 0.5f + 0.03f),
                new Vector3(0.28f, doorH, 0.08f), _mats.WoodBrown);
            MeshHelper.CreateBox("RoofDoor_FrameR", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH * 0.5f, doorZ + doorW * 0.5f - 0.03f),
                new Vector3(0.28f, doorH, 0.08f), _mats.WoodBrown);
            MeshHelper.CreateBox("RoofDoor_FrameTop", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH - 0.03f, doorZ),
                new Vector3(0.28f, 0.06f, doorW), _mats.WoodBrown);

            // Interactive wooden roof door (USER SPECIFICATION: puerta de madera que abriendola puede subir al techo)
            GameObject doorPivot = MeshHelper.CreateGroup("RoofDoorPivot", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY, doorZ - doorW * 0.5f + 0.06f));
            doorPivot.AddComponent<DoorHingeAnchor>().openAngle = -90f; // swings outward onto roof deck

            MeshHelper.CreateBox("DoorLeaf", doorPivot.transform,
                new Vector3(0f, doorH * 0.5f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.06f, doorH - 0.04f, doorW - 0.10f), _mats.DarkWoodDoor);

            // Wooden plank battens
            MeshHelper.CreateBox("DoorBatten_Top", doorPivot.transform,
                new Vector3(0.04f, doorH * 0.82f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.02f, 0.14f, doorW - 0.14f), _mats.WoodBrown, false);
            MeshHelper.CreateBox("DoorBatten_Mid", doorPivot.transform,
                new Vector3(0.04f, doorH * 0.50f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.02f, 0.14f, doorW - 0.14f), _mats.WoodBrown, false);
            MeshHelper.CreateBox("DoorBatten_Bot", doorPivot.transform,
                new Vector3(0.04f, doorH * 0.18f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.02f, 0.14f, doorW - 0.14f), _mats.WoodBrown, false);

            // Door handle with latch
            MeshHelper.CreateBox("DoorHandle", doorPivot.transform,
                new Vector3(0.05f, 1.05f, doorW - 0.22f),
                new Vector3(0.06f, 0.16f, 0.04f), _mats.AluminumMetal, false);

            // Interior light inside the stair caseta
            InteriorLightingHelper.AddCeilingLight(bulkhead.transform,
                new Vector3(bhMidX, bhBaseY + bhHeight - 0.15f, landingMidZ), _mats.FluorescentGlow, true, true);
        }

        private void BuildSlopedHandrailX(Transform parent, string name, float midX, float midY, float z, float length, float pitchDeg)
        {
            MeshHelper.CreateSlopedPanel($"{name}_Bar", parent,
                new Vector3(midX, midY - 0.10f, z),
                new Vector3(0.05f, 0.05f, length),
                new Vector3(pitchDeg, -90f, 0f), _mats.AluminumMetal);
            MeshHelper.CreateSlopedPanel($"{name}_Cap", parent,
                new Vector3(midX, midY + 0.02f, z),
                new Vector3(0.09f, 0.05f, length),
                new Vector3(pitchDeg, -90f, 0f), _mats.WoodBrown);
        }
    }
}
