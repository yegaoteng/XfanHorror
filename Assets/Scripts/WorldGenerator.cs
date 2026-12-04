using System;
using System.Collections.Generic;
using UnityEngine;

namespace XfanHorror
{
    [Serializable]
    public class BuildingInfo
    {
        public string Name;
        public Vector3 Center;
        public float Width;
        public float Depth;
        public int Rooms;
        public char DoorSide;
        public float ShaftX => Center.x;
        public float ShaftFront => Center.z + Depth * 0.5f - 2f;
    }

    public class PickupSpot
    {
        public string Type;
        public Vector3 Pos;
    }

    public class WorldGenerator
    {
        public readonly List<BuildingInfo> Buildings = new List<BuildingInfo>();
        public readonly List<PickupSpot> PickupSpots = new List<PickupSpot>();
        public readonly List<Vector3> AnimalSpots = new List<Vector3>();

        private Transform root;
        private Material floorMat, wallMat, woodMat, darkMat, eggMat;
        private System.Random rng = new System.Random(7);

        public void Generate(Transform parent)
        {
            root = parent;
            MakeMaterials();
            MakeGround();

            AddBuilding("b", -45, 45, 68, 48, 2, 'S');
            AddBuilding("c", -20, 4, 70, 18, 2, 'W');
            AddBuilding("d", 15, -30, 44, 34, 4, 'S');
            AddBuilding("e", -62, -60, 40, 30, 4, 'E');
            AddBuilding("f", -62, -100, 40, 30, 4, 'E');
            AddBuilding("g", -62, -140, 40, 30, 4, 'E');
            AddBuilding("h", 45, -110, 34, 24, 2, 'N');
        }

        private void MakeMaterials()
        {
            floorMat = MakeMat(new Color(0.62f, 0.63f, 0.72f));
            wallMat = MakeMat(new Color(0.74f, 0.75f, 0.84f));
            woodMat = MakeMat(new Color(0.45f, 0.33f, 0.24f));
            darkMat = MakeMat(new Color(0.30f, 0.32f, 0.40f));
            eggMat = MakeMat(new Color(0.55f, 0.45f, 0.70f), true);
        }

        private Material MakeMat(Color c, bool emissive = false)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            m.SetFloat("_Glossiness", 0.1f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 0.6f);
            }
            return m;
        }

        private void MakeGround()
        {
            Box(new Vector3(0, -0.35f, -30), new Vector3(360, 0.7f, 380), floorMat);
            Box(new Vector3(0, 5f, -220), new Vector3(360, 14, 1), darkMat);
            Box(new Vector3(0, 5f, 160), new Vector3(360, 14, 1), darkMat);
            Box(new Vector3(-180, 5f, -30), new Vector3(1, 14, 380), darkMat);
            Box(new Vector3(180, 5f, -30), new Vector3(1, 14, 380), darkMat);
        }

        private void AddBuilding(string name, float cx, float cz, float w, float d, int rooms, char doorSide)
        {
            var b = new BuildingInfo { Name = name, Center = new Vector3(cx, 0, cz), Width = w, Depth = d, Rooms = rooms, DoorSide = doorSide };
            Buildings.Add(b);
            float hw = w * 0.5f, hd = d * 0.5f;
            float shaftX = b.ShaftX;
            float shaftFront = b.ShaftFront;
            float shaftRun = 10f;
            float holeX0 = shaftX - 3.6f, holeX1 = shaftX + 3.6f;
            float holeZ0 = shaftFront - shaftRun - 0.5f, holeZ1 = shaftFront + 0.5f;

            for (int floor = 0; floor < 5; floor++)
            {
                float y = floor * GameConfig.FloorH;
                if (floor == 4)
                {
                    Box(new Vector3(cx, y + 1.5f, cz), new Vector3(w, 3f, d), darkMat);
                    continue;
                }

                // 楼板：楼梯井矩形挖洞
                if (floor > 0 && floor < 4)
                    FloorSlab(cx, cz, w, d, y - 0.1f, floorMat, holeX0, holeX1, holeZ0, holeZ1);
                else
                    Box(new Vector3(cx, y - 0.1f, cz), new Vector3(w, 0.2f, d), floorMat);

                // 天花板：四楼封死
                if (floor < 3)
                    FloorSlab(cx, cz, w, d, y + 3.5f, darkMat, holeX0, holeX1, holeZ0, holeZ1);
                else
                    Box(new Vector3(cx, y + 3.5f, cz), new Vector3(w, 0.2f, d), darkMat);

                // 四面墙（一层留门洞）
                float doorW = 4f;
                if (floor == 0 && doorSide == 'S') WallWithDoorX(cx, cz + hd, w, y, doorW);
                else WallX(cx, cz + hd, w, y);
                WallX(cx, cz - hd, w, y);
                if (floor == 0 && doorSide == 'E') WallWithDoorZ(cx + hw, cz, d, y, doorW);
                else WallZ(cx + hw, cz, d, y);
                if (floor == 0 && doorSide == 'W') WallWithDoorZ(cx - hw, cz, d, y, doorW);
                else WallZ(cx - hw, cz, d, y);

                // 楼梯：0-2 层（上到 1/2/3 层），四楼顶层无楼梯
                if (floor < 3) Stairs(shaftX, y, shaftFront);

                // 房间家具
                float roomW = (w - 4f) / rooms;
                for (int r = 0; r < rooms; r++)
                {
                    float x0 = cx - hw + 2f + r * roomW;
                    if (r > 0 && Mathf.Abs(x0 - shaftX) > 3f) Box(new Vector3(x0, y + 1.6f, cz), new Vector3(0.25f, 3.2f, d - 1f), wallMat);
                    float rcx = x0 + roomW * 0.5f;
                    if (Mathf.Abs(rcx - shaftX) > 3f)
                    {
                        float deskZ = cz + hd - 4f;
                        Box(new Vector3(rcx, y + 1.0f, deskZ), new Vector3(2.6f, 0.15f, 1.4f), woodMat);
                        foreach (float lx in new[] { -1.1f, 1.1f })
                            foreach (float lz in new[] { -0.5f, 0.5f })
                                Box(new Vector3(rcx + lx, y + 0.5f, deskZ + lz), new Vector3(0.12f, 1f, 0.12f), woodMat, false);
                        Box(new Vector3(rcx, y + 0.55f, deskZ + 2f), new Vector3(0.9f, 0.12f, 0.9f), woodMat);
                        Box(new Vector3(rcx, y + 0.95f, deskZ + 2.4f), new Vector3(0.9f, 0.7f, 0.1f), woodMat, false);
                    }
                }
            }

            // 道具与小动物刷新点（避开中央楼梯井）
            float safeX = hw - 4f;
            if (name == "b") PickUp("flashlight", new Vector3(cx + 7, 3 * GameConfig.FloorH + 0.9f, cz - 8));
            if (name == "e") PickUp("key", new Vector3(cx + 7, 1 * GameConfig.FloorH + 0.9f, cz - 8));
            if (name == "f") PickUp("key", new Vector3(cx + 7, 2 * GameConfig.FloorH + 0.9f, cz - 8));
            if (name == "g") PickUp("key", new Vector3(cx + 7, 3 * GameConfig.FloorH + 0.9f, cz - 8));
            PickUp("battery", new Vector3(cx + 7, 1 * GameConfig.FloorH + 0.5f, cz - 8));
            for (int f = 1; f <= 3; f++)
                AnimalSpots.Add(new Vector3(cx + (float)(rng.NextDouble() * 2 - 1) * safeX, f * GameConfig.FloorH, cz - 8));
        }

        private void PickUp(string type, Vector3 pos) => PickupSpots.Add(new PickupSpot { Type = type, Pos = pos });

        private void WallX(float cx, float z, float w, float y) => Box(new Vector3(cx, y + 1.6f, z), new Vector3(w, 3.2f, 0.4f), wallMat);
        private void WallZ(float x, float cz, float d, float y) => Box(new Vector3(x, y + 1.6f, cz), new Vector3(0.4f, 3.2f, d), wallMat);

        private void WallWithDoorX(float cx, float z, float w, float y, float doorW)
        {
            float seg = (w - doorW) * 0.5f;
            Box(new Vector3(cx - doorW * 0.5f - seg * 0.5f, y + 1.6f, z), new Vector3(seg, 3.2f, 0.4f), wallMat);
            Box(new Vector3(cx + doorW * 0.5f + seg * 0.5f, y + 1.6f, z), new Vector3(seg, 3.2f, 0.4f), wallMat);
            Box(new Vector3(cx, y + 2.9f, z), new Vector3(doorW, 0.6f, 0.4f), wallMat);
        }

        private void WallWithDoorZ(float x, float cz, float d, float y, float doorW)
        {
            float seg = (d - doorW) * 0.5f;
            Box(new Vector3(x, y + 1.6f, cz - doorW * 0.5f - seg * 0.5f), new Vector3(0.4f, 3.2f, seg), wallMat);
            Box(new Vector3(x, y + 1.6f, cz + doorW * 0.5f + seg * 0.5f), new Vector3(0.4f, 3.2f, seg), wallMat);
            Box(new Vector3(x, y + 2.9f, cz), new Vector3(0.4f, 0.6f, doorW), wallMat);
        }

        private void Stairs(float cx, float floorY, float czFront)
        {
            const int steps = 12;
            const float run = 10f, rise = GameConfig.FloorH, stairW = 4f;
            float stepRun = run / steps, stepRise = rise / steps;
            for (int i = 0; i < steps; i++)
            {
                float y = floorY + stepRise * (i + 1);
                float z = czFront - stepRun * (i + 0.5f);
                Box(new Vector3(cx, y - 0.09f, z), new Vector3(stairW, 0.18f, stepRun * 1.1f), woodMat, false);
            }
            // 倾斜碰撞坡道
            var go = new GameObject("StairRamp");
            go.transform.SetParent(root);
            go.transform.position = new Vector3(cx, floorY + rise * 0.5f, czFront - run * 0.5f);
            go.transform.rotation = Quaternion.Euler(Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(stairW, 0.2f, Mathf.Sqrt(run * run + rise * rise) + 0.3f);
        }

        private void FloorSlab(float cx, float cz, float w, float d, float y, Material mat,
            float hx0, float hx1, float hz0, float hole_z1)
        {
            float left = cx - w * 0.5f, right = cx + w * 0.5f;
            float front = cz - d * 0.5f, back = cz + d * 0.5f;
            if (hx0 > left + 0.2f) Box(new Vector3((left + hx0) * 0.5f, y, cz), new Vector3(hx0 - left, 0.2f, d), mat);
            if (hx1 < right - 0.2f) Box(new Vector3((hx1 + right) * 0.5f, y, cz), new Vector3(right - hx1, 0.2f, d), mat);
            if (hz0 > front + 0.2f) Box(new Vector3((hx0 + hx1) * 0.5f, y, (front + hz0) * 0.5f), new Vector3(hx1 - hx0, 0.2f, hz0 - front), mat);
            if (hole_z1 < back - 0.2f) Box(new Vector3((hx0 + hx1) * 0.5f, y, (hole_z1 + back) * 0.5f), new Vector3(hx1 - hx0, 0.2f, back - hole_z1), mat);
        }

        private void Box(Vector3 pos, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "WorldBox";
            go.transform.SetParent(root);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) UnityEngine.Object.Destroy(go.GetComponent<Collider>());
        }
    }
}
