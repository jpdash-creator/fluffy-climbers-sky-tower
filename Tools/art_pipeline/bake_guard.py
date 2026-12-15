"""Guard for every baker that writes SHIPPED art (Assets/Art, Assets/Resources/Art). Stdlib only.

Why: several bakers write the same kind folders (for example bake_region3_fc6_platforms.py and bake_fc9_platforms.py both write moonjellychain;
bake_region3_new_platforms.py would restore the tall clam shell pieces that patch_clam_widths.py shortened). Running an old baker by accident
silently undoes shipped art. Which script owns which picture family: BAKE_MANIFEST.md and bake_manifest.py (same folder).

Use, as the last lines of a baker:

    if __name__ == "__main__":
        import bake_guard
        bake_guard.require_ack(__file__)
        main()

Without the flag the script prints the owner of its pictures and exits with code 2 BEFORE it touches any file. With the flag it runs exactly as before
(the flag is removed from sys.argv, so positional arguments keep their places).
"""
import os
import sys

FLAG = "--i-know-this-overwrites-shipped-art"


def require_ack(script, safe=False):
    """Exit unless FLAG is on the command line. safe=True (a baker that was told to write review copies elsewhere) skips the check."""
    acked = FLAG in sys.argv
    while FLAG in sys.argv:
        sys.argv.remove(FLAG)
    if acked or safe:
        return
    name = os.path.basename(script)
    sys.stderr.write(
        "REFUSED: %s overwrites shipped art in Assets/ and is not run by accident.\n"
        "  Check Tools/art_pipeline/BAKE_MANIFEST.md (python Tools/art_pipeline/bake_manifest.py --owner %s) to see what it owns\n"
        "  and whether a later script or patch has to be run again afterwards.\n"
        "  To run it on purpose, add  %s  to the command line.\n" % (name, name, FLAG))
    sys.exit(2)
