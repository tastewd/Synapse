"""Run after publishing into ./publish. Requires NSIS on PATH."""
from pathlib import Path
from shutil import make_archive
import subprocess

root = Path("publish")
assert (root / "Synapse.exe").is_file()
lines = []
for f in sorted(root.rglob("*"), reverse=True):
    rel = str(f.relative_to(root)).replace("/", "\\")
    assert '"' not in rel and '$' not in rel
    cmd = "RMDir" if f.is_dir() else "Delete"
    lines.append(f'{cmd} "$INSTDIR\\{rel}"')
Path("uninstall-files.nsh").write_text("\n".join(lines), encoding="utf-8")
make_archive("Synapse-Windows-x64", "zip", root)
subprocess.run(["makensis", "setup.nsi"], check=True)
