"""Restore source texture references in the generated prehistoric URP materials."""

from pathlib import Path
import re

root = Path(__file__).resolve().parents[3]
assets = root / "Assets"
generated = assets / "Salle1_Prehistoire/Materiaux/AssetStore_URP"
source_by_guid = {}
asset_guids = set()
for meta in assets.rglob("*.meta"):
    match = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(encoding="utf-8", errors="replace"), re.M)
    if match:
        asset_guids.add(match.group(1))
for meta in assets.rglob("*.mat.meta"):
    match = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(encoding="utf-8"), re.M)
    if match:
        source_by_guid[match.group(1)] = meta.with_suffix("")


def texture(text, name):
    match = re.search(
        rf"(?m)^    - {re.escape(name)}:\s*\n        m_Texture: (\{{[^\n]+\}})", text
    )
    if not match or "fileID: 0}" in match.group(1):
        return None
    guid = re.search(r"guid: ([0-9a-f]{32})", match.group(1))
    return match.group(1) if guid and guid.group(1) in asset_guids else None


def color(text, name):
    match = re.search(rf"(?m)^    - {re.escape(name)}: (\{{[^\n]+\}})", text)
    return match.group(1) if match else None


repaired = 0
for target in generated.glob("*_URP.mat"):
    source = source_by_guid.get(target.stem.removesuffix("_URP"))
    if source is None or not source.exists():
        continue
    original = source.read_text(encoding="utf-8")
    result = target.read_text(encoding="utf-8")
    base = next((value for key in ("_BaseMap", "_MainTex", "_BaseColor", "_ColorTexture")
                 if (value := texture(original, key))), None)
    if base is None:
        print(f"COLOR ONLY {source.relative_to(assets)}: no source albedo")
    for dest, candidates in {
        "_BaseMap": ("_BaseMap", "_MainTex", "_BaseColor", "_ColorTexture"),
        "_BumpMap": ("_BumpMap", "_Normal", "_NormalMapTexture"),
        "_OcclusionMap": ("_OcclusionMap", "_AOMap"),
    }.items():
        found = next((value for key in candidates if (value := texture(original, key))), None)
        if found:
            result = re.sub(
                rf"(?m)(^    - {re.escape(dest)}:\s*\n        m_Texture: )\{{[^\n]+\}}",
                lambda m: m.group(1) + found,
                result,
                count=1,
            )
    tint = (color(original, "_TopColor") if base is None else None) or color(original, "_BaseColor") or color(original, "_Color")
    if tint and "m_Texture:" not in tint:
        result = re.sub(
            r"(?m)(^    - _BaseColor: )\{[^\n]+\}",
            lambda m: m.group(1) + tint,
            result,
            count=1,
        )
    if re.search(r"(?m)^    - _AlphaClip: 1(?:\.0+)?$", original):
        result = re.sub(r"(?m)^    - _AlphaClip: 0$", "    - _AlphaClip: 1", result)
        result = re.sub(r"(?m)^    - _Cull: 2$", "    - _Cull: 0", result)
        result = result.replace("  m_CustomRenderQueue: -1", "  m_CustomRenderQueue: 2450", 1)
        if "  - _ALPHATEST_ON\n" not in result:
            result = result.replace("  m_ValidKeywords: []", "  m_ValidKeywords:\n  - _ALPHATEST_ON", 1)
    if result != target.read_text(encoding="utf-8"):
        target.write_text(result, encoding="utf-8", newline="\n")
        repaired += 1
        print(f"REPAIRED {target.name} <- {source.relative_to(assets)}")

print(f"Restored {repaired} generated materials")
