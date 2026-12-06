"""
CRIMESIGHT Revival - Discord: your status and invites.

The launcher stays connected to the Discord app on this PC (a named pipe on Windows, a socket on Linux) while it
runs: no sign-in and nothing sent anywhere else. If Discord isn't running it tries again now and then.
- Status: while the game is open from the launcher, what you are doing ("In a match · Turn 3 of 10"). Never the
  roles: who plays whom is the game's secret, and friends watching your status may be in the same match.
- Invites: while your room waits for players, the status carries a join code (join_secret: the server's addresses,
  room, password and your name; Discord only hands it to whoever you invite). Discord then offers "Invite to CRIMESIGHT Revival"
  in its chats; when a friend accepts, their launcher gets the code (on_join) and takes them to your room.

Everything belongs to the project's Discord app (APP_ID): its name is the game's name Discord shows.
"""
import json, logging, os, select, socket, struct, sys, threading, time, uuid

log = logging.getLogger("crimesight")

APP_ID = "1578688097477206116"
RETRY = 15                       # seconds between attempts to reach Discord when it isn't there
OP_HANDSHAKE, OP_FRAME, OP_CLOSE = 0, 1, 2
SECRET_MAX = 128                 # Discord's limit for a join code
SECRET_VERSION = "csr1"


# ------------------------------------------------------------ join codes
def local_only(address):
    """An address that only reaches this PC (127.0.0.1, localhost): a friend's launcher would look on their own PC."""
    host = str(address).strip().split("://")[-1].split("/")[0]
    host = host[1:host.index("]")] if host.startswith("[") and "]" in host else host.rsplit(":", 1)[0]
    return host.lower() in ("localhost", "::1") or host.startswith("127.")


def join_secret(addresses, room, password="", inviter=""):
    """The join code of your room: every address friends may reach you at, best first (your friend's launcher uses
    the first one that answers), as many as fit in Discord's limit. "" if there is none."""
    inviter = str(inviter or "").replace("|", " ")[:32]
    fit = []
    for addr in addresses:
        addr = str(addr).strip()
        if not addr or local_only(addr) or "," in addr or addr in fit:
            continue
        s = "|".join([SECRET_VERSION, str(room), inviter, ",".join(fit + [addr]), str(password or "")])
        if len(s.encode("utf-8")) <= SECRET_MAX:
            fit.append(addr)
    if not fit:
        return ""
    return "|".join([SECRET_VERSION, str(room), inviter, ",".join(fit), str(password or "")])


def parse_secret(secret):
    """{"room", "inviter", "addresses", "password"} or None (not one of ours)."""
    parts = str(secret or "").split("|", 4)
    if len(parts) != 5 or parts[0] != SECRET_VERSION or not parts[1]:
        return None
    addresses = [a for a in parts[3].split(",") if a]
    if not addresses:
        return None
    return {"room": parts[1], "inviter": parts[2], "addresses": addresses, "password": parts[4]}


# ------------------------------------------------------------ the connection
def _candidates():
    """Where the Discord app listens (discord-ipc-0..9; the first one that answers is used)."""
    if sys.platform == "win32":
        return [r"\\.\pipe\discord-ipc-%d" % i for i in range(10)]
    dirs = [os.environ.get(k) for k in ("XDG_RUNTIME_DIR", "TMPDIR", "TMP", "TEMP")] + ["/tmp"]
    out = []
    for d in filter(None, dirs):
        for sub in ("", "app/com.discordapp.Discord", "snap.discord", ".flatpak/com.discordapp.Discord/xdg-run"):
            out += [os.path.join(d, sub, "discord-ipc-%d" % i) for i in range(10)]
    return out


class _Pipe:
    """One connection to the Discord app. ready() says, without waiting, whether Discord has sent something: one
    thread both sends and listens (on Windows a read that waits would hold up the writes)."""

    def __init__(self, path):
        if sys.platform == "win32":
            import ctypes, msvcrt
            self.f = open(path, "r+b", buffering=0)
            self.sock = None
            self._k32 = ctypes.windll.kernel32
            self._handle = msvcrt.get_osfhandle(self.f.fileno())
            self._ctypes = ctypes
        else:
            self.sock = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
            self.sock.settimeout(5)
            self.sock.connect(path)
            self.f = None

    def send(self, op, data):
        body = json.dumps(data).encode("utf-8")
        frame = struct.pack("<II", op, len(body)) + body
        if self.f:
            self.f.write(frame)
        else:
            self.sock.sendall(frame)

    def ready(self):
        if self.f:
            avail = self._ctypes.c_ulong(0)
            if not self._k32.PeekNamedPipe(self._handle, None, 0, None, self._ctypes.byref(avail), None):
                raise OSError("Discord closed the connection")
            return avail.value > 0
        return bool(select.select([self.sock], [], [], 0)[0])

    def _read(self, n):
        buf = b""
        while len(buf) < n:
            part = self.f.read(n - len(buf)) if self.f else self.sock.recv(n - len(buf))
            if not part:
                raise OSError("Discord closed the connection")
            buf += part
        return buf

    def recv(self):
        op, size = struct.unpack("<II", self._read(8))
        return op, json.loads(self._read(size).decode("utf-8"))

    def close(self):
        try:
            if self.f:
                self.f.close()
            else:
                self.sock.close()
        except OSError:
            pass


def _connect(app_id):
    for path in _candidates():
        if sys.platform != "win32" and not os.path.exists(path):
            continue
        try:
            pipe = _Pipe(path)
        except OSError:
            continue
        try:
            pipe.send(OP_HANDSHAKE, {"v": 1, "client_id": app_id})
            op, data = pipe.recv()
            if op == OP_FRAME and data.get("evt") == "READY":
                return pipe
            log.warning("Discord: Discord said no (%s)", data.get("message") or data)
        except (OSError, ValueError, struct.error):
            pass
        pipe.close()
    return None


class Discord:
    """The launcher's connection to Discord, in its own thread (Discord may be slow or missing). set() changes your
    status; on_join(code) is called when you accept an invite (or someone's "Ask to Join" is accepted for you)."""

    def __init__(self, app_id=APP_ID):
        self.app_id = app_id
        self.lock = threading.Lock()
        self.wanted = None             # the activity to show (None: none)
        self.on_join = None
        self.thread = None
        self.stopping = False

    def start(self, on_join=None):
        """Connects (and keeps reconnecting) while the launcher runs, to hear about invites you accept."""
        if on_join is not None:
            self.on_join = on_join
        with self.lock:
            if self.thread is None:
                self.thread = threading.Thread(target=self._run, daemon=True)
                self.thread.start()

    def set(self, activity):
        with self.lock:
            self.wanted = activity
        self.start()

    def clear(self):
        self.set(None)

    def _run(self):
        pipe, shown, last_try = None, None, 0.0
        while not self.stopping:
            if pipe is None:
                if time.time() - last_try < RETRY:
                    time.sleep(0.5)
                    continue
                last_try = time.time()
                pipe = _connect(self.app_id)
                if pipe is None:
                    continue
                shown = None
                try:
                    pipe.send(OP_FRAME, {"cmd": "SUBSCRIBE", "evt": "ACTIVITY_JOIN", "nonce": uuid.uuid4().hex,
                                         "args": {}})
                except OSError:
                    pipe.close()
                    pipe = None
                    continue
                log.info("Discord: connected")
            try:
                with self.lock:
                    want = self.wanted
                if want != shown:
                    pipe.send(OP_FRAME, {"cmd": "SET_ACTIVITY", "nonce": uuid.uuid4().hex,
                                         "args": {"pid": os.getpid(), "activity": want}})
                    shown = want
                while pipe.ready():
                    self._got(*pipe.recv())
            except (OSError, ValueError, struct.error):
                pipe.close()
                pipe, shown = None, None
                log.info("Discord: disconnected")
                continue
            time.sleep(0.3)

    def _got(self, op, data):
        if op == OP_CLOSE:
            raise OSError(data.get("message", "closed"))
        evt = data.get("evt")
        if evt == "ERROR":
            log.warning("Discord: %s failed: %s", data.get("cmd"), (data.get("data") or {}).get("message", data))
        elif evt == "ACTIVITY_JOIN":
            secret = (data.get("data") or {}).get("secret", "")
            log.info("Discord: invite accepted")
            if self.on_join:
                try:
                    self.on_join(secret)
                except Exception:  # noqa: BLE001
                    log.exception("Discord: could not follow the invite")


PRESENCE = Discord()


# ------------------------------------------------------------ Discord can open the launcher
def register(command):
    """Tells Discord how to open the launcher, so accepting an invite works with the launcher closed (Discord opens
    it, then hands it the invite). Windows only; elsewhere the launcher has to be open."""
    if sys.platform != "win32":
        return
    try:
        import winreg
        key = r"Software\Classes\discord-" + APP_ID
        with winreg.CreateKey(winreg.HKEY_CURRENT_USER, key) as k:
            winreg.SetValueEx(k, None, 0, winreg.REG_SZ, "URL:Run game " + APP_ID + " protocol")
            winreg.SetValueEx(k, "URL Protocol", 0, winreg.REG_SZ, "")
        with winreg.CreateKey(winreg.HKEY_CURRENT_USER, key + r"\shell\open\command") as k:
            winreg.SetValueEx(k, None, 0, winreg.REG_SZ, command)
    except OSError as e:
        log.warning("Discord: could not register the launcher: %s", e)
