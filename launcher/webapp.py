"""
CRIMESIGHT Revival - launcher with a graphical interface (HTML with pywebview / WebView2).

On Windows it runs in its own window; on Linux / Steam Deck the same interface opens in the
browser (browserui.py). If none of that works, the simple interface opens (app.py).
This project only offers the tool; it doesn't run or host servers.
"""
import json, logging, os, re, sys, threading, time, traceback, webbrowser

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import core  # noqa: E402
import art  # noqa: E402
import discordrpc  # noqa: E402
import i18n  # noqa: E402
import sessions  # noqa: E402
import updater  # noqa: E402
from i18n import t  # noqa: E402
from version import VERSION  # noqa: E402

KOFI = "https://ko-fi.com/amrasmithandir95"
SAVE_FILTER = "CRIMESIGHT Revival (*.csrsave)"
STAGE_FILTER = "CRIMESIGHT Revival (*.csrstage)"
ALL_FILTER = "All files (*.*)"
IMAGE_FILTER = "Images (*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp)"
EXE_FILTER = "Executable (*.exe)"
# pywebview dialog types (the same in 5.x and 6.x; the old names are deprecated)
DIALOGS = {"OPEN_DIALOG": 10, "FOLDER_DIALOG": 20, "SAVE_DIALOG": 30}

UI_DIR = os.path.join(getattr(sys, "_MEIPASS", HERE), "ui")
_window = None
_browser = False          # Linux / Steam Deck: the interface goes in the browser


def js(fn, *args):
    if _browser:
        import browserui
        browserui.push(fn, *args)
        return
    if _window is not None:
        try:
            _window.evaluate_js(f"ui.{fn}({','.join(json.dumps(a, ensure_ascii=False) for a in args)})")
        except Exception:  # noqa: BLE001
            pass


class Api:
    """Methods the interface calls with window.pywebview.api.<method>()."""

    def __init__(self):
        self._cfg = core.load_config()
        self._steam = (None, "")
        self._busy = False
        self._cancel = False
        self._reopen = False
        self._mods_answer = None
        self._mods_event = threading.Event()
        self._update = None
        self._bep_lock = threading.Lock()
        self._bep_thread = None
        self._discord_busy = False
        self._session_url = None        # the server of the session going on (Join a friend / a server)
        self._invited = False           # this session follows a Discord invite: the room's mods are downloaded unasked

    # ---------------------------------------------------------------- state
    def init(self):
        imported = core.import_old_data()
        self._steam = core.steam_account()
        if not core.is_game_dir(self._cfg.get("game_dir")):
            self._cfg["game_dir"] = core.find_game()
            core.save_config(self._cfg)
        gd = self._cfg.get("game_dir")
        self._update_lang()
        discordrpc.register(_launch_command())        # Discord can open the launcher to follow an invite
        discordrpc.PRESENCE.start(self._discord_join)
        self._check_update()
        self._watch_updates()
        try:
            core.mods_dir()               # the mods folder already prepared from the start
            core.models_dir()             # and the READMEs of its folders, in the launcher's language
            core.cursor_dir()
        except OSError:
            pass
        if gd and not art.ready(core.app_dir()):
            js("loading", t("loading_art"))
            try:
                art.extract(gd, core.app_dir())
            except Exception:  # noqa: BLE001
                logging.getLogger("crimesight").exception("Could not extract the artwork")
        notice = t("notice_imported") if imported else None
        try:
            added = core.backup_now(self._cfg, self._steam[0])
            if added:
                notice = t("backup_restored", n=added)
        except ValueError as e:
            notice = str(e)
        except Exception:  # noqa: BLE001
            logging.getLogger("crimesight").exception("Automatic backup at startup failed")
        state = self._state()
        if notice:
            state["notice"] = notice
        if self._update:
            state["update"] = self._update_info()
        if _browser:        # the "loading" notices arrive another way and can overtake this reply
            js("loading", None)
        self._bep_auto()
        self._refresh_servers()
        return state

    def _refresh_servers(self):
        """Gets the community servers from GitHub in the background; the list updates if it changed."""
        def run():
            new = core.fetch_public_servers()
            if new is None or new == self._cfg.get("public_servers"):
                return
            self._cfg["public_servers"] = new
            core.save_config(self._cfg)
            js("state", self._state(with_art=False))
        threading.Thread(target=run, daemon=True).start()

    def _check_update(self):
        """Checks whether there is a new launcher version. It doesn't install itself: it is offered with its release notes."""
        updater.cleanup_old()
        try:
            self._update = updater.check(i18n.get_lang())
        except Exception:  # noqa: BLE001
            self._update = None

    def _update_info(self):
        u = self._update
        return {"version": u["version"], "current": VERSION, "notes": u["notes"],
                "skipped": self._cfg.get("update_skipped") == u["version"]}

    def _watch_updates(self, every=30 * 60):
        """With the launcher open it checks again every half hour: if a new version comes out, the
        bell appears (without opening any window, since a match may be under way)."""
        if getattr(self, "_watching", False) or not updater.frozen():
            return
        self._watching = True

        def loop():
            while True:
                time.sleep(every)
                try:
                    new = updater.check(i18n.get_lang())
                except Exception:  # noqa: BLE001
                    new = None
                if new and (not self._update or new["version"] != self._update["version"]):
                    self._update = new
                    js("update", self._update_info())
        threading.Thread(target=loop, daemon=True).start()

    def update_apply(self, force=False):
        """The player accepts the update: it is downloaded, installed and the launcher reopens.
        If there is a session, the game or another launcher open, it asks first; on confirming everything
        closes (the session ends as when pressing "End session") and it updates."""
        upd = self._update
        if not upd:
            return {"error": t("update_failed", err="-")}
        need_close = self._busy or core.game_running() or bool(core.other_launchers())
        if need_close and not force:
            return {"confirm": t("update_confirm_close")}

        def run():
            if need_close:
                js("loading", t("update_closing"))
                core.close_game()
                if self._busy:
                    self.stop()
                    t0 = time.time()
                    while self._busy and time.time() - t0 < 40:
                        time.sleep(0.5)
                core.close_other_launchers()
            js("loading", t("updating", v=upd["version"]))
            try:
                updater.apply(upd, progress=lambda pct: js("loading", t("updating", v=upd["version"]) + f"  {pct}%"))
            except Exception as e:  # noqa: BLE001
                logging.getLogger("crimesight").warning("Update failed: %s", e)
                js("loading", None)
                js("error", t("update_failed", err=e))
        threading.Thread(target=run, daemon=True).start()
        return {"ok": True}

    def update_later(self):
        """"Not now": that version isn't offered again by itself (the notice stays next to the version number)."""
        if self._update:
            self._cfg["update_skipped"] = self._update["version"]
            core.save_config(self._cfg)
        return {"ok": True}

    def _update_lang(self):
        i18n.set_lang(core.game_language(self._cfg.get("game_dir"), self._steam[0]))

    def _state(self, with_art=True):
        sid, name = self._steam
        st = {"account": name or (sid and f"Steam {sid}") or "", "steam_id": sid,
              "record": core.local_record(sid) if sid else {},
              "game_dir": self._cfg.get("game_dir"), "servers": core.server_list(self._cfg),
              "port": self._cfg.get("port", core.DEFAULT_PORT), "last_friend": self._cfg.get("last_friend", ""),
              "lang": i18n.get_lang(), "i18n": i18n.table(), "version": VERSION, "kofi": KOFI,
              "backup_dir": self._cfg.get("backup_dir", "")}
        if with_art:
            st["art"] = art.data_urls(core.app_dir())
        return st

    # ---------------------------------------------------------------- sessions
    def start(self, mode, args):
        if self._busy:
            return {"error": t("err_busy")}
        gd = self._cfg.get("game_dir")
        if not gd:
            return {"error": t("err_no_game")}
        if not self._steam[0]:
            self._steam = core.steam_account()
            if not self._steam[0]:
                return {"error": t("err_no_steam")}
        args = args or {}
        if mode in ("join", "server") and not (args.get("address") or "").strip():
            return {"error": t("err_no_address")}
        self._busy, self._cancel = True, False
        self._invited = bool(args.get("invited"))
        js("busy", True, t("title_" + mode))
        threading.Thread(target=self._run, args=(mode, args), daemon=True).start()
        return {"ok": True}

    def _run(self, mode, args):
        self._mode = mode
        self._session_url = core.normalize_address(args.get("address", "")) if mode in ("join", "server") else None
        try:
            core.ensure_keys(self._cfg["game_dir"])
            self._bep_ready()
            if mode == "solo":
                sessions.solo(self, self._cfg)
            elif mode == "host":
                sessions.host(self, self._cfg, args.get("port"))
            else:
                sessions.join(self, self._cfg, self._steam[0], args.get("address", ""), args.get("password", ""))
        except ValueError as e:
            self.log(f"✗ {e}", "err")
            js("error", str(e))
        except Exception as e:  # noqa: BLE001
            self.log("✗ " + t("err_unexpected", err="".join(traceback.format_exception_only(type(e), e)).strip()), "err")
            logging.getLogger("crimesight").exception("Error in the session")
        finally:
            self._busy = False
            self._mode = None
            self._session_url = None
            self._invited = False
            self._auto_backup()
            self._update_lang()          # the game may have changed language during the match
            js("state", self._state(with_art=False))
            js("busy", False)

    def _discord_join(self, secret):
        """You accepted a Discord invite (discordrpc.py): to that server, and the game offers you the room. Already
        playing (a session, or the game open without the launcher), you're told to finish first; on that same
        server the game offers the room right away."""
        inv = discordrpc.parse_secret(secret)
        if not inv:
            logging.getLogger("crimesight").warning("Discord: an invite that isn't ours: %r", str(secret)[:40])
            return
        gd = self._cfg.get("game_dir")
        name = inv["inviter"] or "?"
        if self._busy or core.game_running():
            if self._busy and self._session_url in {core.normalize_address(a) for a in inv["addresses"]}:
                core.set_invite(gd, inv)            # already on that server: the game offers the room right away
                self.log(t("invite_room", name=name))
            else:
                js("error", t("invite_busy", name=name))
            return
        address = core.first_reachable(inv["addresses"])
        if not address:
            js("error", t("invite_unreachable", name=name))
            return
        if gd:
            core.set_invite(gd, inv)
        r = self.start("join", {"address": address, "password": inv["password"], "invited": True})
        if r.get("error"):
            if gd:
                core.set_invite(gd, None)
            js("error", r["error"])
        else:
            self.log(t("invite_joining", name=name))

    def _auto_backup(self):
        try:
            if core.backup_now(self._cfg, self._steam[0]) is not None:
                self.log(t("backup_saved"), "ok")
        except Exception as e:  # noqa: BLE001
            self.log(t("backup_failed", err=e), "err")

    def stop(self):
        self._cancel = True
        self.log(t("stopping"))

    def reopen(self):
        """The "Reopen game" button: your game closed mid-match and this server keeps your seat (sessions._while_kept)."""
        self._reopen = True

    def offer_reopen(self, on):
        self._reopen = False
        js("reopen", bool(on))

    def reopen_requested(self):
        asked, self._reopen = self._reopen, False
        return asked

    # sessions.py context
    def log(self, text, kind=None):
        js("log", text, kind)

    def set_address(self, addr):
        js("address", addr)

    def cancelled(self):
        return self._cancel

    # ---------------------------------------------------------------- helpers
    def copy(self, text):
        core.copy_to_clipboard(text or "")

    def open_url(self, url):
        if url.startswith(("https://github.com/", "https://x.com/", KOFI)):
            webbrowser.open(url)

    def pick_game(self):
        exe = self._dialog("OPEN_DIALOG", file_types=(EXE_FILTER, ALL_FILTER))
        if not exe:
            return None
        d = os.path.dirname(exe)
        if not core.is_game_dir(d):
            js("error", t("err_bad_folder"))
            return None
        self._cfg["game_dir"] = os.path.normpath(d)
        self._cfg["game_exe"] = os.path.normpath(exe)
        core.save_config(self._cfg)
        self._update_lang()
        if not art.ready(core.app_dir()):
            try:
                art.extract(self._cfg["game_dir"], core.app_dir())
            except Exception:  # noqa: BLE001
                pass
        self._bep_auto()
        return self._state()

    def restore(self):
        if self._busy:
            return t("err_finish_first")
        gd = self._cfg.get("game_dir")
        if not gd:
            return None
        return t("restored") if core.restore_game(gd) else t("already_original")

    # ---------------------------------------------------------------- progress
    def _dialog(self, kind, **kw):
        if _browser:
            import browserui
            return browserui.dialog(kind, save_filename=kw.get("save_filename"))
        res = _window.create_file_dialog(DIALOGS[kind], **kw)
        if not res:
            return None
        return res[0] if isinstance(res, (list, tuple)) else res

    def _need_account(self):
        if not self._steam[0]:
            self._steam = core.steam_account()
        if self._busy:
            return t("err_finish_first")
        if not self._steam[0]:
            return t("err_no_steam")
        return None

    def export_progress(self):
        err = self._need_account()
        if err:
            return {"msg": err}
        name = re.sub(r"[^\w.-]+", "_", self._steam[1] or "") or str(self._steam[0])
        path = self._dialog("SAVE_DIALOG", save_filename=f"CrimeSightRevival_{name}{core.SAVE_EXT}",
                            file_types=(SAVE_FILTER,))
        if not path:
            return None
        if not path.lower().endswith(core.SAVE_EXT):
            path += core.SAVE_EXT
        try:
            core.export_save(self._steam[0], path)
        except (OSError, ValueError) as e:
            return {"msg": t("err_save_write", err=e)}
        return {"msg": t("exported", path=path)}

    def import_progress(self):
        err = self._need_account()
        if err:
            return {"msg": err}
        path = self._dialog("OPEN_DIALOG", file_types=(SAVE_FILTER, ALL_FILTER))
        if not path:
            return None
        try:
            added = core.import_save(self._steam[0], path)
        except ValueError as e:
            return {"msg": str(e)}
        self._auto_backup()
        msg = t("imported", n=added) if added else t("import_nothing")
        return {"msg": msg, "state": self._state(with_art=False)}

    def reset_profile(self):
        """The "Reset profile" button (after its confirmation window): see core.reset_profile."""
        err = self._need_account()
        if err:
            return {"msg": err}
        # a running server or game would write the old profile back (it keeps its own copy in memory)
        if self._busy or core.game_running() or core.other_launchers():
            return {"msg": t("err_reset_busy")}
        try:
            res = core.reset_profile(self._cfg, self._steam[0])
        except (OSError, ValueError) as e:
            return {"msg": str(e)}
        msg = t("reset_done")
        if res["failed"]:
            msg += " " + t("reset_sync_failed", servers=", ".join(res["failed"]))
        logging.getLogger("crimesight").warning("Profile reset (servers notified: %s)", res["synced"])
        return {"msg": msg, "state": self._state(with_art=False)}

    def pick_backup(self):
        err = self._need_account()
        if err:
            return {"msg": err}
        folder = self._dialog("FOLDER_DIALOG")
        if not folder:
            return None
        self._cfg["backup_dir"] = os.path.normpath(folder)
        core.save_config(self._cfg)
        try:
            added = core.backup_now(self._cfg, self._steam[0])
        except (OSError, ValueError) as e:
            return {"msg": t("backup_failed", err=e), "state": self._state(with_art=False)}
        msg = t("backup_restored", n=added) if added else t("backup_set")
        return {"msg": msg, "state": self._state(with_art=False)}

    def clear_backup(self):
        self._cfg.pop("backup_dir", None)
        core.save_config(self._cfg)
        return {"msg": t("backup_removed"), "state": self._state(with_art=False)}

    # ---------------------------------------------------------------- appearance mods
    def mods_list(self):
        import base64
        out = []
        for m in core.my_mods(self._cfg):
            def thumbs(items, n):
                return ["data:image/png;base64," + base64.b64encode(it["png"]).decode() for it in items[:n]]
            out.append({"folder": os.path.basename(m["folder"]), "name": m["name"], "author": m["author"],
                        "stamps": len(m["stamps"]), "avatars": len(m["avatars"]),
                        "stamps_on": m["stamps_on"], "avatars_on": m["avatars_on"],
                        "errors": len(m["errors"]),
                        "thumbs": thumbs(m["stamps"] + m["avatars"], 5),
                        "stamp_thumbs": thumbs(m["stamps"], 12),     # tabs of the mods window
                        "avatar_thumbs": thumbs(m["avatars"], 12)})
        return {"dir": core.mods_dir(), "mods": out}

    def mods_stamps(self, folder):
        """A mod's stamps with their message, to edit them from the launcher."""
        import base64, modpack
        m = modpack.load_mod(core.mod_folder(folder))
        out = []
        for it in m["stamps"]:
            cur = it.get("text") or ""
            if isinstance(cur, dict):            # per-language texts set by hand in mod.json
                cur = cur.get(i18n.get_lang()) or next(iter(cur.values()), "")
            out.append({"key": it["key"], "text": cur, "means": it.get("means") or "",
                        "thumb": "data:image/png;base64," + base64.b64encode(it["png"]).decode()})
        return {"name": m["name"], "stamps": out}

    def mods_set_text(self, folder, key, text):
        import modpack
        try:
            return {"ok": True, "text": modpack.set_text(core.mod_folder(folder), key, text)}
        except (OSError, ValueError) as e:
            return {"error": str(e)}

    def mods_set_means(self, folder, key, value):
        """Which game stamp a stamp is equivalent to (so the AIs reply to it)."""
        import modpack
        try:
            return {"ok": True, "means": modpack.set_means(core.mod_folder(folder), key, value) or ""}
        except (OSError, ValueError) as e:
            return {"error": str(e)}

    def mods_toggle(self, kind, on):
        """The switch of your stamps or your avatars (Mods > Stamps / Avatars): the other kind and your models aren't
        affected. It applies from the next session, as before."""
        try:
            core.set_mod_kind(self._cfg, kind, bool(on))
        except ValueError as e:
            return {"error": str(e)}
        return True

    def mods_open(self):
        core.open_folder(core.mods_dir())

    def _cursor_apply(self):
        try:                                   # if the game is already open, it is applied live
            core.install_cursor(self._cfg.get("game_dir") or "")
        except (OSError, KeyError, TypeError):
            pass
        return core.cursor_state()

    def cursor_open(self):
        core.open_folder(core.cursor_dir())
        return self._cursor_apply()

    def cursor_state(self):
        return self._cursor_apply()

    def cursor_pick(self):
        path = self._dialog("OPEN_DIALOG", file_types=(IMAGE_FILTER, ALL_FILTER))
        if not path:
            return None
        if isinstance(path, (list, tuple)):
            path = path[0] if path else ""
        try:
            core.cursor_set_image(path)
        except ValueError as e:
            return {"error": str(e)}
        self._cfg["cursor_enabled"] = True
        core.save_config(self._cfg)
        return self._cursor_apply()

    def cursor_hotspot(self, mode):
        core.cursor_set_hotspot(mode)
        return self._cursor_apply()

    def cursor_toggle(self, on):
        self._cfg["cursor_enabled"] = bool(on)
        core.save_config(self._cfg)
        return self._cursor_apply()

    # hot reload (BepInEx): on by default. The launcher installs it by itself at startup, unless
    # the player removed it (bep_removed in the config, until they turn it on again).
    def _bep_wanted(self):
        gd = self._cfg.get("game_dir")
        return core.is_game_dir(gd) and not self._cfg.get("bep_removed") and not core.live_mode(gd)

    def _bep_auto(self):
        """When the launcher opens (or the game folder is chosen) it installs BepInEx if missing, without waiting.
        Not with the game open: it is tried when starting to play."""
        if not self._bep_wanted() or core.game_running():
            return
        if self._bep_thread is not None and self._bep_thread.is_alive():
            return
        self._bep_thread = threading.Thread(target=self._bep_install, args=(self._cfg["game_dir"],), daemon=True)
        self._bep_thread.start()

    def _bep_install(self, gd):
        """Installs BepInEx and records it in the log. If it fails, play goes on without it and it is retried later."""
        with self._bep_lock:
            if core.live_mode(gd):
                return
            self.log(t("bep_installing_log"))
            js("bepProgress", t("bep_installing_log"), None)      # notice with a bar in the main window
            try:
                core.install_bepinex(gd, progress=lambda pct: js("bepProgress", t("bep_installing", pct=pct), pct))
                self.log(t("bep_ready_log"), "ok")
                js("bepDone", t("bep_installed"))
            except ValueError as e:
                self.log(t("bep_failed_log", err=e), "err")
                js("bepDone", str(e), True)
            except Exception as e:  # noqa: BLE001
                logging.getLogger("crimesight").exception("Could not install BepInEx")
                self.log(t("bep_failed_log", err=t("err_unexpected", err=e)), "err")
                js("bepDone", t("err_unexpected", err=e), True)

    def _bep_ready(self):
        """Before opening the game: waits for the running install or tries it again."""
        th = self._bep_thread
        if th is not None and th.is_alive():
            self.log(t("bep_wait"))
            th.join()
        elif self._bep_wanted() and not core.game_running():
            self._bep_install(self._cfg["game_dir"])
        gd = self._cfg.get("game_dir")
        if not core.IS_WINDOWS and core.live_mode(gd) and core.linux_launch_option_ok() is not True:
            self.log(t("bep_linux_note", opt=core.LINUX_LAUNCH_OPTION), "err")

    def bep_state(self):
        st = core.bepinex_state(self._cfg.get("game_dir"))
        st["busy"] = self._busy
        if not core.IS_WINDOWS:          # Linux / Steam Deck: Proton needs a launch option
            st["linux"] = True
            st["launch_ok"] = core.linux_launch_option_ok()
            st["launch_option"] = core.LINUX_LAUNCH_OPTION
        return st

    def bep_install(self):
        gd = self._cfg.get("game_dir")
        if not gd:
            return {"error": t("err_no_game")}
        if self._bep_thread is not None and self._bep_thread.is_alive():
            return {"ok": True}                  # already installing: the notice comes when it finishes
        if self._busy or core.game_running():
            return {"error": t("bep_busy")}
        self._cfg.pop("bep_removed", None)   # it reinstalls itself
        core.save_config(self._cfg)
        self._bep_thread = threading.Thread(target=self._bep_install, args=(gd,), daemon=True)
        self._bep_thread.start()
        return {"ok": True}

    def bep_uninstall(self):
        gd = self._cfg.get("game_dir")
        if self._busy or core.game_running():
            return {"error": t("bep_busy")}
        if self._bep_thread is not None and self._bep_thread.is_alive():
            return {"error": t("bep_wait")}
        try:
            core.uninstall_bepinex(gd)
        except OSError as e:
            return {"error": t("err_unexpected", err=e)}
        self._cfg["bep_removed"] = True      # it doesn't install itself again until they turn it on
        core.save_config(self._cfg)
        return {"ok": True, "msg": t("bep_removed")}

    # ---------------------------------------------------------------- 3D models
    def models_state(self):
        gd = self._cfg.get("game_dir") or ""
        try:                                   # a re-exported .glb reaches the game on refresh
            core.install_models(gd)
        except OSError:
            pass
        names = {"ThreatTypeData_Survivor": t("models_survivor"), "ThreatTypeData_Traitor": t("models_traitor")}
        slots = [{"id": k, "name": n or names.get(k, k)} for k, n in core.MODEL_SLOTS]
        custom = [{"id": core.CUSTOM_PREFIX + n, "name": t("models_custom_tag", name=n), "custom": True}
                  for n in core.custom_models()]
        targets = slots + custom + [{"id": k, "name": n} for k, n in core.MODEL_EXTRA if core.dev_mode()]
        issues = {core.CUSTOM_PREFIX + k: v for k, v in core.model_issues.items() if v}
        return {"slots": slots, "targets": targets, "swaps": core.model_swaps(), "issues": issues,
                "live": bool(gd) and core.live_mode(gd), "skeletons": core.sync_skeletons(gd),
                "anims": core.custom_anims(), "anim_swaps": core.anim_swaps(), "anim_kinds": list(core.ANIM_KINDS),
                "anim_issues": {k: v for k, v in core.anim_issues.items() if v}}

    # ---- new characters (Character Selector slots)
    def chars_state(self):
        return {"chars": core.characters(), "models": core.custom_models(), "anims": core.custom_anims(),
                "images": list(core.custom_images()), "talk_keys": list(core.TALK_KEYS), "kinds": list(core.ANIM_KINDS),
                "reactions": dict(core.TALK_REACTION)}

    # ---- developer mode: choose killer and target (only in rooms you create)
    def dev_roles_state(self):
        if not core.dev_mode():
            return {"dev": False}
        cfg = core.load_config()
        names = dict(core.MODEL_SLOTS)
        opts = [{"id": "orig:" + k, "name": names.get(k) or k} for k, _ in core.MODEL_SLOTS if k.startswith("PawnTypeData_")]
        opts += [{"id": c["id"], "name": c["name"] or c["model"] or c["id"], "new": True} for c in core.characters() if c["active"]]
        return {"dev": True, "options": opts, "killer": cfg.get("dev_killer") or "", "target": cfg.get("dev_target") or ""}

    def dev_roles_set(self, killer, target):
        if not core.dev_mode():
            return {"dev": False}
        killer, target = str(killer or ""), str(target or "")
        if killer and killer == target:
            target = ""
        cfg = core.load_config()
        cfg["dev_killer"], cfg["dev_target"] = killer, target
        core.save_config(cfg)
        self._cfg["dev_killer"], self._cfg["dev_target"] = killer, target
        return self.dev_roles_state()

    def chars_save(self, c):
        if not isinstance(c, dict) or not c.get("model"):
            return {"error": t("chars_need_model")}
        core.save_character(c)
        return self.chars_state()

    def chars_active(self, cid, on):
        core.set_character_active(str(cid or ""), bool(on))
        return self.chars_state()

    def chars_delete(self, cid):
        core.delete_character(str(cid or ""))
        return self.chars_state()

    def chars_images_open(self):
        core.open_folder(core.images_dir())

    def models_anim_set(self, slot, kind, name):
        core.set_anim_swap(slot, kind, name)
        try:
            core.install_models(self._cfg.get("game_dir") or "")
        except OSError as e:
            return {"error": t("err_unexpected", err=e)}
        return self.models_state()

    def models_anims_open(self):
        core.open_folder(core.anims_dir())

    def models_open(self):
        core.sync_skeletons(self._cfg.get("game_dir") or "")
        core.open_folder(core.models_dir())

    def models_set(self, slot, target):
        core.set_model_swap(slot, target)
        try:
            core.install_models(self._cfg.get("game_dir") or "")
        except OSError as e:
            return {"error": t("err_unexpected", err=e)}
        return self.models_state()

    # ---------------------------------------------------------------- stage creator
    STAGE_LABELS = {"Stage_Yokn": "01 · Lauriston Gardens", "Stage_Yokn_v1030": "02 · Briony Lodge",
                    "Stage_Yokn_v1040": "03 · Josiah Amberley", "Stage_Yokn_v1050": "04 · The Abbey Grange",
                    "Stage_Yokn_v1060": "05 · Lysander Stark"}

    def _stage_cat(self):
        return core.stage_catalog(self._cfg.get("game_dir"))

    def stage_open(self):
        """Data to open the editor. The first time the game has to be read (slow): it is done separately."""
        gd = self._cfg.get("game_dir")
        if not getattr(self, "_stage_ready", False):
            if not getattr(self, "_stage_loading", False):
                self._stage_loading = True

                def work():
                    try:
                        core.stage_catalog(gd, progress=lambda pct: js("stageProgress", t("stage_reading", pct=pct)))
                        self._stage_ready = True
                        js("stageReady", "")
                    except ValueError as e:
                        js("stageReady", str(e))
                    except Exception as e:  # noqa: BLE001
                        logging.getLogger("crimesight").exception("Could not read the stages")
                        js("stageReady", t("err_unexpected", err=e))
                    finally:
                        self._stage_loading = False
                threading.Thread(target=work, daemon=True).start()
            return {"loading": True}
        import stagedata
        cat = self._stage_cat()
        self._stage_publish()
        types = {k: {x: v[x] for x in ("w", "d", "floor", "block", "outline")} for k, v in cat["types"].items()}
        stages = [{"scene": sc, "label": self.STAGE_LABELS.get(sc, sc),
                   "rooms": [{"type": r["type"], "entrance": r["entrance"]} for r in cat["stages"][sc]["rooms"]]}
                  for sc in core.STAGE_BASES if sc in cat["stages"]]
        return {"types": types, "stages": stages, "layouts": self._stage_layouts(), "bep": core.live_mode(gd),
                "active": core.stage_test_active(gd) if gd else "",
                "grid": [stagedata.MIN_X, stagedata.MAX_X, stagedata.MIN_Z, stagedata.MAX_Z]}

    def _stage_view(self, layout):
        import stagelayout
        d = stagelayout.derive(self._stage_cat(), layout)
        probs = []
        for p in d["problems"]:
            kw = {k: v for k, v in p.items() if k not in ("level", "code")}
            for k in ("room", "other"):
                if k in kw:
                    kw[k] = kw[k] + 1
            probs.append({"level": p["level"], "text": t("stage_p_" + p["code"], **kw),
                          "rooms": [p[k] for k in ("room", "other") if k in p]})
        keys = ("src", "type", "x", "z", "yaw", "i", "j", "w", "d", "rot", "entrance")
        return {"layout": d["layout"], "rooms": [{k: r[k] for k in keys} for r in d["rooms"]], "edges": d["edges"],
                "ok": d["ok"], "problems": probs, "stats": t("stage_stats", **d["stats"])}

    def stage_default(self, scene):
        import stagelayout
        try:
            return self._stage_view(stagelayout.default_layout(self._stage_cat(), scene))
        except (ValueError, KeyError, TypeError) as e:
            return {"error": str(e)}

    def stage_derive(self, layout):
        try:
            return self._stage_view(layout)
        except (ValueError, KeyError, TypeError, IndexError) as e:
            return {"error": str(e)}

    def stage_load(self, sid):
        try:
            return self._stage_view(core.stage_load(sid))
        except (OSError, ValueError, KeyError, TypeError, IndexError) as e:
            return {"error": t("err_unexpected", err=e)}

    def stage_save(self, layout):
        try:
            view = self._stage_view(layout)
            if not view["layout"]["name"].strip():
                return {"error": t("stage_need_name")}
            sid = core.stage_save(view["layout"])
            msg = "stage_saved_errors" if not view["ok"] else None
            if sum(1 for it in self._stage_layouts() if it["enabled"]) > core.MAX_GAME_STAGES:
                self._stage_enable(sid, False)
                msg = msg or "stage_saved_off"
            live = self._stage_publish()
        except (OSError, ValueError, KeyError, TypeError, IndexError) as e:
            return {"error": t("err_unexpected", err=e)}
        msg = msg or ("stage_saved_live" if live else "stage_saved")
        return {"ok": True, "id": sid, "layouts": self._stage_layouts(), "msg": t(msg, n=core.MAX_GAME_STAGES)}

    def _stage_publish(self):
        """Your active stages -> the game's stage list (only with the plugin). True if there is a plugin.
        It isn't touched in another player's room: the room's stages rule there."""
        gd = self._cfg.get("game_dir")
        if not gd or not core.live_mode(gd):
            return False
        if getattr(self, "_mode", None) in ("join", "server"):
            return True
        try:
            core.stage_publish(gd, core.stage_own(self._cfg.get("stages_disabled", [])), self._stage_cat())
        except OSError:
            logging.getLogger("crimesight").exception("Could not publish the stages")
        return True

    def _stage_layouts(self):
        return core.stage_list(self._cfg.get("stages_disabled", []))

    def _stage_enable(self, sid, on):
        off = [x for x in self._cfg.get("stages_disabled", []) if x != sid]
        if not on:
            off.append(sid)
        self._cfg["stages_disabled"] = off
        core.save_config(self._cfg)

    def stage_toggle(self, sid, on):
        if on and sum(1 for it in self._stage_layouts() if it["enabled"]) >= core.MAX_GAME_STAGES:
            return {"error": t("stage_too_many", n=core.MAX_GAME_STAGES)}
        self._stage_enable(sid, bool(on))
        self._stage_publish()
        return {"ok": True, "layouts": self._stage_layouts()}

    def stage_export(self, sid):
        try:
            name = core.stage_load(sid).get("name") or sid
        except (OSError, ValueError):
            return {"error": t("stage_import_bad")}
        path = self._dialog("SAVE_DIALOG", save_filename=re.sub(r"[^\w.-]+", "_", name) + core.STAGE_EXT,
                            file_types=(STAGE_FILTER,))
        if not path:
            return None
        if not path.lower().endswith(core.STAGE_EXT):
            path += core.STAGE_EXT
        try:
            core.stage_export(sid, path)
        except (OSError, ValueError) as e:
            return {"error": t("err_save_write", err=e)}
        return {"ok": True, "msg": t("stage_exported", path=path)}

    def stage_import(self):
        path = self._dialog("OPEN_DIALOG", file_types=(STAGE_FILTER, ALL_FILTER))
        if not path:
            return None
        try:
            sid = core.stage_import(path, self._stage_cat())
        except ValueError as e:
            return {"error": str(e)}
        msg = "stage_imported"
        if sum(1 for it in self._stage_layouts() if it["enabled"]) > core.MAX_GAME_STAGES:
            self._stage_enable(sid, False)
            msg = "stage_saved_off"
        self._stage_publish()
        return {"ok": True, "id": sid, "layouts": self._stage_layouts(), "msg": t(msg, n=core.MAX_GAME_STAGES)}

    def stage_delete(self, sid):
        try:
            core.stage_delete(sid)
            self._stage_enable(sid, True)          # out of the disabled list
            self._stage_publish()
        except OSError as e:
            return {"error": t("err_unexpected", err=e)}
        return {"ok": True, "layouts": self._stage_layouts()}

    def stage_test(self, layout):
        gd = self._cfg.get("game_dir")
        try:
            view = self._stage_view(layout)
            if not view["ok"]:
                return {"error": t("stage_fix_first")}
            core.stage_test(gd, self._stage_cat(), view["layout"])
        except ValueError as e:
            return {"error": str(e)}
        except (OSError, KeyError, TypeError, IndexError) as e:
            return {"error": t("err_unexpected", err=e)}
        return {"ok": True, "msg": t("stage_test_ok"), "active": core.stage_test_active(gd)}

    def stage_test_off(self):
        try:
            core.stage_test_clear(self._cfg.get("game_dir") or "")
        except OSError as e:
            return {"error": t("err_unexpected", err=e)}
        return {"ok": True, "msg": t("stage_test_off"), "active": ""}

    def answer_mods(self, ok):
        if ok == "always":                      # "Always accept" in the notice
            self._set_guest_always(True)
            ok = True
        self._mods_answer = bool(ok)
        self._mods_event.set()

    def _set_guest_always(self, on):
        self._cfg["guest_mods_always"] = bool(on)
        core.save_config(self._cfg)

    def guest_mods(self, mode=None):
        """Host: what to do when a guest brings mods ("ask" or "always")."""
        if mode in ("ask", "always"):
            self._set_guest_always(mode == "always")
        return {"mode": "always" if self._cfg.get("guest_mods_always") else "ask"}

    def discord_presence(self, on=None):
        """Your Discord Rich Presence while you play (on by default): sessions.py reads it on every check."""
        if on is not None:
            self._cfg["discord_presence"] = bool(on)
            core.save_config(self._cfg)
        return {"on": self._cfg.get("discord_presence", True)}

    # sessions.py context: joining a room with mods / a player brings mods to your room
    def _ask(self, fn, info, poll=None):
        self._mods_answer = None
        self._mods_event.clear()
        js(fn, info)
        while not self._mods_event.wait(0.3):
            if self._cancel:
                return False
            got = poll() if poll else None
            if got is not None:                 # answered from the game
                js("closeOffer")
                return got
        return bool(self._mods_answer)

    def confirm_mods(self, info):
        if self._invited:                   # accepting the invite is joining that room: its mods come with it
            return True
        return self._ask("confirmMods", info)

    def confirm_offer(self, info):
        """A guest brings mods: asked in the launcher and also inside the game (with the plugin)."""
        gd = self._cfg.get("game_dir") or ""
        oid = str(info.get("id", ""))
        shown = False
        try:
            if info.get("text"):                # 3D models: the text and summary come ready-made
                body = info["text"] + "\n\n" + "\n".join(m.get("text", "") for m in info.get("mods", []))
            else:
                body = t("mods_offer_text", player=info.get("player", "?")) + "\n\n" + \
                    t("mods_count", stamps=info.get("stamps", 0), avatars=info.get("avatars", 0))
            shown = bool(gd) and core.offer_prompt(gd, oid, t("mods_offer_title", player=info.get("player", "?")),
                                                   body, t("mods_offer_yes"), t("mods_offer_no"),
                                                   t("mods_offer_always"))
        except (OSError, ValueError, KeyError):
            logging.getLogger("crimesight").warning("Could not send the mods notice to the game", exc_info=True)
        try:
            got = self._ask("confirmOffer", info, poll=(lambda: core.offer_answer(gd, oid)) if shown else None)
            if got == "always":                 # "Always accept" from the game
                self._set_guest_always(True)
                return True
            return bool(got)
        finally:
            if shown:
                core.offer_clear(gd)

    # ---------------------------------------------------------------- Discord pings (Custom server)
    def discord_state(self, address, password):
        """The Discord line of the Custom server panel: None (that server has no pings, or doesn't answer) or
        {"linked": Discord name or None}."""
        if not self._steam[0] or not (address or "").strip():
            return None
        try:
            st = core.discord_state(address, self._steam[0], password)
        except (ValueError, OSError):       # (a timeout is an OSError, not a URLError)
            return None
        return None if st is None else {"linked": st["linked"]}

    def discord_link(self, address, password):
        """Link Discord: Discord's sign-in page opens in the browser; the answer comes back with ui.discord()."""
        if not self._steam[0]:
            return
        if self._discord_busy:
            js("error", t("discord_waiting"))
            return
        self._discord_busy = True

        def run():
            linked, st = None, None
            try:
                st = core.discord_state(address, self._steam[0], password)
                if st is None:
                    return
                linked = st["linked"]
                js("error", t("discord_waiting"))
                name = core.discord_link(address, self._steam[0], password, st["client_id"])
                if name:
                    linked = name
                else:
                    js("error", t("discord_cancelled"))
            except Exception as e:  # noqa: BLE001 - port in use, Discord or the server said no
                js("error", t("discord_failed", err=e))
            finally:
                self._discord_busy = False
                js("discord", address, {"linked": linked} if st is not None else None)
        threading.Thread(target=run, daemon=True).start()

    def discord_unlink(self, address, password):
        try:
            core.discord_unlink(address, self._steam[0], password)
        except (ValueError, OSError) as e:
            js("error", str(e))
        return self.discord_state(address, password)

    def save_server(self, name, address, password):
        name = (name or address or "").strip()
        if not name or not (address or "").strip():
            js("error", t("err_need_address"))
            return None
        self._cfg["servers"] = [s for s in self._cfg["servers"] if s["name"] != name]
        self._cfg["servers"].append({"name": name, "address": address.strip(), "password": password or ""})
        core.save_config(self._cfg)
        return self._state(with_art=False)

    def delete_server(self, name):
        self._cfg["servers"] = [s for s in self._cfg["servers"] if s["name"] != name]
        core.save_config(self._cfg)
        return self._state(with_art=False)


class _GuiLog(logging.Handler):
    """Brings to the launcher, translated, the server lines the player cares about."""

    def emit(self, record):
        msg = record.getMessage()
        text = i18n.server_event(msg)
        if text:
            js("log", "· " + text, "ok" if " WINS," in msg else None)


def _launch_command():
    """How to open this launcher (Discord uses it to follow an invite while it is closed)."""
    if getattr(sys, "frozen", False):
        return f'"{sys.executable}"'
    exe = sys.executable
    if exe.lower().endswith("python.exe"):
        exe = exe[:-len("python.exe")] + "pythonw.exe"
    return f'"{exe}" "{os.path.abspath(__file__)}"'


def main():
    global _window, _browser
    logging.getLogger("crimesight").addHandler(_GuiLog())
    try:
        core.setup_launcher_log()
    except OSError:
        pass
    logging.getLogger("crimesight").warning("Launcher %s started", VERSION)
    if not core.IS_WINDOWS or os.environ.get("CSR_BROWSER"):
        import browserui
        _browser = True
        api = Api()
        return browserui.serve(api, UI_DIR, busy=lambda: api._busy)
    try:
        import webview
    except ImportError:
        import app
        return app.main()
    api = Api()
    _window = webview.create_window("CRIMESIGHT Revival", os.path.join(UI_DIR, "index.html"), js_api=api,
                                    width=1280, height=780, min_size=(1100, 700), background_color="#07081a")
    try:
        webview.start(gui="edgechromium" if core.IS_WINDOWS else None, debug=False)
    except Exception:  # noqa: BLE001  (without WebView2: simple interface)
        _window = None
        import app
        app.main()


if __name__ == "__main__":
    main()
