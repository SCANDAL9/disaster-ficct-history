import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class CampusPbrAssetsTests(unittest.TestCase):
    def test_campus_pbr_replacements_have_verified_sources_and_mappings(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        replacements = {
            "CampusRoadSurface": ("Clean_Asphalt", "clean_asphalt", "new Vector2(1.90f, 1.90f)"),
            "CampusPavement": ("Concrete_Pavement_02", "concrete_pavement_02", "new Vector2(1.67f, 1.67f)"),
        }
        for material, (folder_name, asset_id, tiling) in replacements.items():
            mapping = f'{{ "{material}", new PbrDefinition {{ ResourcePath = "PBR/{folder_name}", Tiling = {tiling}'
            self.assertIn(mapping, switcher)
            asset = ROOT / "Assets/Resources/PBR" / folder_name
            for filename in ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"):
                self.assertTrue((asset / filename).is_file(), f"{folder_name}/{filename}")
            source = (asset / "SOURCE.md").read_text(encoding="utf-8")
            self.assertIn(f"https://polyhaven.com/a/{asset_id}", source)
            self.assertIn("CC0", source)

        self.assertIn('{ "AsphaltRoad", new PbrDefinition { ResourcePath = "PBR/Asphalt_Road"', switcher)
        self.assertIn('{ "WhiteConcrete", new PbrDefinition { ResourcePath = "PBR/Concrete_White"', switcher)
        self.assertTrue((ROOT / "Assets/Resources/PBR/Asphalt_Road").is_dir())
        self.assertTrue((ROOT / "Assets/Resources/PBR/Concrete_White").is_dir())

    def test_legacy_landscape_mappings_use_verified_sources(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        replacements = {
            "GrassGreen": ("Grass001_AmbientCG", "new Vector2(24f, 24f)", False),
            "FoliageGreen": ("LeafSet018_AmbientCG", "new Vector2(4f, 4f)", True),
            "FoliageDark": ("LeafSet018_AmbientCG", "new Vector2(4f, 4f)", True),
            "FoliageSunlit": ("LeafSet018_AmbientCG", "new Vector2(4f, 4f)", True),
            "PalmTrunk": ("Palm_Bark_PolyHaven", "new Vector2(1f, 8f)", False),
            "TreeTrunk": ("Bark_Brown_02_PolyHaven", "new Vector2(1f, 4f)", False),
            "DirtParking": ("Dirt_PolyHaven", "new Vector2(10f, 24f)", False),
            "PalmCrownshaft": ("LeafSet018_AmbientCG", "new Vector2(1f, 2f)", False),
            "PalmFrond": ("LeafSet018_AmbientCG", "new Vector2(2f, 8f)", True),
            "SoilBed": ("Dirt_PolyHaven", "new Vector2(4f, 4f)", False),
            "GardenBushVariegated": ("LeafSet018_AmbientCG", "new Vector2(3f, 3f)", True),
            "GardenBushFlowering": ("LeafSet018_AmbientCG", "new Vector2(3f, 3f)", True),
        }
        for material, (folder_name, tiling, alpha_clip) in replacements.items():
            mapping_start = f'{{ "{material}", new PbrDefinition {{ ResourcePath = "PBR/{folder_name}", Tiling = {tiling}'
            mapping_end = "AlphaClip = true" if alpha_clip else "}"
            mapping = next((line for line in switcher.splitlines() if mapping_start in line), "")
            self.assertTrue(mapping, f"Missing verified mapping for {material}")
            if alpha_clip:
                self.assertIn(mapping_end, mapping, f"Missing alpha clipping for {material}")
            else:
                self.assertNotIn("AlphaClip = true", mapping, f"Unexpected alpha clipping for {material}")

        self.assertNotIn('ResourcePath = "PBR/Foliage_Leaves"', switcher)
        self.assertNotIn('ResourcePath = "PBR/Grass_Lawn"', switcher)
        self.assertNotIn('ResourcePath = "PBR/Palm_Bark"', switcher)
        self.assertNotIn('ResourcePath = "PBR/Soil_Ground"', switcher)

        assets = {
            "Grass001_AmbientCG": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
            "LeafSet018_AmbientCG": ("albedo.png", "normal.jpg", "mask.png", "SOURCE.md"),
            "Palm_Bark_PolyHaven": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
            "Bark_Brown_02_PolyHaven": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
            "Dirt_PolyHaven": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
        }
        for folder_name, filenames in assets.items():
            asset = ROOT / "Assets/Resources/PBR" / folder_name
            for filename in filenames:
                self.assertTrue((asset / filename).is_file(), f"{folder_name}/{filename}")
            source = (asset / "SOURCE.md").read_text(encoding="utf-8")
            self.assertIn("CC0", source)

        leaf_source = (ROOT / "Assets/Resources/PBR/LeafSet018_AmbientCG/SOURCE.md").read_text(encoding="utf-8")
        leaf_import = (ROOT / "Assets/Resources/PBR/LeafSet018_AmbientCG/albedo.png.meta").read_text(encoding="utf-8")
        self.assertIn("Opacity map in alpha", leaf_source)
        self.assertIn("alphaIsTransparency: 1", leaf_import)
        self.assertIn("mipMapsPreserveCoverage: 1", leaf_import)
