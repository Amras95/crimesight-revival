"""
Posts a release's changes to the Discord updates channel, so players read them there in full.

  python tools/discord_release.py <notes file> <version> <release url>

The webhook URL comes from the DISCORD_UPDATES_WEBHOOK environment variable (a repository secret): without it,
nothing is posted. Only releases whose notes come from CHANGELOG.md (with its "### language" sections) are posted;
one whose notes are just a commit message is skipped. Each language is its own box (embed); the download line and
the SHA-256 stay on GitHub.
"""
import json, os, sys, urllib.request

MAX_DESC = 4096      # Discord: characters in one embed's text
MAX_TOTAL = 6000     # Discord: characters in all of one message's embeds


def sections(notes):
    """[(language, text)] of the notes' changes ("### English" ...); [] if they have none."""
    a, b = notes.find("<!-- changes -->"), notes.find("<!-- /changes -->")
    if a < 0 or b < a:
        return []
    out = []
    for ln in notes[a + len("<!-- changes -->"):b].replace("\r\n", "\n").split("\n"):
        if ln.startswith("### "):
            out.append([ln[4:].strip(), []])
        elif out:
            out[-1][1].append(ln)
    return [(lang, "\n".join(lines).strip()) for lang, lines in out if "\n".join(lines).strip()]


def _fit(text, room, url):
    """The text cut at a whole line to fit, ending with a link to the rest."""
    if len(text) <= room:
        return text
    more = "\n…\n" + url
    lines, out = text.split("\n"), ""
    for ln in lines:
        if len(out) + len(ln) + 1 + len(more) > room:
            break
        out += ln + "\n"
    return out.rstrip() + more


def messages(notes, version, url):
    """The webhook messages for these notes: one, or one per language if together they are too long."""
    embeds = []
    for i, (lang, text) in enumerate(sections(notes)):
        head = "**%s**\n\n" % lang
        e = {"description": head + _fit(text, MAX_DESC - len(head), url)}
        if i == 0:
            e.update(title="CRIMESIGHT Revival " + version, url=url)
        embeds.append(e)
    if not embeds:
        return []
    size = sum(len(e["description"]) + len(e.get("title", "")) for e in embeds)
    groups = [embeds] if size <= MAX_TOTAL else [[e] for e in embeds]
    return [{"embeds": g, "allowed_mentions": {"parse": []}} for g in groups]


def post(webhook, body):
    req = urllib.request.Request(webhook, data=json.dumps(body).encode(), method="POST",
                                 headers={"Content-Type": "application/json",
                                          "User-Agent": "CrimeSightRevival-release (GitHub Actions)"})
    with urllib.request.urlopen(req, timeout=30) as r:
        r.read()


if __name__ == "__main__":
    webhook = os.environ.get("DISCORD_UPDATES_WEBHOOK", "").strip()
    if not webhook:
        print("No DISCORD_UPDATES_WEBHOOK: nothing posted")
        sys.exit(0)
    notes_file, version, url = sys.argv[1:4]
    with open(notes_file, encoding="utf-8") as f:
        msgs = messages(f.read(), version, url)
    if not msgs:
        print("These notes have no changelog: nothing posted")
    for m in msgs:
        post(webhook, m)
    print("Posted to Discord: %d message(s)" % len(msgs))
