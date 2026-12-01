"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0, files=None):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        for name, contents in (files or {}).items():
            (path.parent / name).write_text(contents, encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert (report["trimWidthMm"], report["trimHeightMm"]) == (650, 339)
assert (report["artworkWidthMm"], report["artworkHeightMm"]) == (658, 347)
assert (report["usableStockWidthMm"], report["usableStockHeightMm"]) == (655, 345)
assert report["orientations"][0] == {"orientation": "as-cut", "fits": False, "widthOverMm": 3, "heightOverMm": 2}
assert not report["fits"]
layers = {row["name"]: row for row in report["layers"]}
assert layers["spine"] == {"name": "spine", "xmm": 331, "ymm": 16, "widthMm": 8, "heightMm": 315}
assert layers["front"]["xmm"] == 339
rotated = variant({**sample, "stockWidthMm": 357, "stockHeightMm": 668})
assert rotated["fittingOrientations"] == ["quarter-turn"]
plain = variant({**sample, "spineMm": 0, "topFlapMm": 0, "bottomFlapMm": 0})
assert [row["name"] for row in plain["layers"]] == ["back", "front", "closure-flap"]
assert "bleedMm" in variant({**sample, "bleedMm": -.1}, 2)
assert "usable board area" in variant({**sample, "stockEdgeMarginMm": 177.5}, 2)
print("Sample, edge case and invalid input checks passed.")
