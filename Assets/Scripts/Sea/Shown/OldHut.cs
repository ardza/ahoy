using UnityEngine;

namespace Ahoy.AtSea
{
    /// The broken hut at the cove: its pieces, and what one bumps into. Pieces that are missing now and mended later have models of their own.
    static class OldHut
    {
        static readonly Color Wood = new Color(0.47f, 0.39f, 0.31f);
        static readonly Vector3 Shelf = new Vector3(-1.87f, 1.15f, 0.45f), Chest = new Vector3(-1.4f, 0.15f, 1.05f);

        public static void Stand(IslandProp p, Transform under)
        {
            var hut = new GameObject("Old hut").transform; hut.SetParent(under, false); hut.localPosition = p.At; hut.localRotation = Quaternion.Euler(0f, p.Yaw, 0f);
            bool there = Art.Has("isle_oldhut");
            if (there) Piece("isle_oldhut", hut, Vector3.zero, 0f, Vector3.one);
            Solid(hut, new Vector3(0f, 0.075f, 0f), new Vector3(IslandShape.HutFloor.x, 0.075f, IslandShape.HutFloor.z), !there);
            var l = IslandShape.HutParts; for (int i = 0; i < l.Length; i += 2) Solid(hut, l[i], l[i + 1], !there);
            Solid(hut, Shelf + new Vector3(0.13f, -0.02f, 0f), new Vector3(0.13f, 0.02f, 0.5f), false);
            Piece("isle_oldhut_shelf", hut, Shelf, 90f, new Vector3(1f, 0.04f, 0.25f));
            // The loose board lies beside the hole it covered.
            if (there) { Piece("isle_oldhut_hollow", hut, new Vector3(0.9f, 0.1f, 0.425f), 0f, Vector3.one); Piece("isle_oldhut_board", hut, new Vector3(0.98f, 0.15f, 0.84f), 13f, Vector3.one); }
            Piece("isle_chest_open", hut, Chest, 90f, new Vector3(0.64f, 0.35f, 0.42f));
        }

        static void Piece(string name, Transform hut, Vector3 at, float yaw, Vector3 size) { var g = Art.Spawn(name, hut, size, Wood, Vector3.up * (size.y * 0.5f)); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); }

        static void Solid(Transform hut, Vector3 at, Vector3 half, bool shown)
        {
            var g = new GameObject("Wall"); g.transform.SetParent(hut, false); g.transform.localPosition = at; g.AddComponent<BoxCollider>().size = half * 2f; if (!shown) return;
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(b.GetComponent<Collider>()); b.transform.SetParent(g.transform, false); b.transform.localScale = half * 2f; b.GetComponent<Renderer>().sharedMaterial = Art.Paint(Wood);
        }
    }
}
