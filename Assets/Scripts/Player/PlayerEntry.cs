using UnityEngine;

namespace Ahoy
{
    /// <summary>Starts the player section: input, the captain and the camera.</summary>
    static class PlayerEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            var root = new GameObject("Ahoy Player");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<InputReader>();
            var captain = new GameObject("Captain Wren", typeof(CharacterController));
            captain.transform.SetParent(root.transform, false);
            captain.AddComponent<Captain>();
        }
    }
}
