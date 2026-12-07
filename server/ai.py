"""
CRIMESIGHT Revival - AI of the bot players.

Every turn the client sends the server (reference_data) the state of the mansion:
for each character, the squares it can reach this turn (gridList) with
their room, the searchable furniture, the items on the floor and the distance
from that square to each character (pawnDistance). With that the AI generates valid
orders without knowing the map.

Rules (community guides + client code):
- Sherlock gives orders to 3 characters (the target can be one); Moriarty to 2,
  never to the target. If both order the same character, Moriarty wins.
- Walking reaches 2 squares, running 3 (isRun). Hungry or injured ones reach less.
- To kill, the killer needs a weapon, to be on the target's square and for there to be
  no witnesses in the room. The "Assault" (order type 5) makes the killer
  act last and go straight for the target; if it fails, both are
  exposed.
- Watson (Sherlock's side) and Irene (Moriarty's side) give 1 order each. Irene can't
  assault or give orders to the target. Irene against Sherlock/Watson on the same character is drawn,
  and when she wins it leaves no trace; if Moriarty overrides a different order from Sherlock/Watson,
  it shows (isBatting).
- Moriarty's side knows which furniture has weapons from the start.
- Characters without orders act on their own (online the server decides).
- Hazards: gas leaks injure whoever ends the turn in that room; wild
  dogs attack nearby characters (some threats count as witnesses).
- Medicine and food: a character carrying a medicine (Item.Type POTION) can heal an injured one, and one carrying
  food can give it to a hungry one: the order goes to the square where the patient will be and points at them
  (targetId = their uniqId, as in the saved matches), with the item (itemId). Injured or hungry characters reach less.
- Tear spray: as in the game's order screen, the character goes to a square and sprays one of the four next to it
  ("target" = the sprayed square, targetId -1, itemId = the spray). Only that square is gassed, for 2 turns
  (sprayStayCount); whoever stays in it is injured (passing through is safe). Blindness: 2 stacks of hunger and/or
  injury (hungryCount + injureCount) make a character blind (isBlind), so it sees nothing; a dog or traitor injures too.
- House objects (the plugin's "csrObjects", with their squares): gas leaks are fixed on their square (order 12,
  targetId = the leak's id); an armed character can attack a dog on its square (order 4); items on the floor are
  picked up on their square (order 7, targetId = the dropped item's id); a discovered secret passage is opened on its
  square (order 13).
- Fuse boxes: a fuse box is the piece of furniture where its plan (Item.Type BOARD) is found. Breaking it (order 10)
  puts the mansion in the dark from the next turn, for 2 turns (seen in the saved matches and in a test match); in
  the dark only whoever is on the same square sees a murder. A fuse box found by Sherlock's side is "Protected":
  Moriarty can't break it. A broken one is "Disabled": Sherlock's side brings the light back (order 11) from another
  found fuse box (the game's texts; fixing the broken one did nothing in a test match). Each fuse box is used once:
  broken or used to fix the light, it is gone (the room drops it).
"""
import copy, math, random

MOVE, SEARCH, TARGET = 2, 3, 5
BOARD, REPAIR = 10, 11       # break / fix a fuse box (Pawn.InstructData.InstructType)
POTION, FEED = 6, 8          # heal / give food to a character, with an item the ordered character carries
SPRAY = 9                    # tear spray on a square next to the character, with a spray it carries
ATTACK, PICK, GASPIPE, BYWAY = 4, 7, 12, 13   # attack a dog, pick up from the floor, fix a gas leak, open a passage
ITEM_WEAPON = 2
ITEM_FOOD, ITEM_POTION, ITEM_SPRAY = 1, 4, 5   # Item.Type
NO_TARGET = 130              # value the client sends when the order doesn't point at a square
WALK_RANGE = 2
GRID_W = 10                  # GridManager: id = x*10 + z (z with x's sign)

DIFFICULTIES = ["normal", "hard", "expert", "nightmare", "easy"]     # order of the cycle when "kicking" an AI
RANK = {"easy": 0, "normal": 1, "hard": 2, "expert": 3, "nightmare": 4}
# Names of the AIs in the host's language (the game's language codes)
BOT_NAMES = {
    "ES": ("IA", {"easy": "Fácil", "normal": "Normal", "hard": "Difícil", "expert": "Experto", "nightmare": "Pesadilla"}),
    "EN": ("AI", {"easy": "Easy", "normal": "Normal", "hard": "Hard", "expert": "Expert", "nightmare": "Nightmare"}),
    "FR": ("IA", {"easy": "Facile", "normal": "Normal", "hard": "Difficile", "expert": "Expert", "nightmare": "Cauchemar"}),
    "IT": ("IA", {"easy": "Facile", "normal": "Normale", "hard": "Difficile", "expert": "Esperto", "nightmare": "Incubo"}),
    "DE": ("KI", {"easy": "Leicht", "normal": "Normal", "hard": "Schwer", "expert": "Experte", "nightmare": "Albtraum"}),
    "PT": ("IA", {"easy": "Fácil", "normal": "Normal", "hard": "Difícil", "expert": "Especialista", "nightmare": "Pesadelo"}),
    "RU": ("ИИ", {"easy": "Легко", "normal": "Нормально", "hard": "Сложно", "expert": "Эксперт", "nightmare": "Кошмар"}),
    "JP": ("AI", {"easy": "かんたん", "normal": "ふつう", "hard": "むずかしい", "expert": "エキスパート", "nightmare": "ナイトメア"}),
    "KO": ("AI", {"easy": "쉬움", "normal": "보통", "hard": "어려움", "expert": "전문가", "nightmare": "악몽"}),
    "CN": ("AI", {"easy": "简单", "normal": "普通", "hard": "困难", "expert": "专家", "nightmare": "噩梦"}),
    "TW": ("AI", {"easy": "簡單", "normal": "普通", "hard": "困難", "expert": "專家", "nightmare": "噩夢"}),
}


def bot_name(slot, difficulty, lang=None):
    prefix, labels = BOT_NAMES.get(str(lang or "").upper(), BOT_NAMES["EN"])
    return f"{prefix}_{slot} ({labels.get(difficulty, difficulty)})"


def turn_clock(turn):
    """turn -> (day, time of day): 3 times per day."""
    t = max(1, int(turn))
    return (t - 1) // 3 + 1, (t - 1) % 3


class View:
    """Handy reading of a turn's reference_data."""

    def __init__(self, ref, unavailable_objects=()):
        self.turn = int(ref.get("turn", 1))
        self.pawns = {int(p["pawnId"]): p for p in ref.get("pawns", []) if isinstance(p, dict)}
        self.unavailable = set(unavailable_objects)
        self.weapon_objects = set()     # furniture with a weapon (only Moriarty's side knows it)
        self.food_objects = set()       # furniture with food (Moriarty knows all of it)
        self.dark = bool(int(ref.get("isBlack", 0) or 0))
        self.threats = [t for t in ref.get("threatList") or [] if isinstance(t, dict) and not t.get("isDie")]
        self.gas_rooms = {g.get("roomId") for g in ref.get("gaspipeList") or [] if isinstance(g, dict)}
        self.max_turn = None            # set by the room: the match's turns (to know how many are left)
        self.fuseboxes = {}             # set by the room: working fuse boxes already found (furniture -> its square)
        self.breakable = {}             # set by the room: the ones Moriarty's side can break (not "Protected")
        objs = ref.get("csrObjects") if isinstance(ref.get("csrObjects"), dict) else {}

        def rows(key, n):
            out = []
            for r in objs.get(key) or []:
                try:
                    if len(r) >= n:
                        out.append(tuple(int(x) for x in r[:n]))
                except (TypeError, ValueError):
                    continue
            return out
        # (id, square) of the live leaks: a fixed one is switched off (isActivated); "done" is already 1 on a live one
        self.leaks = [(i, sq) for i, sq, on, _ in rows("gas", 4) if on]
        self.dogs = [(i, sq) for i, sq, dead in rows("dogs", 3) if not dead]
        self.byways = [(i, sq) for i, sq, found, opened in rows("byways", 4) if found >= 0 and not opened]
        self.drops = rows("drops", 3)                                                       # (id, square, item)
        self.item_types = [t for t in ref.get("itemTypes") or [] if isinstance(t, int)]

    @staticmethod
    def xy(grid_id):
        g = int(grid_id)
        return int(g / GRID_W), abs(g) % GRID_W

    def danger(self, grid):
        """How risky it is to end the turn on that square (gas, dogs nearby)."""
        d = 2 if grid.get("roomId") in self.gas_rooms else 0
        if self.threats:
            x, z = self.xy(grid.get("gridId", 0))
            for t in self.threats:
                if t.get("gridId") is None:
                    continue
                tx, tz = self.xy(t["gridId"])
                if max(abs(tx - x), abs(tz - z)) <= 2:
                    d += 1
        return d

    def threat_witness(self, room):
        return any(t.get("isWitness") and t.get("roomId") == room for t in self.threats)

    def ids(self):
        return sorted(self.pawns)

    def grids(self, pid):
        return self.pawns[pid].get("gridList") or []

    def here(self, pid):
        p = self.pawns[pid]
        return {"gridId": p.get("gridId"), "roomId": p.get("roomId")}

    @staticmethod
    def dist(grid, pid):
        d = grid.get("pawnDistance") or []
        return d[pid] if 0 <= pid < len(d) else 99

    def self_dist(self, pid, grid):
        return self.dist(grid, pid)

    def searchable(self, grid):
        return [o["id"] for o in grid.get("searchObjects") or [] if o.get("id") not in self.unavailable]

    def room_mates(self, pid):
        room = self.pawns[pid].get("roomId")
        return [q for q, p in self.pawns.items() if q != pid and p.get("roomId") == room]

    def pair_distance(self, a, b):
        for other in self.pawns.get(a, {}).get("pawnList") or []:
            if int(other.get("pawnId", -1)) == b:
                return int(other.get("distance", 99))
        return 99


def order(view, player_index, pid, kind, grid, target_id=-1):
    days, tz = turn_clock(view.turn)
    if kind == SEARCH:
        view.unavailable.add(target_id)   # nobody else searches this furniture this turn
    return {"pawnId": pid, "playerId": player_index, "type": kind, "days": days, "timeZone": tz,
            "grid": int(grid["gridId"]), "target": NO_TARGET,
            "isRun": 1 if view.self_dist(pid, grid) > WALK_RANGE else 0, "targetId": int(target_id)}


def search_or_move(view, idx, pid, grids, rng, prefer=None):
    """Searches a piece of furniture if there is one at hand; otherwise, moves (optionally towards 'prefer').
    Furniture known to hold a weapon or food is left alone when the character has no room for it (has_room): what
    it finds would only make it drop something else."""
    options = [(g, o) for g in grids for o in view.searchable(g) if fits(view, pid, o)]
    if options:
        if prefer is not None:
            options.sort(key=lambda go: (view.danger(go[0]), view.dist(go[0], prefer), rng.random()))
            g, o = options[0]
        else:
            safe = min(view.danger(g) for g, _ in options)
            g, o = rng.choice([go for go in options if view.danger(go[0]) == safe])
        return order(view, idx, pid, SEARCH, g, o)
    if not grids:
        return None
    if prefer is not None:
        g = min(grids, key=lambda g: (view.danger(g), view.dist(g, prefer), rng.random()))
    else:
        safe = min(view.danger(g) for g in grids)
        g = rng.choice([g for g in grids if view.danger(g) == safe])
    return order(view, idx, pid, MOVE, g)


def seek_weapon(view, idx, pid, grids, rng, prefer=None):
    """Search a piece of furniture known to hold a weapon, if there is one at hand."""
    options = [(g, o) for g in grids for o in view.searchable(g) if o in view.weapon_objects]
    if not options:
        return None
    options.sort(key=lambda go: (view.danger(go[0]), view.dist(go[0], prefer) if prefer is not None else 0,
                                 rng.random()))
    g, o = options[0]
    return order(view, idx, pid, SEARCH, g, o)


NPC_SEARCH_PROB = 0.5


def npc_order(view, pid, rng):
    """Pawn.RunNpcAction: without orders, the character searches something within walking reach or
    moves to a nearby square (sometimes it stays where it is)."""
    grids = [g for g in view.grids(pid) if view.self_dist(pid, g) <= WALK_RANGE]
    if not grids:
        return None
    if rng.random() < NPC_SEARCH_PROB:
        options = [(g, o) for g in grids for o in view.searchable(g)]
        if options:
            g, o = rng.choice(options)
            return order(view, -1, pid, SEARCH, g, o)
    return order(view, -1, pid, MOVE, rng.choice(grids))


def away_from(view, pid, other):
    """Square reachable by pid as far as possible from 'other' (without walking into danger if possible)."""
    return max(view.grids(pid), key=lambda g: (view.dist(g, other) - 2 * view.danger(g), view.dist(g, other)))


# ------------------------------------------------------------------ Moriarty
def plan_moriarty(view, idx, killer, target, n_orders, difficulty, rng, taken=(), memory=None):
    """Orders for Moriarty's side. Returns (orders, assault?)."""
    if killer not in view.pawns or target not in view.pawns:
        return [], False
    if difficulty == "nightmare":
        return plan_moriarty_nightmare(view, idx, killer, target, n_orders, rng, taken, memory)
    if difficulty == "expert":
        return plan_moriarty_expert(view, idx, killer, target, n_orders, rng, taken, memory)
    if difficulty == "hard":
        return plan_moriarty_hard(view, idx, killer, target, n_orders, rng, taken, memory)
    if difficulty == "easy":
        return plan_moriarty_easy(view, idx, killer, target, n_orders, rng, taken)
    return plan_moriarty_normal(view, idx, killer, target, n_orders, rng, taken)


def assault_order(view, idx, killer, target):
    t = view.pawns[target]
    return {**order(view, idx, killer, TARGET, {"gridId": t.get("gridId"), "pawnDistance": []}),
            "targetId": int(t.get("uniqId", -1)), "isRun": 0}


def plan_moriarty_normal(view, idx, killer, target, n_orders, rng, taken=()):
    """Normal Moriarty: takes three things from the hard one, without being relentless.
    - It never makes anyone run (it would draw Sherlock's attention).
    - It only assaults if nobody can reach the target's room this turn (although it doesn't
      check whether she can escape, so it sometimes fails).
    - With a weapon, it stands on the target's square if she is alone in her room right now; otherwise, half the
      time it stays next to her and half the time it lets the killer act on its own.
    Its other order sprays the target's witnesses, breaks a found fuse box when the dark helps, heals or feeds its
    killer, or moves, walking, whoever is with the target away."""
    orders, used = [], set(taken) | {target}
    k, t = view.pawns[killer], view.pawns[target]
    armed = bool(k.get("isHaveWeapon"))
    kwalk = walk(view, killer) if view.grids(killer) else []
    troom = t.get("roomId")
    witnesses = [q for q in view.room_mates(target) if q != killer and awake(view, q)]
    others = [q for q in view.ids() if q not in (killer, target) and awake(view, q)]
    nobody_can_come = not any(g.get("roomId") == troom for q in others for g in view.grids(q))
    reach = any(view.dist(g, target) == 0 for g in view.grids(killer)) and not view.threat_witness(troom)

    if armed and killer not in used and reach and nobody_can_come:
        return [assault_order(view, idx, killer, target)], True

    if killer not in used and kwalk:
        if not armed:
            o = pick_weapon(view, idx, killer) or seek_weapon(view, idx, killer, kwalk, rng, prefer=target) or \
                search_or_move(view, idx, killer, kwalk, rng, prefer=target)
        else:
            here = next((g for g in kwalk if view.dist(g, target) == 0), None)
            if here is not None and not witnesses:
                o = order(view, idx, killer, MOVE, here)
            elif rng.random() < 0.5:
                o = None            # half the time it lets the armed killer act on its own (stalking gives it away)
            else:
                g = min(kwalk, key=lambda g: (abs(view.dist(g, target) - 1), view.danger(g), rng.random()))
                o = order(view, idx, killer, MOVE, g)
        if o:
            orders.append(o)
        used.add(killer)        # with no order, it acts on its own

    if len(orders) < n_orders:
        o = moriarty_spray(view, idx, killer, target, used, rng, planned=[o["grid"] for o in orders])
        if o:
            orders.append(o)
            used.add(o["pawnId"])
    if len(orders) < n_orders and blackout_helps(view, killer, target):
        o = blackout_order(view, idx, killer, target, used, rng)
        if o:
            orders.append(o)
            used.add(o["pawnId"])

    for o in killer_care(view, idx, killer, target, orders, used - {killer}, n_orders - len(orders), rng):
        orders.append(o)
        used.add(o["pawnId"])

    while len(orders) < n_orders:
        candidates = [q for q in view.ids() if q not in used and view.grids(q)]
        if not candidates:
            break
        w = next((q for q in witnesses if q in candidates), None)
        if w is not None:
            g = max(walk(view, w), key=lambda g: (view.dist(g, target) - 2 * view.danger(g), rng.random()))
            orders.append(order(view, idx, w, MOVE, g))
            used.add(w)
            witnesses.remove(w)
            continue
        q = rng.choice(candidates)
        o = search_or_move(view, idx, q, walk(view, q), rng)   # behave like one more suspect
        if o:
            orders.append(o)
        used.add(q)
    return orders, False


def plan_moriarty_easy(view, idx, killer, target, n_orders, rng, taken=()):
    """Easy Moriarty: makes mistakes an attentive Sherlock can catch.
    - It makes its killer run often and sticks it to the target turn after turn.
    - It sometimes assaults even with witnesses (and then usually fails and gets exposed).
    - Its other order is almost always a random move."""
    orders, used = [], set(taken) | {target}
    k = view.pawns[killer]
    armed = bool(k.get("isHaveWeapon"))
    kgrids = view.grids(killer)
    witnesses = [q for q in view.room_mates(target) if q != killer and awake(view, q)]
    reach = any(view.dist(g, target) == 0 for g in kgrids)

    if armed and killer not in used and reach and rng.random() < (0.6 if not witnesses else 0.35):
        return [assault_order(view, idx, killer, target)], True

    if killer not in used and kgrids:
        if armed or rng.random() < 0.5:
            # stick to the target, running if needed: very obvious
            g = min(kgrids, key=lambda g: (view.dist(g, target), -view.self_dist(killer, g), rng.random()))
            o = order(view, idx, killer, MOVE, g)
        else:
            o = search_or_move(view, idx, killer, kgrids, rng)
        if o:
            orders.append(o)
            used.add(killer)

    while len(orders) < n_orders:
        candidates = [q for q in view.ids() if q not in used and view.grids(q)]
        if not candidates:
            break
        q = rng.choice(candidates)
        orders.append(order(view, idx, q, MOVE, rng.choice(view.grids(q))))
        used.add(q)
    return orders, False


# ------------------------------------------------------------------ Sherlock
def plan_sherlock(view, idx, n_orders, difficulty, rng, taken=(), memory=None):
    """Orders for Sherlock's side: search for items and leave nobody alone."""
    if difficulty == "nightmare":
        return plan_sherlock_nightmare(view, idx, n_orders, rng, taken, memory or new_memory())
    if difficulty == "expert":
        return plan_sherlock_expert(view, idx, n_orders, rng, taken, memory or new_memory())
    if difficulty == "hard":
        return plan_sherlock_hard(view, idx, n_orders, rng, taken, memory or new_memory())
    pool = [q for q in view.ids() if q not in set(taken) and view.grids(q)]
    if difficulty == "easy":
        return plan_sherlock_easy(view, idx, n_orders, rng, pool)
    return plan_sherlock_normal(view, idx, n_orders, rng, pool, memory or new_memory())


def plan_sherlock_normal(view, idx, n_orders, rng, pool, memory):
    """Normal Sherlock: takes three things from the hard one.
    - It doesn't spend orders on characters Moriarty already controls (overridden order) if there are others.
    - It keeps people together, 3 squares apart or less, starting with the isolated possible targets.
    - At the end it almost always accuses the most suspicious one from what it has seen (see accuse).
    - In the dark it fixes a found fuse box; it heals the injured and feeds the hungry it trusts (sherlock_care);
      it sprays a very suspicious armed character next to a possible target (sherlock_spray); it fixes gas leaks,
      attacks dogs and picks up dangerous items from the floor (sherlock_house)."""
    orders = []

    def lonely(q):
        return len(view.room_mates(q))

    pool = [q for q in pool if q not in memory["moriarty"]] or pool
    fix = repair_order(view, idx, pool[:], rng) if n_orders else None
    if fix:
        orders.append(fix)
        pool = [q for q in pool if q != fix["pawnId"]]
    for o in sherlock_care(view, idx, pool, {}, n_orders - len(orders), rng,
                           trusted=lambda q: q not in memory["moriarty"]):
        orders.append(o)
        pool = [q for q in pool if q != o["pawnId"]]
    if len(orders) < n_orders:
        o = sherlock_spray(view, idx, pool, {q: suspicion(view, memory, q) for q in view.ids()}, 4, rng)
        if o:
            orders.append(o)
            pool = [q for q in pool if q != o["pawnId"]]
    for o in sherlock_house(view, idx, pool, lambda q: q not in memory["moriarty"], n_orders - len(orders), rng):
        orders.append(o)
        pool = [q for q in pool if q != o["pawnId"]]
    pool.sort(key=lambda q: (not view.pawns[q].get("isTargetCandidate", 1), lonely(q), rng.random()))
    for q in pool:
        if len(orders) >= n_orders:
            break
        grids = view.grids(q)
        others = [x for x in view.ids() if x != q]

        def company(g):
            return sum(1 for x in others if view.dist(g, x) <= 3) - view.danger(g)

        best = max(company(g) for g in grids)
        good = [g for g in grids if company(g) == best]
        if lonely(q) == 0:
            near_best = [g for g in grids if company(g) >= max(1, best - 1)]
            with_obj = [g for g in good if view.searchable(g)] or [g for g in near_best if view.searchable(g)]
            if with_obj:
                g = rng.choice(with_obj)
                o = order(view, idx, q, SEARCH, g, rng.choice(view.searchable(g)))
            else:
                o = order(view, idx, q, MOVE, rng.choice(good))
        else:
            o = search_or_move(view, idx, q, grids, rng)
        if o:
            orders.append(o)
    return orders


# ------------------------------------------------------------------ Irene and Watson
def plan_irene(view, idx, killer, target, difficulty, rng, taken=(), memory=None):
    """Irene (Moriarty's side): 1 order, no assault and never on the target.
    Priority: move a witness away from the target; otherwise, a blackout when it helps (not Easy); otherwise, help
    the unarmed killer; otherwise, mislead like any Watson would.
    Hard: Irene against Sherlock on the same character is a draw, so it prefers characters Sherlock isn't expected
    to order (predict_sherlock), and it only sends the killer for a weapon within walking reach (running draws
    attention)."""
    used = set(taken) | {target}
    if target not in view.pawns:
        return []
    if difficulty in ("expert", "nightmare"):
        mem = memory or new_memory()
        prof = mem.get("prof_sherlock") if difficulty == "nightmare" else None
        return plan_irene_expert(view, idx, killer, target, rng, taken, mem,
                                 frame_first=bool(prof and (prof.get("fooled_by_runner") or 0) >= 0.5))
    hard = difficulty == "hard"
    pred = predict_sherlock(view, memory or new_memory(), rng) if hard else {}
    witnesses = [q for q in view.room_mates(target) if q not in used and q != killer and view.grids(q)]
    if witnesses and difficulty != "easy":
        w = min(witnesses, key=lambda q: (q in pred, view.pair_distance(q, target)))
        return [order(view, idx, w, MOVE, away_from(view, w, target))]
    if difficulty != "easy" and blackout_helps(view, killer, target):
        o = blackout_order(view, idx, killer, target, used, rng, pred) or \
            blackout_order(view, idx, killer, target, used, rng)
        if o:
            return [o]
    k = view.pawns.get(killer, {})
    if killer not in used and view.grids(killer) and not k.get("isHaveWeapon"):
        if hard:
            o = seek_weapon(view, idx, killer, walk(view, killer), rng, prefer=target)
            if o:
                return [o]
        else:
            o = (seek_weapon(view, idx, killer, view.grids(killer), rng, prefer=target) if difficulty != "easy"
                 else None) or search_or_move(view, idx, killer, view.grids(killer), rng, prefer=target)
            return [o] if o else []
    pool = [q for q in view.ids() if q not in used and q != killer and view.grids(q)]
    if not pool:
        return []
    q = rng.choice([x for x in pool if x not in pred] or pool)
    o = search_or_move(view, idx, q, view.grids(q), rng)
    return [o] if o else []


def plan_sherlock_easy(view, idx, n_orders, rng, pool):
    """Easy Sherlock: almost random orders, without looking at hazards or who is armed; it sometimes leaves
    a possible target alone or brings her closer to a suspect."""
    orders = []
    rng.shuffle(pool)
    for q in pool[:n_orders]:
        grids = view.grids(q)
        objs = [(g, o) for g in grids for o in view.searchable(g)]
        if objs and rng.random() < 0.5:
            g, o = rng.choice(objs)
            orders.append(order(view, idx, q, SEARCH, g, o))
        else:
            orders.append(order(view, idx, q, MOVE, rng.choice(grids)))
    return orders


def plan_watson(view, idx, difficulty, rng, taken=(), memory=None):
    """Watson (Sherlock's side): 1 order with the same criteria as Sherlock. From Hard up, unless that order is a
    special one (fixing a fuse box, healing...), it probes instead: an order to a random possible killer not caught yet,
    to any square it reaches. If Moriarty overrides it, its hand shows, and a random choice can't be foreseen. Spent
    on protecting, like Sherlock, it was easy for Moriarty to foresee and helped less than a random order did in
    simulated matches (2026-12-07)."""
    orders = plan_sherlock(view, idx, 1, difficulty, rng, taken, memory)
    if RANK.get(difficulty, 1) < RANK["hard"] or any(o["type"] not in (MOVE, SEARCH) for o in orders):
        return orders
    mem = memory or new_memory()
    pool = [q for q in view.ids() if q not in set(taken) and q not in mem["moriarty"] and view.grids(q)
            and view.pawns[q].get("isKillerCandidate", 1)]
    if not pool:
        return orders
    q = rng.choice(pool)
    o = search_or_move(view, idx, q, view.grids(q), rng)
    return [o] if o else orders


def accuse(view, difficulty, rng, n_pawns, memory=None):
    """Final accusation of an AI Sherlock."""
    everyone = list(range(n_pawns))
    if view is None:
        return rng.choice(everyone)
    cands = [q for q, p in view.pawns.items() if p.get("isKillerCandidate")] or everyone
    if difficulty == "easy":
        return rng.choice(everyone)
    if difficulty in ("expert", "nightmare"):
        mem = memory or new_memory()
        fn = suspicion_nightmare if difficulty == "nightmare" else suspicion_expert
        best = max(fn(view, mem, q) for q in cands)
        top = [q for q in cands if fn(view, mem, q) == best]
        return rng.choice(top)
    if difficulty == "hard":
        # Only with what it has seen: the most suspicious of those who can still be the killer
        mem = memory or new_memory()
        best = max(suspicion_hard(view, mem, q) for q in cands)
        return rng.choice([q for q in cands if suspicion_hard(view, mem, q) == best])
    # normal: it usually accuses the most suspicious one from what it has seen, but not always
    mem = memory or new_memory()
    if rng.random() < 0.6:
        best = max(suspicion(view, mem, q) for q in cands)
        return rng.choice([q for q in cands if suspicion(view, mem, q) == best])
    return rng.choice(cands)


# ------------------------------------------------------------------ hard: helpers
def new_memory():
    """What was seen during the match (no cheating: any player sees it):
    moved: times a character did something striking without Sherlock's side ordering it;
    moriarty: characters where Moriarty's hand was detected (overridden order);
    ran: times it ran without a Sherlock order (whoever acts on their own never runs: someone told them to);
    approach: times it got close to a possible target without a Sherlock order;
    search: times it searched a piece of furniture without a Sherlock order;
    acts: actions without a Sherlock order (to compare);
    evidence: how much its moves without a Sherlock order point at Moriarty (approach_evidence, added up).
    The room adds prof_moriarty / prof_sherlock: what was learned from the match's people (Nightmare)."""
    return {"moved": {}, "moriarty": set(), "ran": {}, "approach": {}, "search": {}, "acts": {}, "evidence": {}}


def suspicion(view, memory, q):
    p = view.pawns.get(q, {})
    if not p.get("isKillerCandidate", 1):
        return -99
    score = memory["moved"].get(q, 0) + (4 if q in memory["moriarty"] else 0)
    if p.get("isHaveWeapon"):
        score += 2
    return score


MORIARTY_APPROACH = 0.7    # how often Moriarty's orders bring a character close to a possible target (assumed)


def approach_evidence(me, dest, targets, pid):
    """How much a move without a Sherlock order points at Moriarty. On their own, characters end on any square
    within walking reach, so getting close to a possible target says a lot when few of those squares do it and little
    when most do (log of how much likelier it is from Moriarty than on its own; below 0 when it kept away).
    me: the character's turn data; dest: the square it went to; targets: the possible targets."""
    before = {int(o.get("pawnId", -1)): int(o.get("distance", 99)) for o in me.get("pawnList") or []}

    def close(g):
        after = g.get("pawnDistance") or []
        return any(v != pid and v < len(after) and after[v] < before.get(v, 99) and after[v] <= 2 for v in targets)
    walking = [g for g in me.get("gridList") or [] if View.dist(g, pid) <= WALK_RANGE]
    if not walking:
        return 0.0
    p = min(max(sum(1 for g in walking if close(g)) / len(walking), 0.05), 0.95)
    q = MORIARTY_APPROACH
    return math.log(q / p) if close(dest) else math.log((1 - q) / (1 - p))


def suspicion_hard(view, memory, q):
    """The hard Sherlock's suspicion: the normal one's plus how unlikely its approaches were for someone acting on
    their own (approach_evidence)."""
    base = suspicion(view, memory, q)
    return base if base == -99 else base + memory.get("evidence", {}).get(q, 0)


def reach(view, pid):
    return max((view.dist(g, pid) for g in view.grids(pid)), default=0)


def awake(view, q):
    return not view.pawns.get(q, {}).get("isBlind")


def watched(view, grid, dark, watchers, room_of_target=None):
    """Could anyone see what happens on that square at the end of the turn?
    watchers: {character: list of squares where it can end}. In a blackout only whoever
    ends on the same square counts; with light, anyone in the room. Witness dogs too."""
    room, gid = grid.get("roomId"), grid.get("gridId")
    for ends in watchers.values():
        for g in ends:
            if (g.get("gridId") == gid) if dark else (g.get("roomId") == room):
                return True
    return view.threat_witness(room)


def assault_is_certain(view, killer, target, watchers):
    """Assault only if it is safe: wherever the target goes, the killer gets there and nobody sees it."""
    kr = reach(view, killer)
    tg = view.grids(target)
    if not tg or kr <= 0:
        return False
    dark = view.dark and not view.pawns[target].get("isNoBlack")
    for g in tg:
        if view.dist(g, killer) > kr or watched(view, g, dark, watchers):
            return False
    return True


def walk(view, pid):
    """Squares reached walking: making someone run draws Sherlock's attention."""
    return [g for g in view.grids(pid) if view.self_dist(pid, g) <= WALK_RANGE] or view.grids(pid)


def fusebox_order(view, idx, pid, kind, walking=True):
    """Send pid to a found fuse box to break it (BOARD: one that isn't protected) or to bring the light back from it
    (REPAIR: any working one; the broken one is disabled), if it can get there this turn. The order goes on the fuse
    box's square, pointing at it, like a search, and like a search, no teammate is sent to the same one this turn
    (seen 2026-12-07: Moriarty and Irene both sent someone to break the same box)."""
    grids = view.grids(pid)
    if walking:
        grids = [g for g in grids if view.self_dist(pid, g) <= WALK_RANGE]
    best = None
    for box, sq in sorted((view.breakable if kind == BOARD else view.fuseboxes).items()):
        for g in grids:
            if g.get("gridId") == sq or any(o.get("id") == box for o in g.get("searchObjects") or []):
                if best is None or view.danger(g) < view.danger(best[0]):
                    best = (g, box)
                break
    if not best:
        return None
    (view.breakable if kind == BOARD else view.fuseboxes).pop(best[1], None)
    return order(view, idx, pid, kind, best[0], best[1])


def blackout_helps(view, killer, target):
    """Moriarty's side: is breaking a fuse box now worth it? The dark comes next turn and lasts 2: only if the
    killer is armed, close enough to reach the target in those turns, and the target has (or can get) company that
    would see a murder with the light on. A target the dark doesn't affect (isNoBlack) is no use."""
    if view.dark or not view.breakable or killer not in view.pawns or target not in view.pawns:
        return False
    k, t = view.pawns[killer], view.pawns[target]
    left = turns_left(view)
    if not k.get("isHaveWeapon") or t.get("isNoBlack") or (left is not None and left < 1):
        return False
    if view.pair_distance(killer, target) > 2 * max(WALK_RANGE, reach(view, killer)):
        return False
    troom = t.get("roomId")
    others = [q for q in view.ids() if q not in (killer, target) and awake(view, q)]
    return any(view.pawns[q].get("roomId") == troom or any(g.get("roomId") == troom for g in view.grids(q))
               for q in others)


def blackout_order(view, idx, killer, target, used, rng, predicted=()):
    """Break a found fuse box with a character that is not the killer (whoever breaks it draws Sherlock's eye: better
    an innocent) nor the target, walking, and one Sherlock isn't expected to order (they would clash)."""
    cands = [q for q in view.ids() if q not in used and q not in (killer, target) and q not in predicted
             and view.grids(q)]
    rng.shuffle(cands)
    for q in cands:
        o = fusebox_order(view, idx, q, BOARD)
        if o:
            return o
    return None


def repair_order(view, idx, pool, rng):
    """Sherlock's side in the dark: fix a found fuse box with whoever can get there (running if needed), better
    someone already ruled out as the killer and not a possible target (the target shouldn't wander off alone)."""
    if not view.dark or not view.fuseboxes:
        return None
    for q in sorted(pool, key=lambda q: (bool(view.pawns[q].get("isKillerCandidate", 1)),
                                         bool(view.pawns[q].get("isTargetCandidate", 1)), rng.random())):
        o = fusebox_order(view, idx, q, REPAIR, walking=False)
        if o:
            return o
    return None


def stacks(view, q):
    """Hunger and injury stacks (hungryCount + injureCount): at 2 the character is blind (isBlind)."""
    p = view.pawns.get(q, {})
    try:
        return int(p.get("hungryCount", 0) or 0) + int(p.get("injureCount", 0) or 0)
    except (TypeError, ValueError):
        return 0


def carried(view, pid, item_type):
    """Ids of the items of that type the character carries."""
    out = []
    for i in view.pawns.get(pid, {}).get("itemList") or []:
        try:
            if int(i.get("itemType", -1)) == item_type:
                out.append(int(i["itemId"]))
        except (TypeError, ValueError, KeyError):
            continue
    return out


def injured(view, q):
    p = view.pawns.get(q, {})
    try:
        return int(p.get("injureCount", 0) or 0) + int(bool(int(p.get("isInjure", 0) or 0)))
    except (TypeError, ValueError):
        return 0


def hungry(view, q):
    p = view.pawns.get(q, {})
    try:
        return bool(int(p.get("isHungry", 0) or 0) or int(p.get("hungryCount", 0) or 0))
    except (TypeError, ValueError):
        return False


def care_orders(view, idx, kind, patients, givers, free, planned, room, rng):
    """Heal (POTION) or feed (FEED) the first patient someone can reach. patients: in order of priority; givers:
    characters that can be ordered; free: characters that can still get a "stay" order; planned: {character: square}
    already sent somewhere this turn; room: orders left. Returns the orders (the care, plus maybe the patient's).
    The care goes where the patient is now, and only to a patient who stays there: a hungry or injured character
    acts late in the turn ("ailing pawns move down in the turn order"), so one sent elsewhere is not there yet when
    the care arrives (tested 2026-12-07). With an order to spare, the patient is told to stay."""
    item_type = ITEM_POTION if kind == POTION else ITEM_FOOD
    if room <= 0:
        return []
    for v in patients:
        if kind == FEED and carried(view, v, ITEM_FOOD):
            continue                    # carries food already
        dest = view.here(v)
        if v in planned and planned[v].get("gridId") != dest.get("gridId"):
            continue                    # goes somewhere else this turn
        for giver in sorted(givers, key=lambda q: (q != v, rng.random())):
            items = carried(view, giver, item_type)
            if not items or (kind == FEED and giver == v):
                continue
            g = next((x for x in view.grids(giver) if x.get("gridId") == dest.get("gridId")), None)
            if g is None:
                continue
            o = order(view, idx, giver, kind, g, view.pawns[v].get("uniqId", -1))
            o["itemId"] = items[0]
            out = [o]
            if giver != v and v not in planned and v in free and room >= 2:
                stay = next((x for x in view.grids(v) if x.get("gridId") == dest.get("gridId")), None)
                if stay is not None:
                    out.append(order(view, idx, v, MOVE, stay))
            return out
    return []


def sherlock_care(view, idx, pool, planned, room, rng, trusted):
    """Sherlock's side: heal the injured first (possible targets first, the worst first), then feed the hungry, only
    characters it trusts. pool: the characters it can order; planned: {character: square} already decided."""
    out = []
    for kind, need in ((POTION, injured), (FEED, hungry)):
        left = room - len(out)
        if left <= 0:
            break
        pats = sorted([q for q in view.ids() if need(view, q) and trusted(q)],
                      key=lambda q: (not view.pawns[q].get("isTargetCandidate", 1), -int(need(view, q)), rng.random()))
        busy = {o["pawnId"] for o in out}
        plan = dict(planned)
        for o in out:
            plan[o["pawnId"]] = {"gridId": o["grid"]}
        got = care_orders(view, idx, kind, pats, [q for q in pool if q not in busy], [q for q in pool if q not in busy],
                          plan, left, rng)
        out += got
    return out


def killer_care(view, idx, killer, target, orders, used, room, rng):
    """Moriarty's side: heal its injured killer (an injured one reaches less) and feed it if it is hungry with no food.
    orders: what the plan already gives; used: characters it can't order. The care only reaches a killer that stays
    put, so a killer that is only walking somewhere waits where it is for it (its order in 'orders' is changed);
    one sent to strike or anything else is left alone."""
    out = []
    for kind, need in ((POTION, injured), (FEED, hungry)):
        left = room - len(out)
        if left <= 0 or not need(view, killer):
            continue
        busy = set(used) | {o["pawnId"] for o in orders + out}
        plan = {o["pawnId"]: {"gridId": o["grid"]} for o in orders + out}
        here = view.here(killer).get("gridId")
        stay = next((g for g in view.grids(killer) if g.get("gridId") == here), None)
        walk = next((i for i, o in enumerate(orders) if o["pawnId"] == killer and o["type"] == MOVE), None)
        if walk is not None and stay is not None:
            plan[killer] = {"gridId": here}
        givers = [q for q in view.ids() if q not in busy and q != target]
        got = care_orders(view, idx, kind, [killer], givers, [], plan, left, rng)
        if got and walk is not None and stay is not None:
            orders[walk] = order(view, idx, killer, MOVE, stay)     # waits here for the care
        out += got
    return out


def next_to(a, b):
    """Squares side by side (the four directions); the caller checks they are in the same room, which also keeps
    apart the floors whose ids look alike."""
    (ax, az), (bx, bz) = View.xy(a), View.xy(b)
    return abs(ax - bx) + abs(az - bz) == 1


def spray_order(view, idx, pool, square, room, rng):
    """Tear spray on 'square' (in 'room') by someone in pool who carries a spray. As in the game's order screen, the
    character goes to a square next to it (same room) and sprays it (left/up/right/down): it never stands in the gas.
    The order's "target" is the sprayed square; with "no square" (NO_TARGET) the game only moved the character, and
    a sprayed own square gassed the sprayer (tested 2026-12-07)."""
    for q in sorted(pool, key=lambda q: rng.random()):
        sprays = carried(view, q, ITEM_SPRAY)
        if not sprays:
            continue
        spots = [g for g in view.grids(q) if g.get("roomId") == room and g.get("gridId") != square
                 and next_to(g["gridId"], square)]
        if not spots:
            continue
        g = min(spots, key=lambda g: (view.self_dist(q, g), view.danger(g), rng.random()))
        o = order(view, idx, q, SPRAY, g)
        o["itemId"] = sprays[0]
        o["target"] = int(square)
        return o
    return None


def on_square(view, square):
    return [q for q in view.ids() if view.pawns[q].get("gridId") == square]


def sherlock_spray(view, idx, pool, sus, threshold, rng):
    """Sherlock's side: gas the square of a clear, armed suspect who is next to a possible target (2 squares or
    less). The gas injures whoever stays in it, and an injured character reaches less and acts later in the turn:
    it hinders the villain. Never a square where a possible target (other than the suspect) stands."""
    for q in sorted(view.ids(), key=lambda q: -sus.get(q, -99)):
        if sus.get(q, -99) < threshold or not view.pawns[q].get("isHaveWeapon") or not awake(view, q):
            continue
        near = [v for v in view.ids() if v != q and view.pawns[v].get("isTargetCandidate", 1)
                and view.pair_distance(q, v) <= 2]
        if not near:
            continue
        p = view.pawns[q]
        sq = p.get("gridId")
        if sq is None or any(v != q and view.pawns[v].get("isTargetCandidate", 1) for v in on_square(view, sq)):
            continue
        o = spray_order(view, idx, [x for x in pool if x != q], sq, p.get("roomId"), rng)
        if o:
            return o
    return None


def moriarty_spray(view, idx, killer, target, used, rng, predicted=(), planned=()):
    """Moriarty's side: the armed killer is within reach of the target's room but not in it yet: gas the square of
    someone with the target: the injury is one more stack, so a witness already hungry or injured goes blind (2
    stacks) and can't see the murder (those first); any other reaches less and acts later, and can't keep up with
    her. Never the square of the killer or the target, nor one where its own orders send someone (planned)."""
    k, t = view.pawns[killer], view.pawns[target]
    troom = t.get("roomId")
    if not k.get("isHaveWeapon") or k.get("roomId") == troom or view.pair_distance(killer, target) > reach(view, killer):
        return None
    avoid = {k.get("gridId"), t.get("gridId")} | set(planned)
    squares = []
    for w in sorted(view.room_mates(target), key=lambda w: (stacks(view, w) != 1, w not in predicted, rng.random())):
        sq = view.pawns[w].get("gridId")
        if w != killer and awake(view, w) and sq not in avoid and sq not in squares:
            squares.append(sq)
    pool = [q for q in view.ids() if q not in used and q not in (killer, target)]
    for sq in squares:
        o = spray_order(view, idx, pool, sq, troom, rng)
        if o:
            return o
    return None


def object_order(view, idx, pid, kind, square, target_id, walking=False):
    """Send pid to a square of the house to act on what is there (a leak, a dog, an item, a passage)."""
    for g in view.grids(pid):
        if g.get("gridId") == square and (not walking or view.self_dist(pid, g) <= WALK_RANGE):
            return order(view, idx, pid, kind, g, target_id)
    return None


def item_type(view, item):
    return view.item_types[item] if 0 <= item < len(view.item_types) else -1


def claim(view, kind, entry):
    """Someone on this side was sent to it: it leaves the side's view for this turn, so no teammate is sent
    to the same leak, dog, item or passage (one per turn: the second order would be wasted)."""
    rows = getattr(view, kind)
    if entry in rows:
        setattr(view, kind, [r for r in rows if r != entry])


def sherlock_house(view, idx, pool, trusted, room, rng):
    """Sherlock's side, one order at most: fix a gas leak (whoever reaches it, trusted first); otherwise an armed
    character it trusts attacks a dog; otherwise someone it trusts picks up a weapon, medicine or spray from the
    floor (out of the killer's hands), walking. Only someone with a free slot for it is sent (has_room): with
    the slot full, picking it up would only drop something else in its place."""
    if room <= 0:
        return []
    order_by_trust = sorted(pool, key=lambda q: (not trusted(q), rng.random()))
    for e in view.leaks:
        for q in order_by_trust:
            o = object_order(view, idx, q, GASPIPE, e[1], e[0])
            if o:
                claim(view, "leaks", e)
                return [o]
    for e in view.dogs:
        for q in order_by_trust:
            if trusted(q) and view.pawns[q].get("isHaveWeapon"):
                o = object_order(view, idx, q, ATTACK, e[1], e[0])
                if o:
                    claim(view, "dogs", e)
                    return [o]
    for e in view.drops:
        kind = item_type(view, e[2])
        if kind in (ITEM_WEAPON, ITEM_POTION, ITEM_SPRAY):
            for q in order_by_trust:
                if trusted(q) and has_room(view, q, kind):
                    o = object_order(view, idx, q, PICK, e[1], e[0], walking=True)
                    if o:
                        claim(view, "drops", e)
                        return [o]
    return []


def fits(view, pid, furniture):
    """False if this side knows the furniture holds a weapon or food and the character has no room for it."""
    if furniture in view.weapon_objects:
        return has_room(view, pid, ITEM_WEAPON)
    if furniture in view.food_objects:
        return has_room(view, pid, ITEM_FOOD)
    return True


def has_room(view, pid, kind):
    """A character carries one weapon and two other items; picking up one more drops one to make room."""
    p = view.pawns.get(pid, {})
    if kind == ITEM_WEAPON:
        return not p.get("isHaveWeapon")
    others = 0
    for i in p.get("itemList") or []:
        try:
            others += int(i.get("itemType", -1)) != ITEM_WEAPON
        except (TypeError, ValueError):
            continue
    return others < 2


def pick_weapon(view, idx, pid):
    """A weapon on the floor within walking reach."""
    for e in view.drops:
        if item_type(view, e[2]) == ITEM_WEAPON:
            o = object_order(view, idx, pid, PICK, e[1], e[0], walking=True)
            if o:
                claim(view, "drops", e)
                return o
    return None


def open_byway(view, idx, pool, rng):
    """Moriarty's side: open a discovered secret passage (it counts for Moriarty) with someone who walks there."""
    for e in view.byways:
        for q in sorted(pool, key=lambda q: rng.random()):
            o = object_order(view, idx, q, BYWAY, e[1], e[0], walking=True)
            if o:
                claim(view, "byways", e)
                return o
    return None


def lure(view, idx, w, target, rng):
    """Move a witness away from the target, better towards a hazard (gas, dogs), always walking
    (if it runs, Sherlock gets suspicious)."""
    troom = view.pawns[target].get("roomId")

    def value(g):
        return (3 * view.danger(g) + view.dist(g, target) - (5 if g.get("roomId") == troom else 0), rng.random())
    g = max(walk(view, w), key=value)
    return order(view, idx, w, MOVE, g), g


def has_food(view, pid):
    return any(int(i.get("itemType", -1)) == 1 for i in view.pawns.get(pid, {}).get("itemList") or [])


def search_no_food(view, idx, pid, grids, rng, prefer=None):
    """Search or move without taking food: the others are better off staying hungry."""
    saved = set(view.unavailable)
    view.unavailable |= view.food_objects
    try:
        o = search_or_move(view, idx, pid, grids, rng, prefer)
    finally:
        added = view.unavailable - saved - view.food_objects
        view.unavailable = saved | added
    return o


# ------------------------------------------------------------------ hard: Moriarty
def plan_moriarty_hard(view, idx, killer, target, n_orders, rng, taken=(), memory=None):
    """Hard Moriarty: the one below (_moriarty_hard_core); without an assault, it doesn't order its killer when
    Sherlock is likely to (predict_sherlock) and its spare orders are not wasted (fill_free_orders), even on
    characters Sherlock may order too."""
    orders, assault = _moriarty_hard_core(view, idx, killer, target, n_orders, rng, taken)
    if assault:
        return orders, True
    pred = predict_sherlock(view, memory or new_memory(), rng)
    # if Sherlock is likely to order the killer, it lets it act on its own (a clash would show Moriarty's hand),
    # unless the order kills: standing on the target's square, armed
    tgrid = view.pawns[target].get("gridId")
    armed = view.pawns[killer].get("isHaveWeapon")
    orders = [o for o in orders if o["pawnId"] != killer or killer not in pred
              or (armed and o["type"] == MOVE and o["grid"] == tgrid)]
    # its spare orders may clash with Sherlock's: on an innocent, that only points Sherlock at the wrong one
    # (it made Hard Moriarty much harder to catch in simulated matches; Expert and up still avoid clashes)
    return fill_free_orders(view, idx, killer, target, orders, n_orders, rng, taken, ()), False


def fill_free_orders(view, idx, killer, target, orders, n_orders, rng, taken, predicted):
    """Hard and above: Moriarty doesn't waste orders, but doesn't take risks without a reason either. Its
    spare ones always walk, like the character would on its own. The chores (0-0c) are worth a clash with Sherlock on an
    innocent; the rest (1-3) go to characters Sherlock isn't going to order (predicted: a clash would show its hand):
    0. heal an injured killer and feed a hungry one with no food (killer_care);
    0b. gas the square of someone with the target when the armed killer is close (moriarty_spray);
    0c. break a found fuse box when the dark would help the murder (blackout_helps), with an innocent;
    1. move a possible witness away from the target (someone who could reach her room);
    2. open a discovered secret passage;
    3. otherwise, search or move without taking food, without getting close to the target (it doesn't spoil its murder).
    It never orders the killer (the plan decides that) or the target."""
    out = list(orders)
    used = set(taken) | {killer, target} | {o["pawnId"] for o in out}
    # heal / feed the killer (itself, if the plan left it without an order)
    self_ok = killer not in taken and not any(o["pawnId"] == killer for o in out)
    for o in killer_care(view, idx, killer, target, out, used - ({killer} if self_ok else set()),
                         n_orders - len(out), rng):
        out.append(o)
        used.add(o["pawnId"])
    if len(out) < n_orders:
        o = moriarty_spray(view, idx, killer, target, used, rng, predicted, planned=[o["grid"] for o in out])
        if o:
            out.append(o)
            used.add(o["pawnId"])
    if len(out) < n_orders and blackout_helps(view, killer, target):
        o = blackout_order(view, idx, killer, target, used, rng)
        if o:
            out.append(o)
            used.add(o["pawnId"])
    # blind characters still take orders (they just see nothing): fine for the chores, never worth luring away
    free = [q for q in view.ids() if q not in used and q not in predicted and view.grids(q)]
    troom = view.pawns[target].get("roomId")
    rooms = {g.get("roomId") for g in view.grids(target)} | {troom}
    witnesses = sorted([q for q in free if awake(view, q) and any(g.get("roomId") in rooms for g in view.grids(q))],
                       key=lambda q: (view.pawns[q].get("roomId") != troom, view.pair_distance(q, target)))
    for q in witnesses:
        if len(out) >= n_orders:
            return out
        o, g = lure(view, idx, q, target, rng)
        if g.get("roomId") not in rooms:
            out.append(o)
            used.add(q)
    if len(out) < n_orders:
        o = open_byway(view, idx, [q for q in free if q not in used], rng)
        if o:
            out.append(o)
            used.add(o["pawnId"])
    rest = [q for q in free if q not in used]
    rng.shuffle(rest)
    for q in rest:
        if len(out) >= n_orders:
            break
        away = [g for g in walk(view, q) if g.get("roomId") not in rooms]
        o = search_no_food(view, idx, q, away, rng) if away else None
        if o:
            out.append(o)
    return out


def _moriarty_hard_core(view, idx, killer, target, n_orders, rng, taken=(), stalk_far=True):
    """Hard Moriarty:
    - Assault only when it is safe: the target can't escape the killer's reach and no
      witness can end in her room (working out how far each one can walk). In a
      blackout only whoever ends on the same square counts, so it takes advantage of the dark.
    - Its killer always armed and fed: if it has no weapon it goes for the one it knows about (or
      gets closer to it) and if it carries no food, it takes the one it knows (hungry with food on it, it eats its
      own); armed, it sometimes takes a second while it has room.
    - With a weapon it prefers to stand on the target's square when nobody can see it: if the
      target doesn't move, she falls at the end of the turn without it being revealed.
    - It gives as few orders as possible: each order that clashes with a Sherlock one gives it away. It only uses
      the second order if it gets the kill with it (moving the only witness away); with nothing to do, it doesn't
      even move its killer and lets it act on its own, like everyone else (stalk_far: unless it is far from the
      target).
    - It never makes anyone run (Sherlock suspects whoever runs) and doesn't let the others take
      food."""
    used = set(taken) | {target}
    k = view.pawns[killer]
    armed = bool(k.get("isHaveWeapon"))
    others = [q for q in view.ids() if q not in (killer, target) and awake(view, q)]
    watchers = {q: view.grids(q) or [view.here(q)] for q in others}
    tgrids = view.grids(target)
    troom = view.pawns[target].get("roomId")

    def threatens(q):     # can end in some room the target can go to
        rooms = {g.get("roomId") for g in tgrids} | {troom}
        return any(g.get("roomId") in rooms for g in watchers[q])

    blockers = sorted([q for q in others if q not in used and view.grids(q) and threatens(q)],
                      key=lambda q: (view.pawns[q].get("roomId") != troom, view.pair_distance(q, target)))
    if killer in used or not view.grids(killer):
        return [], False
    kwalk = walk(view, killer)
    dark = view.dark and not view.pawns[target].get("isNoBlack")

    def with_one_lure(test):
        """Tries without extra orders and, if that isn't enough, moving a single witness away."""
        if test(watchers):
            return []
        if n_orders < 2:
            return None
        for w in blockers[:3]:
            extra, g = lure(view, idx, w, target, rng)
            ws = dict(watchers)
            ws[w] = [g]
            if test(ws):
                return [extra]
        return None

    def grab(kinds, prefer=None):
        """Search a known piece of furniture (weapon or food) within walking reach."""
        opts = [(g, o) for g in kwalk for o in view.searchable(g) if o in kinds]
        if not opts:
            return None
        g, o = min(opts, key=lambda go: (view.danger(go[0]), view.dist(go[0], prefer) if prefer is not None else 0,
                                          rng.random()))
        return order(view, idx, killer, SEARCH, g, o)

    def toward(kinds):
        """Get closer to a known piece of furniture that isn't within reach yet: some character has it close."""
        holders = [q for q in view.ids() if q != killer and
                   any(o in kinds for g in view.grids(q) for o in view.searchable(g))]
        if not holders:
            return None
        q = min(holders, key=lambda q: view.pair_distance(killer, q))
        g = min(kwalk, key=lambda g: (view.dist(g, q), view.danger(g), rng.random()))
        return order(view, idx, killer, MOVE, g)

    if armed:
        # 1. Safe assault
        extra = with_one_lure(lambda ws: assault_is_certain(view, killer, target, ws))
        if extra is not None:
            return [assault_order(view, idx, killer, target)] + extra, True
    fed = has_food(view, killer)        # hungry with food on it, it eats its own
    spare = grab(view.food_objects, prefer=target) if has_room(view, killer, ITEM_FOOD) else None
    food = None if fed else spare
    # 2. When hungry, eat first (hungry, it reaches less far)
    if food and k.get("isHungry"):
        return [food], False
    if not armed:
        # 3. Arm itself: the weapon it knows about; if it isn't at hand, take spare food or get closer to the weapon
        o = pick_weapon(view, idx, killer) or grab(view.weapon_objects, prefer=target) or food or \
            toward(view.weapon_objects) or \
            search_no_food(view, idx, killer, kwalk, rng, prefer=target)
        return ([o] if o else []), False
    # 3b. Armed: get food if it has none, or a second one while it has room (sometimes, so as not to be
    #     predictable; less often for the second)
    if spare and rng.random() < (0.25 if fed else 0.5):
        return [spare], False
    # 4. Stand on the target's square without anyone seeing it
    here = next((g for g in kwalk if view.dist(g, target) == 0), None)
    if here is not None:
        extra = with_one_lure(lambda ws: not watched(view, here, dark, ws))
        if extra is not None:
            return [order(view, idx, killer, MOVE, here)] + extra, False
    # 5. No chance: it lets its killer act on its own (it gives no clues: stalking the target is what gave the killer
    #    away the most in simulated matches, 2026-12-07)...
    if view.pair_distance(killer, target) <= 3 or not stalk_far:
        return [], False
    # ...and if it is far (Hard), it gets closer to her, 2 squares away, walking
    g = min(kwalk, key=lambda g: (abs(view.dist(g, target) - 2), view.danger(g), rng.random()))
    return [order(view, idx, killer, MOVE, g)], False


# ------------------------------------------------------------------ hard: Sherlock
def plan_sherlock_hard(view, idx, n_orders, rng, taken, memory, sus_fn=None, probes=1):
    """Hard Sherlock (only with what a player sees):
    - It protects the most exposed possible target first, bringing her close to trusted people and away from
      armed suspects.
    - It uses as an escort whoever is already ruled out as the killer; if they are also ruled out as the
      target, they can share a square with her.
    - It doesn't waste orders on characters Moriarty already controls and moves the most suspicious away.
    - The rest, together 3 squares apart or less so nobody is left alone.
    - In the dark, it first sends someone to fix a found fuse box (trusted, if possible); then it heals the
      injured and feeds the hungry, except suspects (sherlock_care), and sprays a clear armed suspect next to a
      possible target (sherlock_spray); it fixes gas leaks, attacks dogs and picks up dangerous items (sherlock_house)."""
    orders, used = [], set(taken)
    ids = view.ids()
    pw = view.pawns
    sus = {q: (sus_fn or suspicion_hard)(view, memory, q) for q in ids}
    cleared = [q for q in ids if not pw[q].get("isKillerCandidate", 1)]
    cleared_both = [q for q in cleared if not pw[q].get("isTargetCandidate", 1)]
    targets = [q for q in ids if pw[q].get("isTargetCandidate", 1)]
    armed_sus = [q for q in ids if pw[q].get("isHaveWeapon") and sus[q] > -99]
    planned = {}          # character -> square we send it to

    def orderable(q):
        return q not in used and view.grids(q) and q not in memory["moriarty"]

    def risk(g, who):
        """Risk of ending on that square for a possible target: armed suspects who get there."""
        return sum(1 for a in armed_sus if a != who and any(x.get("gridId") == g.get("gridId") for x in view.grids(a)))

    def add(q, kind, g, target_id=-1):
        orders.append(order(view, idx, q, kind, g, target_id))
        used.add(q)
        planned[q] = g

    def exposure(v):
        room = pw[v].get("roomId")
        guards = [q for q in cleared if q != v and pw[q].get("roomId") == room]
        near_armed = sum(1 for a in armed_sus if a != v and view.pair_distance(a, v) <= 3)
        return (len(guards) == 0) * 2 + near_armed + (len(view.room_mates(v)) == 0)

    def go(q, must, nice=lambda g: 0):
        """Send q to one of its best squares and search there if it can (early on nobody is ruled out, so
        protecting would otherwise take every order and nobody would search). 'must' is never traded away;
        'nice' (friends next to it) can be lower for a square with something to search, down to 2."""
        opts = view.grids(q)
        best = max(must(g) for g in opts)
        top = [g for g in opts if must(g) == best]
        most = max(nice(g) for g in top)
        with_obj = [g for g in top if nice(g) >= min(most, 2) and view.searchable(g)]
        if with_obj:
            g = max(with_obj, key=lambda g: (nice(g), rng.random()))
            add(q, SEARCH, g, rng.choice(view.searchable(g)))
        else:
            add(q, MOVE, rng.choice([g for g in top if nice(g) == most]))

    def push_away(q):
        far = max(view.grids(q), key=lambda g: (min((view.dist(g, v) for v in targets if v != q), default=0),
                                                  -view.danger(g), rng.random()))
        add(q, MOVE, far)

    # 0. In the dark, fix a found fuse box (with someone who can be trusted, if possible)
    fix = repair_order(view, idx, [q for q in ids if orderable(q)], rng) if n_orders else None
    if fix:
        q = fix["pawnId"]
        add(q, REPAIR, next(g for g in view.grids(q) if g.get("gridId") == fix["grid"]), fix["targetId"])

    # 0a. Heal the injured and feed the hungry (not anyone it finds suspicious)
    for o in sherlock_care(view, idx, [q for q in ids if orderable(q)], planned, n_orders - len(orders), rng,
                           trusted=lambda q: sus[q] < 3):
        add(o["pawnId"], o["type"], next(g for g in view.grids(o["pawnId"]) if g.get("gridId") == o["grid"]),
            o["targetId"])
        if "itemId" in o:
            orders[-1]["itemId"] = o["itemId"]
    # 0a'. Tear spray on a clear, armed suspect next to a possible target
    if len(orders) < n_orders:
        o = sherlock_spray(view, idx, [q for q in ids if orderable(q)], sus, 3, rng)
        if o:
            orders.append(o)
            used.add(o["pawnId"])
            planned[o["pawnId"]] = next(g for g in view.grids(o["pawnId"]) if g.get("gridId") == o["grid"])
    # 0a''. Gas leaks, dogs and dangerous items on the floor
    for o in sherlock_house(view, idx, [q for q in ids if orderable(q)], lambda q: sus[q] < 3,
                            n_orders - len(orders), rng):
        orders.append(o)
        used.add(o["pawnId"])
        planned[o["pawnId"]] = next(g for g in view.grids(o["pawnId"]) if g.get("gridId") == o["grid"])

    # 1. Most exposed possible target: with an escort and away from armed ones
    for v in sorted(targets, key=lambda v: (-exposure(v), rng.random())):
        if len(orders) >= n_orders:
            break
        if exposure(v) == 0:
            break
        if orderable(v):
            friends = [q for q in cleared if q != v] or [q for q in ids if q != v and sus[q] <= 0]

            go(v, lambda g, v=v: (-risk(g, v), -view.danger(g)),
               lambda g, friends=friends: sum(1 for f in friends if view.dist(g, f) <= 1))
        # ruled-out escort
        dest = planned.get(v) or view.here(v)
        guard = next((q for q in sorted(cleared, key=lambda q: view.pair_distance(q, v))
                      if q != v and orderable(q)), None)
        if guard is not None and len(orders) < n_orders:
            same_ok = guard in cleared_both

            def closeness(g, guard=guard, same_ok=same_ok, dest=dest):
                d = 0 if g.get("gridId") == dest.get("gridId") else (1 if g.get("roomId") == dest.get("roomId") else 3)
                if d == 0 and not same_ok and risk(g, guard):
                    d = 2            # don't share a square if an armed one can get there
                return (-d, -view.danger(g))
            go(guard, closeness)

    # 2. Move the most suspicious away from the possible targets (if Moriarty also moves them, it shows)
    done = 0
    for q in sorted(ids, key=lambda q: -sus[q]):
        if len(orders) >= n_orders or sus[q] <= 0 or done >= probes:
            break
        if orderable(q):
            push_away(q)
            done += 1

    # 3. The rest: all together (3 squares apart or less) and searching if possible
    rest = [q for q in ids if orderable(q)]
    for q in sorted(rest, key=lambda q: (len(view.room_mates(q)), rng.random())):
        if len(orders) >= n_orders:
            break
        others = [x for x in ids if x != q]

        def company(g):
            return sum(1 for x in others if view.dist(g, x) <= 3) - 2 * view.danger(g)
        best = max(company(g) for g in view.grids(q))
        good = [g for g in view.grids(q) if company(g) >= best - 1]
        with_obj = [g for g in good if view.searchable(g)]
        if with_obj:
            g = rng.choice(with_obj)
            add(q, SEARCH, g, rng.choice(view.searchable(g)))
        else:
            add(q, MOVE, rng.choice([g for g in good if company(g) == best]))
    return orders


# ------------------------------------------------------------------ expert
# The same rules as everyone: only what a person in that role would see. What changes is how it thinks.
def chase_order(view, idx, killer, target, pred, rng):
    """Go for the target: as close as possible to where she will be (if Sherlock is expected to move her, from there), and
    better on her same square, where she falls at the end of the turn if nobody sees it. It runs if needed."""
    goal = pred.get(target)

    def gap(g):
        if goal is not None:
            return 0 if g.get("gridId") == goal.get("gridId") else (1 if g.get("roomId") == goal.get("roomId") else 2)
        return view.dist(g, target)
    g = min(view.grids(killer), key=lambda g: (gap(g), view.dist(g, target), view.danger(g), rng.random()))
    return order(view, idx, killer, MOVE, g)


def turns_left(view):
    """Turns left after this one (None if not known)."""
    if not view.max_turn:
        return None
    return int(view.max_turn) - int(view.turn)


def suspicion_expert(view, memory, q):
    """The expert Sherlock's suspicion: the hard one's, with each approach to a possible target weighed three times
    as much by how unlikely it was for someone acting on their own (approach_evidence). Neither running nor Moriarty's
    hand (overridden order) weigh more: decoys run on purpose and Moriarty's spare orders clash on innocents. Only
    what piled up over the match counts, not where someone happens to stand right now (each tested in simulated
    matches, 2026-12-07). Whoever is already ruled out as the killer doesn't count."""
    base = suspicion(view, memory, q)
    return base if base == -99 else base + 3 * memory.get("evidence", {}).get(q, 0)


def plan_sherlock_expert(view, idx, n_orders, rng, taken, memory):
    """Expert Sherlock: like the hard one, but
    - it suspects with more judgement (suspicion_expert);
    - it moves away and probes up to two suspects: ordering them something reveals whether Moriarty moves them (overridden
      order), and moves them away from the possible targets along the way;
    - in the last two turns, the spare orders go to moving suspects away (up to three)."""
    left = turns_left(view)
    end = left is not None and left <= 1
    return plan_sherlock_hard(view, idx, n_orders, rng, taken, memory, sus_fn=suspicion_expert,
                              probes=3 if end else 2)


def predict_sherlock(view, memory, rng):
    """What Sherlock would order this turn with what is seen in the match (its way of thinking is simulated).
    Returns {character: expected square}. It looks at nothing hidden: no weapons in furniture or anything of
    Moriarty's side. It expects 4 orders (Sherlock's 3 and Watson's): missing Watson's let the killer clash on
    turn 1 in most simulated matches (2026-12-07)."""
    v = copy.copy(view)
    v.unavailable = set(view.unavailable)
    v.fuseboxes, v.breakable = dict(view.fuseboxes), dict(view.breakable)
    v.weapon_objects, v.food_objects = set(), set()
    try:
        orders = plan_sherlock_hard(v, -1, 4, random.Random(rng.random()), set(), memory)
    except Exception:  # noqa: BLE001  (a failed prediction must not break the turn)
        return {}
    out = {}
    for o in orders:
        g = next((x for x in view.grids(o["pawnId"]) if x.get("gridId") == o["grid"]), None)
        if g is not None:
            out[o["pawnId"]] = g
    return out


def killer_is_hot(view, memory, killer, threshold=3):
    """The killer is already the main suspect in Sherlock's eyes."""
    mine = suspicion_expert(view, memory, killer)
    rest = [suspicion_expert(view, memory, q) for q in view.ids() if q != killer]
    return mine >= threshold and mine >= max(rest, default=-99)


def frame_decoy(view, idx, killer, target, memory, used, rng):
    """Make an innocent look like the killer: make them run towards another possible target (not the real one,
    so as not to leave a witness next to her). Running without a Sherlock order is what gives the most away."""
    cands = [q for q in view.ids() if q not in used and q not in (killer, target)
             and view.pawns[q].get("isKillerCandidate", 1) and view.grids(q)]
    if not cands:
        return None
    q = max(cands, key=lambda q: (suspicion_expert(view, memory, q), rng.random()))
    targets = [v for v in view.ids() if v not in (q, target, killer) and view.pawns[v].get("isTargetCandidate", 1)]
    grids = view.grids(q)
    runs = [g for g in grids if view.self_dist(q, g) > WALK_RANGE] or grids
    troom = view.pawns[target].get("roomId")
    runs = [g for g in runs if g.get("roomId") != troom] or runs
    if targets:
        g = min(runs, key=lambda g: (min(view.dist(g, v) for v in targets), view.danger(g), rng.random()))
    else:
        g = max(runs, key=lambda g: (view.dist(g, target), -view.danger(g), rng.random()))
    return order(view, idx, q, MOVE, g)


def _kill_now(view, idx, killer, target, pred, n_orders, rng, taken, desperate):
    """Last turns: look for the murder counting on what Sherlock will probably do. On the last
    turn, if nothing is safe, it takes the risk (if it doesn't kill, Moriarty doesn't win)."""
    k = view.pawns.get(killer, {})
    if not k.get("isHaveWeapon") or killer in taken or not view.grids(killer):
        return None
    others = [q for q in view.ids() if q not in (killer, target) and awake(view, q)]
    watchers = {q: ([pred[q]] if q in pred else (view.grids(q) or [view.here(q)])) for q in others}
    tgrids = [pred[target]] if target in pred else view.grids(target)
    kr = reach(view, killer)
    dark = view.dark and not view.pawns[target].get("isNoBlack")
    if tgrids and kr > 0 and all(view.dist(g, killer) <= kr and not watched(view, g, dark, watchers) for g in tgrids):
        return [assault_order(view, idx, killer, target)]
    if desperate:
        troom = view.pawns[target].get("roomId")
        now = [q for q in view.room_mates(target) if q != killer and awake(view, q)]
        if not now and not view.threat_witness(troom) and any(view.dist(g, target) == 0 for g in view.grids(killer)):
            return [assault_order(view, idx, killer, target)]
    return None


def plan_moriarty_expert(view, idx, killer, target, n_orders, rng, taken=(), memory=None,
                         kill_window=2, frame_p=0.3, hot_threshold=3, decoy_when_hot=True):
    """Expert Moriarty: the hard one (safe assault, armed, no running, darkness...) and also
    - it foresees Sherlock's orders: if Sherlock is going to move its killer, it doesn't give it an order that doesn't kill
      (they would clash and its hand would show);
    - if its killer is already the main suspect, it hides: it doesn't bring it close to the target and makes
      an innocent run towards another possible target so they look like the killer;
    - in the last turns it looks for the murder counting on what is expected, and on the last one it takes the risk;
    - in the last kill_window + 2 turns, if its armed killer can still reach the target in the turns
      left, it stops hiding and goes for her (running if needed). If it can't, it stays hidden with
      decoys: better a draw (Sherlock doesn't get it right) than being seen and losing."""
    mem = memory or new_memory()
    left = turns_left(view)
    pred = predict_sherlock(view, mem, rng)
    chase = left is not None and left <= kill_window + 2 and bool(view.pawns[killer].get("isHaveWeapon")) \
        and killer not in taken and bool(view.grids(killer)) \
        and view.pair_distance(killer, target) <= reach(view, killer) * (left + 1)   # there is time to get there
    if left is not None and left <= kill_window:
        kill = _kill_now(view, idx, killer, target, pred, n_orders, rng, set(taken) | {target}, desperate=left <= 0)
        if kill:
            return kill, True
    orders, assault = _moriarty_hard_core(view, idx, killer, target, n_orders, rng, taken, stalk_far=False)
    if assault:
        return orders, True
    tgrid = view.pawns[target].get("gridId")
    hot = killer_is_hot(view, mem, killer, hot_threshold)

    def kills(o):           # stand on the target's square, armed: if she stays, she falls at the end of the turn
        return o["pawnId"] == killer and o["type"] == MOVE and o["grid"] == tgrid and \
            view.pawns[killer].get("isHaveWeapon")
    keep = []
    for o in orders:
        if o["pawnId"] == killer and not kills(o):
            if chase:
                continue                    # at the end, the killer's order is to go for the target (below)
            if killer in pred and (left is None or left > 3):
                continue                    # it would clash with Sherlock and give it away
            if hot and o["type"] == MOVE:
                continue                    # low profile: neither approach nor stalk
        keep.append(o)
    if chase and not any(o["pawnId"] == killer for o in keep):
        keep.insert(0, chase_order(view, idx, killer, target, pred, rng))
    used = set(taken) | {target} | {o["pawnId"] for o in keep}
    if len(keep) < n_orders and ((hot and decoy_when_hot) or rng.random() < frame_p):
        d = frame_decoy(view, idx, killer, target, mem, used, rng)
        if d:
            keep.append(d)
    return fill_free_orders(view, idx, killer, target, keep[:n_orders], n_orders, rng, taken, pred), False


def plan_irene_expert(view, idx, killer, target, rng, taken, memory, frame_first=False):
    """Expert Irene (when she beats Sherlock it leaves no trace): moves the target's witness towards a
    hazard; if there is none, breaks a fuse box when the dark helps; otherwise arms the killer; if it already is,
    makes an innocent look guilty. Irene against Sherlock on the same character is a draw, so she prefers
    characters Sherlock isn't expected to order (predict_sherlock) and only falls back on the others."""
    used = set(taken) | {target}
    pred = predict_sherlock(view, memory, rng)

    def first(cands):           # the unpredicted ones first, keeping the order of preference
        return sorted(cands, key=lambda q: q in pred)

    witnesses = [q for q in view.room_mates(target) if q not in used and q != killer and view.grids(q)]
    if witnesses:
        w = min(witnesses, key=lambda q: (q in pred, view.pair_distance(q, target)))
        o, _ = lure(view, idx, w, target, rng)
        return [o]
    if blackout_helps(view, killer, target):
        o = blackout_order(view, idx, killer, target, used, rng, pred) or \
            blackout_order(view, idx, killer, target, used, rng)
        if o:
            return [o]
    k = view.pawns.get(killer, {})
    if killer not in used and view.grids(killer) and not k.get("isHaveWeapon") and not frame_first:
        o = seek_weapon(view, idx, killer, walk(view, killer), rng, prefer=target)
        if o:
            return [o]
    d = frame_decoy(view, idx, killer, target, memory, used | {killer} | set(pred), rng) or \
        frame_decoy(view, idx, killer, target, memory, used | {killer}, rng)
    if d:
        return [d]
    pool = first([q for q in view.ids() if q not in used and q != killer and view.grids(q)])
    if not pool:
        return []
    q = rng.choice([x for x in pool if x not in pred] or pool)
    o = search_or_move(view, idx, q, view.grids(q), rng)
    return [o] if o else []


# ------------------------------------------------------------------ nightmare
# The expert, plus what it learned from the match's people in their earlier matches (profiles.py).
# Without a profile (few matches), it plays like the expert but more aggressive.
def suspicion_nightmare(view, memory, q):
    """The Nightmare Sherlock's suspicion: the expert's plus what gave away this person's killer
    in their matches (if their killer used to run, search, get close...)."""
    base = suspicion_expert(view, memory, q)
    prof = memory.get("prof_moriarty")
    if base == -99 or not prof:
        return base
    w = prof.get("weights") or {}
    learned = (w.get("run", 0) * memory.get("ran", {}).get(q, 0)
               + w.get("search", 0) * memory.get("search", {}).get(q, 0)
               + w.get("approach", 0) * memory.get("approach", {}).get(q, 0)
               + w.get("batting", 0) * (q in memory.get("moriarty", ())))
    return base + 2 * learned


def danger_turn(view, memory):
    """Turn on which this match's Moriarty usually attacks (or one before/after)."""
    prof = memory.get("prof_moriarty")
    if not prof or not prof.get("kill_turns"):
        return False
    return any(abs(int(view.turn) - t) <= 1 for t in prof["kill_turns"])


def plan_sherlock_nightmare(view, idx, n_orders, rng, taken, memory):
    """Nightmare Sherlock: the expert with the learned suspicion. On the turns that person usually
    attacks and on the last two, everything goes to protecting (it only moves the main suspect away)."""
    left = turns_left(view)
    end = left is not None and left <= 1
    tense = danger_turn(view, memory)
    probes = 3 if end else (1 if tense else 2)
    return plan_sherlock_hard(view, idx, n_orders, rng, taken, memory, sus_fn=suspicion_nightmare,
                              probes=probes)


def plan_moriarty_nightmare(view, idx, killer, target, n_orders, rng, taken=(), memory=None):
    """Nightmare Moriarty: the expert adjusted to the match's Sherlock.
    - If that person falls for the decoys (accuses the innocent who ran), decoys almost always; if they don't
      fall for them, few (they would only give Moriarty away).
    - If they usually watch the killer with their orders, it hides its own earlier.
    - It looks for the murder from four turns before the end (the expert, two)."""
    mem = memory or new_memory()
    prof = mem.get("prof_sherlock")
    frame_p, hot = 0.45, 3
    if prof:
        fooled = prof.get("fooled_by_runner")
        if fooled is not None:
            frame_p = 0.9 if fooled >= 0.5 else (0.15 if fooled < 0.25 else 0.45)
        if prof.get("tracks_killer", 1.0) >= 1.4:
            hot = 1.5
    return plan_moriarty_expert(view, idx, killer, target, n_orders, rng, taken, mem,
                                kill_window=4, frame_p=frame_p, hot_threshold=hot,
                                decoy_when_hot=frame_p >= 0.45)
