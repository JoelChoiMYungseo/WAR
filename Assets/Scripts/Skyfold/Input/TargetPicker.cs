using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>작은 표적 시선선택 리스크 대응: 판정반경 + 최근접 흡착.</summary>
    public static class TargetPicker
    {
        public static float snapDegrees = 4f; // 광선에서 이 각도 안의 가장 가까운 유닛으로 흡착

        public static Unit Pick(Ray ray, IReadOnlyList<Unit> units, float extraRadius = 0f)
        {
            Unit best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i]; if (u == null || !u.Alive) continue;
                Vector3 to = u.transform.position - ray.origin;
                float along = Vector3.Dot(to, ray.direction); if (along <= 0f) continue;
                float perp = (to - ray.direction * along).magnitude;
                float r = u.pickRadius + extraRadius;
                float ang = Mathf.Atan2(perp, along) * Mathf.Rad2Deg;
                if (perp > r && ang > snapDegrees) continue;
                float score = perp / r;
                if (score < bestScore) { bestScore = score; best = u; }
            }
            return best;
        }

        public static bool RayOnHorizontalPlane(Ray ray, float y, out Vector3 p)
        {
            p = default; if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float t = (y - ray.origin.y) / ray.direction.y; if (t < 0f) return false;
            p = ray.origin + ray.direction * t; return true;
        }
    }
}
