using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace XfanHorror
{
    public enum GameState { Menu, Settings, Difficulty, Playing, Ending }

    public class GameBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindFirstObjectByType<GameBootstrap>() != null) return;
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        public static GameBootstrap Instance;
        public GameState State = GameState.Menu;
        public WorldGenerator World;
        public PlayerController Player;
        public MonsterAI Monster;
        public Camera MainCamera;

        // 玩家状态
        public List<string> Inventory = new List<string> { "", "", "", "" };
        public int SelectedSlot = 0;
        public int Keys = 0;
        public int Health = 3;
        public bool PowerOn = false;
        public bool ChaseMode = false;
        public float Battery = 0f;
        public bool FlashlightOn = false;
        public bool FlashlightReady = false;
        public float HealthRegen = 30f;
        private float chargeFlicker = 0f;

        // 道具/敌人
        private readonly List<GameObject> pickups = new List<GameObject>();
        private readonly List<GameObject> animals = new List<GameObject>();
        private readonly List<Vector3> animalVel = new List<Vector3>();
        private readonly List<float> animalAtkCd = new List<float>();
        private readonly List<float> animalRepelCd = new List<float>();

        // 手电筒
        private GameObject beamPlane;
        private Material beamMat;
        private Light flashlightSpot;

        // UI
        private Canvas canvas;
        private Text msgText, taskText, keyText, routeText, batteryText, fpsText, healthText;
        private Image[] slotImages = new Image[4];
        private Text[] slotTexts = new Text[4];
        private RectTransform joystickBase, joystickKnob;
        private int joyFinger = -1;
        private Vector2 joyOrigin;
        private GameObject uiRoot;

        void Awake()
        {
            Instance = this;
            GameConfig.Load();
            Application.targetFrameRate = GameConfig.TargetFps;
        }

        void Start()
        {
            BuildMenu();
        }

        // ---------- 菜单/设置/难度 ----------
        private void ClearUI()
        {
            if (uiRoot != null) Destroy(uiRoot);
            uiRoot = new GameObject("UI");
            canvas = uiRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiRoot.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            uiRoot.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720);
            uiRoot.AddComponent<GraphicRaycaster>();
        }

        private void FullBg(Color c)
        {
            var img = new GameObject("BG").AddComponent<Image>();
            img.transform.SetParent(canvas.transform, false);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            img.color = c;
        }

        private Text MakeText(string text, int size, Vector2 anchored, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
        {
            var go = new GameObject("Text"); go.transform.SetParent(canvas.transform, false);
            var t = go.AddComponent<Text>();
            t.text = text; t.fontSize = size; t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.alignment = align; t.color = color ?? Color.white;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchored; rt.sizeDelta = new Vector2(900, 80);
            return t;
        }

        private Button MakeButton(string label, Vector2 pos, Action onClick)
        {
            var go = new GameObject("Button"); go.transform.SetParent(canvas.transform, false);
            var img = go.AddComponent<Image>(); img.color = new Color(0.15f, 0.16f, 0.22f, 0.95f);
            var btn = go.AddComponent<Button>(); btn.onClick.AddListener(() => onClick());
            var t = new GameObject("Label").AddComponent<Text>();
            t.transform.SetParent(go.transform, false); t.text = label; t.fontSize = 30;
            t.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); t.color = Color.white; t.alignment = TextAnchor.MiddleCenter;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(420, 84);
            var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return btn;
        }

        private void BuildMenu()
        {
            State = GameState.Menu;
            ClearUI();
            FullBg(new Color(0.02f, 0.02f, 0.05f));
            MakeText("XFAN HORROR", 70, new Vector2(0, 220));
            MakeButton("新游戏", new Vector2(0, 40), () => BuildDifficulty());
            MakeButton("设置", new Vector2(0, -80), () => BuildSettings());
        }

        private void BuildSettings()
        {
            State = GameState.Settings;
            ClearUI();
            FullBg(new Color(0.02f, 0.02f, 0.05f));
            MakeText("设置", 56, new Vector2(0, 220));

            // 帧率滑块
            var go = new GameObject("FPS"); go.transform.SetParent(canvas.transform, false);
            var slider = go.AddComponent<Slider>();
            slider.minValue = 30; slider.maxValue = 120; slider.wholeNumbers = true; slider.value = GameConfig.TargetFps;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, 80); rt.sizeDelta = new Vector2(520, 50);
            var label = MakeText("目标帧率: " + GameConfig.TargetFps + " FPS", 26, new Vector2(0, 140));
            slider.onValueChanged.AddListener(v => { GameConfig.TargetFps = (int)v; GameConfig.Save(); label.text = "目标帧率: " + (int)v + " FPS"; });

            // FPS 显示开关
            var toggleGo = new GameObject("Toggle"); toggleGo.transform.SetParent(canvas.transform, false);
            var tg = toggleGo.AddComponent<Toggle>(); tg.isOn = GameConfig.ShowFps;
            var trt = toggleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 0.5f); trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(0, 0); trt.sizeDelta = new Vector2(50, 50);
            MakeText("显示帧率", 26, new Vector2(120, 0));
            tg.onValueChanged.AddListener(v => { GameConfig.ShowFps = v; GameConfig.Save(); });

            MakeButton("返回", new Vector2(0, -180), () => BuildMenu());
        }

        private void BuildDifficulty()
        {
            State = GameState.Difficulty;
            ClearUI();
            FullBg(new Color(0.02f, 0.02f, 0.05f));
            MakeText("选择难度", 56, new Vector2(0, 230));
            MakeButton("简单  怪物 0.9x", new Vector2(0, 100), () => StartGame(0.9f, "简单"));
            MakeButton("普通  怪物 1.1x", new Vector2(0, 0), () => StartGame(1.1f, "普通"));
            MakeButton("困难  怪物 1.2x", new Vector2(0, -100), () => StartGame(1.2f, "困难"));
            MakeButton("返回", new Vector2(0, -230), () => BuildMenu());
        }

        private void StartGame(float factor, string name)
        {
            GameConfig.MonsterFactor = factor;
            GameConfig.DifficultyName = name;
            GameConfig.Save();
            BuildWorld();
            BuildHUD();
            State = GameState.Playing;
        }

        // ---------- 世界 ----------
        private void BuildWorld()
        {
            // 清理场景
            foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go != gameObject && go.transform.parent == null) Destroy(go);

            World = new WorldGenerator();
            var worldRoot = new GameObject("World");
            World.Generate(worldRoot.transform);

            // 光照
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.36f, 0.46f);
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.72f, 0.78f, 1f);
            moon.intensity = 1.05f;
            moon.transform.rotation = Quaternion.Euler(50, -30, 0);

            // 玩家
            var pgo = new GameObject("Player");
            pgo.transform.position = new Vector3(40, 0.1f, 66);
            var cc = pgo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0, 0.9f, 0);
            Player = pgo.AddComponent<PlayerController>();
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(pgo.transform);
            camGo.transform.localPosition = new Vector3(0, 1.7f, 0);
            MainCamera = camGo.AddComponent<Camera>();
            MainCamera.fieldOfView = 75; MainCamera.nearClipPlane = 0.05f; MainCamera.farClipPlane = 400;
            MainCamera.clearFlags = CameraClearFlags.SolidColor;
            MainCamera.backgroundColor = new Color(0.03f, 0.03f, 0.06f);
            MainCamera.transform.SetParent(pgo.transform, false);
            Player.ViewCamera = MainCamera;

            // 手电筒
            flashlightSpot = camGo.AddComponent<Light>();
            flashlightSpot.type = LightType.Spot;
            flashlightSpot.spotAngle = 50; flashlightSpot.range = 40;
            flashlightSpot.color = new Color(1, 0.95f, 0.85f);
            flashlightSpot.intensity = 0;
            beamMat = new Material(Shader.Find("Unlit/Transparent"));
            beamMat.color = new Color(1, 1, 0.9f, 0.6f);
            beamPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            beamPlane.name = "Beam";
            beamPlane.GetComponent<Renderer>().material = beamMat;
            UnityEngine.Object.Destroy(beamPlane.GetComponent<Collider>());
            beamPlane.SetActive(false);

            // 怪物
            var mgo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mgo.name = "Monster";
            mgo.transform.position = new Vector3(0, 0.9f, 26);
            mgo.transform.localScale = new Vector3(1.2f, 1.3f, 1.2f);
            mgo.GetComponent<Renderer>().material = new Material(Shader.Find("Standard")) { color = new Color(0.25f, 0.07f, 0.09f) };
            Monster = mgo.AddComponent<MonsterAI>();
            Monster.Target = pgo.transform; Monster.World = World; Monster.SpeedFactor = GameConfig.MonsterFactor;

            // 道具
            foreach (var spot in World.PickupSpots)
            {
                var pick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pick.name = "Pickup_" + spot.Type;
                pick.transform.position = spot.Pos;
                pick.transform.localScale = spot.Type == "key" ? new Vector3(0.7f, 0.7f, 0.2f) : new Vector3(0.35f, 0.7f, 0.35f);
                var mat = new Material(Shader.Find("Standard"));
                mat.color = spot.Type == "key" ? new Color(1, 0.85f, 0.2f) : spot.Type == "flashlight" ? new Color(1, 0.92f, 0.5f) : new Color(0.4f, 0.9f, 0.6f);
                mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", mat.color * 0.5f);
                pick.GetComponent<Renderer>().material = mat;
                UnityEngine.Object.Destroy(pick.GetComponent<Collider>());
                pickups.Add(pick);
            }

            // 小动物（每层一只）
            foreach (var pos in World.AnimalSpots)
            {
                var a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                a.name = "Animal"; a.transform.position = pos + Vector3.up * 0.3f;
                a.transform.localScale = new Vector3(0.5f, 0.4f, 0.7f);
                a.GetComponent<Renderer>().material = new Material(Shader.Find("Standard")) { color = new Color(0.55f, 0.42f, 0.62f) };
                UnityEngine.Object.Destroy(a.GetComponent<Collider>());
                animals.Add(a);
                animalVel.Add(Vector3.zero); animalAtkCd.Add(0); animalRepelCd.Add(0);
            }

            // 祭台
            var altar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            altar.name = "Altar"; altar.transform.position = new Vector3(40, 0.3f, -84);
            altar.transform.localScale = new Vector3(9, 0.6f, 9);
            altar.GetComponent<Renderer>().material = new Material(Shader.Find("Standard")) { color = new Color(0.3f, 0.3f, 0.4f) };
        }

        // ---------- HUD ----------
        private void BuildHUD()
        {
            ClearUI();
            msgText = MakeText("", 28, new Vector2(-380, 310), TextAnchor.MiddleLeft);
            taskText = MakeText("", 24, new Vector2(-380, 260), TextAnchor.MiddleLeft, new Color(0.7f, 0.9f, 1f));
            healthText = MakeText("", 26, new Vector2(-380, 210), TextAnchor.MiddleLeft, new Color(1f, 0.45f, 0.45f));
            fpsText = MakeText("", 20, new Vector2(-380, 160), TextAnchor.MiddleLeft, new Color(0.4f, 1f, 0.4f));
            keyText = MakeText("钥匙碎片: 0/3", 34, new Vector2(0, 310), TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));
            routeText = MakeText("", 24, new Vector2(0, 255), TextAnchor.MiddleCenter, new Color(0.6f, 1f, 0.7f));
            MakeText("+", 30, Vector2.zero, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
            batteryText = MakeText("", 24, new Vector2(430, 310), TextAnchor.MiddleRight, new Color(1f, 0.95f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var go = new GameObject("Slot"); go.transform.SetParent(canvas.transform, false);
                var img = go.AddComponent<Image>(); img.color = new Color(0.05f, 0.05f, 0.09f, 0.9f);
                slotImages[i] = img;
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2((i - 1.5f) * 130f, 70f); rt.sizeDelta = new Vector2(118f, 92f);
                var btn = go.AddComponent<Button>();
                btn.onClick.AddListener(() => { SelectedSlot = idx; UpdateHUD(); });
                var t = new GameObject("Icon").AddComponent<Text>();
                t.transform.SetParent(go.transform, false);
                t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                t.fontSize = 42; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white;
                var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                slotTexts[i] = t;
            }
            var jb = new GameObject("JoyBase").AddComponent<Image>();
            jb.transform.SetParent(canvas.transform, false); jb.color = new Color(1, 1, 1, 0.14f);
            joystickBase = jb.rectTransform;
            joystickBase.anchorMin = new Vector2(0, 0); joystickBase.anchorMax = new Vector2(0, 0);
            joystickBase.anchoredPosition = new Vector2(180, 200); joystickBase.sizeDelta = new Vector2(240, 240);
            var jk = new GameObject("JoyKnob").AddComponent<Image>();
            jk.transform.SetParent(canvas.transform, false); jk.color = new Color(1, 1, 1, 0.45f);
            joystickKnob = jk.rectTransform;
            joystickKnob.anchorMin = new Vector2(0, 0); joystickKnob.anchorMax = new Vector2(0, 0);
            joystickKnob.anchoredPosition = new Vector2(180, 200); joystickKnob.sizeDelta = new Vector2(100, 100);
            MakeButton("拾取", new Vector2(-300, -230), () => Interact());
            MakeButton("道具", new Vector2(-90, -230), () => UseItem());
            UpdateHUD();
        }

        private void UpdateHUD()
        {
            if (msgText == null) return;
            var map = new Dictionary<string, string> { { "flashlight", "手" }, { "battery", "电" }, { "key", "钥" }, { "freeze", "冰" }, { "shock", "击" }, { "drink", "饮" } };
            var cmap = new Dictionary<string, Color> {
                { "flashlight", new Color(1,0.9f,0.5f) }, { "battery", new Color(0.5f,1,0.6f) },
                { "key", new Color(1,0.85f,0.3f) }, { "freeze", new Color(0.55f,0.85f,1) },
                { "shock", new Color(1,0.6f,0.2f) }, { "drink", new Color(0.8f,0.5f,1) } };
            for (int i = 0; i < 4; i++)
            {
                string item = Inventory[i];
                slotTexts[i].text = string.IsNullOrEmpty(item) ? "－" : map.ContainsKey(item) ? map[item] : "?";
                slotTexts[i].color = string.IsNullOrEmpty(item) ? new Color(0.5f, 0.5f, 0.6f) : cmap[item];
                slotImages[i].color = i == SelectedSlot ? new Color(0.25f, 0.22f, 0.10f, 0.95f) : new Color(0.05f, 0.05f, 0.09f, 0.9f);
            }
            keyText.text = "钥匙碎片: " + Keys + "/3";
            healthText.text = "生命 " + Health + "  " + GameConfig.DifficultyName;
            batteryText.text = "电量 " + Battery.ToString("0") + " 秒";
            fpsText.text = GameConfig.ShowFps ? (1f / Mathf.Max(Time.deltaTime, 0.0001f)).ToString("0") + " FPS" : "";
            string task, route;
            Vector3 target = Vector3.zero;
            if (!Inventory.Contains("flashlight")) { task = "任务：b 栋四楼找手电筒"; route = "路线 → 手电筒"; target = new Vector3(-38, 3 * GameConfig.FloorH, 37); }
            else if (!PowerOn) { task = "任务：d 栋拉电力拉杆"; route = "路线 → 电力室"; target = new Vector3(15, 0, -10); }
            else if (Keys < 3) { task = "任务：收集钥匙碎片"; route = "路线 → 钥匙碎片"; target = FindNearestPickup("key"); }
            else { task = "任务：前往祭台"; route = "路线 → 祭台"; target = new Vector3(40, 0, -84); }
            taskText.text = task;
            if (Player != null) route += "  距离 " + Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(target.x, target.z)).ToString("0") + "米";
            routeText.text = route;
        }

        private Vector3 FindNearestPickup(string type)
        {
            Vector3 best = Vector3.zero; float bd = float.MaxValue;
            foreach (var p in pickups)
            {
                if (p == null || !p.name.EndsWith(type)) continue;
                float d = Player == null ? 0 : Vector3.Distance(p.transform.position, Player.transform.position);
                if (d < bd) { bd = d; best = p.transform.position; }
            }
            return best;
        }

        // ---------- 游戏逻辑 ----------
        private void ShowMsg(string s) { if (msgText != null) msgText.text = s; }

        private void Interact()
        {
            if (State != GameState.Playing || Player == null) return;
            // 电闸
            if (!PowerOn && Vector3.Distance(Player.transform.position, new Vector3(15, 0, -10)) < 9f)
            {
                PowerOn = true;
                Monster.Active = true;
                ShowMsg("电力恢复！大门开启，怪物开始追击");
                UpdateHUD();
                return;
            }
            // 拾取
            GameObject best = null; float bd = 3.5f;
            foreach (var p in pickups)
            {
                if (p == null) continue;
                float d = Vector3.Distance(p.transform.position, Player.transform.position);
                if (d < bd) { bd = d; best = p; }
            }
            if (best != null)
            {
                string type = best.name.Substring("Pickup_".Length);
                int slot = Inventory.IndexOf("");
                if (slot >= 0)
                {
                    Inventory[slot] = type;
                    if (type == "flashlight") { FlashlightOn = true; SelectedSlot = slot; }
                    if (type == "key") Keys++;
                    Destroy(best); pickups.Remove(best);
                    ShowMsg("获得道具：" + type);
                    UpdateHUD();
                }
                else ShowMsg("物品栏已满");
                return;
            }
            // 无目标时切换手电筒
            if (Inventory.Contains("flashlight")) ToggleFlashlight();
        }

        private void ToggleFlashlight()
        {
            if (!FlashlightReady || Battery <= 0)
            {
                int b = Inventory.IndexOf("battery");
                if (b >= 0)
                {
                    Inventory[b] = "";
                    Battery += GameConfig.BatterySeconds;
                    FlashlightReady = true; FlashlightOn = true;
                    ShowMsg("装填电池，剩余 " + Battery.ToString("0") + " 秒");
                }
                else ShowMsg("没有电池，无法装填");
            }
            else
            {
                FlashlightOn = !FlashlightOn;
                ShowMsg(FlashlightOn ? "手电筒开启" : "手电筒关闭");
            }
            UpdateHUD();
        }

        private void UseItem()
        {
            if (State != GameState.Playing) return;
            string item = Inventory[SelectedSlot];
            if (string.IsNullOrEmpty(item))
            {
                int first = Inventory.FindIndex(x => !string.IsNullOrEmpty(x));
                if (first < 0) { ShowMsg("物品栏是空的"); return; }
                SelectedSlot = first; item = Inventory[first];
            }
            switch (item)
            {
                case "flashlight": ToggleFlashlight(); break;
                case "battery": ToggleFlashlight(); break;
                case "key": ShowMsg("钥匙碎片需要带到祭台"); break;
                case "freeze":
                    Inventory[SelectedSlot] = "";
                    if (Monster != null) Monster.FreezeTimer = 3f;
                    ShowMsg("冰冻奶奶：怪物减速 3 秒"); UpdateHUD(); break;
                case "shock":
                    if (Monster != null && Vector3.Distance(Monster.transform.position, Player.transform.position) < 18f)
                    {
                        Monster.StunTimer = 3f; Inventory[SelectedSlot] = "";
                        ShowMsg("电击器命中，眩晕 3 秒"); UpdateHUD();
                    }
                    else ShowMsg("怪物不在电击范围内");
                    break;
                case "drink":
                    Inventory[SelectedSlot] = "";
                    Player.SpeedBoost = 1.2f; Player.BoostTimer = 5f;
                    ShowMsg("功能饮料：速度提升 5 秒"); UpdateHUD(); break;
            }
        }

        void Update()
        {
            if (State != GameState.Playing || Player == null) return;
            float dt = Time.deltaTime;

            // 血量与攻击
            HealthRegen -= dt;
            if (HealthRegen <= 0) { HealthRegen = 30f; if (Health < 3) Health++; }
            UpdateAnimals(dt);

            // 手电筒电量
            if (FlashlightOn && FlashlightReady && Battery > 0)
            {
                Battery -= dt;
                if (Battery <= 0) { Battery = 0; FlashlightOn = false; FlashlightReady = false; ShowMsg("电池耗尽！按【道具】键装填"); }
            }
            UpdateFlashlight();

            // 怪物通电后激活
            if (PowerOn && !Monster.Active) { Monster.Active = true; ShowMsg("怪物开始追击"); }
            if (Keys >= 3 && !ChaseMode)
            {
                ChaseMode = true; Monster.Boost = 1.2f;
                Monster.transform.position = Player.transform.position + new Vector3(Player.transform.position.x > 0 ? -175 : 175, 0, -60);
                ShowMsg("追逐战开始！");
            }
            // 处决
            if (Monster != null && Vector3.Distance(Monster.transform.position, Player.transform.position) < 2.5f &&
                Mathf.Abs(Monster.transform.position.y - Player.transform.position.y) < 2f)
                Kill();

            // 祭台
            if (Keys >= 3 && Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(40, -84)) < 8f)
                StartEnding();

            UpdateTouch();
            UpdateHUD();
        }

        private void UpdateAnimals(float dt)
        {
            for (int i = 0; i < animals.Count; i++)
            {
                var a = animals[i];
                if (a == null) continue;
                animalAtkCd[i] -= dt; animalRepelCd[i] -= dt;
                float d = Vector3.Distance(a.transform.position, Player.transform.position);
                bool same = Mathf.Abs(a.transform.position.y - Player.transform.position.y) < 2.5f;
                if (FlashlightOn && d < 10f && same && animalRepelCd[i] <= 0) { animalRepelCd[i] = 20f; animalVel[i] = (a.transform.position - Player.transform.position).normalized * 3f; }
                if (animalRepelCd[i] < 18f && UnityEngine.Random.value < 0.02f) animalVel[i] = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f));
                a.transform.position += animalVel[i] * dt;
                if (d < 1.6f && same && animalAtkCd[i] <= 0)
                {
                    animalAtkCd[i] = 3f; Health--;
                    ShowMsg("被小动物攻击！生命 " + Health);
                    if (Health <= 0) Kill();
                }
            }
        }

        private void UpdateFlashlight()
        {
            if (flashlightSpot == null) return;
            if (FlashlightOn && FlashlightReady && Battery > 0 && MainCamera != null)
            {
                Vector3 origin = MainCamera.transform.position;
                Vector3 dir = MainCamera.transform.forward;
                RaycastHit hit;
                float dist = 12f;
                Vector3 hp = origin + dir * dist;
                Vector3 n = -dir;
                if (Physics.Raycast(origin + dir * 1.2f, dir, out hit, 12f))
                {
                    hp = hit.point; dist = hit.distance; n = hit.normal;
                }
                flashlightSpot.transform.rotation = MainCamera.transform.rotation;
                flashlightSpot.intensity = Battery < 8f && (int)(Battery * 2) % 2 == 0 ? 3f : 14f;
                if (beamPlane != null)
                {
                    beamPlane.SetActive(true);
                    beamPlane.transform.position = hp + n.normalized() * 0.03f;
                    beamPlane.transform.rotation = Quaternion.LookRotation(n.normalized());
                    float radius = 0.8f + dist * 0.1f;
                    beamPlane.transform.localScale = new Vector3(radius, radius, 1);
                    chargeFlicker = Battery < 8f && (int)(Battery * 2) % 2 == 0 ? 0.3f : 0.6f;
                    beamMat.color = new Color(1, 1, 0.9f, chargeFlicker);
                }
            }
            else
            {
                flashlightSpot.intensity = 0;
                if (beamPlane != null) beamPlane.SetActive(false);
            }
        }

        private void Kill()
        {
            ShowMsg("你死了，重新开始");
            Invoke(nameof(BackToMenu), 2f);
        }

        private void StartEnding()
        {
            State = GameState.Ending;
            ClearUI();
            FullBg(Color.black);
            MakeText("第一章 · 终\n\nXFAN 工作室\n制作人  Xfan\n程序  Xfan\n美术  Xfan\n\n感谢游玩", 30, new Vector2(0, 0));
            MakeButton("返回菜单", new Vector2(0, -260), () => BuildMenu());
        }

        private void BackToMenu() => BuildMenu();

        // ---------- 输入（半屏触控） ----------
        private void UpdateTouch()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (t.position.x < Screen.width * 0.5f && joyFinger == -1)
                    { joyFinger = t.fingerId; joyOrigin = t.position; }
                    else if (t.position.x >= Screen.width * 0.5f && !IsOnButton(t.position))
                        Player.BeginLook(t.fingerId, t.position.x, t.position.y);
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == joyFinger)
                    {
                        Vector2 d = (t.position - joyOrigin) / 120f;
                        Player.Joystick = Vector2.ClampMagnitude(d, 1f);
                        if (joystickKnob != null) joystickKnob.anchoredPosition = joyOrigin + d * 60f;
                    }
                    else Player.MoveLook(t.fingerId, t.position.x, t.position.y);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == joyFinger) { joyFinger = -1; Player.Joystick = Vector2.zero; if (joystickKnob != null) joystickKnob.anchoredPosition = new Vector2(180, 200); }
                    Player.EndLook(t.fingerId);
                }
            }
            if (Input.GetKeyDown(KeyCode.E)) Interact();
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Q)) UseItem();
            if (Input.GetKeyDown(KeyCode.Escape)) BuildMenu();
        }

        private bool IsOnButton(Vector2 pos)
        {
            // 右下按钮区（拾取/道具）交给 UI 处理
            return pos.x > Screen.width * 0.55f && pos.y < Screen.height * 0.35f;
        }
}
}
