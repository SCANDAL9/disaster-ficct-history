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
