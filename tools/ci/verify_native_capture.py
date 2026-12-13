"""Verify a private native capture-only report, not a visual or benchmark gate."""
import argparse
import json
from pathlib import Path
import struct

from evidence import digest
from validate import PIN

CASES = (
    ("day", 0, 0, False),
    ("night", 0, 1, False),
    ("interior", 2, 2, False),
    ("pitch-dry", 1, 0, False),
    ("pitch-rain", 1, 0, True),
)
PIPELINES = ("UniversalRenderPipelineAsset", "HDRenderPipelineAsset")


def verify_native_capture(root, pipeline, width):
    root = Path(root)
    if pipeline not in PIPELINES or width not in (2560, 3440):
        raise ValueError("Invalid expected capture configuration")
    manifest = root / "capture-manifest.json"
    data = json.loads(manifest.read_text(encoding="utf-8"))
    expected = {
        "scope": "native-framebuffer-not-benchmark",
        "editor": PIN, "pipeline": pipeline, "graphicsApi": "Vulkan",
        "width": width, "height": 1440,
        "dynamicWidthScale": 1, "dynamicHeightScale": 1,
        "normalRevision": "procedural-normal-v1",
        "lightingRevision": "fixed-exposure-v2",
        "weatherRevision": "seeded-rain-v2",
        "proceduralNormalTextures": 3, "detailedSurfaces": 11,
    }
    if any(data.get(k) != v for k, v in expected.items()):
        raise ValueError("Capture configuration mismatch")
    if any(not isinstance(data.get(k), str) or not data[k].strip()
           for k in ("driver", "gpu", "quality")):
        raise ValueError("Capture hardware or quality metadata missing")
    if any((root / name).exists() for name in ("frames.csv", "memory.csv", "summary.json")):
        raise ValueError("Capture-only report contains benchmark measurements")
    captures = data.get("captures")
    if not isinstance(captures, list) or len(captures) != len(CASES):
        raise ValueError("Capture count mismatch")
    expected_names = {name + ".png" for name, *_ in CASES}
    if {p.name for p in root.glob("*.png")} != expected_names:
        raise ValueError("PNG file set mismatch")
    for entry, (name, camera, lighting, rain) in zip(captures, CASES):
        filename = name + ".png"
        if (entry.get("name") != name or entry.get("file") != filename
                or entry.get("camera") != camera or entry.get("lighting") != lighting
                or entry.get("rain") is not rain
                or entry.get("width") != width or entry.get("height") != 1440
                or entry.get("wetSurfaces") != (11 if rain else 0)):
            raise ValueError("Capture case mismatch")
        particles = entry.get("rainParticles")
        if type(particles) is not int or (rain and particles <= 0) or (not rain and particles != 0):
            raise ValueError("Invalid rain particle state")
        png = root / filename
        if not png.is_file() or png.is_symlink():
            raise ValueError("Missing or nonregular capture file")
        with png.open("rb") as stream:
            header = stream.read(24)
        if (len(header) != 24 or header[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR"
                or struct.unpack(">II", header[16:]) != (width, 1440)):
            raise ValueError("PNG header or dimensions mismatch")
        if png.stat().st_size != entry.get("bytes") or digest(png) != entry.get("sha256"):
            raise ValueError("PNG size or SHA256 mismatch")
    return {"pipeline": pipeline, "width": width, "height": 1440,
            "captures": len(CASES), "manifest_sha256": digest(manifest)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--pipeline", choices=PIPELINES, required=True)
    parser.add_argument("--width", type=int, choices=(2560, 3440), required=True)
    args = parser.parse_args()
    try:
        result = verify_native_capture(args.directory, args.pipeline, args.width)
    except (ValueError, KeyError, TypeError, OSError) as exc:
        parser.exit(1, f"Native capture verification failed: {type(exc).__name__}\n")
    print(json.dumps(result, sort_keys=True))


if __name__ == "__main__":
    main()
