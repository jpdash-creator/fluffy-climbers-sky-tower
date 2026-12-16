"""Record a production release (owner rule 2026-12-12; steps in Planning/RELEASE-AAB-CHECKLIST.md).

The AAB, mapping and symbols go into the PRIVATE repo fluffy-climbers-releases (Git LFS),
under releases/v<version>/. Both repos get the same release table; this public repo never
gets the binaries. Nothing is committed or pushed by this script.

  python Tools/release_publish.py add --version 1.0.160 --commit a1b4d147 --notes notes.md
  python Tools/release_publish.py status --version 1.0.160 --status Released --date 2026-12-20
"""
import argparse
import csv
import hashlib
import re
import shutil
import subprocess
import sys
from pathlib import Path

import toolpaths  # noqa: E402

ROOT = Path(toolpaths.ROOT)
DEFAULT_RELEASES_REPO = ROOT.parent / "fluffy-climbers-releases"
DEFAULT_BUILDS = Path("E:/Unity/builds")
START, END = "<!-- releases:start -->", "<!-- releases:end -->"
HEADER = [
    "| # | Version | Version code | Build date | Status | Released on | Code commit | Notes |",
    "|--|--|--|--|--|--|--|--|",
]


def git(*args):
    return subprocess.run(["git", "-C", str(ROOT), *args], check=True, capture_output=True).stdout


def write(path, text):
    path.write_text(text, encoding="utf-8", newline="\n")


def sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def read_rows(path):
    if not path.exists():
        return []
    body = path.read_text(encoding="utf-8").split(START)[1].split(END)[0]
    lines = [l for l in body.strip().splitlines() if l.startswith("|")][2:]
    return [[c.strip() for c in l.strip("|").split("|")] for l in lines]


def plain_version(cell):
    return re.sub(r"\[(.*?)\]\(.*?\)", r"\1", cell)


def write_table(path, title, intro, rows):
    table = HEADER + ["| " + " | ".join(r) + " |" for r in rows]
    if path.exists():
        text = path.read_text(encoding="utf-8")
        head, rest = text.split(START)
        tail = rest.split(END)[1]
    else:
        head, tail = f"# {title}\n\n{intro}\n\n", "\n"
    write(path, head + START + "\n" + "\n".join(table) + "\n" + END + tail)


def tables(repo):
    """(path, title, intro, links_version_folder) for the two release tables."""
    return [
        (repo / "README.md", "Fluffy Climbers: Tower Jump - releases",
         "Private archive of every production release: the AAB, mapping and symbols (Git LFS).", True),
        (ROOT / "RELEASES.md", "Fluffy Climbers: Tower Jump - release history",
         "Every production release. Build files are archived privately.", False),
    ]


def build_date(version, builds_log):
    found = ""
    with open(builds_log, encoding="utf-8") as f:
        for row in csv.reader(f):
            if len(row) > 2 and row[1] == f"v{version}" and row[2] == "Succeeded":
                found = row[0].split()[0]
    if not found:
        sys.exit(f"No successful build of v{version} in {builds_log}")
    return found


def add(args):
    tag = f"v{args.version}"
    code = args.version.split(".")[-1]
    commit = git("rev-parse", "--short=8", args.commit).decode().strip()
    files = [
        args.builds / f"fluffyclimbers_{tag}.aab",
        args.builds / f"fluffyclimbers_{tag}_mapping.txt",
        args.builds / f"fluffyclimbers_{tag}-{args.version}-v{code}-IL2CPP.symbols.zip",
    ]
    missing = [str(p) for p in files + [args.notes] if not p.is_file()]
    if missing:
        sys.exit("Missing: " + ", ".join(missing))
    if not (args.releases_repo / ".git").exists():
        sys.exit(f"Releases repo not found: {args.releases_repo}")
    folder = args.releases_repo / "releases" / tag
    if folder.exists():
        sys.exit(f"{folder} already exists")

    date = build_date(args.version, ROOT / "Content/builds/build_log.csv")
    # the number lives in LeaderboardContract.cs since v1.3.180 and in LeaderboardConfig.cs before that
    sources = [git("show", f"{commit}:{p}").decode("utf-8-sig") for p in git("ls-files", f"--with-tree={commit}", "Assets/_Game/Economy/LeaderboardContract.cs", "Assets/_Game/Leaderboard/LeaderboardConfig.cs").decode().split()]
    rules = next(m.group(1) for m in (re.search(r"const int SimVersion = (\d+)", t) for t in sources) if m)

    folder.mkdir(parents=True)
    sums = []
    for source in files:
        target = folder / source.name
        shutil.copyfile(source, target)
        digest = sha256(source)
        if sha256(target) != digest:
            sys.exit(f"Copy of {source.name} does not match the original")
        sums.append(f"{digest}  {source.name}")
    write(folder / "SHA256SUMS.txt", "\n".join(sums) + "\n")
    write(folder / "RELEASE-NOTES.md", args.notes.read_text(encoding="utf-8-sig").strip() + "\n")
    for name in ("POLICY.md", "TERMS.md"):
        (folder / name).write_bytes(git("show", f"{commit}:{name}"))

    listing = "\n".join(f"| `{p.name}` | {p.stat().st_size:,} |" for p in files)
    write(folder / "README.md", f"""# {tag}

| Item | Value |
|--|--|
| Package | com.jdlabs.fluffyclimbers |
| Version name / code | {args.version} / {code} |
| Build date | {date} |
| Code commit | {commit} |
| Leaderboard rules version | {rules} |
| Leaderboard server revision | {args.server_revision} |

| File | Bytes |
|--|--|
{listing}

Checksums: `SHA256SUMS.txt`. Play Store notes: `RELEASE-NOTES.md`. `POLICY.md` and `TERMS.md` are the copies from the code commit.
""")

    for path, title, intro, linked in tables(args.releases_repo):
        rows = [r for r in read_rows(path) if plain_version(r[1]) != tag]
        version_cell = f"[{tag}](releases/{tag}/README.md)" if linked else tag
        rows.append([str(len(rows) + 1), version_cell, code, date, args.status, "-", commit, args.note])
        write_table(path, title, intro, rows)
    print(f"Added {tag} to {folder} and both tables")


def status(args):
    tag = f"v{args.version}"
    for path, title, intro, _ in tables(args.releases_repo):
        rows = read_rows(path)
        match = [r for r in rows if plain_version(r[1]) == tag]
        if not match:
            sys.exit(f"{tag} is not in {path}")
        match[0][4] = args.status
        match[0][5] = args.date
        write_table(path, title, intro, rows)
    print(f"{tag}: {args.status} {args.date}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(required=True)
    a = sub.add_parser("add")
    a.add_argument("--version", required=True)
    a.add_argument("--commit", required=True, help="code commit the AAB was built from")
    a.add_argument("--notes", required=True, type=Path)
    a.add_argument("--status", default="Submitted for review")
    a.add_argument("--note", default="-", help="short text for the table")
    a.add_argument("--server-revision", default="-")
    a.add_argument("--builds", type=Path, default=DEFAULT_BUILDS)
    a.set_defaults(run=add)
    s = sub.add_parser("status")
    s.add_argument("--version", required=True)
    s.add_argument("--status", required=True)
    s.add_argument("--date", required=True)
    s.set_defaults(run=status)
    for p in (a, s):
        p.add_argument("--releases-repo", type=Path, default=DEFAULT_RELEASES_REPO)
    args = parser.parse_args()
    args.run(args)


if __name__ == "__main__":
    main()
