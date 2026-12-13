import json
from pathlib import Path
import struct
import tempfile
import unittest
import zlib

from evidence import digest
from validate import PIN
from verify_native_capture import CASES, PIPELINES, verify_native_capture


def png_fixture(width, height):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    header = struct.pack(">IIBBBBB", width, height, 1, 0, 0, 0, 0)
    pixels = zlib.compress(bytes(((width + 7) // 8 + 1) * height))
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", pixels) + chunk(b"IEND", b"")


class NativeCaptureTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.data = {
            "scope": "native-framebuffer-not-benchmark",
            "editor": PIN, "pipeline": PIPELINES[0], "graphicsApi": "Vulkan",
            "driver": "fixture", "gpu": "fixture", "quality": "PC",
            "width": 2560, "height": 1440,
            "dynamicWidthScale": 1, "dynamicHeightScale": 1,
            "normalRevision": "procedural-normal-v1",
            "lightingRevision": "fixed-exposure-v2",
            "weatherRevision": "seeded-rain-v2",
            "proceduralNormalTextures": 3, "detailedSurfaces": 11,
            "captures": [],
        }
        for name, camera, lighting, rain in CASES:
            path = self.root / (name + ".png")
            path.write_bytes(png_fixture(2560, 1440))
            self.data["captures"].append({
                "name": name, "file": path.name, "camera": camera, "lighting": lighting,
                "rain": rain, "rainParticles": 2160 if rain else 0, "wetSurfaces": 11 if rain else 0,
                "width": 2560, "height": 1440, "sha256": digest(path), "bytes": path.stat().st_size,
            })

    def verify(self):
        (self.root / "capture-manifest.json").write_text(json.dumps(self.data), encoding="utf-8")
        return verify_native_capture(self.root, PIPELINES[0], 2560)

    def test_complete_capture(self):
        self.assertEqual(self.verify()["captures"], 5)

    def test_missing_case(self):
        self.data["captures"].pop()
        with self.assertRaises(ValueError):
            self.verify()

    def test_wrong_pipeline(self):
        self.data["pipeline"] = PIPELINES[1]
        with self.assertRaises(ValueError):
            self.verify()

    def test_rain_state(self):
        self.data["captures"][-1]["rainParticles"] = 0
        with self.assertRaises(ValueError):
            self.verify()

    def test_path_escape(self):
        self.data["captures"][0]["file"] = "../day.png"
        with self.assertRaises(ValueError):
            self.verify()

    def test_png_tampering(self):
        path = self.root / "day.png"
        path.write_bytes(path.read_bytes() + b"x")
        with self.assertRaises(ValueError):
            self.verify()

    def test_png_dimensions_even_with_matching_hash(self):
        path = self.root / "day.png"
        path.write_bytes(png_fixture(3440, 1440))
        self.data["captures"][0].update(sha256=digest(path), bytes=path.stat().st_size)
        with self.assertRaises(ValueError):
            self.verify()

    def test_benchmark_output_rejected(self):
        (self.root / "frames.csv").touch()
        with self.assertRaises(ValueError):
            self.verify()


if __name__ == "__main__":
    unittest.main()
