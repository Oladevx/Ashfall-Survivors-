#!/usr/bin/env python3
"""Offline Ashfall project preflight. Static checks only; does not replace Unity compilation/playtests."""
from __future__ import annotations

import re
import sys
import math
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets/Ashfall"
CATALOG = ASSETS / "Runtime/Content/AshfallContentCatalog.cs"
META = ASSETS / "Runtime/Progression/MetaProgression.cs"
BOOTSTRAP = ASSETS / "Runtime/Core/GameBootstrap.cs"


def fail(message: str) -> None:
    print(f"FAIL: {message}")
    failures.append(message)


def data_records(source: str, type_name: str) -> list[dict[str, str]]:
    records = []
    pattern = rf"new\s+{re.escape(type_name)}\s*\{{(.*?)\}}"
    for match in re.finditer(pattern, source, re.S):
        fields = dict(re.findall(r"\b(\w+)\s*=\s*\"([^\"]*)\"", match.group(1)))
        for name, value in re.findall(r"\b(\w+)\s*=\s*([\w.]+)", match.group(1)):
            fields.setdefault(name, value)
        records.append(fields)
    return records


def strip_csharp_noncode(source: str) -> str:
    # Replace comments and quoted literals while retaining newlines/character count enough for balance checks.
    token = re.compile(r'//[^\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'', re.S)
    return token.sub(lambda m: re.sub(r"[^\n]", " ", m.group(0)), source)


failures: list[str] = []
required = [CATALOG, META, BOOTSTRAP, ASSETS / "Runtime/UI/SafeAreaLayout.cs", ASSETS / "Runtime/Core/AudioDirector.cs", ASSETS / "Runtime/World/VfxDirector.cs", ROOT / "Assets/Scenes/AshfallPrototype.unity", ROOT / "Assets/Ashfall/Content/Definitions/AshfallContent.asset", ROOT / "ProjectSettings/EditorBuildSettings.asset", ROOT / "ProjectSettings/InputManager.asset", ASSETS / "Runtime/World/VisualModelLoader.cs"]
for path in required:
    if not path.is_file():
        fail(f"required project file missing: {path.relative_to(ROOT)}")

if not failures:
    scene_path = ROOT / "Assets/Scenes/AshfallPrototype.unity"
    scene_source = scene_path.read_text(encoding="utf-8")
    catalog_asset = ROOT / "Assets/Ashfall/Content/Definitions/AshfallContent.asset"
    build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
    input_settings = (ROOT / "ProjectSettings/InputManager.asset").read_text(encoding="utf-8")
    bootstrap_guid = re.search(r"guid:\s*([0-9a-f]{32})", (BOOTSTRAP.with_suffix(BOOTSTRAP.suffix + ".meta")).read_text())
    catalog_guid = re.search(r"guid:\s*([0-9a-f]{32})", (CATALOG.with_suffix(CATALOG.suffix + ".meta")).read_text())
    scene_guid = re.search(r"guid:\s*([0-9a-f]{32})", (scene_path.with_suffix(scene_path.suffix + ".meta")).read_text())
    catalog_asset_guid = re.search(r"guid:\s*([0-9a-f]{32})", catalog_asset.with_suffix(catalog_asset.suffix + ".meta").read_text())
    for name, match in (("bootstrap script", bootstrap_guid), ("catalog script", catalog_guid), ("scene", scene_guid), ("catalog asset", catalog_asset_guid)):
        if not match: fail(f"missing stable Unity GUID for {name}")
    if bootstrap_guid and bootstrap_guid.group(1) not in scene_source: fail("scene does not reference the stable GameBootstrap script GUID")
    if catalog_asset_guid and catalog_asset_guid.group(1) not in scene_source: fail("scene does not reference the included catalog asset")
    if catalog_guid and catalog_guid.group(1) not in catalog_asset.read_text(encoding="utf-8"): fail("catalog asset does not reference the AshfallContentCatalog script")
    if scene_guid and (scene_guid.group(1) not in build_settings or "Assets/Scenes/AshfallPrototype.unity" not in build_settings): fail("prototype scene is not registered in EditorBuildSettings")
    if "m_Name: Horizontal" not in input_settings or "m_Name: Vertical" not in input_settings: fail("legacy keyboard axes missing from ProjectSettings/InputManager.asset")
    model_dir = ROOT / "Assets/Resources/Ashfall/Models"
    for model_id in ("mara", "bram", "ashling", "cinderstalker", "slagbound", "ashcaller", "hollowmire", "cinderelite", "ashwarden", "broken_obelisk", "ruined_wall", "ash_rock", "boundary_marker"): 
        obj_path, mtl_path = model_dir / (model_id + ".obj"), model_dir / (model_id + ".mtl")
        if not obj_path.is_file() or not mtl_path.is_file():
            fail(f"missing imported low-poly model source/material: {model_id}")
            continue
        obj_lines = obj_path.read_text(encoding="utf-8").splitlines()
        vertex_count = sum(line.startswith("v ") for line in obj_lines)
        face_lines = [line for line in obj_lines if line.startswith("f ")]
        minimum_mesh_parts = 20 if model_id in {"mara", "bram", "ashling", "cinderstalker", "slagbound", "ashcaller", "hollowmire", "cinderelite", "ashwarden"} else 12
        if vertex_count < minimum_mesh_parts or len(face_lines) < minimum_mesh_parts:
            fail(f"model {model_id} has too little mesh geometry")
        for face in face_lines:
            for token in face.split()[1:]:
                try: index = int(token.split("/")[0])
                except ValueError: fail(f"model {model_id} contains an invalid OBJ face index"); continue
                if index < 1 or index > vertex_count: fail(f"model {model_id} face index is outside its vertex table")
        if not any(line.startswith("usemtl ") for line in obj_lines) or not any(line.startswith("newmtl ") for line in mtl_path.read_text(encoding="utf-8").splitlines()):
            fail(f"model {model_id} does not bind a defined MTL material")

    catalog_source = CATALOG.read_text(encoding="utf-8")
    meta_source = META.read_text(encoding="utf-8")
    bootstrap_source = BOOTSTRAP.read_text(encoding="utf-8")

    groups = {
        "survivor": data_records(catalog_source, "SurvivorData"),
        "weapon": data_records(catalog_source, "WeaponData"),
        "passive": data_records(catalog_source, "PassiveData"),
        "enemy": data_records(catalog_source, "EnemyData"),
        "upgrade": data_records(catalog_source, "UpgradeData"),
        "achievement": data_records(catalog_source, "AchievementData"),
    }
    ids: dict[str, set[str]] = {}
    for kind, records in groups.items():
        values = [item.get("id", "") for item in records]
        ids[kind] = {value for value in values if value}
        if len(ids[kind]) != len(values):
            fail(f"{kind} definitions have missing or duplicate IDs")

    for minimums in (("survivor", 2), ("weapon", 8), ("passive", 6), ("enemy", 6), ("achievement", 5)):
        kind, minimum = minimums
        if len(groups[kind]) < minimum:
            fail(f"catalog has {len(groups[kind])} {kind} records; expected at least {minimum}")

    # Catalog references: starting loadouts, acquisition offers and evolution recipes.
    for survivor in groups["survivor"]:
        if survivor.get("startingWeaponId") not in ids["weapon"]:
            fail(f"survivor {survivor.get('id')} references missing starting weapon")
        if survivor.get("startingPassiveId") not in ids["passive"]:
            fail(f"survivor {survivor.get('id')} references missing starting passive")
    for upgrade in groups["upgrade"]:
        if upgrade.get("kind") == "AcquireWeapon" and upgrade.get("weaponId") not in ids["weapon"]:
            fail(f"upgrade {upgrade.get('id')} references missing acquired weapon")
        if upgrade.get("kind") == "EvolveWeapon":
            for field in ("weaponId", "evolvedWeaponId"):
                if upgrade.get(field) not in ids["weapon"]:
                    fail(f"evolution {upgrade.get('id')} references missing {field}")
            if upgrade.get("requiredPassiveId") not in ids["upgrade"]:
                fail(f"evolution {upgrade.get('id')} references missing passive upgrade")
            if int(upgrade.get("requiredPassiveLevel", "0")) < 1:
                fail(f"evolution {upgrade.get('id')} has invalid required passive rank")

    if "const int CurrentSchema = 3;" not in meta_source:
        fail("save schema source is not at the documented v3 version")
    if not re.search(r"CompleteRun\s*\(bool\s+victory,\s*int\s+kills,\s*int\s+level,\s*int\s+surgesSurvived\)", meta_source):
        fail("run completion signature is missing expected achievement inputs")
    if not re.search(r"\.CompleteRun\s*\(victory,\s*KillCount,", bootstrap_source):
        fail("GameBootstrap is not wired to the current run completion API")

    for axis in ('Horizontal','Vertical','Submit','Cancel'):
        if f'm_Name: {axis}' not in input_settings: fail('Missing input: '+axis)
    forge=ROOT/'Assets/Resources/Ashfall/Forge'
    actors='mara bram ashling cinderstalker slagbound ashcaller hollowmire cinderelite ashwarden'.split()
    sizes={}
    for name in actors+[id+'_far' for id in actors]+['prism','relics','gate','pyre']:
        path=forge/(name+'.bytes')
        raw=path.read_bytes() if path.is_file() else b''
        sizes[name]=len(raw)
        if not raw or len(raw)%72 or len(raw)>65535*24:
            fail('Missing or invalid triangle buffer: '+name);continue
        for x,y,z,r,g,b,a,joint,material in struct.iter_unpack('<3f4B2f',raw):
            if not all(math.isfinite(v) for v in (x,y,z)) or joint not in range(7) or material not in range(3):
                fail('Invalid vertex in '+name);break
    for name in actors:
        if sizes[name]<=sizes[name+'_far']: fail('Bad LOD pair: '+name)
    for file in 'Ember.shader Wisp.shader stone.jpg Cinzel.ttf Ashfall.png omen.png bar.png brass.png seal.png vellum.png glow.png verge.jpg korr.jpg warden.jpg ashen.jpg'.split():
        if not (forge/file).is_file():fail('Missing resource: '+file)
    serialized=catalog_asset.read_text()
    for field,count in [('survivors',2),('weapons',8),('passives',6),('enemies',6),('upgrades',14),('achievements',5)]:
        section=serialized.partition('  '+field+':')[2]
        section=re.split(r'\n  [A-Za-z]',section)[0]
        if section.count('  - id:')<count: fail('Missing serialized records: '+field)
    print('Inspected 22 Forge mesh buffers, input mappings and serialized content.')

    sources = list(ASSETS.rglob("*.cs"))
    for path in sources:
        code = strip_csharp_noncode(path.read_text(encoding="utf-8"))
        for opening, closing in (("{", "}"), ("(", ")"), ("[", "]")):
            depth = 0
            for character in code:
                if character == opening:
                    depth += 1
                elif character == closing:
                    depth -= 1
                    if depth < 0:
                        fail(f"unbalanced {opening}{closing} delimiters in {path.relative_to(ROOT)}")
                        break
            if depth != 0:
                fail(f"unbalanced {opening}{closing} delimiters in {path.relative_to(ROOT)}")
                break

    print(f"Checked {len(sources)} C# files and catalog references.")

if failures:
    print(f"Static preflight found {len(failures)} issue(s).")
    sys.exit(1)
print("PASS: offline static preflight. Unity compilation and runtime/device checks are still required.")
