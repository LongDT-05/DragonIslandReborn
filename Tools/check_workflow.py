"""Validate ownership and task documentation for a Git commit range."""

import argparse
import re
import subprocess
import sys
from pathlib import PurePosixPath

FIELDS = (
    "Task ID", "Owner", "Target agent", "Base commit", "Status",
    "Dependencies", "Changed files", "Shared interfaces", "Gameplay constraints",
    "UI/animation/VFX requirements", "Acceptance criteria", "Test results",
    "Known issues", "Next actions",
)
OWNERS = {"Codex", "Gemini", "Integration"}
STATUSES = {"DRAFT", "READY", "ACKNOWLEDGED", "BLOCKED", "DONE"}
GAMEPLAY_FILES = {
    "Assets/IslandPrototype/BuildingEconomy.cs",
    "Assets/IslandPrototype/BreedingReview.cs",
}
PRESENTATION_FILES = {
    "Assets/IslandPrototype/IslandEnvironment.cs",
    "Assets/IslandPrototype/IslandBreedingVisuals.cs",
    "Assets/IslandPrototype/Editor/IslandTextureImport.cs",
    "Tools/prepare-island01-environment.py",
}
GAMEPLAY_PREFIXES = ("Assets/Scripts/Gameplay/", "Assets/Scripts/Core/")
PRESENTATION_PREFIXES = (
    "Assets/Scripts/UI/", "Assets/UI/", "Assets/Art/", "Assets/Resources/",
    "Tools/ArtSources/",
)
GDD = "Docs/GDD/"
HANDOFFS = "Docs/Handoffs/"


def git(*args):
    return subprocess.check_output(["git", *args]).decode("utf-8", "surrogateescape")


def owner_for(path):
    asset = path.removesuffix(".meta")
    if asset.endswith((".unity", ".prefab")):
        return "Shared"
    if asset in GAMEPLAY_FILES or path.startswith((*GAMEPLAY_PREFIXES, "Assets/Tests/", GDD)):
        return "Codex"
    if asset in PRESENTATION_FILES or asset.startswith(PRESENTATION_PREFIXES):
        return "Gemini"
    if not path.startswith(HANDOFFS):
        return "Shared"
    return None


def read_handoff(head, path, errors):
    sections = re.split(r"^## (.+)$", git("show", f"{head}:{path}"), flags=re.M)
    fields = {}
    pairs = zip(sections[1::2], sections[2::2])
    for heading, content in pairs:
        if heading in fields:
            errors.append(f"Duplicate handoff field: {heading}")
        fields[heading] = content.strip()
    for field in FIELDS:
        if not fields.get(field) or fields[field].startswith("<"):
            errors.append(f"Missing handoff value: {field}")
    if fields.get("Task ID") != PurePosixPath(path).stem:
        errors.append("Task ID must match the filename.")
    if fields.get("Owner") not in OWNERS:
        errors.append("Invalid handoff owner.")
    if fields.get("Status") not in STATUSES:
        errors.append("Invalid handoff status.")
    return fields


def validate(base, head, branch):
    paths = set(git("diff", "--no-renames", "--name-only", "-z", f"{base}...{head}").split("\0"))
    paths.discard("")
    present = set(git("ls-tree", "-r", "--name-only", "-z", head).split("\0"))
    handoffs = [
        path for path in paths & present
        if re.fullmatch(r"Docs/Handoffs/[A-Za-z0-9][A-Za-z0-9_-]*\.md", path)
        and PurePosixPath(path).stem not in {"README", "TEMPLATE"}
    ]
    if len(handoffs) != 1:
        return ["Change exactly one task handoff under Docs/Handoffs."]

    errors = []
    fields = read_handoff(head, handoffs[0], errors)
    task_base = fields.get("Base commit", "")
    if not re.fullmatch(r"[a-f0-9]{40}", task_base):
        errors.append("Base commit must be a full Git SHA.")
    elif subprocess.run(
        ["git", "merge-base", "--is-ancestor", task_base, base], capture_output=True
    ).returncode or subprocess.run(
        ["git", "merge-base", "--is-ancestor", task_base, head], capture_output=True
    ).returncode:
        errors.append("Base commit must be an ancestor of both compared refs.")

    owner = fields.get("Owner")
    prefix = branch.partition("/")[0]
    expected_owner = {"codex": "Codex", "gemini": "Gemini", "integration": "Integration"}
    if branch == "main" or (prefix in expected_owner and expected_owner[prefix] != owner):
        errors.append("Task branch and declared owner disagree.")

    applicable = {path: owner_for(path) for path in paths}
    for path, path_owner in sorted(applicable.items()):
        if path_owner in {"Codex", "Gemini"} and owner not in {path_owner, "Integration"}:
            errors.append(f"{owner} cannot change a {path_owner} path: {path}")

    if "Shared" in applicable.values() or owner == "Integration":
        coordination = fields.get("Shared interfaces", "")
        if not coordination or coordination.lower().startswith(("n/a", "none")):
            errors.append("Describe shared scope and coordination under Shared interfaces.")

    # Existing mixed runtime files may change gameplay even when the overall PR is visual.
    mixed_runtime = {
        "Assets/IslandPrototype/IslandConstruction.cs",
        "Assets/IslandPrototype/IslandBreedingReview.cs",
    }
    if any(path.removesuffix(".meta") in GAMEPLAY_FILES | mixed_runtime
           or path.startswith(GAMEPLAY_PREFIXES) for path in paths):
        gdd_changes = paths & present
        required = {GDD + "CHANGELOG.md", GDD + "TESTING.md"}
        if not required <= gdd_changes:
            errors.append("Update the GDD changelog and testing evidence.")
        if not any(path.startswith(GDD) and path.endswith(".md")
                   and path not in required | {GDD + "README.md"} for path in gdd_changes):
            errors.append("Update the affected GDD feature and implementation status.")
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("base")
    parser.add_argument("head")
    parser.add_argument("--branch", default="")
    args = parser.parse_args()
    try:
        base = git("rev-parse", "--verify", "--end-of-options", f"{args.base}^{{commit}}").strip()
        head = git("rev-parse", "--verify", "--end-of-options", f"{args.head}^{{commit}}").strip()
        errors = validate(base, head, args.branch)
    except subprocess.CalledProcessError as error:
        print(f"Unable to compare Git revisions: {error}", file=sys.stderr)
        return 1
    if errors:
        print("\n".join(errors), file=sys.stderr)
        return 1
    print("Ownership, task handoff and applicable GDD checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
