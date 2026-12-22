using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ComboDemo.TowerDefense
{
    public sealed class TowerDefenseBattle : MonoBehaviour
    {
        private sealed class SlotView
        {
            public Button Button;
            public Image Background;
            public Text Label;
        }

        private sealed class EnemyView
        {
            public RectTransform Rect;
            public Image Background;
            public Text Label;
        }

        private static readonly Color Ink = new Color(0.08f, 0.11f, 0.18f, 1f);
        private static readonly Color Panel = new Color(0.12f, 0.17f, 0.27f, 0.97f);
        private static readonly Color LaneA = new Color(0.14f, 0.24f, 0.32f, 0.96f);
        private static readonly Color LaneB = new Color(0.12f, 0.21f, 0.3f, 0.96f);
        private static readonly Color Accent = new Color(0.17f, 0.65f, 0.94f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.76f, 0.22f, 1f);
        private static readonly Color Muted = new Color(0.65f, 0.73f, 0.82f, 1f);
        private static readonly Color Selected = new Color(0.95f, 0.64f, 0.16f, 1f);

        private readonly List<SlotView> slotViews = new List<SlotView>();
        private readonly Dictionary<int, EnemyView> enemyViews = new Dictionary<int, EnemyView>();
        private readonly List<RectTransform> laneRoots = new List<RectTransform>();
        private readonly List<Canvas> hiddenCanvases = new List<Canvas>();

        private TowerDefenseModel model;
        private Canvas battleCanvas;
        private Font font;
        private Text goldText;
        private Text timeText;
        private Text waveText;
        private Text baseText;
        private Text messageText;
        private Text selectedText;
        private Text summonButtonText;
        private Text skillButtonText;
        private Text sellButtonText;
        private Text pauseButtonText;
        private Text speedButtonText;
        private Button summonButton;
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

        public static void Open()
        {
            if (FindObjectOfType<TowerDefenseBattle>() != null)
                return;

            var existingCanvases = FindObjectsOfType<Canvas>();
            var battleObject = new GameObject("TowerDefenseBattle");
            var battle = battleObject.AddComponent<TowerDefenseBattle>();
            foreach (var canvas in existingCanvases)
            {
                if (!canvas.gameObject.activeSelf)
                    continue;
                battle.hiddenCanvases.Add(canvas);
                canvas.gameObject.SetActive(false);
            }
            battle.Build();
        }

        private void Build()
        {
            font = Resources.Load<Font>("Fonts/RoundFonts");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            battleCanvas = gameObject.AddComponent<Canvas>();
            battleCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            battleCanvas.sortingOrder = 1000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventObject = new GameObject("EventSystem");
                eventObject.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventObject.AddComponent<StandaloneInputModule>();
            }

            model = new TowerDefenseModel(Environment.TickCount);
            model.Message += OnMessage;
            model.Changed += OnModelChanged;

            var background = CreateRect("Background", transform, Vector2.zero, new Vector2(1280f, 720f), Ink);
            background.GetComponent<Image>().raycastTarget = false;
            BuildHeader();
            BuildBoard();
            BuildControls();
            startPanel = BuildStartPanel();
            endPanel = BuildEndPanel();
            endPanel.SetActive(false);
            RefreshDynamic();
            RefreshSlots();
            RefreshSelection();
        }

        private void BuildHeader()
        {
            CreateRect("Header", transform, new Vector2(0f, 320f), new Vector2(1220f, 64f), Panel);
            CreateText("Title", transform, "蔚蓝守卫战", 29, Color.white, new Vector2(-480f, 320f), new Vector2(250f, 48f), TextAnchor.MiddleLeft);
            goldText = CreateText("Gold", transform, "", 22, GoldColor, new Vector2(-220f, 320f), new Vector2(210f, 48f), TextAnchor.MiddleCenter);
            baseText = CreateText("Base", transform, "", 21, new Color(1f, 0.45f, 0.45f), new Vector2(0f, 320f), new Vector2(200f, 48f), TextAnchor.MiddleCenter);
            timeText = CreateText("Time", transform, "", 22, Color.white, new Vector2(220f, 320f), new Vector2(180f, 48f), TextAnchor.MiddleCenter);
            waveText = CreateText("Wave", transform, "", 20, Muted, new Vector2(430f, 320f), new Vector2(220f, 48f), TextAnchor.MiddleCenter);
        }

        private void BuildBoard()
        {
            var board = CreateRect("Board", transform, new Vector2(0f, 42f), new Vector2(1190f, 444f), new Color(0.07f, 0.12f, 0.19f, 1f));
            CreateText("BaseLabel", board, "基\n地", 24, new Color(1f, 0.55f, 0.45f), new Vector2(-545f, 0f), new Vector2(70f, 130f), TextAnchor.MiddleCenter);
            CreateText("SpawnLabel", board, "敌\n军", 22, Muted, new Vector2(548f, 0f), new Vector2(56f, 130f), TextAnchor.MiddleCenter);

            for (var lane = 0; lane < TowerDefenseModel.LaneCount; lane++)
            {
                var y = 136f - lane * 136f;
                var laneRoot = CreateRect("Lane" + lane, board, new Vector2(0f, y), new Vector2(1110f, 122f), lane % 2 == 0 ? LaneA : LaneB);
                laneRoots.Add(laneRoot);
                CreateText("LaneName", laneRoot, "路线 " + (lane + 1), 17, new Color(0.55f, 0.7f, 0.8f), new Vector2(-510f, 0f), new Vector2(80f, 36f), TextAnchor.MiddleCenter);
                for (var column = 0; column < TowerDefenseModel.SlotsPerLane; column++)
                {
                    var slot = lane * TowerDefenseModel.SlotsPerLane + column;
                    CreateSlot(slot, laneRoot);
                }
            }
        }

        private void CreateSlot(int slot, RectTransform laneRoot)
        {
            var x = -200f + slot % TowerDefenseModel.SlotsPerLane * 250f;
            var slotObject = CreateRect("Slot" + slot, laneRoot, new Vector2(x, 0f), new Vector2(150f, 96f), new Color(0.2f, 0.3f, 0.4f, 0.96f));
            var button = slotObject.gameObject.AddComponent<Button>();
            var image = slotObject.GetComponent<Image>();
            button.targetGraphic = image;
            var capturedSlot = slot;
            button.onClick.AddListener(() => OnSlotClicked(capturedSlot));
            var label = CreateText("Label", slotObject, "", 17, Color.white, Vector2.zero, new Vector2(142f, 88f), TextAnchor.MiddleCenter);
            slotViews.Add(new SlotView { Button = button, Background = image, Label = label });
        }

        private void BuildControls()
        {
            CreateRect("Controls", transform, new Vector2(0f, -274f), new Vector2(1220f, 100f), Panel);
            summonButton = CreateButton("Summon", transform, "召唤英雄", new Vector2(-490f, -270f), new Vector2(170f, 58f), Accent, OnSummon);
            summonButtonText = summonButton.GetComponentInChildren<Text>();
            CreateButton("AutoMerge", transform, "自动合成", new Vector2(-305f, -270f), new Vector2(150f, 58f), new Color(0.44f, 0.35f, 0.76f), OnAutoMerge);
            skillButton = CreateButton("Skill", transform, "释放技能", new Vector2(-120f, -270f), new Vector2(170f, 58f), new Color(0.82f, 0.35f, 0.25f), OnSkill);
            skillButtonText = skillButton.GetComponentInChildren<Text>();
            sellButton = CreateButton("Sell", transform, "出售英雄", new Vector2(70f, -270f), new Vector2(150f, 58f), new Color(0.42f, 0.45f, 0.51f), OnSell);
            sellButtonText = sellButton.GetComponentInChildren<Text>();
            pauseButton = CreateButton("Pause", transform, "暂停", new Vector2(245f, -270f), new Vector2(120f, 58f), new Color(0.25f, 0.38f, 0.52f), OnPause);
            pauseButtonText = pauseButton.GetComponentInChildren<Text>();
            speedButton = CreateButton("Speed", transform, "1 倍速", new Vector2(380f, -270f), new Vector2(120f, 58f), new Color(0.25f, 0.38f, 0.52f), OnSpeed);
            speedButtonText = speedButton.GetComponentInChildren<Text>();
            CreateButton("Exit", transform, "返回 Demo", new Vector2(525f, -270f), new Vector2(130f, 58f), new Color(0.48f, 0.24f, 0.29f), Close);

            selectedText = CreateText("Selected", transform, "", 17, Color.white, new Vector2(-165f, -330f), new Vector2(870f, 42f), TextAnchor.MiddleLeft);
            messageText = CreateText("Message", transform, "", 17, GoldColor, new Vector2(450f, -330f), new Vector2(300f, 42f), TextAnchor.MiddleRight);
        }

        private GameObject BuildStartPanel()
        {
            var shade = CreateRect("StartPanel", transform, Vector2.zero, new Vector2(1280f, 720f), new Color(0.02f, 0.04f, 0.08f, 0.9f));
            var panel = CreateRect("StartCard", shade, Vector2.zero, new Vector2(720f, 500f), Panel);
            CreateText("StartTitle", panel, "蔚蓝守卫战", 42, Color.white, new Vector2(0f, 190f), new Vector2(650f, 66f), TextAnchor.MiddleCenter);
            CreateText("StartSubtitle", panel, "随机召唤 · 英雄 2 合 1 · 三路线塔防", 23, Accent, new Vector2(0f, 140f), new Vector2(650f, 44f), TextAnchor.MiddleCenter);
            var instructions =
                "1. 消耗金币随机召唤英雄，每个英雄附带一种随机天赋。\n" +
                "2. 两个同名、同星英雄可以合成，最高 4 星。\n" +
                "3. 守住 3 分钟；击杀敌人获得金币，最后一波有 Boss。\n" +
                "4. 先点一个英雄，再点同名同星英雄合成；点空位移动。\n" +
                "5. 每个英雄都有主动技能，选中后点击“释放技能”。";
            var help = CreateText("Instructions", panel, instructions, 20, Color.white, new Vector2(0f, 15f), new Vector2(620f, 190f), TextAnchor.UpperLeft);
            help.lineSpacing = 1.2f;
            var poolNames = new List<string>();
            foreach (var hero in model.BattleHeroes)
                poolNames.Add(hero.Name);
            CreateText("HeroPool", panel, "本局英雄池：" + string.Join("、", poolNames.ToArray()), 17, GoldColor,
                new Vector2(0f, -105f), new Vector2(650f, 54f), TextAnchor.MiddleCenter);
            CreateButton("StartBattle", panel, "开始守卫", new Vector2(-130f, -190f), new Vector2(220f, 62f), Accent, StartBattle);
            CreateButton("BackToDemo", panel, "返回 Demo", new Vector2(130f, -190f), new Vector2(220f, 62f), new Color(0.4f, 0.43f, 0.5f), Close);
            CreateText("Credit", panel, "英雄与技能名称参考官网图鉴，战斗数值为 Demo 原创设计", 15, Muted, new Vector2(0f, -235f), new Vector2(650f, 28f), TextAnchor.MiddleCenter);
            return shade.gameObject;
        }

        private GameObject BuildEndPanel()
        {
            var shade = CreateRect("EndPanel", transform, Vector2.zero, new Vector2(1280f, 720f), new Color(0.02f, 0.04f, 0.08f, 0.88f));
            var panel = CreateRect("EndCard", shade, Vector2.zero, new Vector2(560f, 350f), Panel);
            endTitle = CreateText("EndTitle", panel, "", 42, Color.white, new Vector2(0f, 105f), new Vector2(500f, 70f), TextAnchor.MiddleCenter);
            endStats = CreateText("EndStats", panel, "", 22, Muted, new Vector2(0f, 25f), new Vector2(500f, 100f), TextAnchor.MiddleCenter);
            CreateButton("Restart", panel, "再守一局", new Vector2(-125f, -110f), new Vector2(210f, 60f), Accent, Restart);
            CreateButton("EndBack", panel, "返回 Demo", new Vector2(125f, -110f), new Vector2(210f, 60f), new Color(0.4f, 0.43f, 0.5f), Close);
            return shade.gameObject;
        }

        private void StartBattle()
        {
            model.Start();
            startPanel.SetActive(false);
            paused = false;
            dirty = true;
        }

        private void Restart()
        {
            model.Reset(Environment.TickCount);
            model.Start();
            selectedSlot = -1;
            paused = false;
            fast = false;
            endShown = false;
            endPanel.SetActive(false);
            ClearEnemyViews();
            dirty = true;
        }

        private void OnSummon()
        {
            HeroUnit hero;
            string error;
            if (model.TrySummon(out hero, out error))
            {
                selectedSlot = hero.Slot;
                dirty = true;
            }
            else
            {
                ShowMessage(error);
            }
        }

        private void OnAutoMerge()
        {
            string error;
            if (!model.TryAutoMerge(out error))
                ShowMessage(error);
            selectedSlot = -1;
            dirty = true;
        }

        private void OnSlotClicked(int slot)
        {
            if (model.State != BattleState.Running)
                return;
            if (selectedSlot < 0)
            {
                if (model.HeroAt(slot) != null)
                    selectedSlot = slot;
                else
                    ShowMessage("这个位置是空的，请先召唤英雄。");
                dirty = true;
                return;
            }
            if (selectedSlot == slot)
            {
                selectedSlot = -1;
                dirty = true;
                return;
            }

            string error;
            if (model.TryMoveOrMerge(selectedSlot, slot, out error))
                selectedSlot = model.HeroAt(slot) == null ? -1 : slot;
            else if (model.HeroAt(slot) != null)
                selectedSlot = slot;
            else
                ShowMessage(error);
            dirty = true;
        }

        private void OnSkill()
        {
            if (selectedSlot < 0)
            {
                ShowMessage("请先点击一个英雄，再释放技能。");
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
                ShowMessage("请先选择要出售的英雄。");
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
            ShowMessage(paused ? "战斗已暂停。" : "战斗继续。");
        }

        private void OnSpeed()
        {
            fast = !fast;
            speedButtonText.text = fast ? "2 倍速" : "1 倍速";
        }

        private void OnMessage(string message)
        {
            ShowMessage(message);
        }

        private void OnModelChanged()
        {
            dirty = true;
        }

        private void ShowMessage(string message)
        {
            if (messageText == null)
                return;
            messageText.text = message;
            messageTimer = 4f;
        }

        private void Update()
        {
            if (model == null)
                return;
            if (model.State == BattleState.Running && !paused)
                model.Tick(Time.deltaTime * (fast ? 2f : 1f));

            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f)
                    messageText.text = "";
            }

            RefreshDynamic();
            if (dirty)
            {
                RefreshSlots();
                RefreshSelection();
                dirty = false;
            }
            RefreshEnemyViews();

            if (!endShown && (model.State == BattleState.Won || model.State == BattleState.Lost))
            {
                endShown = true;
                endTitle.text = model.State == BattleState.Won ? "守卫成功" : "防线告破";
                endTitle.color = model.State == BattleState.Won ? Accent : new Color(1f, 0.42f, 0.36f);
                endStats.text = "击杀 " + model.Kills + "  ·  召唤 " + model.SummonCount + "  ·  剩余生命 " + model.BaseHealth +
                    "\n坚持时间 " + Mathf.FloorToInt(model.Elapsed) + " / " + Mathf.FloorToInt(TowerDefenseModel.RoundDuration) + " 秒";
                endPanel.SetActive(true);
            }
        }

        private void RefreshDynamic()
        {
            goldText.text = "金币  " + model.Gold;
            baseText.text = "基地  " + model.BaseHealth + " / " + TowerDefenseModel.MaxBaseHealth;
            var remaining = Mathf.Max(0f, TowerDefenseModel.RoundDuration - model.Elapsed);
            timeText.text = "剩余  " + Mathf.FloorToInt(remaining / 60f).ToString("00") + ":" + Mathf.FloorToInt(remaining % 60f).ToString("00");
            waveText.text = "第 " + model.CurrentWave + " / 6 波";
            summonButtonText.text = "召唤英雄\n<size=16>" + model.SummonCost + " 金币</size>";
            summonButton.interactable = model.State == BattleState.Running && model.Gold >= model.SummonCost;
        }

        private void RefreshSlots()
        {
            for (var slot = 0; slot < slotViews.Count; slot++)
            {
                var view = slotViews[slot];
                var hero = model.HeroAt(slot);
                if (hero == null)
                {
                    view.Background.color = slot == selectedSlot ? Selected : new Color(0.2f, 0.3f, 0.4f, 0.96f);
                    view.Label.text = "空位\n<size=14>可召唤</size>";
                    view.Button.interactable = model.State == BattleState.Running;
                    continue;
                }

                view.Background.color = slot == selectedSlot ? Selected : RoleColor(hero.Definition.Role);
                var cooldown = hero.SkillTimer <= 0f ? "技能就绪" : "冷却 " + Mathf.CeilToInt(hero.SkillTimer) + "s";
                view.Label.text = "<color=#FFD75E>" + hero.Star + "★</color> " + hero.Definition.Name +
                    "\n<size=14>" + RoleName(hero.Definition.Role) + " · " + TowerDefenseModel.TraitName(hero.Trait) + "</size>" +
                    "\n<size=13>" + cooldown + "</size>";
                view.Button.interactable = model.State == BattleState.Running;
            }
        }

        private void RefreshSelection()
        {
            var hero = selectedSlot >= 0 ? model.HeroAt(selectedSlot) : null;
            if (hero == null)
            {
                selectedSlot = -1;
                selectedText.text = "点击英雄选择；再点同名同星英雄合成，点空位移动。";
                skillButtonText.text = "释放技能";
                sellButtonText.text = "出售英雄";
                skillButton.interactable = false;
                sellButton.interactable = false;
                return;
            }

            selectedText.text = "已选 " + hero.Star + "★ " + hero.Definition.Name + "（" + RoleName(hero.Definition.Role) +
                "）  攻击 " + Mathf.RoundToInt(hero.Damage) + "  攻速 " + hero.AttackInterval.ToString("0.00") +
                "\n技能「" + hero.Definition.SkillName + "」：" + hero.Definition.SkillDescription;
            skillButtonText.text = hero.SkillTimer <= 0f
                ? "释放技能\n<size=14>" + hero.Definition.SkillName + "</size>"
                : "技能冷却\n<size=14>" + Mathf.CeilToInt(hero.SkillTimer) + " 秒</size>";
            sellButtonText.text = "出售英雄\n<size=14>+" + hero.SellPrice + " 金币</size>";
            skillButton.interactable = model.State == BattleState.Running && hero.SkillTimer <= 0f;
            sellButton.interactable = model.State == BattleState.Running;
        }

        private void RefreshEnemyViews()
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
                var size = enemy.Kind == EnemyKind.Boss ? 102f : enemy.Kind == EnemyKind.Tank ? 82f : enemy.Kind == EnemyKind.Runner ? 58f : 68f;
                view.Rect.sizeDelta = new Vector2(size, size);
                view.Rect.anchoredPosition = new Vector2(-450f + enemy.Position * 10f, 0f);
                var status = enemy.FreezeTimer > 0f ? "冰冻" : enemy.PoisonTimer > 0f ? "中毒" : enemy.SlowTimer > 0f ? "减速" : "";
                view.Label.text = EnemyName(enemy.Kind) + (status.Length > 0 ? "·" + status : "") +
                    "\n<size=13>" + Mathf.Max(0, Mathf.CeilToInt(enemy.Hp)) + "</size>";
                view.Background.color = EnemyColor(enemy.Kind);
            }

            var stale = new List<int>();
            foreach (var pair in enemyViews)
            {
                if (!alive.Contains(pair.Key))
                    stale.Add(pair.Key);
            }
            foreach (var id in stale)
            {
                Destroy(enemyViews[id].Rect.gameObject);
                enemyViews.Remove(id);
            }
        }

        private EnemyView CreateEnemyView(EnemyUnit enemy)
        {
            var enemyObject = CreateRect("Enemy" + enemy.Id, laneRoots[enemy.Lane], Vector2.zero, new Vector2(68f, 68f), EnemyColor(enemy.Kind));
            var label = CreateText("Label", enemyObject, "", 16, Color.white, Vector2.zero, new Vector2(96f, 66f), TextAnchor.MiddleCenter);
            return new EnemyView { Rect = enemyObject, Background = enemyObject.GetComponent<Image>(), Label = label };
        }

        private void ClearEnemyViews()
        {
            foreach (var pair in enemyViews)
                Destroy(pair.Value.Rect.gameObject);
            enemyViews.Clear();
        }

        private void Close()
        {
            foreach (var canvas in hiddenCanvases)
            {
                if (canvas != null)
                    canvas.gameObject.SetActive(true);
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (model != null)
            {
                model.Message -= OnMessage;
                model.Changed -= OnModelChanged;
            }
        }

        private RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size, Color color)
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

        private Text CreateText(string name, Transform parent, string text, int fontSize, Color color, Vector2 position, Vector2 size, TextAnchor alignment)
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

        private Button CreateButton(string name, Transform parent, string text, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
        {
            var buttonObject = CreateRect(name, parent, position, size, color);
            var button = buttonObject.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.96f, 1f, 1f);
            colors.pressedColor = new Color(0.72f, 0.85f, 0.95f, 1f);
            colors.disabledColor = new Color(0.55f, 0.58f, 0.62f, 0.65f);
            button.colors = colors;
            button.onClick.AddListener(action);
            CreateText("Label", buttonObject, text, 20, Color.white, Vector2.zero, size - new Vector2(10f, 6f), TextAnchor.MiddleCenter);
            return button;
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

        private static Color RoleColor(HeroRole role)
        {
            switch (role)
            {
                case HeroRole.Warrior: return new Color(0.58f, 0.32f, 0.2f, 0.98f);
                case HeroRole.Shooter: return new Color(0.2f, 0.5f, 0.31f, 0.98f);
                case HeroRole.Poison: return new Color(0.34f, 0.53f, 0.17f, 0.98f);
                case HeroRole.Mage: return new Color(0.37f, 0.28f, 0.66f, 0.98f);
                case HeroRole.Summoner: return new Color(0.55f, 0.34f, 0.57f, 0.98f);
                case HeroRole.Controller: return new Color(0.17f, 0.47f, 0.63f, 0.98f);
                case HeroRole.Support: return new Color(0.65f, 0.47f, 0.17f, 0.98f);
                default: return new Color(0.25f, 0.35f, 0.45f, 0.98f);
            }
        }

        private static string EnemyName(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Runner: return "疾行";
                case EnemyKind.Tank: return "重甲";
                case EnemyKind.Boss: return "领主";
                default: return "小怪";
            }
        }

        private static Color EnemyColor(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Runner: return new Color(0.82f, 0.56f, 0.16f, 0.98f);
                case EnemyKind.Tank: return new Color(0.48f, 0.25f, 0.28f, 0.98f);
                case EnemyKind.Boss: return new Color(0.55f, 0.12f, 0.24f, 0.98f);
                default: return new Color(0.48f, 0.31f, 0.43f, 0.98f);
            }
        }
    }
}
