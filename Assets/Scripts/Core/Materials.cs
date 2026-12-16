using UnityEngine;

namespace DuskDrift
{
    /// <summary>One shared unlit, vertex-coloured material that works in URP 2D and the Built-in pipeline.</summary>
    public static class Materials
    {
        static Material unlit;

        public static Material Unlit
        {
            get
            {
                if (unlit == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    unlit = new Material(shader) { name = "DuskDrift Unlit" };
                }
                return unlit;
            }
        }
    }
}
