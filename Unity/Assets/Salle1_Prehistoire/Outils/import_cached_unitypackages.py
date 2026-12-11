"""Import already downloaded Asset Store archives without overwriting project files.

Unity's .unitypackage is a tar archive of GUID/asset, GUID/asset.meta and
GUID/pathname records. This extracts the original Unity paths and meta GUIDs.
"""

import argparse
import os
import pathlib
import shutil
import tarfile


def import_package(archive: pathlib.Path, project: pathlib.Path, dry_run: bool) -> None:
    with tarfile.open(archive, "r:gz") as src:
        members = src.getmembers()
        names = {}
        for member in members:
            if member.name.endswith("/pathname"):
                names[member.name.split("/", 1)[0]] = src.extractfile(member).read().decode("utf-8-sig").splitlines()[0].strip("\x00")

        plan = []
        for member in members:
            guid, _, kind = member.name.partition("/")
            if kind not in ("asset", "asset.meta") or guid not in names:
                continue
            original = names[guid].replace("\\", "/")
            if not original.startswith("Assets/"):
                continue  # Never import a package's ProjectSettings or Packages/manifest.json.
            if ".." in pathlib.PurePosixPath(original).parts:
                raise ValueError(f"Unsafe pathname in {archive.name}: {original}")
            if original.endswith(".unity") or "/Demo/" in original or "/Scenes/" in original:
                continue
            destination = project.joinpath(*pathlib.PurePosixPath(original).parts)
            if kind == "asset.meta":
                destination = destination.with_name(destination.name + ".meta")
            if destination.exists():
                raise FileExistsError(f"Refusing to overwrite: {destination}")
            plan.append((member, destination))

        bytes_total = sum(m.size for m, _ in plan)
        print(f"{archive.name}: {len(plan)} files, {bytes_total / 1048576:.1f} MiB")
        if dry_run:
            return
        free = shutil.disk_usage(project).free
        if bytes_total + 400 * 1048576 > free:
            raise OSError(f"Not enough free disk: {free / 1048576:.1f} MiB")
        for member, destination in plan:
            destination.parent.mkdir(parents=True, exist_ok=True)
            with src.extractfile(member) as stream, destination.open("xb") as output:
                shutil.copyfileobj(stream, output, length=1024 * 1024)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=pathlib.Path)
    parser.add_argument("--project", type=pathlib.Path, default=pathlib.Path(__file__).resolve().parents[3])
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()
    import_package(args.archive, args.project.resolve(), args.dry_run)
