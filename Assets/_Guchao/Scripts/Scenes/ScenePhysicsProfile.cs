using UnityEngine;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 古代运动场景的物理体验配置。
    /// 这些参数影响手感和镜头预览，不能被商业化道具直接修改。
    /// </summary>
    [CreateAssetMenu(menuName = "Guchao/Scenes/Scene Physics Profile", fileName = "ScenePhysicsProfile")]
    public sealed class ScenePhysicsProfile : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float groundFriction = 0.82f;
        [SerializeField, Min(0.1f)] private float ballElasticity = 0.68f;
        [SerializeField, Min(0f)] private float windInfluence = 0.15f;
        [SerializeField] private Vector3 prevailingWind = new(0.35f, 0f, 0.1f);

        public float GroundFriction => groundFriction;
        public float BallElasticity => ballElasticity;
        public float WindInfluence => windInfluence;
        public Vector3 PrevailingWind => prevailingWind.normalized * windInfluence;
    }
}
