using UnityEngine;

namespace Foothill.Overworld
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MeadowWind : MonoBehaviour
    {
        [SerializeField] private Transform playerFeet;
        [SerializeField] private GameObject bladeMeshes;
        [SerializeField, Range(0f, 2f)] private float windStrength = 1f;

        private static readonly int Wind = Shader.PropertyToID("_MeadowWind");
        private static readonly int Player = Shader.PropertyToID("_MeadowWindPlayer");

        public void Configure(Transform player, GameObject blades)
        {
            playerFeet = player;
            bladeMeshes = blades;
            ApplyPose(0f);
        }

        public void ApplyPose(float seconds)
        {
            Shader.SetGlobalVector(Wind, new Vector4(seconds, windStrength, 0f, 0f));
            Vector3 feet = playerFeet ? playerFeet.position : Vector3.zero;
            Shader.SetGlobalVector(Player, new Vector4(feet.x, feet.y, playerFeet ? 1f : 0f, 0f));
        }

        private void OnEnable()
        {
            ApplyPose(Application.IsPlaying(gameObject) ? Time.time : 0f);
        }

        private void LateUpdate()
        {
            if (!Application.IsPlaying(gameObject))
                return;

            if (bladeMeshes && Input.GetKeyDown(KeyCode.G))
                bladeMeshes.SetActive(!bladeMeshes.activeSelf);
            ApplyPose(Time.time);
        }
    }
}
