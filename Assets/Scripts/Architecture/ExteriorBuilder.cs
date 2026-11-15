using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Constructs the exterior architecture of Módulo 236 (FICCT - UAGRM)
    /// faithfully matching the reference photographs: coral-red perimeter frame,
    /// double-height charcoal portico, 1st-floor front balcony, louvered central shaft,
    /// 13-bay brise-soleil side grids, ground colonnade, and hipped roof with 3 towers.
    /// </summary>
    public sealed class ExteriorBuilder
    {
        private readonly MaterialLibrary _mats;

        public ExteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public GameObject Build(Transform parent)
        {
            GameObject root = MeshHelper.CreateGroup("ExteriorShell", parent);

            BuildCoralRedFrame(root.transform);
            BuildFrontFacade(root.transform);
            BuildRearFacade(root.transform);
            BuildSideFacades(root.transform);
            BuildRoofAndTowers(root.transform);

            return root;
        }

        private void BuildCoralRedFrame(Transform parent)
        {
            GameObject frame = MeshHelper.CreateGroup("CoralRedFrame", parent);
            float fw = BuildingSpec.RedFrameWidth;
            float fd = BuildingSpec.RedFrameDepth;
            float topY = BuildingSpec.ParapetTopY;
            float hw = BuildingSpec.HalfWidth;
            float len = BuildingSpec.BuildingLength;

            // Front U-shaped coral-red frame (Z = 0 .. fd)
            MeshHelper.CreateBox("FrontFrame_Left", frame.transform,
                new Vector3(-hw + fw * 0.5f, topY * 0.5f, fd * 0.5f),
                new Vector3(fw, topY, fd), _mats.CoralRed);

            MeshHelper.CreateBox("FrontFrame_Right", frame.transform,
                new Vector3(hw - fw * 0.5f, topY * 0.5f, fd * 0.5f),
                new Vector3(fw, topY, fd), _mats.CoralRed);

            MeshHelper.CreateBox("FrontFrame_Top", frame.transform,
                new Vector3(0f, topY - fw * 0.5f, fd * 0.5f),
                new Vector3(BuildingSpec.BuildingWidth, fw, fd), _mats.CoralRed);

            // Long side top coral-red cornice beams
            float sideBeamH = 0.78f;
            float sideBeamW = 0.55f;
            for (int side = -1; side <= 1; side += 2)
            {
                MeshHelper.CreateBox($"SideCornice_{(side < 0 ? "L" : "R")}", frame.transform,
                    new Vector3(side * (hw - sideBeamW * 0.5f), topY - sideBeamH * 0.5f, len * 0.5f),
                    new Vector3(sideBeamW, sideBeamH, len), _mats.CoralRed);

                // Rear vertical red corners
                MeshHelper.CreateBox($"RearCorner_{(side < 0 ? "L" : "R")}", frame.transform,
                    new Vector3(side * (hw - fw * 0.5f), topY * 0.5f, len - fd * 0.5f),
                    new Vector3(fw, topY, fd), _mats.CoralRed);
            }

            MeshHelper.CreateBox("RearFrame_Top", frame.transform,
                new Vector3(0f, topY - fw * 0.5f, len - fd * 0.5f),
                new Vector3(BuildingSpec.BuildingWidth, fw, fd), _mats.CoralRed);

            // Iconic white "236" module number on both front red corner faces
            MeshHelper.CreateTextSign("Sign236_Right", frame.transform,
                new Vector3(hw + 0.03f, 4.35f, fd * 0.5f),
                new Vector3(0f, -90f, 0f),
                "236", Color.white, 0.09f, 52);

            MeshHelper.CreateTextSign("Sign236_Left", frame.transform,
                new Vector3(-hw - 0.03f, 4.35f, fd * 0.5f),
                new Vector3(0f, 90f, 0f),
                "236", Color.white, 0.09f, 52);
        }

        private void BuildFrontFacade(Transform parent)
        {
            GameObject front = MeshHelper.CreateGroup("FrontFacade", parent);

            // 1. Double-height central charcoal-gray portico (Planta Baja + Piso 1)
            float porticoH = BuildingSpec.FloorHeight * 2f + 0.15f;
            float colW = 0.68f;
            float colD = 0.72f;
            float porticoZ = 0.55f;

            MeshHelper.CreateBox("Portico_ColLeft", front.transform,
                new Vector3(-BuildingSpec.PorticoColumnX, porticoH * 0.5f, porticoZ),
                new Vector3(colW, porticoH, colD), _mats.PorticoGray);

            MeshHelper.CreateBox("Portico_ColRight", front.transform,
                new Vector3(BuildingSpec.PorticoColumnX, porticoH * 0.5f, porticoZ),
                new Vector3(colW, porticoH, colD), _mats.PorticoGray);

            MeshHelper.CreateBox("Portico_HeaderBeam", front.transform,
                new Vector3(0f, porticoH - 0.35f, porticoZ),
                new Vector3(BuildingSpec.PorticoColumnX * 2f + colW, 0.70f, colD), _mats.PorticoGray);

            // Bolivian flag on right portico column
            BuildFlag(front.transform, new Vector3(BuildingSpec.PorticoColumnX + 0.36f, 2.4f, porticoZ - 0.18f));

            // 2. Front ground entrance steps, wheelchair ramp, handrails, and hedges
            BuildFrontEntranceApproach(front.transform);

            // 3. Left outer ground-floor pier with blue/gold campus mural (visible in photos 0, 7, 10)
            MeshHelper.CreateBox("MuralPier_Back", front.transform,
                new Vector3(-8.40f, 1.85f, 0.65f),
                new Vector3(1.85f, 3.70f, 0.60f), _mats.MuralBlue);
            MeshHelper.CreateBox("MuralPier_GoldDetail", front.transform,
                new Vector3(-8.40f, 1.45f, 0.33f),
                new Vector3(0.95f, 1.65f, 0.04f), _mats.MuralGold, false);

            // 4. Floor 1 open balcony railing spanning across all 3 front bays
            float balcY = BuildingSpec.FloorY(1);
            BuildBalconyRailing(front.transform, new Vector3(-9.35f, balcY, 0.42f), new Vector3(9.35f, balcY, 0.42f), 1.05f);
            // Side balcony railings in bay 0
            BuildBalconyRailing(front.transform, new Vector3(-9.85f, balcY, 0.45f), new Vector3(-9.85f, balcY, 3.75f), 1.05f);
            BuildBalconyRailing(front.transform, new Vector3(9.85f, balcY, 0.45f), new Vector3(9.85f, balcY, 3.75f), 1.05f);

            // Under-balcony AC condenser units on left ground wall
            BuildAcUnit(front.transform, new Vector3(-6.2f, 2.55f, 3.65f), 0f);
            BuildAcUnit(front.transform, new Vector3(-4.4f, 2.55f, 3.65f), 0f);

            // 5. Floors 2, 3, 4 front facade bays
            float frontWallZ = 0.65f;
            float outerBayStart = 2.55f;
            float outerBayEnd = 9.35f;
            float outerBayWidth = outerBayEnd - outerBayStart;
            float outerBayCenter = (outerBayStart + outerBayEnd) * 0.5f;

            // Floor slabs visible along front facade (Floors 2..4 + roof header)
            for (int f = 2; f <= 4; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"FrontSpandrel_F{f}", front.transform,
                    new Vector3(0f, fy + 0.16f, frontWallZ),
                    new Vector3(BuildingSpec.BuildingWidth - 1.6f, 0.48f, 0.45f), _mats.WhiteConcrete);
            }

            // Vertical mullions separating central shaft from outer bays (Floors 2..4)
            float shaftH = BuildingSpec.FloorHeight * 3f;
            float shaftBaseY = BuildingSpec.FloorY(2);
            MeshHelper.CreateBox("FrontShaftCol_L", front.transform,
                new Vector3(-2.35f, shaftBaseY + shaftH * 0.5f, frontWallZ),
                new Vector3(0.45f, shaftH, 0.50f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("FrontShaftCol_R", front.transform,
                new Vector3(2.35f, shaftBaseY + shaftH * 0.5f, frontWallZ),
                new Vector3(0.45f, shaftH, 0.50f), _mats.WhiteConcrete);

            // Central louvered shaft on Floors 2, 3, 4
            for (int f = 2; f <= 4; f++)
            {
                BuildFrontLouverPanel(front.transform, BuildingSpec.FloorY(f), frontWallZ, 4.25f, BuildingSpec.FloorHeight - 0.42f);
            }

            // Floor 2: solid smooth white panels on left and right outer bays
            float f2Y = BuildingSpec.FloorY(2);
            MeshHelper.CreateBox("FrontF2_LeftSolid", front.transform,
                new Vector3(-outerBayCenter, f2Y + BuildingSpec.FloorHeight * 0.5f, frontWallZ + 0.12f),
                new Vector3(outerBayWidth, BuildingSpec.FloorHeight - 0.35f, 0.24f), _mats.WarmWall);
            MeshHelper.CreateBox("FrontF2_RightSolid", front.transform,
                new Vector3(outerBayCenter, f2Y + BuildingSpec.FloorHeight * 0.5f, frontWallZ + 0.12f),
                new Vector3(outerBayWidth, BuildingSpec.FloorHeight - 0.35f, 0.24f), _mats.WarmWall);

            // Floors 3 & 4: 4-pane wide glass windows on left and right outer bays
            for (int f = 3; f <= 4; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                BuildMultiPaneWindow(front.transform,
                    new Vector3(-outerBayCenter, fy + BuildingSpec.FloorHeight * 0.54f, frontWallZ + 0.12f),
                    outerBayWidth, 2.55f, 4, true);
                BuildMultiPaneWindow(front.transform,
                    new Vector3(outerBayCenter, fy + BuildingSpec.FloorHeight * 0.54f, frontWallZ + 0.12f),
                    outerBayWidth, 2.55f, 4, true);

                // Parapet wall below windows
                MeshHelper.CreateBox($"FrontSill_F{f}_L", front.transform,
                    new Vector3(-outerBayCenter, fy + 0.45f, frontWallZ + 0.12f),
                    new Vector3(outerBayWidth, 0.65f, 0.22f), _mats.WhiteConcrete);
                MeshHelper.CreateBox($"FrontSill_F{f}_R", front.transform,
                    new Vector3(outerBayCenter, fy + 0.45f, frontWallZ + 0.12f),
                    new Vector3(outerBayWidth, 0.65f, 0.22f), _mats.WhiteConcrete);
            }
        }

        private void BuildFrontEntranceApproach(Transform parent)
        {
            GameObject approach = MeshHelper.CreateGroup("FrontEntranceApproach", parent);

            // Raised entry walkway slab (Z = -4.2 to Z = 3.8, slight plinth Y = 0.32)
            MeshHelper.CreateBox("Walkway_Top", approach.transform,
                new Vector3(0f, -0.05f, -2.0f), new Vector3(4.6f, 0.12f, 8.0f), _mats.TileFloor);

            // Right half: 3 concrete steps leading from courtyard (-0.36) up to ground floor (0.0)
            for (int s = 0; s < 3; s++)
            {
                float stepY = -0.24f + s * 0.08f;
                float stepZ = -1.2f + s * 0.42f;
                MeshHelper.CreateBox($"EntryStep_{s}", approach.transform,
                    new Vector3(1.1f, stepY, stepZ), new Vector3(2.2f, 0.16f, 0.45f), _mats.TileFloor);
            }

            // Left half: wheelchair ramp
            MeshHelper.CreateSlopedPanel("EntryRamp", approach.transform,
                new Vector3(-1.1f, -0.10f, -0.7f), new Vector3(1.8f, 0.10f, 2.2f),
                new Vector3(-7.5f, 0f, 0f), _mats.TileFloor);

            // Metal handrails along approach
            BuildBalconyRailing(approach.transform, new Vector3(-2.35f, 0f, -5.5f), new Vector3(-2.35f, 0f, 0.2f), 0.90f);
            BuildBalconyRailing(approach.transform, new Vector3(2.35f, 0f, -5.5f), new Vector3(2.35f, 0f, 0.2f), 0.90f);

            // Trimmed green hedges flanking the entrance walkway
            MeshHelper.CreateBox("Hedge_Left", approach.transform,
                new Vector3(-3.3f, 0.52f, -2.1f), new Vector3(1.25f, 1.05f, 4.6f), _mats.FoliageGreen);
            MeshHelper.CreateBox("Hedge_Right", approach.transform,
                new Vector3(3.3f, 0.52f, -2.1f), new Vector3(1.25f, 1.05f, 4.6f), _mats.FoliageGreen);
        }

        private void BuildFrontLouverPanel(Transform parent, float floorY, float z, float width, float height)
        {
            GameObject group = MeshHelper.CreateGroup($"Louvers_{floorY:0}", parent);
            // Recessed dark backing window behind louvers
            MeshHelper.CreateBox("LouverWindowBack", group.transform,
                new Vector3(0f, floorY + height * 0.5f + 0.15f, z + 0.28f),
                new Vector3(1.45f, 1.35f, 0.10f), _mats.ClearGlass, false);

            int slatCount = 16;
            float spacing = height / slatCount;
            for (int i = 0; i < slatCount; i++)
            {
                float y = floorY + 0.28f + i * spacing;
                MeshHelper.CreateBox($"Slat_{i}", group.transform,
                    new Vector3(0f, y, z + 0.04f),
                    new Vector3(width, 0.06f, 0.18f), _mats.AluminumMetal, false);
            }
        }

        private void BuildRearFacade(Transform parent)
        {
            GameObject rear = MeshHelper.CreateGroup("RearFacade", parent);
            float rearZ = BuildingSpec.BuildingLength - 0.35f;

            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                // Side rear walls enclosing bathrooms & rear rooms
                MeshHelper.CreateBox($"RearWall_L_F{f}", rear.transform,
                    new Vector3(-5.65f, fy + BuildingSpec.FloorHeight * 0.5f, rearZ),
                    new Vector3(7.6f, BuildingSpec.FloorHeight, 0.24f), _mats.WarmWall);
                MeshHelper.CreateBox($"RearWall_R_F{f}", rear.transform,
                    new Vector3(5.65f, fy + BuildingSpec.FloorHeight * 0.5f, rearZ),
                    new Vector3(7.6f, BuildingSpec.FloorHeight, 0.24f), _mats.WarmWall);

                // Rear stairwell window / wall
                if (f == 0)
                {
                    // Rear emergency door opening on ground floor
                    MeshHelper.CreateBox("RearDoor_Frame", rear.transform,
                        new Vector3(0f, 1.15f, rearZ),
                        new Vector3(1.5f, 2.3f, 0.14f), _mats.AluminumMetal);
                }
                else
                {
                    BuildMultiPaneWindow(rear.transform,
                        new Vector3(0f, fy + BuildingSpec.FloorHeight * 0.54f, rearZ),
                        3.2f, 2.1f, 3, true);
                    MeshHelper.CreateBox($"RearSill_F{f}", rear.transform,
                        new Vector3(0f, fy + 0.45f, rearZ),
                        new Vector3(3.4f, 0.90f, 0.22f), _mats.WhiteConcrete);
                }
            }
        }

        private void BuildSideFacades(Transform parent)
        {
            GameObject sides = MeshHelper.CreateGroup("SideFacades_BriseSoleil", parent);
            float hw = BuildingSpec.HalfWidth;
            float finCenterX = (BuildingSpec.OuterWindowPlaneX + hw) * 0.5f;
            float finW = hw - BuildingSpec.OuterWindowPlaneX;

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "Left" : "Right";
                GameObject sideGroup = MeshHelper.CreateGroup($"Side_{tag}", sides.transform);

                // 14 vertical pillars / concrete fins forming 13 bays
                for (int b = 0; b <= BuildingSpec.BayCount; b++)
                {
                    float z = b * BuildingSpec.BayLength;
                    // Ground floor open colonnade square columns
                    MeshHelper.CreateBox($"GroundCol_{b}", sideGroup.transform,
                        new Vector3(side * (hw - 0.30f), BuildingSpec.FloorHeight * 0.5f, z + (b == 0 ? 0.35f : b == BuildingSpec.BayCount ? -0.35f : 0f)),
                        new Vector3(0.55f, BuildingSpec.FloorHeight, 0.55f), _mats.WhiteConcrete);

                    // Upper floor vertical brise-soleil fins (Floors 1..4)
                    float upperH = BuildingSpec.FloorHeight * 4f;
                    float upperMidY = BuildingSpec.FloorY(1) + upperH * 0.5f;
                    MeshHelper.CreateBox($"UpperFin_{b}", sideGroup.transform,
                        new Vector3(side * finCenterX, upperMidY, z),
                        new Vector3(finW, upperH, 0.24f), _mats.WhiteConcrete);
                }

                // Horizontal slab overhangs on Floors 1..4 along the entire length
                for (int f = 1; f <= 4; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    MeshHelper.CreateBox($"SideSlabEdge_F{f}", sideGroup.transform,
                        new Vector3(side * finCenterX, fy, BuildingSpec.BuildingLength * 0.5f),
                        new Vector3(finW + 0.1f, 0.26f, BuildingSpec.BuildingLength), _mats.WhiteConcrete);
                }

                // Windows & recessed wall infill per bay (Floors 1..4)
                for (int f = 1; f <= 4; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    for (int b = 0; b < BuildingSpec.BayCount; b++)
                    {
                        float bayCenterZ = (b + 0.5f) * BuildingSpec.BayLength;

                        // Bay 0 on Floor 1 is part of the open front balcony wrap
                        if (f == 1 && b == 0) continue;

                        // Bay 0 on Floor 4 has solid upper wall panel (observed in photo 0 & 8)
                        if (f == 4 && b == 0)
                        {
                            MeshHelper.CreateBox($"Bay0_Solid_F4", sideGroup.transform,
                                new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + BuildingSpec.FloorHeight * 0.5f, bayCenterZ),
                                new Vector3(0.20f, BuildingSpec.FloorHeight - 0.26f, BuildingSpec.BayLength - 0.24f),
                                _mats.WarmWall);
                            continue;
                        }

                        // Lower spandrel wall + 2-pane sliding window
                        MeshHelper.CreateBox($"Spandrel_F{f}_B{b}", sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + 0.52f, bayCenterZ),
                            new Vector3(0.20f, 0.85f, BuildingSpec.BayLength - 0.22f), _mats.WarmWall);

                        BuildMultiPaneWindow(sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + 2.28f, bayCenterZ),
                            BuildingSpec.BayLength - 0.24f, 2.55f, 2, false);

                        // Subtle AC condenser units on selected bays (matching photos 8 & 9)
                        if ((f == 1 || f == 2 || f == 3) && (b == 3 || b == 6 || b == 9))
                        {
                            BuildAcUnit(sideGroup.transform,
                                new Vector3(side * (BuildingSpec.OuterWindowPlaneX + 0.28f), fy + 0.55f, bayCenterZ - 0.6f),
                                side > 0 ? 90f : -90f);
                        }
                    }
                }
            }
        }

        private void BuildRoofAndTowers(Transform parent)
        {
            GameObject roof = MeshHelper.CreateGroup("RoofAndTowers", parent);
            float baseRoofY = BuildingSpec.RoofEaveY;
            float halfW = BuildingSpec.HalfWidth - 0.75f;
            float len = BuildingSpec.BuildingLength - 1.5f;
            float centerZ = BuildingSpec.BuildingLength * 0.5f;

            // Low-pitched corrugated gable roof recessed behind the coral-red parapet
            float slopeAngle = 11.5f;
            float slopeWidth = halfW / Mathf.Cos(slopeAngle * Mathf.Deg2Rad) + 0.2f;
            float panelCenterY = baseRoofY + 0.90f;

            MeshHelper.CreateSlopedPanel("Roof_LeftSlope", roof.transform,
                new Vector3(-halfW * 0.5f, panelCenterY, centerZ),
                new Vector3(slopeWidth, 0.14f, len),
                new Vector3(0f, 0f, slopeAngle), _mats.CorrugatedRoof);

            MeshHelper.CreateSlopedPanel("Roof_RightSlope", roof.transform,
                new Vector3(halfW * 0.5f, panelCenterY, centerZ),
                new Vector3(slopeWidth, 0.14f, len),
                new Vector3(0f, 0f, -slopeAngle), _mats.CorrugatedRoof);

            // 3 concrete rooftop elevator/stair towers seen in aerial photo 7
            MeshHelper.CreateBox("Tower_ElevatorMachineRoom", roof.transform,
                new Vector3(-3.8f, baseRoofY + 1.85f, 6.8f),
                new Vector3(3.4f, 3.7f, 4.8f), _mats.WhiteConcrete);

            MeshHelper.CreateBox("Tower_MainStairBulkhead", roof.transform,
                new Vector3(4.5f, baseRoofY + 1.45f, 7.4f),
                new Vector3(4.4f, 2.9f, 5.2f), _mats.WhiteConcrete);

            MeshHelper.CreateBox("Tower_RearBulkhead", roof.transform,
                new Vector3(0f, baseRoofY + 1.35f, 45.8f),
                new Vector3(3.4f, 2.7f, 5.0f), _mats.WhiteConcrete);
        }

        private void BuildMultiPaneWindow(Transform parent, Vector3 center, float width, float height, int panes, bool alignAlongX)
        {
            GameObject win = MeshHelper.CreateGroup("Window", parent, center);
            Vector3 glassSize = alignAlongX ? new Vector3(width, height, 0.05f) : new Vector3(0.05f, height, width);
            MeshHelper.CreateBox("Glass", win.transform, Vector3.zero, glassSize, _mats.ClearGlass, false);

            // Aluminum outer + mullion frames
            for (int i = 0; i <= panes; i++)
            {
                float offset = -width * 0.5f + i * (width / panes);
                Vector3 pos = alignAlongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset);
                Vector3 size = alignAlongX ? new Vector3(0.06f, height, 0.08f) : new Vector3(0.08f, height, 0.06f);
                MeshHelper.CreateBox($"Mullion_{i}", win.transform, pos, size, _mats.AluminumMetal, false);
            }

            // Horizontal transom bar
            Vector3 hSize = alignAlongX ? new Vector3(width, 0.06f, 0.08f) : new Vector3(0.08f, 0.06f, width);
            MeshHelper.CreateBox("Transom_Top", win.transform, new Vector3(0f, height * 0.5f, 0f), hSize, _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Transom_Mid", win.transform, new Vector3(0f, height * 0.16f, 0f), hSize, _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Transom_Bot", win.transform, new Vector3(0f, -height * 0.5f, 0f), hSize, _mats.AluminumMetal, false);
        }

        private void BuildBalconyRailing(Transform parent, Vector3 start, Vector3 end, float height)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.1f) return;

            Vector3 mid = (start + end) * 0.5f;
            float angleY = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;

            GameObject rail = MeshHelper.CreateGroup("BalconyRailing", parent, mid);
            rail.transform.localEulerAngles = new Vector3(0f, angleY, 0f);

            // Top wooden handrail
            MeshHelper.CreateBox("WoodTopRail", rail.transform,
                new Vector3(0f, height, 0f), new Vector3(0.09f, 0.08f, length), _mats.WoodBrown);

            // 3 horizontal metal bars
            for (int r = 1; r <= 3; r++)
            {
                MeshHelper.CreateBox($"MetalBar_{r}", rail.transform,
                    new Vector3(0f, height * (r * 0.24f), 0f), new Vector3(0.03f, 0.03f, length), _mats.AluminumMetal, false);
            }

            // Vertical posts every ~1.4m
            int posts = Mathf.Max(2, Mathf.CeilToInt(length / 1.4f) + 1);
            for (int p = 0; p < posts; p++)
            {
                float z = -length * 0.5f + p * (length / (posts - 1));
                MeshHelper.CreateBox($"Post_{p}", rail.transform,
                    new Vector3(0f, height * 0.5f, z), new Vector3(0.05f, height, 0.05f), _mats.AluminumMetal, false);
            }
        }

        private void BuildAcUnit(Transform parent, Vector3 pos, float rotY)
        {
            GameObject ac = MeshHelper.CreateGroup("AC_OutdoorUnit", parent, pos);
            ac.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            MeshHelper.CreateBox("Body", ac.transform, Vector3.zero, new Vector3(0.82f, 0.55f, 0.30f), _mats.WarmWall, false);
            MeshHelper.CreateCylinder("FanGrille", ac.transform, new Vector3(-0.14f, 0f, -0.15f),
                new Vector3(0.38f, 0.02f, 0.38f), _mats.CharcoalGray, false).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        }

        private void BuildFlag(Transform parent, Vector3 basePos)
        {
            GameObject flag = MeshHelper.CreateGroup("BolivianFlag", parent, basePos);
            MeshHelper.CreateCylinder("Pole", flag.transform, new Vector3(0f, 0.85f, -0.25f),
                new Vector3(0.04f, 1.0f, 0.04f), _mats.AluminumMetal, false).transform.localEulerAngles = new Vector3(-28f, 0f, 0f);

            MeshHelper.CreateBox("Red", flag.transform, new Vector3(0f, 1.55f, -0.58f), new Vector3(0.02f, 0.16f, 0.65f), _mats.BolivianRed, false);
            MeshHelper.CreateBox("Yellow", flag.transform, new Vector3(0f, 1.39f, -0.58f), new Vector3(0.02f, 0.16f, 0.65f), _mats.BolivianYellow, false);
            MeshHelper.CreateBox("Green", flag.transform, new Vector3(0f, 1.23f, -0.58f), new Vector3(0.02f, 0.16f, 0.65f), _mats.BolivianGreen, false);
        }
    }
}
