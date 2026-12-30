using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// A chunky captain built from simple shapes and moved by a few sine waves, used until the finished model is
    /// in the project. Same coat, hat and proportions, and it acts out every pose the real one does.
    /// </summary>
    public sealed class CaptainStandIn : ICaptainBody
    {
        public Transform Root { get; private set; }
        public Transform HandL { get; private set; }
        public Transform HandR { get; private set; }
        public Transform Carry { get; private set; }
        public Transform Head { get; private set; }

        readonly Transform _hips, _chest, _armL, _armR, _foreL, _foreR, _legL, _legR, _shinL, _shinR, _tails, _feather;
        float _throw, _grab, _time;

        static readonly Color Coat = Hex(0xE0A021), Cuff = Hex(0x5E2A1A), Skin = Hex(0xDB8B5A), Hair = Hex(0x4A2015), Hat = Hex(0x1C1B22),
            Gold = Hex(0xD98C2B), Teal = Hex(0x1F8F7A), Trousers = Hex(0x2B2A3A), Boot = Hex(0x4B2A1C), Sash = Hex(0x9E2B2B), White = Hex(0xF4EFE6), Shirt = Hex(0x22303A);

        readonly bool _friend;

        public CaptainStandIn(Transform parent, bool friend = false)
        {
            _friend = friend;
            Root = Joint("captain (stand-in)", parent, Vector3.zero);
            _hips = Joint("hips", Root, new Vector3(0f, 0.62f, 0f));
            Part(PrimitiveType.Sphere, _hips, Trousers, new Vector3(0f, 0f, 0f), new Vector3(0.40f, 0.30f, 0.32f));
            _tails = Joint("tails", _hips, new Vector3(0f, 0.06f, -0.04f));
            Part(PrimitiveType.Cube, _tails, Coat, new Vector3(0.12f, -0.22f, -0.10f), new Vector3(0.20f, 0.42f, 0.07f), new Vector3(10f, 12f, 6f));
            Part(PrimitiveType.Cube, _tails, Coat, new Vector3(-0.12f, -0.22f, -0.10f), new Vector3(0.20f, 0.42f, 0.07f), new Vector3(10f, -12f, -6f));

            _chest = Joint("chest", _hips, new Vector3(0f, 0.10f, 0f));
            Part(PrimitiveType.Capsule, _chest, Coat, new Vector3(0f, 0.19f, 0f), new Vector3(0.44f, 0.28f, 0.34f));
            Part(PrimitiveType.Cube, _chest, Shirt, new Vector3(0f, 0.20f, 0.13f), new Vector3(0.15f, 0.30f, 0.12f));
            Part(PrimitiveType.Cylinder, _chest, Sash, new Vector3(0f, 0.02f, 0f), new Vector3(0.43f, 0.045f, 0.35f));
            Part(PrimitiveType.Cube, _chest, Gold, new Vector3(0f, 0.02f, 0.175f), new Vector3(0.10f, 0.10f, 0.03f));

            Head = Joint("head", _chest, new Vector3(0f, 0.42f, 0f));
            Part(PrimitiveType.Sphere, Head, Skin, new Vector3(0f, 0.21f, 0.01f), new Vector3(0.42f, 0.46f, 0.40f));
            Part(PrimitiveType.Sphere, Head, Hair, new Vector3(0f, 0.22f, -0.06f), new Vector3(0.48f, 0.50f, 0.40f));
            Part(PrimitiveType.Sphere, Head, Skin, new Vector3(0f, 0.18f, 0.21f), new Vector3(0.09f, 0.10f, 0.12f));
            foreach (float s in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, Head, White, new Vector3(0.085f * s, 0.26f, 0.165f), new Vector3(0.12f, 0.13f, 0.08f));
                Part(PrimitiveType.Sphere, Head, Teal, new Vector3(0.08f * s, 0.26f, 0.195f), new Vector3(0.055f, 0.06f, 0.04f));
            }
            Part(PrimitiveType.Cylinder, Head, Hat, new Vector3(0f, 0.40f, 0f), new Vector3(0.62f, 0.025f, 0.56f));
            Part(PrimitiveType.Sphere, Head, Hat, new Vector3(0f, 0.44f, -0.01f), new Vector3(0.40f, 0.32f, 0.38f));
            Part(PrimitiveType.Cube, Head, Hat, new Vector3(0f, 0.50f, -0.24f), new Vector3(0.58f, 0.20f, 0.04f), new Vector3(-12f, 0f, 0f));
            Part(PrimitiveType.Cube, Head, Hat, new Vector3(0.22f, 0.50f, 0.08f), new Vector3(0.44f, 0.20f, 0.04f), new Vector3(0f, 58f, 8f));
            Part(PrimitiveType.Cube, Head, Hat, new Vector3(-0.22f, 0.50f, 0.08f), new Vector3(0.44f, 0.20f, 0.04f), new Vector3(0f, -58f, -8f));
            Part(PrimitiveType.Cube, Head, Gold, new Vector3(0.22f, 0.61f, 0.08f), new Vector3(0.45f, 0.025f, 0.055f), new Vector3(0f, 58f, 8f));
            Part(PrimitiveType.Cube, Head, Gold, new Vector3(-0.22f, 0.61f, 0.08f), new Vector3(0.45f, 0.025f, 0.055f), new Vector3(0f, -58f, -8f));
            _feather = Joint("feather", Head, new Vector3(0.17f, 0.52f, -0.06f));
            Part(PrimitiveType.Sphere, _feather, Teal, new Vector3(0.03f, 0.17f, -0.04f), new Vector3(0.09f, 0.38f, 0.06f), new Vector3(-18f, 0f, -12f));

            _armL = Arm(-1f, out _foreL, out var hl); _armR = Arm(1f, out _foreR, out var hr);
            HandL = hl; HandR = hr;
            _legL = Leg(-1f, out _shinL); _legR = Leg(1f, out _shinR);
            Carry = Joint("carry", _chest, new Vector3(0f, 0.20f, 0.36f));
        }

        Transform Arm(float side, out Transform fore, out Transform hand)
        {
            var arm = Joint(side < 0 ? "arm_L" : "arm_R", _chest, new Vector3(0.24f * side, 0.33f, 0f));
            Part(PrimitiveType.Capsule, arm, Coat, new Vector3(0f, -0.11f, 0f), new Vector3(0.15f, 0.14f, 0.15f));
            fore = Joint("fore", arm, new Vector3(0f, -0.22f, 0f));
            Part(PrimitiveType.Capsule, fore, Cuff, new Vector3(0f, -0.09f, 0f), new Vector3(0.14f, 0.11f, 0.14f));
            hand = Joint(side < 0 ? "hand_L" : "hand_R", fore, new Vector3(0f, -0.24f, 0f));
            Part(PrimitiveType.Sphere, hand, Skin, Vector3.zero, new Vector3(0.14f, 0.15f, 0.14f));
            return arm;
        }

        Transform Leg(float side, out Transform shin)
        {
            var leg = Joint(side < 0 ? "leg_L" : "leg_R", _hips, new Vector3(0.12f * side, -0.04f, 0f));
            Part(PrimitiveType.Capsule, leg, Trousers, new Vector3(0f, -0.13f, 0f), new Vector3(0.18f, 0.16f, 0.18f));
            shin = Joint("shin", leg, new Vector3(0f, -0.27f, 0f));
            Part(PrimitiveType.Capsule, shin, Boot, new Vector3(0f, -0.13f, 0f), new Vector3(0.19f, 0.16f, 0.19f));
            Part(PrimitiveType.Sphere, shin, Boot, new Vector3(0f, -0.24f, 0.06f), new Vector3(0.18f, 0.14f, 0.28f));
            return leg;
        }

        static Transform Joint(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        readonly Dictionary<Color, Material> _paints = new Dictionary<Color, Material>();
        Material Paint(Color c)
        {
            if (!_paints.TryGetValue(c, out var m)) _paints[c] = m = Art.Paint(!_friend ? c : c == Hat ? CoatDye.Red : CoatDye.Of(c));
            return m;
        }

        void Part(PrimitiveType type, Transform parent, Color c, Vector3 pos, Vector3 size, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            col.enabled = false; // gone from physics now; the component goes at the end of the frame
            Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size; go.transform.localEulerAngles = euler;
            go.GetComponent<Renderer>().sharedMaterial = Paint(c);
        }

        static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);

        public void Throw(float releaseIn) => _throw = 1f;
        public void Grab() => _grab = 1f;
        public void Snap() { _throw = _grab = 0f; Tick(default, 10f); }
        public void Dispose() { if (Root != null) Object.Destroy(Root.gameObject); }

        public void Tick(in CaptainPose p, float dt)
        {
            _time += dt;
            _throw = Mathf.MoveTowards(_throw, 0f, dt * 3f); _grab = Mathf.MoveTowards(_grab, 0f, dt * 4f);
            float run = Mathf.InverseLerp(0.2f, 5.5f, p.Speed), wave = p.Stride * Mathf.PI * 2f, s = Mathf.Sin(wave), breathe = Mathf.Sin(_time * 2.2f);

            // Angles in degrees: negative x swings a limb forwards.
            Vector3 hips = new Vector3(0f, s * 6f * run, 0f), chest = new Vector3(5f + 9f * run + breathe * 1.2f * (1f - run), -s * 9f * run, 0f), head = new Vector3(-4f - 6f * run, s * 4f * run, 0f);
            Vector3 armL = new Vector3(s * 52f * run, 0f, -13f), armR = new Vector3(-s * 52f * run, 0f, 13f);
            float foreL = -20f - 50f * run, foreR = foreL;
            float legL = -s * 48f * run, legR = s * 48f * run, shinL = Mathf.Max(0f, Mathf.Cos(wave)) * 75f * run, shinR = Mathf.Max(0f, -Mathf.Cos(wave)) * 75f * run;
            float bob = Mathf.Abs(Mathf.Cos(wave)) * 0.055f * run, rate = 16f;
            var tilt = Vector3.zero;

            switch (p.Act)
            {
                case BodyAct.Fall:
                    armL = new Vector3(-20f, 0f, -115f + Mathf.Sin(_time * 17f) * 14f); armR = new Vector3(-20f, 0f, 115f - Mathf.Sin(_time * 17f) * 14f);
                    foreL = foreR = -25f; legL = -38f; legR = 14f; shinL = 55f; shinR = 35f; bob = 0f; break;
                case BodyAct.Slide:
                    tilt = new Vector3(-34f, 0f, 0f); chest = new Vector3(16f, 0f, 0f); armL = new Vector3(35f, 0f, -55f); armR = new Vector3(-50f, 0f, 75f);
                    legL = -62f; legR = -44f; shinL = 12f; shinR = 40f; bob = -0.26f; break;
                case BodyAct.Swim:
                    float w = _time * 6.5f;
                    tilt = new Vector3(Mathf.Lerp(18f, 52f, p.Speed / 3f), 0f, 0f); chest = new Vector3(4f, Mathf.Sin(w) * 12f, 0f); head = new Vector3(-38f, 0f, 0f);
                    armL = new Vector3(-90f + Mathf.Sin(w) * 75f, 0f, -22f); armR = new Vector3(-90f - Mathf.Sin(w) * 75f, 0f, 22f); foreL = foreR = -18f;
                    legL = Mathf.Sin(w * 1.6f) * 24f; legR = -legL; shinL = shinR = 14f; bob = 0f; break;
                case BodyAct.Stumble:
                    tilt = new Vector3(24f, 0f, Mathf.Sin(p.ActTime * 14f) * 16f); armL = new Vector3(-70f + Mathf.Sin(p.ActTime * 21f) * 50f, 0f, -60f); armR = new Vector3(-70f - Mathf.Sin(p.ActTime * 21f) * 50f, 0f, 60f);
                    legL = -45f * Mathf.Sin(p.ActTime * 16f); legR = -legL; rate = 26f; break;
                case BodyAct.Brace:
                    chest = new Vector3(26f, 0f, 0f); head = new Vector3(-20f, 0f, 0f); armL = new Vector3(-78f, 0f, -8f); armR = new Vector3(-78f, 0f, 8f); foreL = foreR = -12f;
                    legL = -42f; legR = 20f; shinL = 48f; shinR = 34f; bob = -0.12f; break;
                case BodyAct.Climb:
                    armL = new Vector3(-150f + s * 30f, 0f, -10f); armR = new Vector3(-150f - s * 30f, 0f, 10f); foreL = foreR = -30f;
                    legL = -40f - s * 30f; legR = -40f + s * 30f; shinL = shinR = 60f; break;
                case BodyAct.Ride:
                    chest = new Vector3(4f, 0f, 0f); head = Vector3.zero; armL = new Vector3(-30f, 0f, -14f); armR = new Vector3(-30f, 0f, 14f); foreL = foreR = -50f;
                    legL = legR = -82f; shinL = shinR = 78f; bob = -0.54f; break;
                case BodyAct.Pull:
                    chest = new Vector3(52f, 0f, 0f); head = new Vector3(-18f, 0f, 0f); armL = new Vector3(-70f + Mathf.Sin(_time * 6f) * 14f, 0f, -6f); armR = new Vector3(-70f - Mathf.Sin(_time * 6f) * 14f, 0f, 6f); foreL = foreR = -8f;
                    legL = -70f; shinL = 72f; legR = 8f; shinR = 84f; bob = -0.26f; break;
                case BodyAct.Cheer:
                    float hop = Mathf.Abs(Mathf.Sin(_time * 6f));
                    armL = new Vector3(-10f, 0f, -150f - hop * 15f); armR = new Vector3(-10f, 0f, 150f + hop * 15f); foreL = foreR = -10f; bob = hop * 0.12f; head = new Vector3(-12f, 0f, 0f); break;
            }
            if (p.Act == BodyAct.Emote)
            {
                // Only enough to tell them apart while the model is missing.
                float beat = Mathf.Sin(p.ActTime * 10f), up = Mathf.Clamp01(p.ActTime * 4f); 
                if (p.Emote.BothHands) { armL = new Vector3(-60f, 0f, -20f - 12f * beat); armR = new Vector3(-60f, 0f, 20f + 12f * beat); foreL = foreR = -60f; if (p.Emote.Dance) bob = Mathf.Abs(beat) * 0.06f; }
                else armL = new Vector3(-160f * up, 0f, -12f - 14f * beat);
            }
            bool free = p.Act == BodyAct.Move || p.Act == BodyAct.Fall || p.Act == BodyAct.Slide || p.Act == BodyAct.Climb;
            if (free && p.Lifting) { armL = new Vector3(-118f, 0f, -10f); armR = new Vector3(-118f, 0f, 10f); foreL = foreR = -62f; }
            else if (free && p.TwoHanded) { armL = new Vector3(-52f, 0f, -14f); armR = new Vector3(-52f, 0f, 14f); foreL = foreR = -42f; chest.x -= 12f; }
            else if (free && p.Aiming) { armR = new Vector3(-165f, 0f, 24f); foreR = -55f; armL = new Vector3(-85f, 0f, -6f); foreL = -8f; chest.y = 16f; }
            if (_throw > 0f)
            {
                float a = Mathf.Sin((1f - _throw) * Mathf.PI * 0.5f);
                armR = new Vector3(Mathf.Lerp(-170f, -35f, a), 0f, 12f); foreR = -12f; chest = new Vector3(Mathf.Lerp(0f, 26f, a), -18f, 0f); rate = 34f;
                if (p.TwoHanded) { armL = new Vector3(armR.x, 0f, -12f); foreL = foreR; }
            }
            if (_grab > 0.35f) { chest = new Vector3(48f, 0f, 0f); armR = new Vector3(-62f, 0f, 6f); foreR = -6f; if (p.TwoHanded) { armL = new Vector3(-62f, 0f, -6f); foreL = -6f; } rate = 26f; }

            float k = 1f - Mathf.Exp(-rate * dt);
            Root.localRotation = Quaternion.Slerp(Root.localRotation, Quaternion.Euler(tilt), k);
            // Lying forward to swim turns about the feet, so shift back to stay over the captain's real position.
            Root.localPosition = Vector3.Lerp(Root.localPosition, new Vector3(0f, 0f, p.Act == BodyAct.Swim ? -0.75f * Mathf.Sin(tilt.x * Mathf.Deg2Rad) : 0f), k);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, new Vector3(0f, 0.62f + bob, 0f), k);
            Turn(_hips, hips, k); Turn(_chest, chest, k); Turn(Head, head, k);
            Turn(_armL, armL, k); Turn(_armR, armR, k); Turn(_foreL, new Vector3(foreL, 0f, 0f), k); Turn(_foreR, new Vector3(foreR, 0f, 0f), k);
            Turn(_legL, new Vector3(legL, 0f, 0f), k); Turn(_legR, new Vector3(legR, 0f, 0f), k); Turn(_shinL, new Vector3(shinL, 0f, 0f), k); Turn(_shinR, new Vector3(shinR, 0f, 0f), k);
            Turn(_tails, new Vector3(22f * run + Mathf.Abs(s) * 8f * run, 0f, 0f), k);
            Turn(_feather, new Vector3(-20f * run + Mathf.Sin(_time * 7f) * 5f, 0f, Mathf.Sin(_time * 5f) * 4f), k);
        }

        static void Turn(Transform t, Vector3 euler, float k) => t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(euler), k);
    }
}
