import argparse
import io
import re
import shutil
import sys
import tarfile
import tempfile
from pathlib import Path


EXECUTABLES = ("RadioMaker", "Addons/RMVoice/RMVoice", "Addons/RMWave/RMWave", "Addons/RMCast/RMCast")
REQUIRED = (*EXECUTABLES, "RadioMaker.dll", "RadioMaker.deps.json", "RadioMaker.runtimeconfig.json", "libcoreclr.so",
            "Addons/RMVoice/RMVoice.Core.dll", "Addons/RMWave/RMWave.Core.dll", "Addons/RMCast/RMCast.dll",
            "Addons/RMCast/RMCast.Core.dll", "Addons/RMCast/RMCast.deps.json", "Addons/RMCast/RMCast.runtimeconfig.json",
            "Addons/RMCast/ManagedBass.dll", "Addons/RMCast/ManagedBass.Enc.dll",
            *(f"runtimes/linux-x64/native/{name}" for name in ("libbass.so", "libbassmix.so", "libbass_fx.so")),
            *(f"Addons/RMCast/runtimes/linux-x64/native/{name}"
              for name in ("libbass.so", "libbassenc.so", "libbassenc_mp3.so")))
BRIDGE = "libRadioMakerVst3.so"
BRIDGE_LICENSE = "VST3-SDK-LICENSE.txt"
DEPENDENCIES = (
    "ca-certificates, tzdata, libc6 (>= 2.36), libgcc-s1, libstdc++6, zlib1g, libgssapi-krb5-2, "
    "libssl3t64 | libssl3, libicu76 | libicu72, "
    "libasound2t64 | libasound2, libfontconfig1, libfreetype6, libice6, libsm6, libx11-6, libxext6, libxi6, libgl1"
)


def payload_files(published):
    for source in sorted(published.rglob("*")):
        if not source.is_file() or source.name.startswith(".") or source.suffix.lower() == ".pdb":
            continue
        relative = source.relative_to(published)
        runtime = next((part for previous, part in zip(relative.parts, relative.parts[1:])
                        if previous == "runtimes" and part.startswith(("linux-", "osx-", "win-"))), None)
        if runtime not in (None, "linux-x64") or relative.as_posix() == "run.sh":
            continue
        if relative.as_posix() == BRIDGE_LICENSE and not (published / BRIDGE).is_file():
            continue
        yield relative.as_posix(), source


def ensure_elf_amd64(source):
    with source.open("rb") as file:
        header = file.read(20)
    # ELF magic, 64-bit little-endian class and x86-64 machine number.
    if header[:6] != b"\x7fELF\x02\x01" or header[18:20] != b"\x3e\x00":
        raise ValueError(f"El archivo no es un binario Linux x64: {source}")


def add_tar_file(archive, name, source, mode=0o644):
    entry = tarfile.TarInfo(f"./{name}")
    entry.mode = mode
    if isinstance(source, bytes):
        entry.size = len(source)
        archive.addfile(entry, io.BytesIO(source))
    else:
        entry.size = source.stat().st_size
        with source.open("rb") as file:
            archive.addfile(entry, file)


def add_ar_member(archive, name, source):
    size = source.stat().st_size
    name_field = f"{name}/"
    if len(name_field) > 16 or size > 9_999_999_999:
        raise ValueError(f"El miembro {name} excede los límites de ar.")
    archive.write(f"{name_field:<16}{0:<12}{0:<6}{0:<6}{0o100644:<8o}{size:<10}`\n".encode("ascii"))
    with source.open("rb") as file:
        shutil.copyfileobj(file, archive)
    if size % 2:
        archive.write(b"\n")


def build_deb(published, version, output):
    if not re.fullmatch(r"[0-9]+(?:\.[0-9]+){3}", version):
        raise ValueError("La versión debe ser la de RadioMaker, por ejemplo 2.01.261209.2300.")
    if not published.is_dir():
        raise ValueError(f"No existe la carpeta publicada: {published}")
    required = REQUIRED + ((BRIDGE, BRIDGE_LICENSE) if (published / BRIDGE).exists() else ())
    for name in required:
        path = published / name
        if not path.is_file() or path.stat().st_size == 0:
            raise ValueError(f"Falta un archivo válido en la publicación Linux x64: {name}")
    if not (published / BRIDGE).is_file():
        print("El paquete se generará sin el puente VST3.")

    linux = Path(__file__).resolve().parent
    repo = linux.parent.parent
    files = {}
    for relative, source in payload_files(published):
        executable = relative in EXECUTABLES or source.name == "createdump"
        if executable or source.name.endswith(".so"):
            ensure_elf_amd64(source)
        files[f"usr/lib/radiomaker/{relative}"] = (source, 0o755 if executable else 0o644)
    files.update({
        "usr/bin/radiomaker": (b'#!/bin/sh\nexec /usr/lib/radiomaker/RadioMaker "$@"\n', 0o755),
        "usr/share/applications/radiomaker.desktop": (linux / "radiomaker.desktop", 0o644),
        "usr/share/icons/hicolor/256x256/apps/radiomaker.png": (linux / "radiomaker.png", 0o644),
        "usr/share/doc/radiomaker/copyright": (repo / "LICENSE", 0o644),
        "usr/share/doc/radiomaker/README-LINUX.md": (repo / "distribution/README-LINUX.md", 0o644),
        "usr/share/doc/radiomaker/README-LINUX.en.md": (repo / "distribution/README-LINUX.en.md", 0o644),
        "usr/share/doc/radiomaker/manual-usuario.md": (repo / "RadioMaker/docs/manual-usuario.md", 0o644),
        "usr/share/doc/radiomaker/user-manual.en.md": (repo / "RadioMaker/docs/user-manual.en.md", 0o644),
    })
    installed_size = sum(len(source) if isinstance(source, bytes) else source.stat().st_size
                         for source, _ in files.values())
    control_fields = (
        "Package: radiomaker\n"
        f"Version: {version}\n"
        "Section: sound\nPriority: optional\nArchitecture: amd64\n"
        "Maintainer: Christian Adrian Del Monte <creadig@gmail.com>\n"
        f"Installed-Size: {(installed_size + 1023) // 1024}\nDepends: {DEPENDENCIES}\n"
        "Homepage: https://github.com/ChristianDelMonte/RadioMaker_2\n"
        "Description: Radio automation and live playout\n"
        " Desktop radio automation with scheduled playback, carts, and streaming.\n"
        " Includes the RMVoice, RMWave, and RMCast add-ons.\n"
    )

    output.mkdir(parents=True, exist_ok=True)
    final = output / f"radiomaker_{version}_amd64.deb"
    with tempfile.TemporaryDirectory(prefix=".radiomaker-deb-", dir=output) as directory:
        work = Path(directory)
        (work / "debian-binary").write_bytes(b"2.0\n")
        with tarfile.open(work / "control.tar.gz", "w:gz", format=tarfile.GNU_FORMAT) as archive:
            add_tar_file(archive, "control", control_fields.encode("utf-8"))
        with tarfile.open(work / "data.tar.gz", "w:gz", format=tarfile.GNU_FORMAT, compresslevel=5) as archive:
            parents = {str(parent) for name in files for parent in Path(name).parents if str(parent) != "."}
            for parent in sorted(parents):
                entry = tarfile.TarInfo(f"./{Path(parent).as_posix()}")
                entry.type = tarfile.DIRTYPE
                entry.mode = 0o755
                archive.addfile(entry)
            for name, (source, mode) in sorted(files.items()):
                add_tar_file(archive, name, source, mode)
        # Inherit permissions from the output directory. On Windows, a file
        # moved out of the private TemporaryDirectory can retain its restricted ACL.
        temporary = None
        try:
            with tempfile.NamedTemporaryFile(mode="wb", prefix=".radiomaker-deb-", suffix=".tmp",
                                             dir=output, delete=False) as archive:
                temporary = Path(archive.name)
                archive.write(b"!<arch>\n")
                for name in ("debian-binary", "control.tar.gz", "data.tar.gz"):
                    add_ar_member(archive, name, work / name)
            temporary.replace(final)
        finally:
            if temporary is not None:
                temporary.unlink(missing_ok=True)
    print(f"Paquete listo: {final.resolve()}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Generar un paquete Debian x64 desde una publicación de RadioMaker.")
    parser.add_argument("published_directory", type=Path)
    parser.add_argument("version")
    parser.add_argument("output_directory", type=Path)
    args = parser.parse_args()
    try:
        build_deb(args.published_directory, args.version, args.output_directory)
    except (OSError, ValueError) as error:
        sys.exit(str(error))
