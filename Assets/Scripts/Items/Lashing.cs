using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The storm lashing on anything that takes two hands: a moment's hold to slip the knot, and the same press
    /// carries on into picking it up. Until then the thing stays put however far the ship leans.
    /// </summary>
    [DefaultExecutionOrder(-500)] // after the buttons are read, before the captain acts on them
    public sealed class Lashing : MonoBehaviour, IInteractable
    {
        static readonly System.Collections.Generic.List<Lashing> _tied = new System.Collections.Generic.List<Lashing>();
        ItemObject _item;
        bool _handOn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _tied.Clear();
        void OnEnable() => _tied.Add(this);
        void OnDisable() => _tied.Remove(this);

        public string Prompt => _item != null ? "Untie: " + _item.Def.Name : "";
        public Vector3 PromptPoint => transform.position + Vector3.up * 0.3f;
        public float HoldSeconds => _item != null ? SpawnPlan.Knot(_item.Def.Size) : 0f;
        public bool CanUse(IPlayer p) => _item != null && !Practice.Active && (Run.State == RunState.Scramble || Run.State == RunState.Prelude);

        /// Ties it down where it lies.
        internal static void Tie(ItemObject item, Transform parent)
        {
            if (SpawnPlan.Knot(item.Def.Size) <= 0f) return;
            var go = new GameObject("lashing " + item.Def.Id);
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Lashing>();
            l._item = item;
            item.Held = true; // which is what keeps every hand and the raft off it
            item.Body.isKinematic = true;

            // Two turns of rope over whichever way it lies.
            var t = item.transform;
            var size = item.Def.Bounds;
            var middle = t.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f));
            bool flat = Mathf.Abs(t.up.y) < 0.5f; // on its back
            float high = flat ? size.z : size.y, deep = flat ? size.y : size.z, wide = size.x;
            var turn = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            go.transform.SetPositionAndRotation(middle + Vector3.up * (high * 0.5f), turn);
            const float r = 0.045f;
            bool across = wide > deep;
            float along = Mathf.Max(wide, deep), girth = Mathf.Min(wide, deep) + 0.05f;
            var over = across ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            foreach (float s in new[] { -0.26f, 0.26f })
            {
                Rope.Strand(go.transform, over * new Vector3(0f, 0.02f, along * s), over, new Vector3(girth, r, r));
                foreach (float side in new[] { -0.5f, 0.5f })
                    Rope.Strand(go.transform, over * new Vector3(girth * side, -high * 0.5f + 0.01f, along * s), over, new Vector3(r, high, r));
            }
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, -high * 0.5f, 0f);
            reach.size = new Vector3(wide + 0.1f, high + 0.1f, deep + 0.1f);
        }

        public void Use(IPlayer p)
        {
            if (!CanUse(p) || !Net.Duo.Untie(_item)) return;
            Slip();
            _handOn = Controls.GrabHeld;
        }

        /// The friend untied it, on their PC.
        internal static void Free(ItemObject item)
        {
            for (int i = 0; i < _tied.Count; i++) if (_tied[i]._item == item) { _tied[i].Slip(); return; }
        }

        void Slip()
        {
            _item.Held = false;
            _item.Body.isKinematic = false;
            _item = null;
            Sfx.PlayAt("grab", transform.position, 0.6f);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
        }

        void Update()
        {
            if (!_handOn) return;
            _handOn = false;
            // Still holding on: that's as good as asking for it.
            if (Controls.GrabHeld) Controls.GrabDown = true;
        }
    }
}
