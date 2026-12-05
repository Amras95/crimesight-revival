"""
Discord pings for async matches.

Players link their Discord account from the launcher (Custom server > Link Discord: Discord's own sign-in page,
"identify" only). The server then @mentions them in one channel, through that channel's webhook, when an async
match waits for them while they are away, and with the result when one ends: one message per match, naming its
players (whoever hasn't linked by their name in the match, without a ping). Players who haven't linked get no pings.

The settings are a JSON file kept on the server, never in the repository (server.py --discord FILE or CSR_DISCORD):
    {"webhook": "https://discord.com/api/webhooks/...", "client_id": "...", "client_secret": "..."}
"""
import asyncio, json, logging, time

import aiohttp

log = logging.getLogger("crimesight")

API = "https://discord.com/api/v10"
PING_AFTER = 5 * 60         # a phase must wait this long for someone before they are pinged (they may be playing)
REMIND_UNDER = 24 * 3600    # one more ping when less than this is left


def load(path):
    """The settings, or None (no file given, or it lacks something: Discord stays off)."""
    if not path:
        return None
    with open(path, encoding="utf-8") as f:
        cfg = json.load(f)
    missing = [k for k in ("webhook", "client_id", "client_secret") if not cfg.get(k)]
    if missing:
        raise SystemExit(f"{path}: missing {', '.join(missing)}")
    return {k: str(cfg[k]) for k in ("webhook", "client_id", "client_secret")}


class Discord:
    def __init__(self, cfg, store):
        self.cfg = cfg
        self.store = store
        self.pinged = {}        # (room id, player id) -> (async_since of the phase, reminded)

    @property
    def client_id(self):
        return self.cfg["client_id"]

    # ---------------------------------------------------------------- linking (launcher)
    async def link(self, pid, code, redirect_uri):
        """Discord's sign-in code -> the player's Discord account, saved with their profile. Returns its name."""
        form = {"grant_type": "authorization_code", "code": code, "redirect_uri": redirect_uri,
                "client_id": self.cfg["client_id"], "client_secret": self.cfg["client_secret"]}
        async with aiohttp.ClientSession(timeout=aiohttp.ClientTimeout(total=15)) as http:
            async with http.post(API + "/oauth2/token", data=form) as r:
                tok = await r.json(content_type=None)
                if r.status != 200 or "access_token" not in tok:
                    raise ValueError(tok.get("error_description") or tok.get("error") or f"HTTP {r.status}")
            async with http.get(API + "/users/@me",
                                headers={"Authorization": "Bearer " + tok["access_token"]}) as r:
                me = await r.json(content_type=None)
                if r.status != 200 or "id" not in me:
                    raise ValueError(f"HTTP {r.status}")
        name = me.get("global_name") or me.get("username") or me["id"]
        self.store.user(pid)["discord"] = {"id": str(me["id"]), "name": name}
        self.store.save()
        log.info("Discord linked: %s -> %s", self.store.user(pid).get("name") or pid, name)
        return name

    def unlink(self, pid):
        if self.store.user(pid).pop("discord", None) is not None:
            self.store.save()

    def linked(self, pid):
        """The Discord name linked to that player, or None."""
        d = self.store.db["users"].get(pid, {}).get("discord")     # (no new profile for someone just asking)
        return d["name"] if d else None

    # ---------------------------------------------------------------- pings
    def _who(self, room, pids, ids):
        """Those players as one phrase ("@A, @B and C"): an @mention for whoever linked Discord (their id goes in
        ids), the name in the match for the others (AIs included)."""
        names = []
        for pid in pids:
            d = self.store.db["users"].get(pid, {}).get("discord") if not room.members[pid].get("bot") else None
            if d:
                ids.append(d["id"])
                names.append(f"<@{d['id']}>")
            else:
                names.append(_plain(room.members[pid].get("name") or "?"))
        return names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1]

    def post(self, text, ids):
        """Sends one message to the channel (in the background) if it mentions someone who linked Discord: only
        they get pinged."""
        if ids:
            asyncio.ensure_future(self._send(text, sorted(set(ids))))

    async def _send(self, content, ids):
        body = {"content": content, "allowed_mentions": {"users": ids}}
        try:
            async with aiohttp.ClientSession(timeout=aiohttp.ClientTimeout(total=15)) as http:
                async with http.post(self.cfg["webhook"], json=body) as r:
                    if r.status >= 300:
                        log.warning("Discord ping failed: HTTP %s %s", r.status, (await r.text())[:200])
        except Exception as e:  # noqa: BLE001 - a ping must never break a match
            log.warning("Discord ping failed: %s", e)

    def check(self, hub, room):
        """Called every ASYNC_CHECK for an async match in progress: one message for whoever it waits for and isn't
        there, once per phase (after PING_AFTER), and once more when less than REMIND_UNDER is left."""
        if time.time() - room.async_since < PING_AFTER:
            return
        left = hub.async_left(room)
        due = {}
        for pid in room.seated():
            if pid in room.sessions or room.async_status(pid) != "your_turn":     # (catching up too)
                continue
            since, reminded = self.pinged.get((room.id, pid), (None, False))
            if since != room.async_since:
                due[pid] = ""
            elif not reminded and left < REMIND_UNDER:
                due[pid] = "still "
            else:
                continue
            self.pinged[(room.id, pid)] = (room.async_since, left < REMIND_UNDER)
        if not due:
            return
        ids = []
        who = self._who(room, list(due), ids)
        turn = "Still your turn" if all(due.values()) else "Your turn"
        self.post(f"{turn} in async match {room.id}: {who} ({duration(left)} left)", ids)

    def result(self, room, outcomes, reason):
        """An async match ended. outcomes: player id -> "win", "lose", "abandon", "draw" or "none" (AIs included);
        reason: "deadline", "abandon" (a side surrendered or left), "kill" or "deduction"."""
        for key in [k for k in self.pinged if k[0] == room.id]:
            self.pinged.pop(key, None)
        ids = []
        won = [p for p, o in outcomes.items() if o == "win"]
        lost = [p for p, o in outcomes.items() if o in ("lose", "abandon")]
        drew = [p for p, o in outcomes.items() if o == "draw"]
        match = f"Async match {room.id}:"
        if not won and not lost and not drew:
            text = f"{match} no result, {self._who(room, list(outcomes), ids)} ran out of time"
        elif won and lost:
            winners, losers = self._who(room, won, ids), self._who(room, lost, ids)
            if reason == "deadline":
                text = f"{match} {winners} won, {losers} ran out of time"
            elif reason == "abandon":
                text = f"{match} {winners} won, {losers} surrendered"
            else:
                text = f"{match} {winners} won vs {losers}"
            if drew:
                text += f", {self._who(room, drew, ids)} drew"
        else:
            sherlock = [p for p in outcomes if room.side(p) == "sherlock"]
            moriarty = [p for p in outcomes if room.side(p) != "sherlock"]
            text = f"{match} draw, {self._who(room, sherlock, ids)} vs {self._who(room, moriarty, ids)}"
        self.post(text, ids)


def _plain(name):
    """A name as plain text in Discord (no formatting from its characters)."""
    return "".join("\\" + c if c in "\\*_~`|>#[]" else c for c in name)


def duration(seconds):
    """Like the plugin's room list: "2d 5h", or "5h" under a day (at least 1h)."""
    h = max(1, int(seconds) // 3600)
    return f"{h // 24}d {h % 24}h" if h >= 24 else f"{h}h"

