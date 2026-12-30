"""Assemble the single release ZIP from an explicit list of build outputs."""
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
import os
import struct

root = Path(__file__).resolve().parents[1]
out = root / "checks"
portable = out / "portable"
items = {
    "先读我.txt": root / "docs" / "start.txt",
    "Windows/FlaskPaw.exe": out / "FlaskPaw.exe",
    "Linux/FlaskPaw": portable / "FlaskPaw",
    "Android/FlaskPaw.apk": portable / "FlaskPaw.apk",
    "Mobile/index.html": portable / "FlaskPaw.html",
}
for name in ("demo_train.py", "demo_notebook.ipynb", "flaskpaw.py"):
    items["Python/" + name] = root / "python" / name
for sub in ("", "科研配字"):
    folder = out / "stickers" / sub
    for i in range(1, 10):
        picture, = folder.glob(f"{i:02d}-*.png")
        items["Stickers/" + picture.relative_to(out / "stickers").as_posix()] = picture

# Verify architecture and the offline app before replacing any existing archive.
with items["Windows/FlaskPaw.exe"].open("rb") as exe:
    assert exe.read(2) == b"MZ"
    exe.seek(60)
    exe.seek(struct.unpack("<I", exe.read(4))[0])
    assert exe.read(6) == b"PE\0\0\x64\x86"
with items["Linux/FlaskPaw"].open("rb") as linux:
    header = linux.read(20)
    assert header[:6] == b"\x7fELF\x02\x01" and header[18:] == b"\x3e\x00"
html = items["Mobile/index.html"].read_bytes()
assert b"__POSES__" not in html and b"image/webp" in html
with ZipFile(items["Android/FlaskPaw.apk"]) as apk:
    assert {"classes.dex", "AndroidManifest.xml", "assets/index.html"} <= set(apk.namelist())
    assert apk.read("assets/index.html") == html and not apk.testzip()

tmp = out / "FlaskPaw.zip.tmp"
with ZipFile(tmp, "w", compression=ZIP_DEFLATED, compresslevel=7) as bundle:
    for name, path in items.items():
        data = path.read_bytes()
        if not data:
            raise ValueError("Empty release file: " + name)
        entry = ZipInfo.from_file(path, "FlaskPaw/" + name)
        entry.create_system = 3
        entry.external_attr = (0o100755 if name == "Linux/FlaskPaw" else 0o100644) << 16
        bundle.writestr(entry, data, compress_type=ZIP_DEFLATED)
with ZipFile(tmp) as bundle:
    assert not bundle.testzip()
    assert len(bundle.namelist()) == len(items) == 26
    assert bundle.getinfo("FlaskPaw/Linux/FlaskPaw").external_attr >> 16 == 0o100755
os.replace(tmp, root / "FlaskPaw.zip")
print("FlaskPaw.zip", len(items), "files,", (root / "FlaskPaw.zip").stat().st_size, "bytes")
