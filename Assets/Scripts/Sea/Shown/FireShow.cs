using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// How the fire looks and sounds: stones, wood, flames, light, smoke and the stew; what grows on the beds; and how brown the food is. All of it from the state, so both PCs see the same.
    sealed class FireShow
    {
        static readonly Color Stone = new Color(0.42f, 0.41f, 0.40f), Bark = new Color(0.55f, 0.45f, 0.34f), Ash = new Color(0.16f, 0.15f, 0.15f), Broth = new Color(0.62f, 0.38f, 0.18f), Shell = new Color(0.30f, 0.33f, 0.42f);
        readonly LegSea sea; GameObject ring, embers, stew; readonly GameObject[] wood = new GameObject[3]; readonly GameObject[][] grown = new GameObject[FireState.Beds][];
        ParticleSystem flames; Light glow; float heat, flicker, smoke, crackle, hiss, feed, stands = -1f; Vector3 at = new Vector3(0f, -999f, 0f); bool was; byte served;

        internal FireShow(LegSea s) { sea = s; }
        internal void End() { }
        internal static void Ahead() => Art.Ahead("isle_fire_ring", "isle_fire_wood_1", "isle_fire_wood_2", "isle_fire_wood_3", "isle_fire_embers", "isle_stew", "isle_oyster_rock", "isle_mussel_rock", "item_oysters", "item_oysters_open", "item_mussels", "item_mussels_open", "item_crab", "item_crab_cooked");

        /// The clump on its rock, a piece for each handful.
        internal void Bed(int bed, ShellKind kind, Vector3 local)
        {
            bool oysters = kind == ShellKind.Oysters; int n = FireRules.Full(kind); grown[bed] = new GameObject[n]; var root = sea.Island.transform; string rock = oysters ? "isle_oyster_rock" : "isle_mussel_rock", one = oysters ? "item_oysters" : "item_mussels";
            var under = Art.Spawn(rock, root, new Vector3(1f, 0.45f, 0.9f), Stone, new Vector3(0f, 0.2f, 0f)); under.transform.localPosition = local; under.transform.localRotation = Quaternion.Euler(0f, 57f * bed, 0f);
            for (int i = 0; i < n; i++)
            {
                float a = 360f / n * i + 40f * bed; var g = grown[bed][i] = Art.Spawn(one, under.transform, new Vector3(0.24f, 0.12f, 0.2f), Shell, new Vector3(0f, 0.06f, 0f));
                g.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.30f, 0.28f); g.transform.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(27f, 0f, 0f);
            }
        }

        internal void Tick(in LegState s, float dt)
        {
            ref readonly var f = ref s.Fire;
            for (int b = 0; b < grown.Length; b++) if (grown[b] != null) for (int i = 0; i < grown[b].Length; i++) On(grown[b][i], i < f.GrowsOn(b));
            Colour(s);
            if (!f.Laid) return; if (ring == null) Build(); var root = sea.Island.transform;
            if (f.At != at) { at = f.At; ring.transform.localPosition = at; var n = root.InverseTransformDirection(Vector3.up); ring.transform.localRotation = sea.Plan.Shape.Under != null && sea.Plan.Shape.Under.Holds(at, 0.6f) ? Quaternion.identity : Quaternion.FromToRotation(n, sea.Plan.Shape.Normal(at.x, at.z)); }
            int size = s.FireWood == 0 ? 0 : s.FireWood < 3 ? 1 : s.FireWood < 5 ? 2 : 3; for (int i = 0; i < wood.Length; i++) On(wood[i], i == size - 1); On(embers, s.FireLit || size == 0);
            if (s.FireLit && !was) { heat = 0.05f; Sfx.PlayAt("fire_catch", ring.transform.position, 1f); } was = s.FireLit;

            // A fresh fire takes some seconds to get going; one down to its last wood burns low.
            heat = Mathf.MoveTowards(heat, s.FireLit ? 0.55f + 0.15f * size : 0f, dt * (s.FireLit ? 0.25f : 0.5f)); flicker += dt * (7f + 3f * Mathf.Sin(flicker * 0.31f));
            var mid = ring.transform.position; glow.enabled = heat > 0.02f; glow.intensity = heat * (2.6f + 0.45f * Mathf.Sin(flicker) + 0.3f * Mathf.Sin(flicker * 2.7f)); glow.transform.position = mid + new Vector3(0.05f * Mathf.Sin(flicker * 1.3f), 0.55f, 0.05f * Mathf.Cos(flicker));
            if (heat > 0.02f)
            {
                feed += dt * 34f * heat;
                for (; feed > 1f; feed -= 1f)
                {
                    float a = Random.value * 6.283f, r = 0.22f * Mathf.Sqrt(Random.value) * (0.6f + 0.4f * heat), hot = 1f - r / 0.24f;
                    flames.Emit(new ParticleSystem.EmitParams { position = mid + new Vector3(Mathf.Sin(a) * r, 0.1f, Mathf.Cos(a) * r), velocity = new Vector3(-Mathf.Sin(a) * r * 0.7f, 0.75f + 0.9f * hot * heat, -Mathf.Cos(a) * r * 0.7f), startSize = 0.2f + 0.14f * hot, startLifetime = 0.32f + 0.4f * hot * heat, startColor = Color.Lerp(new Color(1f, 0.30f, 0.06f, 0.75f), new Color(1f, 0.72f, 0.26f, 0.9f), hot), applyShapeToPosition = false }, 1);
                }
                if (Random.value < dt * 2.2f * heat) Fx.Ember(mid + Vector3.up * 0.4f);
                if ((smoke -= dt) < 0f) { smoke = 0.32f; Fx.Puff(mid + Vector3.up * 0.95f, 0.45f, new Color(0.55f, 0.54f, 0.53f, 0.16f)); }
                if ((crackle -= dt) < 0f) { crackle = 0.9f + 0.5f * Random.value; Sfx.PlayAt("fire_burn", mid, 0.55f + 0.45f * heat); }
            }
            Pot(f, size, dt); Food(s, dt);
        }

        /// The pot stands on the wood, and comes down with it as it burns away.
        void Pot(in FireState f, int size, float dt)
        {
            float to = size == 0 ? 0.08f : size == 1 ? 0.14f : size == 2 ? 0.23f : 0.35f; ItemObject it = null; var live = ItemSpawner.Live;
            if (f.Pot != 0) for (int i = 0; i < live.Count && it == null; i++) if (live[i] != null && live[i].Number == f.Pot - 1 && !live[i].Held && !live[i].Aboard) it = live[i];
            stands = it == null || stands < 0f ? to : Mathf.MoveTowards(stands, to, dt * 0.25f); if (it == null) return;
            var w = ring.transform.TransformPoint(new Vector3(0f, stands, 0f)); if ((it.transform.position - w).sqrMagnitude < 1e-6f || (it.transform.position - w).sqrMagnitude > 0.25f) return; it.transform.position = w; it.Body.position = w;
        }

        /// It hisses while it cooks, steams when it is good, and smokes black before it is spoilt. That is all the telling there is.
        void Food(in LegState s, float dt)
        {
            ref readonly var f = ref s.Fire; bool pot = f.Pot != 0 && f.StewIn == f.Pot && f.Stew > 0; On(stew, pot);
            if (pot && f.StewFar == FireState.Done && f.Stew < served) Sfx.PlayAt("gulp", stew.transform.position, 0.5f); served = f.StewFar == FireState.Done ? f.Stew : (byte)0;
            if (pot) { stew.transform.localPosition = new Vector3(0f, stands + 0.08f + 0.013f * Mathf.Min(8, (int)f.Stew), 0f); }
            if (!s.FireLit || (hiss -= dt) > 0f) return; hiss = 0.55f; bool cooks = false;
            if (pot) { cooks = f.StewFar < FireState.Done; Fx.Puff(stew.transform.position + Vector3.up * 0.15f, 0.22f, new Color(0.95f, 0.95f, 0.93f, f.StewFar < FireState.Done ? 0.12f : 0.3f)); }
            for (int i = 0; i < FireState.Stones; i++)
            {
                int far = f.FarOn(i); if (f.Thing(i) < 0) continue; cooks |= far < FireState.Done; var w = ring.transform.TransformPoint(FireRules.Stone(i)) + Vector3.up * 0.12f;
                if (far >= FireState.Burnt) Fx.Puff(w, 0.2f, new Color(0.10f, 0.10f, 0.10f, 0.35f));
                else if (far >= 150) { float k = (far - 150) / 50f; Fx.Puff(w, 0.2f + 0.15f * k, new Color(0.3f - 0.18f * k, 0.29f - 0.17f * k, 0.28f - 0.17f * k, 0.3f + 0.35f * k)); }
                else if (far >= FireState.Done) Fx.Puff(w, 0.2f, new Color(0.95f, 0.95f, 0.93f, 0.3f));
            }
            if (cooks) Sfx.PlayAt("sizzle", ring.transform.position, 0.9f);
        }

        void Build()
        {
            ring = new GameObject("Fire"); ring.transform.SetParent(sea.Island.transform, false); var t = ring.transform;
            if (Art.Has("isle_fire_ring")) Art.Spawn("isle_fire_ring", t, Vector3.one, Stone);
            else for (int i = 0; i < 8; i++) { var g = Art.Spawn("isle_fire_stone", t, i % 2 == 0 ? new Vector3(0.34f, 0.15f, 0.26f) : new Vector3(0.2f, 0.16f, 0.17f), Stone, new Vector3(0f, 0.075f, 0f)); g.transform.localRotation = Quaternion.Euler(0f, i * 45f, 0f); g.transform.localPosition = g.transform.localRotation * new Vector3(0f, 0f, 0.5f); }
            for (int i = 0; i < wood.Length; i++)
            {
                string name = "isle_fire_wood_" + (i + 1); if (Art.Has(name)) { wood[i] = Art.Spawn(name, t, Vector3.one, Bark); continue; }
                wood[i] = new GameObject(name); wood[i].transform.SetParent(t, false); int n = 2 + i * 2;
                for (int k = 0; k < n; k++) { var g = Art.Spawn("isle_fire_log", wood[i].transform, new Vector3(0.09f, 0.09f, 0.62f), Bark, Vector3.zero); g.transform.localPosition = new Vector3(0f, 0.12f + 0.03f * (k / 2), 0f); g.transform.localRotation = Quaternion.Euler(k % 2 == 0 ? -14f : 14f, 180f / n * k, 0f); }
            }
            embers = Art.Spawn("isle_fire_embers", t, new Vector3(0.5f, 0.04f, 0.5f), Ash, new Vector3(0f, 0.02f, 0f)); stew = Art.Spawn("isle_stew", t, new Vector3(0.26f, 0.02f, 0.26f), Broth);
            var l = new GameObject("Firelight"); l.transform.SetParent(t, false); glow = l.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.6f, 0.27f); glow.range = 9f; glow.shadows = LightShadows.None; glow.enabled = false;
            Flames(t);
        }

        void Flames(Transform t)
        {
            var g = new GameObject("Flames"); g.SetActive(false); g.transform.SetParent(t, false); flames = g.AddComponent<ParticleSystem>(); var main = flames.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 60; main.playOnAwake = false; main.loop = true;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.283f); main.gravityModifier = 0f; var emission = flames.emission; emission.enabled = false; var shape = flames.shape; shape.enabled = false;
            var size = flames.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
            var spin = flames.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);
            var noise = flames.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 1.1f; noise.scrollSpeed = 1.2f;
            var colour = flames.colorOverLifetime; colour.enabled = true; var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.62f, 0.4f), 0.6f), new GradientColorKey(new Color(0.8f, 0.25f, 0.15f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) }); colour.color = fade;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Fx.Glow("Flames", 2.4f); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.12f; r.lengthScale = 1.5f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 1f;
            g.SetActive(true); flames.Play();
        }

        static void On(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }

        // ------------------------------------------------------------ how brown the food is

        static readonly int Base = Shader.PropertyToID("_BaseColor"); static readonly Color Brown = new Color(0.93f, 0.64f, 0.41f), Seared = new Color(0.62f, 0.62f, 0.45f), Tunny = new Color(1.7f, 1.1f, 0.72f), Black = new Color(0.10f, 0.09f, 0.08f), Roast = new Color(0.72f, 0.67f, 0.58f);
        readonly Dictionary<ItemObject, int> done = new Dictionary<ItemObject, int>(); readonly List<ItemObject> gone = new List<ItemObject>(); MaterialPropertyBlock block; float look;

        /// 0 raw, 100 cooked, 200 black, as on the stones.
        void Colour(in LegState s)
        {
            var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (it == null || ItemCatalog.FishSlot(it.Number) < 0 && ItemCatalog.ShellSlot(it.Number) < 0) continue; int far = s.Fire.IsBlack(it.Number) ? 200 : LegFire.IsCooked(s, it.Number) ? 100 : 0;
                for (int k = 0; k < FireState.Stones; k++) if (s.Fire.Thing(k) == it.Number) far = s.Fire.FarOn(k);
                if (done.TryGetValue(it, out int had) ? had == far : far == 0) continue; done[it] = far; Paint(it, far);
            }
            if ((look -= Time.deltaTime) > 0f) return; look = 5f; gone.Clear(); foreach (var k in done.Keys) if (k == null) gone.Add(k); foreach (var k in gone) done.Remove(k);
        }

        void Paint(ItemObject it, int far)
        {
            block ??= new MaterialPropertyBlock(); bool crab = it.Def.Id == "crab"; string name = "item_" + it.Def.Id + (crab ? "_cooked" : "_open"); bool shell = ItemCatalog.ShellSlot(it.Number) >= 0 && Art.Has(name);
            // Shellfish open when they are done, and a crab looks another crab. With those the colour only has to say how far past it they are.
            var other = it.transform.Find(name); if (shell && far >= FireState.Done && other == null) other = Art.Spawn(name, it.transform, it.Def.Bounds, it.Def.Tint).transform;
            if (other != null) { other.gameObject.SetActive(far >= FireState.Done); foreach (Transform raw in it.transform) if (raw != other && raw.name == "item_" + it.Def.Id) raw.gameObject.SetActive(far < FireState.Done); }
            var good = crab ? Roast : shell ? new Color(1f, 0.93f, 0.82f) : it.Def.Id == "fish_snapper" ? Seared : it.Def.Id == "fish_tunny" ? Tunny : Brown; var c = far <= 100 ? Color.Lerp(Color.white, good, far * 0.01f) : Color.Lerp(good, Black, (far - 100) * 0.01f * ((far - 100) * 0.01f));
            foreach (var r in it.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; for (int m = 0; m < mats.Length; m++) if (mats[m] != null && mats[m].HasProperty(Base)) { if (far == 0) { r.SetPropertyBlock(null, m); continue; } r.GetPropertyBlock(block, m); block.SetColor(Base, mats[m].GetColor(Base) * c); r.SetPropertyBlock(block, m); }
            }
        }
    }
}
