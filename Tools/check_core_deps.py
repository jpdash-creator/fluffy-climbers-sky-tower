#!/usr/bin/env python3
"""Guard for the reusable core assemblies (docs: Assets/_Game/Core/README.md).

Fails (exit 1) when
  * a core asmdef (Assets/_Game/Core/**/FluffyCore.*.asmdef) references anything but a lower core assembly or an allowed engine/package assembly,
  * the core assemblies form a cycle,
  * a core asmdef is not autoReferenced (the Editor scripts and the game assemblies would stop seeing it),
  * a core .cs file has a `using FluffyClimbers.<ns>` for a namespace that no core file declares (a game namespace crept in).
Stdlib only. Run from the repo root: python Tools/check_core_deps.py
"""
import json
import os
import re
import sys

ROOT = os.path.join("Assets", "_Game", "Core")
ALLOWED_EXTERNAL = {"Unity.Nuget.Newtonsoft-Json", "Unity.InputSystem", "UnityEngine.UI"}


def main():
    asmdefs = {}
    for d, _, files in os.walk(ROOT):
        for f in files:
            if f.endswith(".asmdef"):
                with open(os.path.join(d, f), encoding="utf-8-sig") as fh:
                    a = json.load(fh)
                asmdefs[a["name"]] = (os.path.join(d, f), a)
    errors = []
    core_names = {n for n in asmdefs if n.startswith("FluffyCore.") and not n.endswith(".Tests")}
    for name, (path, a) in sorted(asmdefs.items()):
        if not name.startswith("FluffyCore."):
            errors.append("%s: core asmdef name must start with FluffyCore." % path)
        if not a.get("autoReferenced", True) and not name.endswith(".Tests"):
            errors.append("%s: core asmdef must stay autoReferenced" % name)
        for r in a.get("references", []):
            if r.startswith("FluffyCore.") or r in ALLOWED_EXTERNAL or r.startswith("UnityEngine.") or r.startswith("UnityEditor."):
                continue
            errors.append("%s references %s: only core and engine/package assemblies are allowed" % (name, r))
    # cycle check
    graph = {n: [r for r in asmdefs[n][1].get("references", []) if r in asmdefs] for n in asmdefs}
    state = {}

    def visit(n, stack):
        if state.get(n) == 1:
            errors.append("cycle: " + " -> ".join(stack + [n]))
            return
        if state.get(n) == 2:
            return
        state[n] = 1
        for m in graph[n]:
            visit(m, stack + [n])
        state[n] = 2

    for n in graph:
        visit(n, [])
    # source namespaces
    declared = set()
    uses = []
    for d, _, files in os.walk(ROOT):
        for f in files:
            if not f.endswith(".cs"):
                continue
            p = os.path.join(d, f)
            if os.sep + "Tests" + os.sep in p:
                continue
            with open(p, encoding="utf-8-sig") as fh:
                text = fh.read()
            for m in re.finditer(r"^\s*namespace\s+([\w.]+)", text, re.M):
                declared.add(m.group(1))
            for m in re.finditer(r"^\s*using\s+(FluffyClimbers\.[\w.]+)\s*;", text, re.M):
                uses.append((p, m.group(1)))
    for p, ns in uses:
        if ns not in declared:
            errors.append("%s: using %s, a namespace no core file declares (game dependency)" % (p, ns))
    if errors:
        print("CORE DEPENDENCY CHECK FAILED")
        for e in errors:
            print("  " + e)
        return 1
    print("core ok: %d assemblies (%s), no game dependency" % (len(core_names), ", ".join(sorted(core_names))))
    return 0


if __name__ == "__main__":
    sys.exit(main())
