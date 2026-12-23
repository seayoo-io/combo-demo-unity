using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ComboDemo.TowerDefense
{
    public sealed class TowerDefenseBattle : MonoBehaviour
    {
        private sealed class HeroView
        {
            public GameObject Root;
            public Transform ArtTransform;
            public SpriteRenderer Art;
            public TextMesh Stars;
            public Vector3 BaseScale;
            public int Star;
            public float Punch;
        }

        private sealed class EnemyView
        {
            public GameObject Root;
            public SpriteRenderer Body;
            public SpriteRenderer HealthFill;
            public Vector3 HealthScale;
            public float HealthWidth;
            public float Height;
        }

        private sealed class PlatformView
        {
            public GameObject Root;
            public SpriteRenderer Ring;
        }

        private sealed class Projectile
        {
            public GameObject Root;
            public Vector3 Start;
            public Vector3 End;
            public float Time;
            public float Duration;
            public int TargetId;
        }

        private sealed class Particle
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Life;
            public float MaxLife;
        }

        private sealed class FloatEffect
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public float Life;
            public float MaxLife;
            public float Grow;
        }

        private static readonly float[] LaneX = { -2.6f, 0f, 2.6f };
        private const float EnemyTopY = 5.8f;
        private const float BaseY = -5f;
        private static readonly Color Accent = new Color(0.18f, 0.68f, 0.95f, 1f);
        private static readonly Color Gold = new Color(1f, 0.77f, 0.25f, 1f);
        private static readonly Color PanelColor = new Color(0.06f, 0.11f, 0.18f, 0.92f);
        private static readonly Color Muted = new Color(0.68f, 0.77f, 0.84f, 1f);

        private readonly Dictionary<int, HeroView> heroViews = new Dictionary<int, HeroView>();
        private readonly Dictionary<int, EnemyView> enemyViews = new Dictionary<int, EnemyView>();
        private readonly Dictionary<int, PlatformView> platformViews = new Dictionary<int, PlatformView>();
        private readonly Dictionary<Collider2D, int> platformColliders = new Dictionary<Collider2D, int>();
        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<EnemyKind, Sprite> monsterSprites = new Dictionary<EnemyKind, Sprite>();
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<Particle> particles = new List<Particle>();
        private readonly List<FloatEffect> floatEffects = new List<FloatEffect>();

        private TowerDefenseModel model;
        private Camera worldCamera;
        private Transform worldRoot;
        private Font font;
        private Sprite squareSprite;
        private Sprite circleSprite;
        private Sprite ringSprite;
        private Sprite shadowSprite;
        private Text goldText;
        private Text baseText;
        private Text timeText;
        private Text waveText;
        private Text messageText;
        private Text selectedNameText;
        private Text selectedSkillText;
        private Text summonButtonText;
        private Text mergeButtonText;
        private Text skillButtonText;
        private Text sellButtonText;
        private Text pauseButtonText;
        private Text speedButtonText;
        private Image baseFill;
        private Image selectedPortrait;
        private Image selectedSkillIcon;
        private Button summonButton;
        private Button mergeButton;
        private Button skillButton;
        private Button sellButton;
        private Button pauseButton;
        private Button speedButton;
        private GameObject startPanel;
        private GameObject endPanel;
        private Text endTitle;
        private Text endStats;
        private int selectedSlot = -1;
        private bool paused;
        private bool fast;
        private bool dirty = true;
        private bool endShown;
        private float messageTimer;
        private float shakeTimer;

        public static void Open()
        {
            SceneManager.LoadScene("TowerDefense");
        }

        private void Start()
        {
            worldCamera = Camera.main;
            if (worldCamera == null)
                worldCamera = FindObjectOfType<Camera>();
            ConfigurePortraitCamera();
            font = Resources.Load<Font>("Fonts/RoundFonts");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            model = new TowerDefenseModel(Environment.TickCount);
            model.Message += ShowMessage;
            model.Changed += OnModelChanged;
            model.AttackPerformed += OnAttackPerformed;
            model.SkillPerformed += OnSkillPerformed;
            model.HeroSummoned += OnHeroSummoned;
            model.HeroMerged += OnHeroMerged;
            model.EnemyLeaked += OnEnemyLeaked;

            BuildSprites();
            BuildWorld();
            BuildHud();
            startPanel = BuildStartPanel();
            endPanel = BuildEndPanel();
            endPanel.SetActive(false);
            dirty = true;
        }

        private void ConfigurePortraitCamera()
        {
            worldCamera.orthographicSize = 8f;
            worldCamera.aspect = 9f / 16f;
            var targetAspect = 9f / 16f;
            var screenAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            var rect = new Rect(0f, 0f, 1f, 1f);
            if (screenAspect > targetAspect)
            {
                var width = targetAspect / screenAspect;
                rect.x = (1f - width) * 0.5f;
                rect.width = width;
            }
            else
            {
                var height = screenAspect / targetAspect;
                rect.y = (1f - height) * 0.5f;
                rect.height = height;
            }
            worldCamera.rect = rect;
            if (Application.isMobilePlatform)
                Screen.orientation = ScreenOrientation.Portrait;
        }

        private void Update()
        {
            if (model == null)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Space) && startPanel != null && !startPanel.activeSelf)
                OnPause();

            if (model.State == BattleState.Running && !paused && !startPanel.activeSelf && !endPanel.activeSelf)
                model.Tick(Time.deltaTime * (fast ? 2f : 1f));

            HandleInput();
            SyncHeroes();
            SyncEnemies();
            UpdateEffects(Time.deltaTime);

            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f)
                    messageText.text = "";
            }

            RefreshHudDynamic();
            if (dirty)
            {
                RefreshSelection();
                dirty = false;
            }

            if (!endShown && (model.State == BattleState.Won || model.State == BattleState.Lost))
                ShowEndPanel();
        }

        private void BuildSprites()
        {
            squareSprite = MakeSolidSprite(Color.white);
            circleSprite = MakeCircleSprite(64, Color.white);
            ringSprite = MakeRingSprite(64);
            shadowSprite = MakeCircleSprite(64, new Color(0f, 0f, 0f, 0.42f));
            monsterSprites[EnemyKind.Grunt] = MakeMonsterSprite(EnemyKind.Grunt);
            monsterSprites[EnemyKind.Runner] = MakeMonsterSprite(EnemyKind.Runner);
            monsterSprites[EnemyKind.Tank] = MakeMonsterSprite(EnemyKind.Tank);
            monsterSprites[EnemyKind.Boss] = MakeMonsterSprite(EnemyKind.Boss);
        }

        private void BuildWorld()
        {
            worldRoot = new GameObject("2D Battle World").transform;
            var background = WorldSprite("Website Background", LoadSprite("Features/feature_01"), worldRoot,
                Vector3.zero, -100, Color.white);
            FitToCamera(background, 1.03f);

            var shade = WorldSprite("Shade", squareSprite, worldRoot, Vector3.zero, -90,
                new Color(0.02f, 0.07f, 0.12f, 0.42f));
            FitToCamera(shade, 1.1f);

            for (var lane = 0; lane < TowerDefenseModel.LaneCount; lane++)
            {
                var x = LaneX[lane];
                var laneSprite = WorldSprite("Lane " + lane, squareSprite, worldRoot, new Vector3(x, 0.4f, 0f), -50,
                    new Color(0.07f, 0.19f, 0.23f, 0.55f));
                SetSize(laneSprite, 2.28f, 11.5f);
                var left = WorldSprite("Lane Left", squareSprite, worldRoot, new Vector3(x - 1.14f, 0.4f, 0f), -49,
                    new Color(0.48f, 0.76f, 0.66f, 0.3f));
                SetSize(left, 0.035f, 11.5f);
                var right = WorldSprite("Lane Right", squareSprite, worldRoot, new Vector3(x + 1.14f, 0.4f, 0f), -49,
                    new Color(0.02f, 0.06f, 0.09f, 0.55f));
                SetSize(right, 0.05f, 11.5f);
                BuildPortal(lane);
            }

            BuildBase();
            for (var slot = 0; slot < TowerDefenseModel.SlotCount; slot++)
                BuildPlatform(slot);
        }

        private void BuildBase()
        {
            var baseRoot = new GameObject("Blue Castle").transform;
            baseRoot.SetParent(worldRoot, false);
            baseRoot.localPosition = new Vector3(0f, BaseY - 0.35f, 0f);
            var foundation = WorldSprite("Foundation", squareSprite, baseRoot, new Vector3(0f, -0.55f, 0f), -10,
                new Color(0.15f, 0.22f, 0.28f, 1f));
            SetSize(foundation, 8.3f, 0.45f);
            var wall = WorldSprite("Wall", squareSprite, baseRoot, new Vector3(0f, 0f, 0f), -9,
                new Color(0.22f, 0.47f, 0.67f, 1f));
            SetSize(wall, 7.8f, 0.85f);
            for (var i = 0; i < 3; i++)
            {
                var tower = WorldSprite("Tower", circleSprite, baseRoot, new Vector3(LaneX[i], 0.85f, 0f), -8,
                    new Color(0.3f, 0.65f, 0.86f, 1f));
                SetSize(tower, 1.05f, 1.2f);
                var roof = WorldSprite("Roof", ringSprite, baseRoot, new Vector3(LaneX[i], 1.5f, 0f), -7, Gold);
                SetSize(roof, 0.48f, 0.48f);
            }
            var gate = WorldSprite("Gate", squareSprite, baseRoot, new Vector3(0f, -0.15f, 0f), -8,
                new Color(0.04f, 0.1f, 0.17f, 1f));
            SetSize(gate, 0.9f, 1.1f);
        }

        private void BuildPortal(int lane)
        {
            var portal = WorldSprite("Enemy Portal", ringSprite, worldRoot,
                new Vector3(LaneX[lane], EnemyTopY + 0.15f, 0f), -20,
                new Color(0.9f, 0.24f, 0.42f, 0.72f));
            SetSize(portal, 1.55f, 1.55f);
        }

        private void BuildPlatform(int slot)
        {
            var root = new GameObject("Platform " + slot);
            root.transform.SetParent(worldRoot, false);
            root.transform.localPosition = PlatformPosition(slot);
            var shadow = WorldSprite("Shadow", shadowSprite, root.transform, new Vector3(0f, -0.58f, 0f), -15, Color.white);
            SetSize(shadow, 1.55f, 0.48f);
            var pad = WorldSprite("Stone", circleSprite, root.transform, Vector3.zero, -10,
                new Color(0.36f, 0.54f, 0.56f, 1f));
            SetSize(pad, 1.55f, 1.55f);
            var inner = WorldSprite("Inner", circleSprite, root.transform, new Vector3(0f, 0.03f, 0f), -9,
                new Color(0.18f, 0.35f, 0.4f, 1f));
            SetSize(inner, 1.25f, 1.25f);
            var ring = WorldSprite("Selection Ring", ringSprite, root.transform, Vector3.zero, -8,
                new Color(1f, 0.78f, 0.2f, 0f));
            SetSize(ring, 1.8f, 1.8f);
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.88f;
            platformColliders[collider] = slot;
            platformViews[slot] = new PlatformView { Root = root, Ring = ring };
        }

        private void BuildHud()
        {
            var canvasObject = new GameObject("HUD", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = worldCamera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1280f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventObject = new GameObject("EventSystem");
                eventObject.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventObject.AddComponent<StandaloneInputModule>();
            }

            UiRect("Top Bar", canvasObject.transform, new Vector2(0f, 565f), new Vector2(720f, 150f), PanelColor);
            UiText("Title", canvasObject.transform, "蔚蓝守卫战", 27, Color.white,
                new Vector2(0f, 610f), new Vector2(600f, 40f), TextAnchor.MiddleCenter);
            goldText = UiText("Gold", canvasObject.transform, "", 21, Gold,
                new Vector2(-245f, 560f), new Vector2(180f, 42f), TextAnchor.MiddleCenter);
            baseText = UiText("Base", canvasObject.transform, "", 18, Color.white,
                new Vector2(0f, 560f), new Vector2(220f, 42f), TextAnchor.MiddleCenter);
            timeText = UiText("Time", canvasObject.transform, "", 22, Color.white,
                new Vector2(245f, 560f), new Vector2(180f, 42f), TextAnchor.MiddleCenter);
            var baseBar = UiRect("Base Bar", canvasObject.transform, new Vector2(0f, 525f), new Vector2(220f, 16f),
                new Color(0.16f, 0.19f, 0.24f, 1f));
            baseFill = UiImage("Base Fill", baseBar, squareSprite, Vector2.zero, new Vector2(216f, 12f),
                new Color(0.28f, 0.85f, 0.46f, 1f));
            baseFill.type = Image.Type.Filled;
            baseFill.fillMethod = Image.FillMethod.Horizontal;
            baseFill.fillOrigin = 0;
            waveText = UiText("Wave", canvasObject.transform, "", 19, Muted,
                new Vector2(-250f, 520f), new Vector2(180f, 35f), TextAnchor.MiddleCenter);
            speedButton = UiButton("Speed", canvasObject.transform, "1 倍速", new Vector2(90f, 520f),
                new Vector2(100f, 42f), new Color(0.2f, 0.34f, 0.46f), OnSpeed);
            speedButtonText = speedButton.GetComponentInChildren<Text>();
            pauseButton = UiButton("Pause", canvasObject.transform, "暂停", new Vector2(205f, 520f),
                new Vector2(100f, 42f), new Color(0.2f, 0.34f, 0.46f), OnPause);
            pauseButtonText = pauseButton.GetComponentInChildren<Text>();
            UiButton("Exit", canvasObject.transform, "退出", new Vector2(315f, 520f),
                new Vector2(80f, 42f), new Color(0.5f, 0.23f, 0.28f), Close);

            UiRect("Bottom Bar", canvasObject.transform, new Vector2(0f, -535f), new Vector2(720f, 210f), PanelColor);
            selectedPortrait = UiImage("Selected Portrait", canvasObject.transform, null, new Vector2(-285f, -500f),
                new Vector2(100f, 110f), Color.white);
            selectedPortrait.color = new Color(1f, 1f, 1f, 0.18f);
            selectedNameText = UiText("Selected Name", canvasObject.transform, "点击地图上的英雄", 18, Color.white,
                new Vector2(-155f, -475f), new Vector2(280f, 35f), TextAnchor.MiddleLeft);
            selectedSkillText = UiText("Selected Skill", canvasObject.transform, "点击空平台可直接召唤", 15, Muted,
                new Vector2(-155f, -535f), new Vector2(280f, 90f), TextAnchor.UpperLeft);
            selectedSkillIcon = UiImage("Skill Icon", canvasObject.transform, null, new Vector2(40f, -500f),
                new Vector2(110f, 90f), Color.white);
            selectedSkillIcon.color = new Color(1f, 1f, 1f, 0.18f);
            skillButton = UiButton("Skill", canvasObject.transform, "释放技能", new Vector2(-270f, -590f),
                new Vector2(160f, 60f), new Color(0.72f, 0.31f, 0.22f), OnSkill);
            skillButtonText = skillButton.GetComponentInChildren<Text>();
            summonButton = UiButton("Summon", canvasObject.transform, "召唤英雄", new Vector2(-95f, -590f),
                new Vector2(160f, 60f), Accent, OnSummon);
            summonButtonText = summonButton.GetComponentInChildren<Text>();
            mergeButton = UiButton("AutoMerge", canvasObject.transform, "自动合成", new Vector2(80f, -590f),
                new Vector2(160f, 60f), new Color(0.43f, 0.34f, 0.7f), OnAutoMerge);
            mergeButtonText = mergeButton.GetComponentInChildren<Text>();
            sellButton = UiButton("Sell", canvasObject.transform, "出售英雄", new Vector2(255f, -590f),
                new Vector2(150f, 60f), new Color(0.4f, 0.43f, 0.48f), OnSell);
            sellButtonText = sellButton.GetComponentInChildren<Text>();
            messageText = UiText("Message", canvasObject.transform, "", 18, Gold,
                new Vector2(0f, -405f), new Vector2(700f, 42f), TextAnchor.MiddleCenter);
        }

        private GameObject BuildStartPanel()
        {
            var overlay = UiRect("Start Panel", transform, Vector2.zero, new Vector2(720f, 1280f),
                new Color(0.02f, 0.04f, 0.08f, 0.88f));
            var card = UiRect("Card", overlay.transform, Vector2.zero, new Vector2(640f, 820f), PanelColor);
            UiText("Title", card, "蔚蓝守卫战", 42, Color.white, new Vector2(0f, 310f),
                new Vector2(600f, 66f), TextAnchor.MiddleCenter);
            UiText("Subtitle", card, "竖屏 2D 塔防  ·  随机召唤  ·  二合进化", 21, Accent,
                new Vector2(0f, 250f), new Vector2(600f, 40f), TextAnchor.MiddleCenter);
            UiText("Pool", card, "本局英雄池", 17, Muted, new Vector2(0f, 190f),
                new Vector2(600f, 30f), TextAnchor.MiddleCenter);

            for (var i = 0; i < model.BattleHeroes.Count; i++)
            {
                var x = -225f + i % 4 * 150f;
                var y = 90f - i / 4 * 150f;
                var hero = model.BattleHeroes[i];
                var portrait = UiImage("Hero " + i, card, HeroPortrait(hero), new Vector2(x, y),
                    new Vector2(100f, 105f), Color.white);
                portrait.preserveAspect = true;
                UiText("Hero Name " + i, card, hero.Name, 14, Color.white, new Vector2(x, y - 66f),
                    new Vector2(130f, 26f), TextAnchor.MiddleCenter);
            }

            UiText("Hint", card, "点平台召唤英雄  ·  同名同星再点一次合成\n英雄守在下方，怪物从上方进攻", 18, Muted,
                new Vector2(0f, -225f), new Vector2(580f, 64f), TextAnchor.MiddleCenter);
            UiButton("StartBattle", card, "开始战斗", new Vector2(-130f, -320f), new Vector2(220f, 62f),
                Accent, StartBattle);
            UiButton("BackToGame", card, "返回游戏", new Vector2(130f, -320f), new Vector2(220f, 62f),
                new Color(0.38f, 0.42f, 0.49f), Close);
            return overlay.gameObject;
        }

        private GameObject BuildEndPanel()
        {
            var overlay = UiRect("End Panel", transform, Vector2.zero, new Vector2(720f, 1280f),
                new Color(0.02f, 0.04f, 0.08f, 0.86f));
            var card = UiRect("Card", overlay.transform, Vector2.zero, new Vector2(600f, 500f), PanelColor);
            endTitle = UiText("End Title", card, "", 43, Color.white, new Vector2(0f, 140f),
                new Vector2(540f, 70f), TextAnchor.MiddleCenter);
            endStats = UiText("End Stats", card, "", 22, Muted, new Vector2(0f, 35f),
                new Vector2(540f, 100f), TextAnchor.MiddleCenter);
            UiButton("Restart", card, "再守一局", new Vector2(-130f, -145f), new Vector2(220f, 62f),
                Accent, Restart);
            UiButton("EndBack", card, "返回游戏", new Vector2(130f, -145f), new Vector2(220f, 62f),
                new Color(0.38f, 0.42f, 0.49f), Close);
            return overlay.gameObject;
        }

        private void StartBattle()
        {
            startPanel.SetActive(false);
            model.Start();
            paused = false;
            dirty = true;
        }

        private void Restart()
        {
            ClearCombatViews();
            model.Reset(Environment.TickCount);
            model.Start();
            selectedSlot = -1;
            paused = false;
            fast = false;
            endShown = false;
            endPanel.SetActive(false);
            pauseButtonText.text = "暂停";
            speedButtonText.text = "1 倍速";
            dirty = true;
        }

        private void HandleInput()
        {
            if (!Input.GetMouseButtonDown(0) || startPanel.activeSelf || endPanel.activeSelf)
                return;
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;
            var screen = Input.mousePosition;
            var world = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
            var hit = Physics2D.OverlapPoint(new Vector2(world.x, world.y));
            int slot;
            if (hit != null && platformColliders.TryGetValue(hit, out slot))
                OnPlatformClicked(slot);
        }

        private void OnPlatformClicked(int slot)
        {
            if (model.State != BattleState.Running)
                return;
            var hero = model.HeroAt(slot);
            if (selectedSlot < 0)
            {
                if (hero != null)
                {
                    selectedSlot = slot;
                    dirty = true;
                }
                else
                {
                    HeroUnit summoned;
                    string error;
                    if (model.TrySummonAt(slot, out summoned, out error))
                        selectedSlot = slot;
                    else
                        ShowMessage(error);
                    dirty = true;
                }
                return;
            }

            if (selectedSlot == slot)
            {
                selectedSlot = -1;
                dirty = true;
                return;
            }

            string mergeError;
            if (model.TryMoveOrMerge(selectedSlot, slot, out mergeError))
                selectedSlot = slot;
            else if (hero != null)
                selectedSlot = slot;
            else
                ShowMessage(mergeError);
            dirty = true;
        }

        private void OnSummon()
        {
            HeroUnit hero;
            string error;
            if (model.TrySummon(out hero, out error))
                selectedSlot = hero.Slot;
            else
                ShowMessage(error);
            dirty = true;
        }

        private void OnAutoMerge()
        {
            string error;
            if (model.TryAutoMerge(out error))
                selectedSlot = -1;
            else
                ShowMessage(error);
            dirty = true;
        }

        private void OnSkill()
        {
            if (selectedSlot < 0)
            {
                ShowMessage("先点击一个英雄。");
                return;
            }
            string error;
            if (!model.TryCastSkill(selectedSlot, out error))
                ShowMessage(error);
            dirty = true;
        }

        private void OnSell()
        {
            if (selectedSlot < 0)
            {
                ShowMessage("先点击一个英雄。");
                return;
            }
            string error;
            if (model.TrySell(selectedSlot, out error))
                selectedSlot = -1;
            else
                ShowMessage(error);
            dirty = true;
        }

        private void OnPause()
        {
            if (model.State != BattleState.Running)
                return;
            paused = !paused;
            pauseButtonText.text = paused ? "继续" : "暂停";
            ShowMessage(paused ? "已暂停" : "战斗继续");
        }

        private void OnSpeed()
        {
            fast = !fast;
            speedButtonText.text = fast ? "2 倍速" : "1 倍速";
        }

        private void OnModelChanged()
        {
            dirty = true;
        }

        private void OnAttackPerformed(HeroUnit hero, EnemyUnit target)
        {
            HeroView heroView;
            if (!heroViews.TryGetValue(hero.InstanceId, out heroView))
                return;
            heroView.Punch = 1f;
            var start = heroView.Root.transform.position + new Vector3(0.45f, 0.3f, 0f);
            var end = EnemyWorldPosition(target) + new Vector3(0f, 0.2f, 0f);
            var projectileSprite = HeroSprite(hero.Definition, "skill", 0);
            if (projectileSprite == null)
                projectileSprite = circleSprite;
            var projectileObject = new GameObject("Attack Projectile");
            projectileObject.transform.SetParent(worldRoot, false);
            projectileObject.transform.position = start;
            var renderer = projectileObject.AddComponent<SpriteRenderer>();
            renderer.sprite = projectileSprite;
            renderer.sortingOrder = 45;
            SetHeight(renderer, 0.55f);
            projectiles.Add(new Projectile
            {
                Root = projectileObject,
                Start = start,
                End = end,
                Time = 0f,
                Duration = 0.18f,
                TargetId = target.Id
            });
        }

        private void OnSkillPerformed(HeroUnit hero)
        {
            var position = hero.Slot >= 0 && hero.Slot < TowerDefenseModel.SlotCount
                ? PlatformPosition(hero.Slot)
                : Vector3.zero;
            var sprite = HeroSprite(hero.Definition, "skill", 0);
            if (sprite == null)
                sprite = ringSprite;
            var effectObject = new GameObject("Skill Burst");
            effectObject.transform.SetParent(worldRoot, false);
            effectObject.transform.position = position + new Vector3(0f, 0.5f, 0f);
            var renderer = effectObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 50;
            SetHeight(renderer, 1.7f);
            floatEffects.Add(new FloatEffect
            {
                Root = effectObject,
                Renderer = renderer,
                Life = 0.6f,
                MaxLife = 0.6f,
                Grow = 1.8f
            });
            SpawnParticles(position, RoleColor(hero.Definition.Role), 12);
        }

        private void OnHeroSummoned(HeroUnit hero)
        {
            SpawnParticles(PlatformPosition(hero.Slot), Accent, 10);
        }

        private void OnHeroMerged(HeroUnit hero)
        {
            SpawnParticles(PlatformPosition(hero.Slot), Gold, 18);
        }

        private void OnEnemyLeaked(int lane)
        {
            shakeTimer = 0.35f;
            SpawnParticles(new Vector3(LaneX[lane], BaseY, 0f), new Color(1f, 0.25f, 0.2f), 16);
        }

        private void SyncHeroes()
        {
            var alive = new HashSet<int>();
            foreach (var hero in model.Heroes)
            {
                alive.Add(hero.InstanceId);
                HeroView view;
                if (!heroViews.TryGetValue(hero.InstanceId, out view))
                {
                    view = CreateHeroView(hero);
                    heroViews.Add(hero.InstanceId, view);
                }
                else if (view.Star != hero.Star)
                {
                    UpdateHeroView(view, hero);
                }

                var position = PlatformPosition(hero.Slot);
                var bob = Mathf.Sin(Time.time * 2.2f + hero.InstanceId) * 0.045f;
                view.Root.transform.position = new Vector3(position.x, position.y + bob, 0f);
                view.Punch = Mathf.Max(0f, view.Punch - Time.deltaTime * 4f);
                view.ArtTransform.localScale = view.BaseScale * (1f + view.Punch * 0.12f);
            }

            var stale = new List<int>();
            foreach (var pair in heroViews)
            {
                if (!alive.Contains(pair.Key))
                    stale.Add(pair.Key);
            }
            foreach (var id in stale)
            {
                Destroy(heroViews[id].Root);
                heroViews.Remove(id);
            }
        }

        private HeroView CreateHeroView(HeroUnit hero)
        {
            var root = new GameObject("Hero " + hero.Definition.Name);
            root.transform.SetParent(worldRoot, false);
            var shadow = WorldSprite("Shadow", shadowSprite, root.transform, new Vector3(0f, -0.8f, 0f), 9, Color.white);
            SetSize(shadow, 1.3f, 0.35f);
            var art = WorldSprite("Art", HeroSprite(hero.Definition, "art"), root.transform,
                new Vector3(0f, 0.15f, 0f), 12, Color.white);
            var view = new HeroView { Root = root, Art = art, ArtTransform = art.transform, Star = -1 };
            var stars = WorldText("Stars", root.transform, "", new Vector3(0f, 1.35f, 0f), 20, Gold);
            view.Stars = stars;
            UpdateHeroView(view, hero);
            return view;
        }

        private void UpdateHeroView(HeroView view, HeroUnit hero)
        {
            view.Star = hero.Star;
            SetHeight(view.Art, 1.75f + (hero.Star - 1) * 0.12f);
            view.BaseScale = view.ArtTransform.localScale;
            view.Stars.text = new string('★', hero.Star);
            view.Stars.color = hero.Trait == HeroTrait.Critical ? new Color(1f, 0.4f, 0.3f) : Gold;
        }

        private void SyncEnemies()
        {
            var alive = new HashSet<int>();
            foreach (var enemy in model.Enemies)
            {
                alive.Add(enemy.Id);
                EnemyView view;
                if (!enemyViews.TryGetValue(enemy.Id, out view))
                {
                    view = CreateEnemyView(enemy);
                    enemyViews.Add(enemy.Id, view);
                }
                view.Root.transform.position = EnemyWorldPosition(enemy);
                var fraction = Mathf.Clamp01(enemy.Hp / enemy.MaxHp);
                view.HealthFill.transform.localScale = new Vector3(view.HealthScale.x * fraction,
                    view.HealthScale.y, view.HealthScale.z);
                view.HealthFill.transform.localPosition = new Vector3(-(1f - fraction) * view.HealthWidth * 0.5f,
                    view.Height * 0.5f + 0.2f, 0f);
                view.HealthFill.color = fraction > 0.5f ? new Color(0.25f, 0.85f, 0.35f) :
                    fraction > 0.22f ? new Color(1f, 0.7f, 0.18f) : new Color(1f, 0.25f, 0.2f);
                view.Body.color = enemy.FreezeTimer > 0f ? new Color(0.55f, 0.85f, 1f) :
                    enemy.PoisonTimer > 0f ? new Color(0.62f, 1f, 0.48f) :
                    enemy.SlowTimer > 0f ? new Color(0.65f, 0.75f, 1f) : Color.white;
            }

            var stale = new List<int>();
            foreach (var pair in enemyViews)
            {
                if (!alive.Contains(pair.Key))
                    stale.Add(pair.Key);
            }
            foreach (var id in stale)
            {
                SpawnParticles(enemyViews[id].Root.transform.position, new Color(0.9f, 0.35f, 0.25f), 6);
                Destroy(enemyViews[id].Root);
                enemyViews.Remove(id);
            }
        }

        private EnemyView CreateEnemyView(EnemyUnit enemy)
        {
            var root = new GameObject("Enemy " + enemy.Kind);
            root.transform.SetParent(worldRoot, false);
            var body = WorldSprite("Body", monsterSprites[enemy.Kind], root.transform, Vector3.zero, 20, Color.white);
            var height = enemy.Kind == EnemyKind.Boss ? 2.1f : enemy.Kind == EnemyKind.Tank ? 1.45f :
                enemy.Kind == EnemyKind.Runner ? 0.9f : 1.1f;
            SetHeight(body, height);
            var width = enemy.Kind == EnemyKind.Boss ? 1.8f : 1.1f;
            var back = WorldSprite("HP Back", squareSprite, root.transform,
                new Vector3(0f, height * 0.5f + 0.2f, 0f), 21, new Color(0.08f, 0.09f, 0.12f, 0.9f));
            SetSize(back, width, 0.13f);
            var fill = WorldSprite("HP Fill", squareSprite, root.transform,
                new Vector3(0f, height * 0.5f + 0.2f, 0f), 22, new Color(0.25f, 0.85f, 0.35f));
            SetSize(fill, width - 0.06f, 0.08f);
            return new EnemyView
            {
                Root = root,
                Body = body,
                HealthFill = fill,
                HealthScale = fill.transform.localScale,
                HealthWidth = width - 0.06f,
                Height = height
            };
        }

        private void UpdateEffects(float dt)
        {
            for (var i = projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = projectiles[i];
                projectile.Time += dt;
                var t = Mathf.Clamp01(projectile.Time / projectile.Duration);
                var position = Vector3.Lerp(projectile.Start, projectile.End, t);
                position.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
                projectile.Root.transform.position = position;
                projectile.Root.transform.Rotate(0f, 0f, 360f * dt);
                if (t < 1f)
                    continue;
                SpawnParticles(projectile.End, new Color(1f, 0.75f, 0.25f), 4);
                Destroy(projectile.Root);
                projectiles.RemoveAt(i);
            }

            for (var i = particles.Count - 1; i >= 0; i--)
            {
                var particle = particles[i];
                particle.Life -= dt;
                if (particle.Life <= 0f)
                {
                    Destroy(particle.Root);
                    particles.RemoveAt(i);
                    continue;
                }
                particle.Velocity += new Vector3(0f, -1.8f, 0f) * dt;
                particle.Root.transform.position += particle.Velocity * dt;
                var color = particle.Renderer.color;
                color.a = particle.Life / particle.MaxLife;
                particle.Renderer.color = color;
            }

            for (var i = floatEffects.Count - 1; i >= 0; i--)
            {
                var effect = floatEffects[i];
                effect.Life -= dt;
                if (effect.Life <= 0f)
                {
                    Destroy(effect.Root);
                    floatEffects.RemoveAt(i);
                    continue;
                }
                effect.Root.transform.localScale *= 1f + effect.Grow * dt;
                var color = effect.Renderer.color;
                color.a = effect.Life / effect.MaxLife;
                effect.Renderer.color = color;
            }

            if (shakeTimer > 0f && worldCamera != null)
            {
                shakeTimer -= dt;
                var offset = UnityEngine.Random.insideUnitCircle * 0.09f;
                worldCamera.transform.position = new Vector3(offset.x, offset.y, -10f);
            }
            else if (worldCamera != null)
            {
                worldCamera.transform.position = new Vector3(0f, 0f, -10f);
            }
        }

        private void SpawnParticles(Vector3 position, Color color, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var particleObject = new GameObject("Particle");
                particleObject.transform.SetParent(worldRoot, false);
                particleObject.transform.position = position;
                var renderer = particleObject.AddComponent<SpriteRenderer>();
                renderer.sprite = circleSprite;
                renderer.color = color;
                renderer.sortingOrder = 55;
                var size = UnityEngine.Random.Range(0.08f, 0.2f);
                SetSize(renderer, size, size);
                var angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var speed = UnityEngine.Random.Range(0.7f, 2.4f);
                particles.Add(new Particle
                {
                    Root = particleObject,
                    Renderer = renderer,
                    Velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f),
                    Life = 0.55f,
                    MaxLife = 0.55f
                });
            }
        }

        private void RefreshHudDynamic()
        {
            goldText.text = "金币  " + model.Gold;
            baseText.text = "基地  " + model.BaseHealth + " / " + TowerDefenseModel.MaxBaseHealth;
            baseFill.fillAmount = Mathf.Clamp01((float)model.BaseHealth / TowerDefenseModel.MaxBaseHealth);
            baseFill.color = model.BaseHealth > 10 ? new Color(0.28f, 0.85f, 0.46f) : new Color(1f, 0.3f, 0.22f);
            var remaining = Mathf.Max(0f, TowerDefenseModel.RoundDuration - model.Elapsed);
            timeText.text = Mathf.FloorToInt(remaining / 60f).ToString("00") + ":" +
                Mathf.FloorToInt(remaining % 60f).ToString("00");
            waveText.text = "第 " + model.CurrentWave + " / 6 波";
            summonButtonText.text = "召唤英雄\n<size=15>" + model.SummonCost + " 金币</size>";
            summonButton.interactable = model.State == BattleState.Running && model.Gold >= model.SummonCost;
        }

        private void RefreshSelection()
        {
            foreach (var pair in platformViews)
            {
                var color = pair.Value.Ring.color;
                color.a = pair.Key == selectedSlot ? 0.95f : 0f;
                pair.Value.Ring.color = color;
            }

            var hero = selectedSlot >= 0 ? model.HeroAt(selectedSlot) : null;
            if (hero == null)
            {
                selectedSlot = -1;
                selectedPortrait.sprite = null;
                selectedPortrait.color = new Color(1f, 1f, 1f, 0.18f);
                selectedSkillIcon.sprite = null;
                selectedSkillIcon.color = new Color(1f, 1f, 1f, 0.18f);
                selectedNameText.text = "点击地图上的英雄";
                selectedSkillText.text = "点击空平台可直接召唤";
                skillButtonText.text = "释放技能";
                sellButtonText.text = "出售英雄";
                mergeButtonText.text = "自动合成";
                skillButton.interactable = false;
                sellButton.interactable = false;
                mergeButton.interactable = model.State == BattleState.Running;
                return;
            }

            selectedPortrait.sprite = HeroPortrait(hero.Definition);
            selectedPortrait.color = Color.white;
            selectedPortrait.preserveAspect = true;
            selectedSkillIcon.sprite = HeroSprite(hero.Definition, "skill", 0);
            selectedSkillIcon.color = Color.white;
            selectedSkillIcon.preserveAspect = true;
            selectedNameText.text = hero.Star + "★ " + hero.Definition.Name + "  ·  " + RoleName(hero.Definition.Role);
            selectedSkillText.text = "「" + hero.Definition.SkillName + "」 " + hero.Definition.SkillDescription +
                "\n天赋：" + TowerDefenseModel.TraitName(hero.Trait) + "    攻击：" + Mathf.RoundToInt(hero.Damage);
            skillButtonText.text = hero.SkillTimer <= 0f
                ? "释放技能\n<size=14>" + hero.Definition.SkillName + "</size>"
                : "冷却 " + Mathf.CeilToInt(hero.SkillTimer) + " 秒";
            sellButtonText.text = "出售英雄\n<size=14>+" + hero.SellPrice + " 金币</size>";
            mergeButtonText.text = "自动合成";
            skillButton.interactable = model.State == BattleState.Running && hero.SkillTimer <= 0f;
            sellButton.interactable = model.State == BattleState.Running;
            mergeButton.interactable = model.State == BattleState.Running;
        }

        private void ShowEndPanel()
        {
            endShown = true;
            endTitle.text = model.State == BattleState.Won ? "守卫成功" : "防线告破";
            endTitle.color = model.State == BattleState.Won ? Accent : new Color(1f, 0.38f, 0.3f);
            endStats.text = "击杀 " + model.Kills + "  ·  召唤 " + model.SummonCount +
                "  ·  基地生命 " + model.BaseHealth + "\n坚持 " + Mathf.FloorToInt(model.Elapsed) + " 秒";
            endPanel.SetActive(true);
        }

        private void ClearCombatViews()
        {
            foreach (var pair in heroViews)
                Destroy(pair.Value.Root);
            heroViews.Clear();
            foreach (var pair in enemyViews)
                Destroy(pair.Value.Root);
            enemyViews.Clear();
            foreach (var projectile in projectiles)
                Destroy(projectile.Root);
            projectiles.Clear();
            foreach (var particle in particles)
                Destroy(particle.Root);
            particles.Clear();
            foreach (var effect in floatEffects)
                Destroy(effect.Root);
            floatEffects.Clear();
        }

        private void ShowMessage(string message)
        {
            if (messageText == null)
                return;
            messageText.text = message;
            messageTimer = 4f;
        }

        private void Close()
        {
            SceneManager.LoadScene("Game");
        }

        private void OnDestroy()
        {
            if (model == null)
                return;
            model.Message -= ShowMessage;
            model.Changed -= OnModelChanged;
            model.AttackPerformed -= OnAttackPerformed;
            model.SkillPerformed -= OnSkillPerformed;
            model.HeroSummoned -= OnHeroSummoned;
            model.HeroMerged -= OnHeroMerged;
            model.EnemyLeaked -= OnEnemyLeaked;
        }

        private Sprite LoadSprite(string path)
        {
            Sprite sprite;
            if (spriteCache.TryGetValue(path, out sprite))
                return sprite;
            sprite = Resources.Load<Sprite>("TowerDefense/" + path);
            spriteCache[path] = sprite;
            return sprite;
        }

        private Sprite HeroPortrait(HeroDefinition hero)
        {
            if (hero.ArtIndex < 0)
                return null;
            return LoadSprite("Heroes/hero_" + hero.ArtIndex.ToString("00") + "_portrait");
        }

        private Sprite HeroSprite(HeroDefinition hero, string kind, int skillIndex = 0)
        {
            if (hero.ArtIndex < 0)
                return null;
            if (kind == "art")
                return LoadSprite("Heroes/hero_" + hero.ArtIndex.ToString("00") + "_art");
            return LoadSprite("Heroes/hero_" + hero.ArtIndex.ToString("00") + "_skill_" + skillIndex);
        }

        private Vector3 PlatformPosition(int slot)
        {
            return new Vector3(LaneX[TowerDefenseModel.LaneOf(slot)],
                5f - TowerDefenseModel.SlotPosition(slot) * 0.1f, 0f);
        }

        private Vector3 EnemyWorldPosition(EnemyUnit enemy)
        {
            return new Vector3(LaneX[enemy.Lane], EnemyTopY - enemy.Position * 0.103f, 0f);
        }

        private SpriteRenderer WorldSprite(string name, Sprite sprite, Transform parent, Vector3 localPosition,
            int order, Color color)
        {
            var spriteObject = new GameObject(name);
            spriteObject.transform.SetParent(parent, false);
            spriteObject.transform.localPosition = localPosition;
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = color;
            return renderer;
        }

        private TextMesh WorldText(string name, Transform parent, string text, Vector3 localPosition,
            int order, Color color)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            textObject.transform.localPosition = localPosition;
            var mesh = textObject.AddComponent<TextMesh>();
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = 0.055f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var renderer = textObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = order;
            return mesh;
        }

        private void FitToCamera(SpriteRenderer renderer, float overscan)
        {
            var height = worldCamera.orthographicSize * 2f;
            var width = height * worldCamera.aspect;
            var size = renderer.sprite.bounds.size;
            var scale = Mathf.Max(width / size.x, height / size.y) * overscan;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static void SetSize(SpriteRenderer renderer, float width, float height)
        {
            var size = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        }

        private static void SetHeight(SpriteRenderer renderer, float height)
        {
            var size = renderer.sprite.bounds.size;
            var scale = height / size.y;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private RectTransform UiRect(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var rectObject = new GameObject(name, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            var rect = rectObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rectObject.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        private Image UiImage(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            var rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = imageObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text UiText(string name, Transform parent, string text, int fontSize, Color color,
            Vector2 position, Vector2 size, TextAnchor alignment)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = textObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private Button UiButton(string name, Transform parent, string text, Vector2 position, Vector2 size,
            Color color, UnityEngine.Events.UnityAction action)
        {
            var rect = UiRect(name, parent, position, size, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.96f, 1f, 1f);
            colors.pressedColor = new Color(0.72f, 0.85f, 0.95f, 1f);
            colors.disabledColor = new Color(0.55f, 0.58f, 0.62f, 0.65f);
            button.colors = colors;
            button.onClick.AddListener(action);
            UiText("Label", rect, text, 19, Color.white, Vector2.zero, size - new Vector2(8f, 6f),
                TextAnchor.MiddleCenter);
            return button;
        }

        private static Sprite MakeSolidSprite(Color color)
        {
            var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var pixels = new Color[64];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = color;
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeCircleSprite(int size, Color color)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = (size - 1) * 0.5f;
            var radius = size * 0.48f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    var pixel = color;
                    pixel.a *= alpha;
                    texture.SetPixel(x, y, pixel);
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeRingSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = (size - 1) * 0.5f;
            var radius = size * 0.44f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = Mathf.Clamp01(1f - Mathf.Abs(distance - radius) / 2.2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeMonsterSprite(EnemyKind kind)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var bodyColor = kind == EnemyKind.Runner ? new Color(0.95f, 0.55f, 0.12f) :
                kind == EnemyKind.Tank ? new Color(0.5f, 0.25f, 0.32f) :
                kind == EnemyKind.Boss ? new Color(0.58f, 0.1f, 0.25f) : new Color(0.48f, 0.3f, 0.48f);
            var outline = bodyColor * 0.55f;
            outline.a = 1f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - size * 0.5f) / (size * 0.38f);
                    var ny = (y - size * 0.43f) / (size * 0.34f);
                    var shape = nx * nx + ny * ny <= 1f;
                    if (kind == EnemyKind.Runner)
                        shape = Mathf.Abs(nx) + Mathf.Abs(ny) <= 1.15f;
                    else if (kind == EnemyKind.Tank)
                        shape = Mathf.Abs(nx) <= 0.9f && Mathf.Abs(ny) <= 0.8f;
                    if (kind == EnemyKind.Boss && y > size * 0.7f && Mathf.Abs(nx) > 0.55f && Mathf.Abs(nx) < 1.15f)
                        shape = true;
                    if (!shape)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    var edge = nx * nx + ny * ny > 0.72f;
                    if (kind == EnemyKind.Tank)
                        edge = Mathf.Abs(nx) > 0.72f || Mathf.Abs(ny) > 0.62f;
                    var pixel = edge ? outline : bodyColor;
                    var eyeY = y > size * 0.5f && y < size * 0.66f;
                    var leftEye = x > size * 0.28f && x < size * 0.4f;
                    var rightEye = x > size * 0.6f && x < size * 0.72f;
                    if (eyeY && (leftEye || rightEye))
                        pixel = kind == EnemyKind.Boss ? new Color(1f, 0.8f, 0.2f) : Color.white;
                    if (y > size * 0.28f && y < size * 0.36f && x > size * 0.4f && x < size * 0.6f)
                        pixel = new Color(0.12f, 0.05f, 0.08f);
                    texture.SetPixel(x, y, pixel);
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color RoleColor(HeroRole role)
        {
            switch (role)
            {
                case HeroRole.Warrior: return new Color(0.9f, 0.48f, 0.25f);
                case HeroRole.Shooter: return new Color(0.3f, 0.85f, 0.45f);
                case HeroRole.Poison: return new Color(0.55f, 0.9f, 0.25f);
                case HeroRole.Mage: return new Color(0.6f, 0.42f, 1f);
                case HeroRole.Summoner: return new Color(0.9f, 0.45f, 0.85f);
                case HeroRole.Controller: return new Color(0.3f, 0.75f, 1f);
                case HeroRole.Support: return new Color(1f, 0.82f, 0.35f);
                default: return Color.white;
            }
        }

        private static string RoleName(HeroRole role)
        {
            switch (role)
            {
                case HeroRole.Warrior: return "战士";
                case HeroRole.Shooter: return "射手";
                case HeroRole.Poison: return "毒系";
                case HeroRole.Mage: return "法师";
                case HeroRole.Summoner: return "召唤";
                case HeroRole.Controller: return "控制";
                case HeroRole.Support: return "辅助";
                default: return "英雄";
            }
        }
    }
}
