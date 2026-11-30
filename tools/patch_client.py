#!/usr/bin/env python3
"""
CRIMESIGHT Revival - client patcher.

Replaces the address of the official server (now closed) inside
CrimeSight_Data/il2cpp_data/Metadata/global-metadata.dat with a
community server's. Keeps a copy of the original and can be reverted.

Usage:
  python patch_client.py "<game folder>"                      -> http://127.0.0.1:18080
  python patch_client.py "<game folder>" --url http://192.168.1.50:18080   (no length limit)
  python patch_client.py "<game folder>" --restore
"""
import argparse, os, shutil, struct, sys

# Errors the launcher shows go out in the player's language (launcher/i18n.py; English when run on its own)
try:
    from i18n import t
except ImportError:
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "launcher"))
    from i18n import t  # noqa: E402

ORIGINAL = "https://cott-game.cs.konami.net"
META_REL = os.path.join("CrimeSight_Data", "il2cpp_data", "Metadata", "global-metadata.dat")
SANITY = 0xFAB11BAF


def literal_table(buf):
    sanity, version = struct.unpack_from("<Ii", buf, 0)
    if sanity != SANITY:
        raise ValueError(t("err_game_version"))   # global-metadata.dat with an unknown header
    lit_off, lit_size, data_off, data_size = struct.unpack_from("<iiii", buf, 8)
    return version, lit_off, lit_size // 8, data_off


def find_server_literal(buf, candidates):
    version, lit_off, count, data_off = literal_table(buf)
    for i in range(count):
        length, idx = struct.unpack_from("<Ii", buf, lit_off + i * 8)
        s = bytes(buf[data_off + idx:data_off + idx + length])
        if s.startswith(b"https://cott-game.") or s in candidates:
            return lit_off + i * 8, data_off + idx, length, s.decode("utf-8", "replace")
    return None


def patch(game_dir, url="http://127.0.0.1:18080"):
    """Points the game at 'url'. Returns a text with what was done. Raises ValueError if something fails."""
    meta = os.path.join(game_dir, META_REL)
    backup = meta + ".original"
    if not os.path.isfile(meta):
        raise ValueError(t("err_game_file_missing", path=meta))
    url = url.rstrip("/")
    if not url.startswith(("http://", "https://")):
        raise ValueError(t("err_url_scheme"))
    if not os.path.isfile(backup):
        shutil.copy2(meta, backup)
    # We always start from the original: the server can be changed as many times as wanted.
    buf = bytearray(open(backup, "rb").read())
    hit = find_server_literal(buf, {ORIGINAL.encode()})
    if not hit:
        raise ValueError(t("err_game_version"))   # the official server address isn't in the file
    entry_pos, data_pos, old_len, old = hit
    new = url.encode()
    if len(new) <= old_len:
        buf[data_pos:data_pos + old_len] = new + b"\x00" * (old_len - len(new))
        struct.pack_into("<I", buf, entry_pos, len(new))
    else:
        # Address longer than the original: it is appended at the end of the file and pointed to there.
        # (IL2CPP reads the strings as file_base + strings_start + index.)
        _, _, _, data_off = literal_table(buf)
        while len(buf) % 8:
            buf.append(0)
        idx = len(buf) - data_off
        buf += new + b"\x00"
        struct.pack_into("<Ii", buf, entry_pos, len(new), idx)
    open(meta, "wb").write(buf)
    return f"{old}  ->  {url}"


def restore(game_dir):
    meta = os.path.join(game_dir, META_REL)
    backup = meta + ".original"
    if not os.path.isfile(backup):
        return False
    shutil.copy2(backup, meta)
    return True


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("game_dir")
    ap.add_argument("--url", default="http://127.0.0.1:18080")
    ap.add_argument("--restore", action="store_true")
    a = ap.parse_args()
    if a.restore:
        print("Original file restored." if restore(a.game_dir) else "The game does not look patched.")
        return
    try:
        print("Patched:", patch(a.game_dir, a.url))
    except ValueError as e:
        sys.exit(str(e))


if __name__ == "__main__":
    main()
