using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Loads finished models by name from Resources/Models, or makes a coloured box if the model isn't there yet,
    /// so gameplay never waits for art. Models carry no colliders: gameplay code adds its own.
    /// </summary>
    public static class Art
    {
        public static bool Has(string name) => Resources.Load<GameObject>("Models/" + name) != null;

        static readonly System.Collections.Generic.Dictionary<string, ResourceRequest> _ahead = new System.Collections.Generic.Dictionary<string, ResourceRequest>();

        /// Fetches models in the background, before they are wanted, and keeps them: otherwise the first of each kind makes the picture catch.
        public static void Ahead(params string[] names)
        {
            foreach (var n in names) if (!_ahead.ContainsKey(n)) _ahead[n] = Resources.LoadAsync<GameObject>("Models/" + n);
        }

        public static GameObject Spawn(string name, Transform parent, Vector3 boxSize, Color tint, Vector3 boxCentre = default)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            GameObject go;
            if (prefab != null)
            {
                go = Object.Instantiate(prefab, parent, false);
            }
            else
            {
                go = new GameObject(name + " (stand-in)");
                go.transform.SetParent(parent, false);
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(box.GetComponent<Collider>());
                box.transform.SetParent(go.transform, false);
                box.transform.localPosition = boxCentre;
                box.transform.localScale = boxSize;
                box.GetComponent<Renderer>().sharedMaterial = Paint(tint);
            }
            go.name = name;
            return go;
        }

        /// Look may replace this so stand-ins use the game's own shader.
        public static System.Func<Color, Material> Paint = DefaultPaint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Paint = DefaultPaint; _ahead.Clear(); }

        static Material DefaultPaint(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }
    }
}
