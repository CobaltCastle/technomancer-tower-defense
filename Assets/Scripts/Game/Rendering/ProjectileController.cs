using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>Presentation of a projectile in flight (pooled).</summary>
    public sealed class ProjectileController : MonoBehaviour
    {
        private MeshRenderer _r;
        private Projectile _p;

        public static ProjectileController Create(Transform parent)
        {
            var go = new GameObject("Projectile");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<ProjectileController>();
            c._r = MeshObject.Create("Mesh", go.transform, null, MaterialLibrary.Additive, SortOrder.Projectile);
            return c;
        }

        public void Bind(Projectile p, float towerRadius)
        {
            _p = p;
            Color color = Palette.ForShot(p.SourceType).ToColor();
            // Railgun and Sniper shots grow with each level; Machine Gun and Burst fire more of them side by side.
            float growth = 1f + 0.4f * (p.SourceLevel - 1);
            float scale, laneSpacing = 0f;
            switch (p.SourceType)
            {
                case TowerType.Railgun: scale = 0.26f * growth; break;
                case TowerType.Sniper: scale = 0.24f * growth; break;
                case TowerType.Burst:
                    scale = 0.3f + p.AoeRadius * 0.13f;
                    laneSpacing = scale * 0.75f;
                    break;
                default:
                    scale = 0.17f;
                    laneSpacing = Mathf.Max(scale, towerRadius * ShapeLibrary.MachineGunBarrelSpacing); // one line of bullets per barrel
                    break;
            }
            MeshObject.SetMesh(_r, ShapeMeshCache.Get(ShapeLibrary.ProjectileFor(p.SourceType), color, scale, 0.028f, 0.054f, 0.5f, 0.6f, p.Lanes, laneSpacing));
            gameObject.SetActive(true);
            Sync();
        }

        public void Unbind()
        {
            _p = null;
            gameObject.SetActive(false);
        }

        public void Sync()
        {
            if (_p == null) return;
            transform.position = _p.Position.ToV3();
            transform.rotation = Quaternion.Euler(0f, 0f, _p.Velocity.AngleDegrees);
        }
    }
}
