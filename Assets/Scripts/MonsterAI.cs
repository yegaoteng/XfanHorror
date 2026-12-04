using UnityEngine;

namespace XfanHorror
{
    public class MonsterAI : MonoBehaviour
    {
        public Transform Target;
        public WorldGenerator World;
        public float SpeedFactor = 1.1f;
        public bool Active = false;
        public bool Chase = true;
        public float FreezeTimer = 0f;
        public float StunTimer = 0f;
        public float Boost = 1f;

        private float detourTimer = 0f;
        private float detourSign = 1f;
        private const float Radius = 0.7f;

        void Update()
        {
            if (Target == null || World == null) return;
            if (StunTimer > 0) { StunTimer -= Time.deltaTime; return; }

            float speed = GameConfig.MonsterBaseSpeed * SpeedFactor * Boost;
            if (FreezeTimer > 0) { FreezeTimer -= Time.deltaTime; speed *= 0.2f; }

            Vector3 target = Target.position;
            // 不同楼层：先走楼梯井
            if (Mathf.Abs(Target.position.y - transform.position.y) > 2f)
            {
                BuildingInfo pb = null;
                float best = float.MaxValue;
                foreach (var b in World.Buildings)
                {
                    float d = Vector2.Distance(new Vector2(Target.position.x, Target.position.z), new Vector2(b.Center.x, b.Center.z));
                    if (d < best) { best = d; pb = b; }
                }
                if (pb != null)
                {
                    bool inShaft = Mathf.Abs(transform.position.x - pb.ShaftX) < 3f &&
                                   transform.position.z < pb.ShaftFront + 1.5f &&
                                   transform.position.z > pb.ShaftFront - 11f;
                    target = inShaft
                        ? new Vector3(pb.ShaftX, Target.position.y, pb.ShaftFront - 10f)
                        : new Vector3(pb.ShaftX, transform.position.y, pb.ShaftFront);
                }
            }

            Vector3 dir = target - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) dir.Normalize();

            float step = speed * Time.deltaTime;
            detourTimer -= Time.deltaTime;
            Vector2 go = new Vector2(dir.x, dir.z);
            if (detourTimer > 0) go = new Vector2(-dir.z * detourSign, dir.x * detourSign);

            float nx = transform.position.x + go.x * step;
            float nz = transform.position.z + go.y * step;
            bool moved = false;
            if (!Blocked(nx, nz)) { transform.position = new Vector3(nx, transform.position.y, nz); moved = true; }
            else
            {
                if (detourTimer <= 0) { detourSign = Random.value < 0.5f ? 1f : -1f; detourTimer = 0.7f; }
                float sx = transform.position.x + (-dir.z * detourSign) * step;
                float sz = transform.position.z + (dir.x * detourSign) * step;
                if (!Blocked(sx, transform.position.z)) { transform.position = new Vector3(sx, transform.position.y, transform.position.z); moved = true; }
                if (!Blocked(transform.position.x, sz)) { transform.position = new Vector3(transform.position.x, transform.position.y, sz); moved = true; }
                if (!moved)
                {
                    detourSign = -detourSign;
                    float rx = transform.position.x + (-dir.z * detourSign) * step;
                    float rz = transform.position.z + (dir.x * detourSign) * step;
                    if (!Blocked(rx, transform.position.z)) transform.position = new Vector3(rx, transform.position.y, transform.position.z);
                    if (!Blocked(transform.position.x, rz)) transform.position = new Vector3(transform.position.x, transform.position.y, rz);
                }
            }

            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0, Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg, 0);

            // 沿楼梯高度跟随（速率限制，避免瞬移）
            float dy = Target.position.y - transform.position.y;
            bool nearStairs = false;
            foreach (var b in World.Buildings)
                if (Mathf.Abs(transform.position.x - b.ShaftX) < 5f && transform.position.z < b.ShaftFront + 2f && transform.position.z > b.ShaftFront - 12f) { nearStairs = true; break; }
            if (Mathf.Abs(dy) < 1.2f || nearStairs)
                transform.position += Vector3.up * Mathf.Clamp(dy, -3.2f * Time.deltaTime, 3.2f * Time.deltaTime);
        }

        private bool Blocked(float x, float z)
        {
            // 用射线向下采样判断该点是否有墙（简单网格检测：查询附近碰撞体）
            Vector3 p = new Vector3(x, transform.position.y + 0.9f, z);
            Collider[] hits = Physics.OverlapSphere(p, 0.6f);
            foreach (var c in hits)
            {
                if (c == null || c.gameObject == gameObject) continue;
                if (c.gameObject.name.StartsWith("WorldBox") && c.bounds.max.y > transform.position.y + 0.3f)
                    return true;
            }
            return false;
        }
    }
}
