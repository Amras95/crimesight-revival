/* CRIMESIGHT Revival - stage creator (launcher window).
   The logic (which piece goes in each gap, validation) is in Python (stagelayout.py): here it only
   draws and collects the player's changes. Uses api(), T(), esc() and toast() from index.html. */
const SE = (() => {
  const G = 6;
  const COL = {floor:'#363c80', floorEnt:'#2c6170', block:'rgba(12,14,44,.42)', wall:'#aab0ff', wallSel:'#ffffff', wallBad:'#ff6a6a',
    door:'#ffb347', blocked:'#8a8fb8', byway:'#e04dff', window:'#4fe3ff', wolf:'#ff6a3d', entrance:'#7dffb0',
    gas:'#c8ff5a', spawn:'#ffffff', grid:'rgba(150,160,255,.10)', gridEdge:'rgba(150,160,255,.28)'};
  let CAT = null, LAY = null, VIEW = null, SEL = -1, DRAG = null, CUR_ID = '', BUSY = 0, PENDING = false;
  let SAVED = null, UNDO = [], REDO = [];      // SAVED: the stage as last saved/opened (to warn about unsaved changes)
  let cv, ctx, tr = {s: 8, ox: 0, oy: 0, x0: 0, z1: 0};
  const $ = s => document.querySelector(s);

  /* ---------- coordinates ---------- */
  function fit() {
    const r = cv.parentElement.getBoundingClientRect(), dpr = window.devicePixelRatio || 1;
    cv.width = Math.max(50, r.width * dpr); cv.height = Math.max(50, r.height * dpr);
    const [minX, maxX, minZ, maxZ] = CAT.grid;
    const x0 = G * minX - 3 - 1.5, x1 = G * maxX + 3 + 1.5, z0 = G * minZ - 3 - 1.5, z1 = G * maxZ + 3 + 1.5;
    const s = Math.min(cv.width / (x1 - x0), cv.height / (z1 - z0));
    tr = {s, x0, z1, ox: (cv.width - s * (x1 - x0)) / 2, oy: (cv.height - s * (z1 - z0)) / 2, dpr};
  }
  const sx = x => tr.ox + (x - tr.x0) * tr.s, sz = z => tr.oy + (tr.z1 - z) * tr.s;
  function toWorld(ev) {
    const r = cv.getBoundingClientRect();
    return [((ev.clientX - r.left) * tr.dpr - tr.ox) / tr.s + tr.x0, tr.z1 - ((ev.clientY - r.top) * tr.dpr - tr.oy) / tr.s];
  }
  const cellOf = (x, z) => [Math.round(x / G), Math.round(z / G)];
  function rot(lx, lz, yaw) { const a = yaw * Math.PI / 180, c = Math.cos(a), s = Math.sin(a); return [lx * c + lz * s, -lx * s + lz * c]; }
  function roomAt(i, j) {
    if (!VIEW) return -1;
    for (let k = VIEW.rooms.length - 1; k >= 0; k--) { const r = VIEW.rooms[k]; if (i >= r.i && i < r.i + r.w && j >= r.j && j < r.j + r.d) return k; }
    return -1;
  }

  /* ---------- drawing ---------- */
  function drawRoom(c, t, px, pz, yaw, map, opt) {
    const P = (lx, lz) => { const [x, z] = rot(lx, lz, yaw); return map(px + x, pz + z); };
    const tris = (list, color, seam) => {
      c.beginPath();
      for (const f of list) { let p = P(f[0], f[1]); c.moveTo(p[0], p[1]); p = P(f[2], f[3]); c.lineTo(p[0], p[1]); p = P(f[4], f[5]); c.lineTo(p[0], p[1]); c.closePath(); }
      c.fillStyle = color; c.fill(); if (seam) { c.strokeStyle = color; c.lineWidth = 1; c.stroke(); }
    };
    tris(t.floor, opt.floor, true);
    tris(t.block, COL.block, false);
    c.beginPath();
    for (const e of t.outline) { let p = P(e[0], e[1]); c.moveTo(p[0], p[1]); p = P(e[2], e[3]); c.lineTo(p[0], p[1]); }
    c.strokeStyle = opt.wall; c.lineWidth = opt.lw; c.lineCap = 'round'; c.stroke();
  }
  function bar(x, z, len, color, lw, dash) {
    const vert = Math.abs(Math.round(x)) % G !== 0;            // vertical edge: the bar runs along z
    ctx.beginPath();
    if (vert) { ctx.moveTo(sx(x), sz(z - len / 2)); ctx.lineTo(sx(x), sz(z + len / 2)); }
    else { ctx.moveTo(sx(x - len / 2), sz(z)); ctx.lineTo(sx(x + len / 2), sz(z)); }
    ctx.strokeStyle = color; ctx.lineWidth = lw * tr.dpr; ctx.lineCap = 'butt'; ctx.setLineDash(dash || []); ctx.stroke(); ctx.setLineDash([]);
  }
  function dot(x, z, r, color, label, textColor) {
    ctx.beginPath(); ctx.arc(sx(x), sz(z), r * tr.dpr, 0, 7); ctx.fillStyle = color; ctx.fill();
    if (label) { ctx.fillStyle = textColor || '#07081a'; ctx.font = `700 ${Math.round(r * 1.25 * tr.dpr)}px "Segoe UI",sans-serif`; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(label, sx(x), sz(z) + .5 * tr.dpr); }
  }
  function draw() {
    if (!CAT || !ctx) return;
    fit();
    ctx.clearRect(0, 0, cv.width, cv.height);
    const [minX, maxX, minZ, maxZ] = CAT.grid;
    ctx.lineWidth = 1;
    for (let i = minX; i <= maxX + 1; i++) { ctx.beginPath(); ctx.moveTo(sx(G * i - 3), sz(G * minZ - 3)); ctx.lineTo(sx(G * i - 3), sz(G * maxZ + 3)); ctx.strokeStyle = (i === minX || i === maxX + 1) ? COL.gridEdge : COL.grid; ctx.stroke(); }
    for (let j = minZ; j <= maxZ + 1; j++) { ctx.beginPath(); ctx.moveTo(sx(G * minX - 3), sz(G * j - 3)); ctx.lineTo(sx(G * maxX + 3), sz(G * j - 3)); ctx.strokeStyle = (j === minZ || j === maxZ + 1) ? COL.gridEdge : COL.grid; ctx.stroke(); }
    if (!VIEW) return;
    const bad = new Set(); for (const p of VIEW.problems) if (p.level === 'error') for (const k of p.rooms) bad.add(k);
    const map = (x, z) => [sx(x), sz(z)];
    VIEW.rooms.forEach((r, k) => {
      const t = CAT.types[r.type]; if (!t) return;
      drawRoom(ctx, t, r.x, r.z, r.yaw, map, {floor: r.entrance ? COL.floorEnt : COL.floor,
        wall: k === SEL ? COL.wallSel : (bad.has(k) ? COL.wallBad : COL.wall), lw: (k === SEL ? 2.6 : 1.6) * tr.dpr});
    });
    const spawnDrag = DRAG && DRAG.s !== undefined;
    if (!DRAG || !DRAG.moved || spawnDrag) for (const e of VIEW.edges) {
      if (e.kind === 'door') bar(e.x, e.z, 2.2, COL.door, 5);
      else if (e.kind === 'inner_door') bar(e.x, e.z, 1.6, COL.door, 3);
      else if (e.kind === 'blocked') bar(e.x, e.z, 2.2, COL.blocked, 5);
      else if (e.kind === 'inner_blocked' || e.kind === 'single') bar(e.x, e.z, 1.6, COL.blocked, 3);
      else if (e.kind === 'byway') { bar(e.x, e.z, 2.2, COL.byway, 5, [5 * tr.dpr, 3 * tr.dpr]); dot(e.x, e.z, 5, COL.byway, '?', '#fff'); }
      else if (e.kind === 'window' || e.kind === 'wall_window') bar(e.x, e.z, 2.0, COL.window, 2);
      else if (e.kind === 'wolf') { bar(e.x, e.z, 2.4, COL.wolf, 5); dot(e.x, e.z, 6.5, COL.wolf, 'W', '#fff'); }
      else if (e.kind === 'entrance') { bar(e.x, e.z, 3.2, COL.entrance, 6); }
    }
    const spawn = (i, j) => {
      ctx.setLineDash([4 * tr.dpr, 3 * tr.dpr]); ctx.strokeStyle = COL.spawn; ctx.lineWidth = 1.5 * tr.dpr;
      ctx.strokeRect(sx(G * i - 2.2), sz(G * j + 2.2), 4.4 * tr.s, 4.4 * tr.s); ctx.setLineDash([]);
    };
    LAY.spawns.forEach(([i, j], k) => { if (!spawnDrag || k !== DRAG.s || !DRAG.moved) { spawn(i, j); dot(G * i, G * j, 6, COL.spawn, 'S'); } });
    if (spawnDrag && DRAG.at) {                 // where it would land (only on a free square of a room), and the marker itself
      const c = spawnTarget(DRAG.at);
      if (c) spawn(c[0], c[1]);
      dot(DRAG.at[0], DRAG.at[1], 6, COL.spawn, 'S');
    }
    for (const [x, z] of LAY.gas) dot(x, z, 6, COL.gas, 'G');
    VIEW.rooms.forEach((r, k) => {
      const t = CAT.types[r.type]; if (!t) return;
      const [ox, oz] = rot(-(t.w - 1) * 3 - 1.9, (t.d - 1) * 3 + 1.9, r.yaw);
      dot(r.x + ox, r.z + oz, 6.5, k === SEL ? '#fff' : 'rgba(10,11,32,.85)', String(k + 1), k === SEL ? '#07081a' : '#c9ccff');
    });
  }
  function thumb(c, type) {
    const t = CAT.types[type], g = c.getContext('2d'), W = c.width, H = c.height;
    const s = Math.min(W / (t.w * G + 1), H / (t.d * G + 1));
    drawRoom(g, t, 0, 0, 0, (x, z) => [W / 2 + x * s, H / 2 - z * s], {floor: COL.floor, wall: COL.wall, lw: 1.4});
  }

  /* ---------- panels ---------- */
  function stage() { return CAT.stages.find(s => s.scene === LAY.base); }
  function renderSide() {
    $('#sthelp').textContent = T('stage_help');
    $('#strot').disabled = $('#strem').disabled = SEL < 0;
    const P = $('#stprob');
    if (!VIEW) { P.innerHTML = ''; return; }
    P.innerHTML = VIEW.problems.length
      ? VIEW.problems.map((p, n) => `<div class="${p.level}" data-n="${n}">${esc(p.text)}</div>`).join('')
      : `<div class="ok">${esc(T('stage_ok'))}</div>`;
    P.querySelectorAll('.error').forEach(d => d.onclick = () => { const p = VIEW.problems[+d.dataset.n]; if (p.rooms.length) { SEL = p.rooms[0]; renderSide(); draw(); } });
    $('#ststats').textContent = VIEW.stats || '';
  }
  function renderPalette() {
    // Every room type once, grouped by size; under each, the stages it comes from (the ones not in the base stage
    // come from the game's kit: dashed border). The base stage's own copy is used when it has one.
    const st = stage(), types = new Map();
    for (const s of [st, ...CAT.stages.filter(x => x !== st)])
      s.rooms.forEach((r, k) => {
        if (!types.has(r.type)) types.set(r.type, {ref: s === st ? {src: k} : {src: k, from: s.scene}, stages: []});
        const e = types.get(r.type); if (!e.stages.includes(s)) e.stages.push(s);
      });
    const num = s => s.label.split(' · ')[0], order = s => CAT.stages.indexOf(s);
    const list = [...types].map(([type, e]) => ({type, ...e, t: CAT.types[type]}))
      .sort((a, b) => a.t.w * a.t.d - b.t.w * b.t.d || a.t.w - b.t.w || !!a.ref.from - !!b.ref.from);
    const P = $('#stpal'); P.innerHTML = '';
    let group = '';
    for (const {type, ref, stages, t} of list) {
      const size = `${t.w}×${t.d}`;
      if (size !== group) { group = size; const h = document.createElement('div'); h.className = 'grp'; h.textContent = size; P.appendChild(h); }
      const d = document.createElement('div'); d.className = 'pt' + (ref.from ? ' kit' : '');
      stages.sort((a, b) => order(a) - order(b));
      d.title = stages.map(s => s.label).join('\n');
      const c = document.createElement('canvas'); c.width = 168; c.height = 124; d.appendChild(c);
      d.appendChild(document.createTextNode(T('stage_room_' + type.split('_').pop().replace(/\d+$/, ''))));
      const f = document.createElement('div'); f.className = 'from'; f.textContent = stages.map(num).join(' · '); d.appendChild(f);
      d.onclick = () => addRoom(ref); P.appendChild(d); thumb(c, type);
    }
  }
  function renderHead() {
    $('#stbase').innerHTML = CAT.stages.map(s => `<option value="${esc(s.scene)}">${esc(s.label)}</option>`).join('');
    if (LAY) $('#stbase').value = LAY.base;
    const M = $('#stmine');
    M.innerHTML = CAT.layouts.length ? '' : `<div class="none">${esc(T('stage_none'))}</div>`;
    for (const l of CAT.layouts) {
      const row = document.createElement('div'); row.className = 'row' + (l.id === CUR_ID ? ' cur' : '') + (l.enabled ? '' : ' off') + (l.ok === false ? ' bad' : '');
      const nm = document.createElement('span'); nm.className = 'nm'; nm.textContent = l.name; nm.title = l.ok === false ? T('stage_broken') : l.name; nm.onclick = () => load(l.id);
      if (l.ok === false) { const b = document.createElement('i'); b.className = 'warn'; b.textContent = '!'; b.title = T('stage_broken'); row.appendChild(b); }
      const tg = document.createElement('button'); tg.textContent = T(l.enabled ? 'mods_on' : 'mods_off'); tg.onclick = () => toggle(l.id, !l.enabled);
      const x = document.createElement('button'); x.className = 'x'; x.textContent = '×'; x.title = T('stage_delete'); x.onclick = () => del(l.id);
      row.appendChild(nm); row.appendChild(tg); row.appendChild(x); M.appendChild(row);
    }
    $('#stexp').disabled = !CUR_ID; renderUndo();
    $('#stname').value = LAY ? LAY.name : ''; $('#stname').placeholder = T('stage_name_ph');
  }

  /* ---------- changes ---------- */
  function take(r) {
    if (!r) return false;
    if (r.error) { toast(r.error); return false; }
    const base = LAY && LAY.base; VIEW = r; LAY = r.layout;
    if (SEL >= VIEW.rooms.length) SEL = -1;
    if (base !== LAY.base) { renderPalette(); $('#stbase').value = LAY.base; }
    renderSide(); draw(); return true;
  }
  async function refresh() {                    // recalculates in Python; if more changes arrive, only the last one counts
    if (BUSY) { PENDING = true; return; }
    BUSY = 1;
    try { do { PENDING = false; const r = await api('stage_derive', LAY); if (!PENDING) take(r); } while (PENDING); } finally { BUSY = 0; }
  }
  const snap = () => JSON.stringify(LAY);
  function mark() { UNDO.push(snap()); if (UNDO.length > 100) UNDO.shift(); REDO = []; renderUndo(); }   // before each change
  function step(from, to) {
    if (!from.length) return;
    to.push(snap()); LAY = JSON.parse(from.pop()); SEL = -1; DRAG = null; renderUndo(); refresh();
  }
  const undo = () => step(UNDO, REDO), redo = () => step(REDO, UNDO);
  function renderUndo() { $('#stundo').disabled = !UNDO.length; $('#stredo').disabled = !REDO.length; }
  function fresh() { UNDO = []; REDO = []; SAVED = state(); renderUndo(); }    // a stage just opened or saved
  const state = () => JSON.stringify([Object.assign({}, LAY, {name: ''}), $('#stname').value.trim()]);   // the name: as typed
  const unsaved = () => !!LAY && SAVED !== null && state() !== SAVED;
  async function discard() { return !unsaved() || await ask(T('stage_unsaved'), T('stage_discard')); }
  function ask(text, yes) {
    return new Promise(done => {
      const m = $('#stask'); $('#staskt').textContent = text; $('#staskyes').textContent = yes;
      const end = ok => { m.classList.remove('on'); done(ok); };
      $('#staskyes').onclick = () => end(true); $('#staskno').onclick = () => end(false);
      m.onclick = ev => { if (ev.target === m) end(false); };
      m.classList.add('on');
    });
  }
  function addRoom(ref) {
    const home = ref.from ? CAT.stages.find(s => s.scene === ref.from) : stage();
    const t = CAT.types[home.rooms[ref.src].type], [minX, maxX, minZ, maxZ] = CAT.grid;
    for (let j = minZ; j <= maxZ - t.d + 1; j++) for (let i = minX; i <= maxX - t.w + 1; i++) {
      let free = true;
      for (let a = 0; a < t.w && free; a++) for (let b = 0; b < t.d; b++) if (roomAt(i + a, j + b) >= 0) { free = false; break; }
      if (free) { mark(); LAY.rooms.push(Object.assign({src: ref.src, i, j, rot: 0}, ref.from ? {from: ref.from} : {})); SEL = LAY.rooms.length - 1; renderSide(); refresh(); return; }
    }
  }
  /* What was put inside a room goes with it: gas points, starting squares and wild dog windows move, turn and go
     away with the room. Furniture or passages on its doorways are dropped when it moves (those doorways change). */
  function contents(k) {
    const r = VIEW.rooms[k], x0 = G * r.i - 3, x1 = G * (r.i + r.w) - 3, z0 = G * r.j - 3, z1 = G * (r.j + r.d) - 3;
    const ins = (x, z) => x >= x0 && x <= x1 && z >= z0 && z <= z1, key = k2 => k2.split(',').map(Number);
    return {gas: LAY.gas.filter(g => ins(g[0], g[1])), spawns: LAY.spawns.filter(c => ins(G * c[0], G * c[1])),
            wolves: LAY.wolves.filter(w => ins(...key(w))), doors: [...LAY.blocked, ...LAY.byways].filter(e => ins(...key(e)))};
  }
  function carry(c, f) {                         // f: (x, z) -> new (x, z) for the room's contents
    for (const g of c.gas) [g[0], g[1]] = f(g[0], g[1]);
    for (const s of c.spawns) { const [x, z] = f(G * s[0], G * s[1]); s[0] = Math.round(x / G); s[1] = Math.round(z / G); }
    LAY.wolves = LAY.wolves.map(w => c.wolves.includes(w) ? f(...w.split(',').map(Number)).map(Math.round).join(',') : w);
    c.wolves = c.wolves.map(w => f(...w.split(',').map(Number)).map(Math.round).join(','));
  }
  function forget(c, all) {                     // drops the doorway choices (and, if all, everything) of a room
    LAY.blocked = LAY.blocked.filter(e => !c.doors.includes(e)); LAY.byways = LAY.byways.filter(e => !c.doors.includes(e));
    if (!all) return;
    LAY.gas = LAY.gas.filter(g => !c.gas.includes(g)); LAY.spawns = LAY.spawns.filter(s => !c.spawns.includes(s));
    LAY.wolves = LAY.wolves.filter(w => !c.wolves.includes(w));
  }
  function rotate() {
    if (SEL < 0) return;
    mark();
    const r = VIEW.rooms[SEL], c = contents(SEL);
    const cx = G * r.i - 3 + 3 * r.w, cz = G * r.j - 3 + 3 * r.d, nx = G * r.i - 3 + 3 * r.d, nz = G * r.j - 3 + 3 * r.w;
    forget(c); carry(c, (x, z) => [nx + (z - cz), nz - (x - cx)]);           // a quarter turn about its centre
    LAY.rooms[SEL].rot = (LAY.rooms[SEL].rot + 1) % 4; refresh();
  }
  function remove() { if (SEL < 0) return; mark(); forget(contents(SEL), true); LAY.rooms.splice(SEL, 1); SEL = -1; refresh(); }
  function toggleList(name, key, on) { LAY[name] = LAY[name].filter(k => k !== key); if (on) LAY[name].push(key); }
  function clickEdge(e) {
    mark();
    if (e.kind === 'door') toggleList('blocked', e.key, true);
    else if (e.kind === 'blocked') { toggleList('blocked', e.key, false); toggleList('byways', e.key, true); }
    else if (e.kind === 'byway') { toggleList('byways', e.key, false); toggleList('blocked', e.key, false); }
    else if (e.kind === 'window') toggleList('wolves', e.key, true);
    else if (e.kind === 'wolf') toggleList('wolves', e.key, false);
    refresh();
  }
  /* Left-click: drag rooms and starting areas (new ones come from the list; dropped outside the rooms, one is
     removed). Right-click: a door (door → furniture → passage), a window (wild dogs) or elsewhere in a room (gas
     point). Removing a gas point works anywhere, even if its room is gone. */
  function down(ev) {
    if (!VIEW || (ev.button !== 0 && ev.button !== 2)) return;
    const [x, z] = toWorld(ev), [i, j] = cellOf(x, z);
    if (ev.button === 2) return place(x, z, i, j);
    const hit = 10 * tr.dpr / tr.s;              // only the "S" marker: the rest of the square still grabs the room
    const s = LAY.spawns.findIndex(p => Math.hypot(G * p[0] - x, G * p[1] - z) < hit);
    if (s >= 0) { DRAG = {s, at: [x, z], moved: false, cx: ev.clientX, cy: ev.clientY}; return; }
    SEL = roomAt(i, j);
    if (SEL >= 0) { const r = VIEW.rooms[SEL]; DRAG = {k: SEL, di: i - r.i, dj: j - r.j, moved: false}; }
    renderSide(); draw();
  }
  function place(x, z, i, j) {
    let best = null;
    for (const e of VIEW.edges) if (e.toggle) { const d = Math.hypot(e.x - x, e.z - z); if (d < 1.2 && (!best || d < best.d)) best = {d, e}; }
    if (best) return clickEdge(best.e);
    const g = LAY.gas.findIndex(p => Math.hypot(p[0] - x, p[1] - z) < 1.3);
    if (g >= 0) { mark(); LAY.gas.splice(g, 1); }
    else if (roomAt(i, j) < 0) return;
    else { mark(); LAY.gas.push([G * i + (x >= G * i ? 1.5 : -1.5), G * j + (z >= G * j ? 1.5 : -1.5)]); }
    refresh();
  }
  function spawnTarget(at) {                    // the square a starting area dropped at `at` goes to, or null
    const [i, j] = cellOf(at[0], at[1]);
    if (roomAt(i, j) < 0 || LAY.spawns.some((p, k) => k !== DRAG.s && p[0] === i && p[1] === j)) return null;
    return [i, j];
  }
  function overCanvas(ev) {
    const r = cv.getBoundingClientRect();
    return ev.clientX >= r.left && ev.clientX < r.right && ev.clientY >= r.top && ev.clientY < r.bottom;
  }
  function move(ev) {
    if (!DRAG) return;
    if (DRAG.s !== undefined) {
      if (!DRAG.moved && DRAG.cx !== undefined && Math.hypot(ev.clientX - DRAG.cx, ev.clientY - DRAG.cy) < 5) return;  // a click, not a drag
      DRAG.at = overCanvas(ev) ? toWorld(ev) : null; DRAG.moved = true; return draw();
    }
    const [x, z] = toWorld(ev), [i, j] = cellOf(x, z), r = VIEW.rooms[DRAG.k], ni = i - DRAG.di, nj = j - DRAG.dj;
    if (ni === r.i && nj === r.j) return;
    if (!DRAG.moved) { mark(); DRAG.c = contents(DRAG.k); forget(DRAG.c); }
    const dx = G * (ni - r.i), dz = G * (nj - r.j);
    carry(DRAG.c, (x, z) => [x + dx, z + dz]);
    r.i = ni; r.j = nj; r.x = G * ni - 3 + 3 * r.w; r.z = G * nj - 3 + 3 * r.d;
    LAY.rooms[DRAG.k].i = ni; LAY.rooms[DRAG.k].j = nj; DRAG.moved = true; draw();
  }
  function up() {
    if (!DRAG) return;
    const d = DRAG, c = d.s !== undefined && d.moved && d.at ? spawnTarget(d.at) : null;
    if (d.s !== undefined && d.moved) {
      if (d.s < 0 && c) { mark(); LAY.spawns.push(c); }                                   // a new one, from the list
      else if (d.s >= 0 && !c && (!d.at || roomAt(...cellOf(d.at[0], d.at[1])) < 0)) {   // dropped outside the rooms
        mark(); LAY.spawns.splice(d.s, 1);
      } else if (d.s >= 0 && c && (c[0] !== LAY.spawns[d.s][0] || c[1] !== LAY.spawns[d.s][1])) { mark(); LAY.spawns[d.s] = c; }
      DRAG = null; return refresh();
    }
    if (d.s >= 0) { DRAG = null; SEL = roomAt(...LAY.spawns[d.s]); renderSide(); return draw(); }   // clicked: selects its room
    DRAG = null; if (d.moved) refresh(); else draw();
  }
  function key(ev) {
    if (!$('#stage').classList.contains('on') || $('#stask').classList.contains('on') || /INPUT|SELECT|TEXTAREA/.test(ev.target.tagName)) return;
    const k = ev.key.toLowerCase();
    if ((ev.ctrlKey || ev.metaKey) && (k === 'z' || k === 'y')) { ev.preventDefault(); return (k === 'y' || ev.shiftKey) ? redo() : undo(); }
    if (ev.ctrlKey || ev.metaKey || ev.altKey) return;
    if (ev.key === 'r' || ev.key === 'R') rotate();
    else if (ev.key === 'Delete' || ev.key === 'Backspace') remove();
    else if (ev.key === 'Escape') close();
  }

  /* ---------- header actions ---------- */
  async function setBase(scene) {             // another base stage, or "Reset to original" (the same one)
    if (!await discard()) { if (LAY) $('#stbase').value = LAY.base; return; }
    const r = await api('stage_default', scene);
    if (r && !r.error) { CUR_ID = ''; SEL = -1; }
    if (take(r)) { renderHead(); fresh(); }
  }
  async function load(id) {
    if (!id || !await discard()) return;
    const r = await api('stage_load', id);
    if (take(r)) { CUR_ID = id; SEL = -1; renderPalette(); renderHead(); fresh(); }
  }
  async function save() {
    LAY.name = $('#stname').value.trim();
    const r = await api('stage_save', LAY, CUR_ID); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; CUR_ID = r.id; SAVED = state(); renderHead(); toast(r.msg);
  }
  async function del(id) {                      // the × of a stage in My scenarios
    const l = CAT.layouts.find(x => x.id === id);
    if (!l || !await ask(T('stage_delete_q', {name: l.name}), T('stage_delete'))) return;
    const r = await api('stage_delete', id); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts;
    if (id === CUR_ID) { CUR_ID = ''; SAVED = null; }  // the open one stays on screen, now unsaved
    renderHead();
  }
  async function toggle(id, on) {
    const r = await api('stage_toggle', id, on); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; renderHead();
  }
  async function imp() {
    if (!await discard()) return;
    const r = await api('stage_import'); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; toast(r.msg); SAVED = null; await load(r.id);
  }
  async function exp() {
    if (!CUR_ID) return;
    const r = await api('stage_export', CUR_ID); if (!r) return; toast(r.error || r.msg);
  }

  /* ---------- open / close ---------- */
  async function open() {
    $('#stage').classList.add('on');
    if (CAT) { renderHead(); draw(); return; }
    $('#stload').classList.add('on'); $('#stloadmsg').textContent = T('stage_reading', {pct: 0});
    const r = await api('stage_open');
    if (!r) { $('#stloadmsg').textContent = T('err_no_game'); return; }
    if (r.loading) return;                       // will notify with ui.stageReady
    CAT = r;
    if (!cv) {
      cv = $('#stcv'); ctx = cv.getContext('2d');
      $('#stspawn').onmousedown = ev => { if (ev.button !== 0 || !VIEW) return; ev.preventDefault(); DRAG = {s: -1, at: null, moved: false}; };  // a new starting area
      cv.addEventListener('mousedown', down); cv.addEventListener('contextmenu', ev => ev.preventDefault()); window.addEventListener('mousemove', move); window.addEventListener('mouseup', up);
      window.addEventListener('keydown', key); window.addEventListener('resize', () => { if ($('#stage').classList.contains('on')) draw(); });
    }
    $('#stload').classList.remove('on');
    await setBase(CAT.stages[0].scene);
    renderPalette(); renderHead();
  }
  function close() { $('#stage').classList.remove('on'); }

  Object.assign(window.ui, {
    stageProgress(t) { $('#stloadmsg').textContent = t; },
    stageReady(err) { if (err) { $('#stload').classList.remove('on'); close(); toast(err); } else if ($('#stage').classList.contains('on')) open(); },
  });
  return {open, close, setBase, load, save, rotate, remove, toggle, imp, exp, undo, redo,
    _state: () => ({LAY, VIEW, SEL}),
    _page: (x, z) => { const r = cv.getBoundingClientRect(); return [r.left + sx(x) / tr.dpr, r.top + sz(z) / tr.dpr]; }};
})();
