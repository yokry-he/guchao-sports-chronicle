using UnityEngine;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 竹林轻羽场的纯表现层动态事件。
    /// 它只移动叶片和地面浮纹，不修改球体碰撞、角色位移、命中率或任何判罚参数。
    /// </summary>
    public sealed class BambooCourtDynamicPresentation : MonoBehaviour
    {
        [SerializeField] private Transform leafRoot;
        [SerializeField] private Transform rippleRoot;
        [SerializeField, Min(1f)] private float leafRotationDegreesPerSecond = 18f;
        [SerializeField, Min(0.02f)] private float ripplePulseSpeed = 0.85f;

        private void Update()
        {
            if (leafRoot != null)
            {
                leafRoot.Rotate(Vector3.up, leafRotationDegreesPerSecond * Time.deltaTime, Space.World);
                for (int i = 0; i < leafRoot.childCount; i++)
                {
                    Transform leaf = leafRoot.GetChild(i);
                    float bob = Mathf.Sin(Time.time * 1.5f + i * 0.47f) * 0.045f;
                    Vector3 local = leaf.localPosition;
                    leaf.localPosition = new Vector3(local.x, 1.15f + bob + (i % 4) * 0.05f, local.z);
                }
            }

            if (rippleRoot != null)
            {
                for (int i = 0; i < rippleRoot.childCount; i++)
                {
                    Transform ripple = rippleRoot.GetChild(i);
                    float pulse = 1f + Mathf.Sin(Time.time * ripplePulseSpeed + i * 1.2f) * 0.08f;
                    ripple.localScale = new Vector3(1f + i * 0.55f, 0.012f, 1f + i * 0.55f) * pulse;
                }
            }
        }
    }
}
