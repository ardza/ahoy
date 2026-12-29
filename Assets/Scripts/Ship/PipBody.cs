using UnityEngine;

namespace Ahoy
{
    /// <summary>Pip's looks. See CrewBody.</summary>
    public static class PipBody
    {
        public static readonly CrewLook Look = new CrewLook
        {
            Model = "pip", Coat = new Color(0.85f, 0.4f, 0.2f), Skin = new Color(0.93f, 0.7f, 0.52f), Hair = new Color(0.8f, 0.36f, 0.14f), Legs = new Color(0.2f, 0.24f, 0.34f),
        };
    }
}
