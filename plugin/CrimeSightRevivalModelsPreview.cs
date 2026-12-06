// CRIMESIGHT Revival - models to show outside the match (Character Selector, automatic portraits).
//
// A custom model (.glb) is assembled still, in the pose it was made in, without the game's skeleton: that way it
// can be seen even if the game hasn't loaded its characters yet (in the waiting room). An original character is
// copied from its prefab (only if the game already has it loaded) with its scripts off.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace CrimeSightRevival.Mods
{
    static partial class Models
    {
        /// <summary>A game character's material (so the model shows with its shading), or null.</summary>
        static Material HumanMaterial()
        {
            try
            {
                var tpl = Template("PawnTypeData_A");
                if (tpl == null) return null;
                foreach (var smr in tpl.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (smr.sharedMaterial != null && Slot.IsMatch(smr.name.Replace("(Clone)", ""))) return smr.sharedMaterial;
            }
            catch { }
            return null;
        }

        /// <summary>A custom model (csr_live/models/&lt;id&gt;.glb) assembled still on the given layer. made: created
        /// meshes
        /// (they must be destroyed with the object).</summary>
        internal static GameObject PreviewGlb(string id, int layer, List<UnityEngine.Object> made)
        {
            var c = LoadCustom(id);
            if (c == null) return null;
            var root = new GameObject("CSR_Preview_" + id);
            root.layer = layer;
            var baseMat = HumanMaterial();
            foreach (var p in c.model.parts)
            {
                int vc = p.pos.Length / 3;
                var verts = new Vector3[vc];
                for (int v = 0; v < vc; v++) verts[v] = new Vector3(p.pos[v * 3], p.pos[v * 3 + 1], p.pos[v * 3 + 2]);
                var mesh = new Mesh { name = "csr_vista_" + id + "_" + p.name };
                if (vc > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = verts;
                if (p.nrm != null)
                {
                    var n = new Vector3[vc];
                    for (int v = 0; v < vc; v++) n[v] = new Vector3(p.nrm[v * 3], p.nrm[v * 3 + 1], p.nrm[v * 3 + 2]);
                    mesh.normals = n;
                }
                if (p.uv != null)
                {
                    var uv = new Vector2[vc];
                    for (int v = 0; v < vc; v++) uv[v] = new Vector2(p.uv[v * 2], p.uv[v * 2 + 1]);
                    mesh.uv = uv;
                }
                mesh.SetTriangles(p.tris, 0);
                if (p.nrm == null) mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                made.Add(mesh);
                var go = new GameObject("CSR_Preview_" + p.name);
                go.layer = layer;
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var tex = p.image >= 0 && p.image < c.tex.Length ? c.tex[p.image] : null;
                mr.sharedMaterials = new Il2CppReferenceArray<Material>(new[] { MaterialFor(baseMat, tex, p.color, id) });
            }
            return root;
        }

        /// <summary>A character to show outside the match, with the game's idle animation.</summary>
        static readonly HashSet<string> _pvLogged = new();

        // ---------------------------------------------------------------- heavy work on another thread
        // Reading a big .glb and adapting its skeleton to the game's (Humanoid.Retarget) is pure computation (no
        // Unity): it is
        // done on another thread so the window or the match start don't freeze. On the game thread
        // stays what can only be done there (textures and meshes).
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (string sig, Glb.Model model)> _parsed = new();
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _parsing = new();
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (Glb.Model fit, string report)> _fits = new();
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _fitting = new();

        static string FileSigOf(string path)
        {
            try { var fi = new FileInfo(path); return fi.Exists ? fi.Length + ":" + fi.LastWriteTimeUtc.Ticks : null; } catch { return null; }
        }

        /// <summary>Starts reading a custom model on another thread (if it isn't already read or being
        /// read).</summary>
        internal static void Prefetch(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            string path = CustomPath(id), sig = FileSigOf(path);
            if (sig == null) return;
            if (_custom.TryGetValue(id, out var have) && have.sig == sig) return;
            if (_parsed.TryGetValue(id, out var p) && p.sig == sig) return;
            if (!_parsing.TryAdd(id, true)) return;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var model = Glb.Read(File.ReadAllBytes(path));
                    var jobs = new System.Threading.Tasks.Task[model.images.Count];            // the textures too, here (at the same time)
                    for (int k = 0; k < jobs.Length; k++) { var img = model.images[k]; jobs[k] = System.Threading.Tasks.Task.Run(() => TexDec.Prepare(img)); }
                    System.Threading.Tasks.Task.WaitAll(jobs);
                    _parsed[id] = (sig, model);
                }
                catch { }
                finally { _parsing.TryRemove(id, out _); }
            });
        }

        /// <summary>Gets ready (bit by bit, and the heavy part on another thread) a custom model assembled over key:
        /// true once it
        /// can be assembled without waiting. Call it every frame until it returns true.</summary>
        internal static bool Prefit(string id, string key)
        {
            string path = CustomPath(id), sig = FileSigOf(path);
            if (sig == null) return true;                                        // not there: let it fail when assembling it
            if (!(_custom.TryGetValue(id, out var c) && c.sig == sig))
            {
                if (_parsed.TryGetValue(id, out var p) && p.sig == sig) { LoadCustom(id); return false; }   // textures: here
                Prefetch(id);
                return false;
            }
            if (c.fitted.ContainsKey(key)) return true;
            string fk = id + "|" + key + "|" + sig;
            if (_fits.TryRemove(fk, out var done))
            {
                c.fitted[key] = done.fit;
                if (done.fit != null) Plugin.L.LogInfo($"[Models] {id} on {key}: {done.report}");
                else Warn("fitc" + key + id, $"[Models] {id} on {key}: {done.report}");
                return true;
            }
            if (_fitting.ContainsKey(fk)) return false;
            var tpl = Template(key);
            if (tpl == null) return true;
            var root = ModelRoot(tpl) ?? tpl;
            var live = new HashSet<string>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) live.Add(t.name);
            var rest = RestPose(key, root, out var parents);
            int known = 0, named = 0;
            foreach (var jt in c.model.joints) if (jt.name != "<root>") { named++; if (live.Contains(jt.name) && rest.ContainsKey(jt.name)) known++; }
            if (!(named > 0 && known < named * 0.5f)) return true;                 // uses the game's skeleton: nothing to adapt
            var game = new Dictionary<string, Humanoid.GameBone>();
            foreach (var kv in rest)
                if (live.Contains(kv.Key))
                    game[kv.Key] = new Humanoid.GameBone { name = kv.Key, parent = parents.GetValueOrDefault(kv.Key), pos = new double[] { kv.Value.m03, kv.Value.m13, kv.Value.m23 } };
            var model = c.model;
            _fitting[fk] = true;
            System.Threading.Tasks.Task.Run(() =>
            {
                try { var f = Humanoid.Retarget(model, game, out var report); _fits[fk] = (f, report); }
                catch (Exception e) { _fits[fk] = (null, "could not fit it: " + e.Message); }
                finally { _fitting.TryRemove(fk, out _); }
            });
            return false;
        }

        internal sealed class Preview
        {
            public GameObject holder;              // what moves / rotates / is destroyed
            public GameObject animGo;              // where the animation is applied (the Animator's)
            public AnimationClip idle;
            public int appliedId;                  // custom model assembled over the game's (Late moves it)
        }

        /// <summary>The idle animation among several (an Animator's); seen notes their names.</summary>
        internal static AnimationClip IdleClip(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<AnimationClip> clips, List<string> seen)
        {
            AnimationClip best = null; int bestScore = 0;
            if (clips == null) return null;
            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                if (c == null) continue;
                string n = c.name.ToLowerInvariant();
                if (seen.Count < 30) seen.Add(c.name);
                int sc = n.Contains("_nml_i_idl_lp") ? 5 : n.Contains("_nml_i_idl") ? 4 : n.Contains("_i_idl") ? 3 : n.Contains("idl") ? 2 : n.Contains("idle") ? 1 : 0;
                if (sc > bestScore) { bestScore = sc; best = c; }
            }
            return best;
        }

        /// <summary>The game character (baseKey: PawnTypeData_X / ThreatTypeData_Traitor) and, if model isn't null, a
        /// custom model assembled on top just like in the match (its bones follow the game's). Its scripts stay
        /// off; the idle animation is set with PreviewTick. null if the game doesn't have the model yet or the
        /// custom model can't be assembled.</summary>
        internal static Preview PreviewChar(string baseKey, string model, int layer)
        {
            GameObject tpl;
            try { tpl = Template(baseKey); } catch { tpl = null; }
            if (tpl == null) return null;
            var holder = new GameObject("CSR_Preview_" + baseKey + (model != null ? "_" + model : ""));
            holder.SetActive(false);                                   // that way the copy doesn't start its scripts
            try
            {
                var go = UnityEngine.Object.Instantiate(tpl, holder.transform, false);
                var pv = new Preview { holder = holder };
                // the idle animation: its controller's (ControllerMixerPlayable.controller, in the prefab itself)
                var cmp = go.GetComponentInChildren<ControllerMixerPlayable>(true);
                var ctrl = cmp != null ? cmp.controller : null;
                if (ctrl != null)
                {
                    var seen = new List<string>();
                    pv.idle = IdleClip(ctrl.animationClips, seen);
                    if (pv.idle != null) pv.animGo = cmp.gameObject;
                }
                var sa = pv.idle == null ? go.GetComponentInChildren<SimpleAnimation>(true) : null;
                if (sa != null)
                {
                    pv.animGo = sa.gameObject;
                    AnimationClip first = null;
                    try
                    {
                        var states = sa.m_States;
                        if (states != null)
                            for (int i = 0; i < states.Length; i++)
                            {
                                var es = states[i];
                                var c = es?.clip;
                                if (c == null) continue;
                                first ??= c;
                                if (pv.idle == null && c.name.ToLowerInvariant().Contains("_nml_i_idl")) pv.idle = c;
                            }
                    }
                    catch (Exception e) { Warn("pvidle" + baseKey, "[Models] preview: animations of " + baseKey + ": " + e.Message); }
                    pv.idle ??= sa.m_Clip ?? first;
                }
                if (pv.idle == null)
                    foreach (var c in go.GetComponentsInChildren(Il2CppType.Of<Animator>(), true))
                    {
                        var an = c.TryCast<Animator>();
                        var rac = an?.runtimeAnimatorController;
                        if (rac == null) continue;
                        foreach (var clip in rac.animationClips)
                            if (clip != null && clip.name.ToLowerInvariant().Contains("_i_idl")) { pv.idle = clip; pv.animGo = an.gameObject; break; }
                        if (pv.idle != null) break;
                    }
                foreach (var c in go.GetComponentsInChildren(Il2CppType.Of<MonoBehaviour>(), true))
                {
                    var mb = c.TryCast<MonoBehaviour>();
                    if (mb != null) mb.enabled = false;
                }
                foreach (var c in go.GetComponentsInChildren(Il2CppType.Of<Animator>(), true))
                {
                    var an = c.TryCast<Animator>();
                    if (an != null) an.enabled = false;
                }
                if (model == null)
                {
                    // the traitor comes with everything hidden (the game shows it later): its meshes are shown
                    bool Shown(Renderer r)
                    {
                        if (!r.enabled) return false;
                        for (var t = r.transform; t != null && t != holder.transform; t = t.parent) if (!t.gameObject.activeSelf) return false;
                        return true;
                    }
                    int vis = 0;
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (Shown(r)) vis++;
                    if (vis == 0)
                    {
                        var names = new List<string>();
                        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        {
                            if (r.TryCast<SkinnedMeshRenderer>() == null && r.TryCast<MeshRenderer>() == null) continue;
                            r.enabled = true;
                            for (var t = r.transform; t != null && t != holder.transform; t = t.parent) t.gameObject.SetActive(true);
                            var mat = r.sharedMaterial;
                            names.Add(r.name + " [" + (mat != null && mat.shader != null ? mat.shader.name : "no material") + "]");
                        }
                        if (_pvLogged.Add("hidden" + baseKey)) Plugin.L.LogInfo($"[Models] preview of {baseKey}: it was hidden, shown: {string.Join(", ", names)}");
                    }
                }
                if (model != null)
                {
                    var root = ModelRoot(go) ?? go;
                    var ac = ApplyCustom(root, CustomPrefix + model, baseKey);
                    if (ac == null) { UnityEngine.Object.Destroy(holder); return null; }
                    pv.appliedId = root.GetInstanceID();
                    _applied[pv.appliedId] = ac;                           // Late: its bones copy the game's
                }
                foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
                holder.SetActive(true);
                PreviewTick(pv, 0f);
                if (_pvLogged.Add(baseKey + "|" + model))
                {
                    int all = 0, on = 0;
                    foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) { all++; if (r.enabled && r.gameObject.activeInHierarchy) on++; }
                    Plugin.L.LogInfo($"[Models] preview of {model ?? baseKey}: {on}/{all} meshes visible, idle pose {(pv.idle != null ? pv.idle.name : "none")}");
                }
                return pv;
            }
            catch (Exception e)
            {
                Warn("pv" + baseKey + model, "[Models] preview of " + (model ?? baseKey) + ": " + e.Message);
                UnityEngine.Object.Destroy(holder);
                return null;
            }
        }

        internal static void PreviewTick(Preview pv, float t)
        {
            if (pv?.idle == null || pv.animGo == null) return;
            try
            {
                float len = pv.idle.length;
                pv.idle.SampleAnimation(pv.animGo, len > 0f ? t % len : 0f);
            }
            catch (Exception e) { Warn("pvtick", "[Models] preview: " + e.Message); pv.idle = null; }
        }

        internal static void PreviewDestroy(Preview pv)
        {
            if (pv == null) return;
            if (pv.appliedId != 0) _applied.Remove(pv.appliedId);
            if (pv.holder != null) UnityEngine.Object.Destroy(pv.holder);
            pv.holder = null;
        }
    }
}
