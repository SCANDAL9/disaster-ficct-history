# Quaternius Ultimate House Interior Pack

- Creator: Quaternius.
- Pack page: https://quaternius.com/packs/ultimatehomeinterior.html
- Author-hosted mirror: https://opengameart.org/content/lowpoly-house-interior-pack (author shown as `quaternius`; license shown as CC0).
- License: CC0, as listed on the official pack page and the author-uploaded mirror. The downloaded archive itself does not include a separate license text file.
- Original archive: `ultimate_house_interior_pack_-_june_2020.zip`.
- Archive SHA-256: `e59e14f0c2f57c6e5d3a057a77deeb7416c4fe3a6bdc5f27c8431f8a0bd7bbbb`.
- Archive inventory: 123 FBX, 123 OBJ, 123 Blend files, 123 MTL files, and one preview image; the archive contains 497 entries including directories.
- Selection status: the files below are import candidates only; no prefab or catalog entry is approved until isolated scale, pivot, materials, and placement checks pass.

## Bathroom fixture import candidates

| Source member | Extracted path | Bytes | SHA-256 |
|---|---|---:|---|
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Sink.fbx` | `ImportCandidates/FBX/Bathroom_Sink.fbx` | 23036 | `5c845efc13e012e19c45406440058172fb41c54940ca30c0f528764342de52e6` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Toilet.fbx` | `ImportCandidates/FBX/Bathroom_Toilet.fbx` | 22268 | `2bcd3d5e4543b904becbbadca78c50c134e0f4a87f85a6182e8e64519f60aac5` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Toilet2.fbx` | `ImportCandidates/FBX/Bathroom_Toilet2.fbx` | 21020 | `7fd341620f15e66b31f0234f09154a4ce4bcfbef9854638b8e9ee602f13b2739` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Mirror1.fbx` | `ImportCandidates/FBX/Bathroom_Mirror1.fbx` | 15340 | `eb97bf073be126f337ebf13835107ac9b9a31aeba037a60c45d63e42272a18a7` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Mirror2.fbx` | `ImportCandidates/FBX/Bathroom_Mirror2.fbx` | 16492 | `74c0fb0223b23179d500b1a0806f2af44d1c04439fc5d58a9fa5377546cda0f8` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_ToiletPaper.fbx` | `ImportCandidates/FBX/Bathroom_ToiletPaper.fbx` | 22524 | `84038ff2a0743816ba28a831c8ea03a1f77d1af67cf8b6206a119f076b44655b` |

## Excluded from the first bathroom candidate set

Bathtub, shower, washing-machine, towel, and toilet-paper-pile models remain in the source archive but are not extracted as campus restroom candidates.

## Isolated prefab candidates

Two fixtures were normalized and registered for technical evaluation only:

| Asset ID | Prefab | Source dimensions (m) | Normalized bounds (m) | Material slots |
|---|---|---:|---:|---|
| `quaternius.ultimate-house-interior.bathroom-sink` | `Processed/QuaterniusBathroomSinkVisual.prefab` | 1.389 × 1.447 × 0.815 | 0.6945 × 0.7235 × 0.4075 | `White` → `CeramicWhite`; `Grey` → `ChromeMetal` |
| `quaternius.ultimate-house-interior.bathroom-toilet` | `Processed/QuaterniusBathroomToiletVisual.prefab` | 1.197 × 1.901 × 1.691 | 0.5985 × 0.9505 × 0.8455 | `White` → `CeramicWhite` |

The imported FBX root has a local scale of 100. It is preserved beneath an outer `SourceModel` wrapper at uniform scale 0.5; the wrapper recenters X/Z and brings the lowest point to Y=0. Do not set the imported FBX root itself to 0.5, because that discards its imported 100× scale. The catalog stores measured normalized bounds and wrapper offsets.

`Assets/Resources/CampusAssets/CampusAssetCatalog.asset` records both entries as `Candidate`, with CC0 provenance, source hashes, bathroom-only zones, base anchors, and no collider policy. The fail-closed `ResolveApproved` API cannot place them yet. The prefab build reuses the existing `CeramicWhite` and `ChromeMetal` materials; no generated material asset was edited.

Diagnostic screenshots captured in the isolated Editor preview (not the FICCT scene):

- [Normalized sink](../../../../../../Screenshots/ModelRenders/t6_quaternius_bathroom_sink_normalized_2026-11-30_v3.png)
- [Normalized toilet](../../../../../../Screenshots/ModelRenders/t6_quaternius_bathroom_toilet_normalized_2026-11-30_v3.png)

These candidates remain unplaced and unapproved for production. The isolated renders show angular, stylized geometry; bathroom circulation, collision behavior, and integrated lighting remain for the planned final validation phase.

## Library shelf candidate

| Source member | Extracted path | Bytes | SHA-256 |
|---|---|---:|---|
| `Ultimate House Interior Pack - June 2020/FBX/Bookshelf.fbx` | `ImportCandidates/FBX/Bookshelf.fbx` | 15676 | `6125bb56f3cb545d82498af9bc3f72d7b98a53b0360b327b99275ea0ce8c0bca` |

The imported FBX root has scale 100 and measures 2.32 × 4.44 × 0.76 m. The isolated visual wrapper preserves the source root and applies uniform scale 0.5 with offset `(0, 0.0117583, 0)`, producing 1.16 × 2.22 × 0.38 m bounds with its base at Y=0. The model has one renderer, one plain white source material, no books, and no collider. The candidate prefab uses the existing `DarkMetal` material without editing that material asset.

`Assets/Resources/CampusAssets/CampusAssetCatalog.asset` records this as `quaternius.ultimate-house-interior.library-bookshelf`, category Furniture, library-only, FloorProp, and status `Candidate`. The isolated geometry is a simple open rack; it supplies shelving only and does not improve the current generated book shapes. Do not treat it as an approved library replacement or a complete library asset until that remaining visual gap is solved.

Diagnostic isolated previews (not the live FICCT scene):

- [Imported source model](../../../../../../Screenshots/ModelRenders/t6_quaternius_bookshelf_isolated_2026-11-30.png)
- [Candidate prefab with the existing DarkMetal profile](../../../../../../Screenshots/ModelRenders/t6_quaternius_library_bookshelf_candidate_2026-11-30.png)
