#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Jibbers.MapTools
{

    public static class FlexPreview
    {
        const float PokeSpeedMetersPerSecond = 8f;
        const float PokeLeadSeconds = 0.03f;
        const float PokeLiveSeconds = 8f;

        static readonly int PokeMotionId = Shader.PropertyToID("_FlexPokeMotion");
        static readonly int PokeAgeId = Shader.PropertyToID("_FlexPokeAge");

        static double pokeStartTime;
        static bool advancing;

        [MenuItem("Jibbers/Poke Flex Objects")]
        public static void Poke()
        {
            var view = SceneView.lastActiveSceneView;
            var sideways = view != null ? view.camera.transform.right : Vector3.right;
            var velocity = new Vector2(sideways.x, sideways.z).normalized * PokeSpeedMetersPerSecond;
            Shader.SetGlobalVector(PokeMotionId, new Vector4(velocity.x * PokeLeadSeconds, velocity.y * PokeLeadSeconds, velocity.x, velocity.y));
            Shader.SetGlobalFloat(PokeAgeId, 0f);
            pokeStartTime = EditorApplication.timeSinceStartup;
            if (advancing) return;
            advancing = true;
            EditorApplication.update += Advance;
        }

        [InitializeOnLoadMethod]
        static void ResetAfterReload() => Shader.SetGlobalVector(PokeMotionId, Vector4.zero);

        static void Advance()
        {
            float age = (float) (EditorApplication.timeSinceStartup - pokeStartTime);
            if (age > PokeLiveSeconds)
            {
                Shader.SetGlobalVector(PokeMotionId, Vector4.zero);
                EditorApplication.update -= Advance;
                advancing = false;
            }
            else
                Shader.SetGlobalFloat(PokeAgeId, age);
            SceneView.RepaintAll();
        }
    }

}
#endif
