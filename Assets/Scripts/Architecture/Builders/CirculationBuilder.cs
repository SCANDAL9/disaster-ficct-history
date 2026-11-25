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
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.10f, midZ),
                new Vector3(landingDepth, 0.20f, lengthZ), _mats.GraniteSpeckled);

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

            MeshHelper.CreateSlopedPanel("Flight1Soffit", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f - 0.14f, lane1Z),
                new Vector3(laneW - 0.06f, 0.22f, flightHyp),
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

            MeshHelper.CreateSlopedPanel("Flight2Soffit", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f - 0.14f, lane2Z),
                new Vector3(laneW - 0.06f, 0.22f, flightHyp),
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

            // Safety guardrail at topY along maxX ONLY on the topmost flight (Floor 4),
            // because on Floors 1..3 this exact edge is the open entrance to the next floor's Flight 1!
            if (isTopFlight)
            {
                MeshHelper.CreateBox("UpperFlight1GuardRail", group.transform,
                    new Vector3(maxX, topY + 0.52f, (minZ + midZ) * 0.5f),
                    new Vector3(0.08f, 1.05f, laneW), _mats.AluminumMetal, true);
                MeshHelper.CreateBox("UpperFlight1WoodCap", group.transform,
                    new Vector3(maxX, topY + 1.06f, (minZ + midZ) * 0.5f),
                    new Vector3(0.12f, 0.06f, laneW), _mats.WoodBrown, false);
            }

            // Planta Baja enclosed office under Flight 2:
            // Wooden front facade along Z on X = maxX facing +X (same side as stair entrance, photo 41),
            // reaching full clearHeight so there are zero gaps below the stair soffit, plus full side/rear enclosure.
            if (Mathf.Approximately(baseY, 0f))
            {
                float z0 = midZ + 0.04f;
                float z1 = maxZ;
                float officeLenZ = z1 - z0;
                float officeMidZ = (z0 + z1) * 0.5f;
                float officeW = maxX - minX;
                float officeMidX = (minX + maxX) * 0.5f;
                float officeH = _clearHeight; // 3.88m flush to Floor 1 soffit/slab

                // Wooden front wall at X = maxX with 2 framed openings + hinged doors
                float doorW = 0.85f;
                float doorH = 2.15f;
                float d1Z = z0 + 0.62f;
                float d2Z = z1 - 0.62f;

                // Top wooden header spanning full length above both doors
                MeshHelper.CreateBox("SideStairWoodHeader", group.transform,
                    new Vector3(maxX, doorH + (officeH - doorH) * 0.5f, officeMidZ),
                    new Vector3(0.10f, officeH - doorH, officeLenZ), _mats.DarkWoodDoor);
                // Vertical wooden piers: front, middle, rear
                float p1Len = (d1Z - doorW * 0.5f) - z0;
                if (p1Len > 0.02f)
                    MeshHelper.CreateBox("SideStairWoodWall_A", group.transform,
                        new Vector3(maxX, doorH * 0.5f, z0 + p1Len * 0.5f),
                        new Vector3(0.10f, doorH, p1Len), _mats.DarkWoodDoor);
                float midPierStart = d1Z + doorW * 0.5f;
                float midPierEnd = d2Z - doorW * 0.5f;
                MeshHelper.CreateBox("SideStairWoodWall_Mid", group.transform,
                    new Vector3(maxX, doorH * 0.5f, (midPierStart + midPierEnd) * 0.5f),
                    new Vector3(0.10f, doorH, midPierEnd - midPierStart), _mats.DarkWoodDoor);
                float p3Len = z1 - (d2Z + doorW * 0.5f);
                if (p3Len > 0.02f)
                    MeshHelper.CreateBox("SideStairWoodWall_B", group.transform,
                        new Vector3(maxX, doorH * 0.5f, z1 - p3Len * 0.5f),
                        new Vector3(0.10f, doorH, p3Len), _mats.DarkWoodDoor);

                // Two interactive wooden doors
                GameObject d1Pivot = MeshHelper.CreateGroup("SideStairDoorPivot_1", group.transform, new Vector3(maxX, 0f, d1Z - doorW * 0.5f));
                d1Pivot.AddComponent<DoorHingeAnchor>().openAngle = 85f;
                MeshHelper.CreateBox("SideStairDoor_1", d1Pivot.transform,
                    new Vector3(0f, doorH * 0.5f, doorW * 0.5f), new Vector3(0.05f, doorH, doorW), _mats.WoodBrown);

                GameObject d2Pivot = MeshHelper.CreateGroup("SideStairDoorPivot_2", group.transform, new Vector3(maxX, 0f, d2Z - doorW * 0.5f));
                d2Pivot.AddComponent<DoorHingeAnchor>().openAngle = 85f;
                MeshHelper.CreateBox("SideStairDoor_2", d2Pivot.transform,
                    new Vector3(0f, doorH * 0.5f, doorW * 0.5f), new Vector3(0.05f, doorH, doorW), _mats.WoodBrown);

                // Enclosure walls sealing the office under MidLanding & Flight 2 without poking above the stairs
                float landingClearH = midY - 0.14f; // 1.86m, flush under MidLanding
                MeshHelper.CreateBox("UnderStairOffice_LeftWall", group.transform,
                    new Vector3(minX, landingClearH * 0.5f, officeMidZ),
                    new Vector3(0.14f, landingClearH, officeLenZ), _mats.WarmWall);
                MeshHelper.CreateBox("UnderStairOffice_MidLandWall", group.transform,
                    new Vector3(minX + landingDepth * 0.5f, landingClearH * 0.5f, midZ),
                    new Vector3(landingDepth, landingClearH, 0.12f), _mats.WarmWall);
                MeshHelper.CreateBox("UnderStairOffice_RearLandWall", group.transform,
                    new Vector3(minX + landingDepth * 0.5f, landingClearH * 0.5f, maxZ),
                    new Vector3(landingDepth, landingClearH, 0.14f), _mats.WarmWall);

                const int slopeSlices = 6;
                float sliceW = runLength / slopeSlices;
                for (int s = 0; s < slopeSlices; s++)
                {
                    float t0 = (float)s / slopeSlices;
                    float sx = (minX + landingDepth) + (s + 0.5f) * sliceW;
                    float sh = Mathf.Lerp(landingClearH, officeH - 0.06f, t0);
                    MeshHelper.CreateBox($"UnderStairOffice_MidSlope_{s}", group.transform,
                        new Vector3(sx, sh * 0.5f, midZ),
                        new Vector3(sliceW + 0.02f, sh, 0.12f), _mats.WarmWall);
                    MeshHelper.CreateBox($"UnderStairOffice_RearSlope_{s}", group.transform,
                        new Vector3(sx, sh * 0.5f, maxZ),
                        new Vector3(sliceW + 0.02f, sh, 0.14f), _mats.WarmWall);
                }

                // Interior desk & light inside the under-stair office
                MeshHelper.CreateBox("UnderStairOffice_Desk", group.transform,
                    new Vector3(maxX - 1.35f, 0.74f, officeMidZ),
                    new Vector3(0.75f, 0.05f, 1.50f), _mats.DeskWhite);
                InteriorLightingHelper.AddCeilingLight(group.transform,
                    new Vector3(maxX - 1.15f, 2.35f, officeMidZ), _mats.FluorescentGlow, false);
            }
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
