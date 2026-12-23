using System;
using System.Collections.Generic;
using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot : MonoBehaviour
    {
        enum Page { Lobby, Hangar, Guide, Records, Missions, Settings, Reset, Tools, Index, Logs, Battle, Pause,
            Abandon, DebugMenu, Result, Store, Checkout, Daily, Board, Rival, Report,
            Profile, News, Supply, Wardrobe, Support, Social }
        struct Hit { internal string Id; internal Rect Box; }

        static readonly Rect Full = new Rect(0, 0, 480, 270);
        static readonly string[] SkillIds = { "0","1","2","3","4","5","6","7" };
        readonly List<Hit> hits = new List<Hit>(40);
        readonly List<string> log = new List<string>();
        readonly Texture2D[] scenes = new Texture2D[4];
        PixelHud ui;
        CombatArt art;
        AdventureSave save;
        AdventureSdk sdk;
        BattleSim sim;
        Page page;
        ProgressData progress => save.Data;
        int stage, hero, pointer = -1, previousBest;
        int keyboardIndex = -1;
#if COMBO_ADVENTURE_MAC
        int returnedFromClassicFrame = -1;
#endif
        string pressed, runId, notice;
        float noticeEnd, accumulator, countdown, stateUntil;
        Vector2 stick, stickOrigin;
        bool dragging, unfocused, background, classic, ready;
        bool Suspended => background || unfocused;
        bool HasBattle => sim != null && (sim.State == BattleState.Running ||
            sim.State == BattleState.Choosing || sim.State == BattleState.Down);
        bool Playing => page == Page.Battle && sim != null && sim.State == BattleState.Running;
        bool Active => ready && !classic && !reporting && !sdk.Sharing && store?.Presenting!=true;
        const string Pref = "ComboAdventure.";
        static readonly string[] HeroNotes = { "单发能量炮   /   均衡", "双管速射炮   /   敏捷", "三连霰弹炮   /   重装" };

        void Setup(string partition)
        {
            ui = new PixelHud();
            art = new CombatArt(gameObject) { Muted = PlayerPrefs.GetInt(Pref+"mute") == 1,
                ShowDamage = PlayerPrefs.GetInt(Pref+"damage",1) == 1 };
            sdk = new AdventureSdk(online);
#if ADVENTURE_SMOKE
            partition = "qa-" + Guid.NewGuid().ToString("N");
#endif
            // Read only the authenticated role partition. Never merge old practice rewards.
            liveLeague = online && AdventureService.Enabled;
            save = new AdventureSave(partition);
            LoadArt(0);
            ready = true;
#if UNITY_STANDALONE
            if (online) desktopLog = new DesktopTicketLog();
#endif
            SetupBase();
            RefreshDay();
            SetClassic(online && PlayerPrefs.GetInt(Pref+"classic") == 1);
            Track("冒险大厅就绪");
            if (save.Error.Length>0) Tip(save.Error);
        }

        void LoadArt(int n)
        {
            if (scenes[n] != null) return;
            var t = Resources.Load<Texture2D>("Adventure/" + (n==0 ? "Hangar" : "Arena"+n));
            if(t==null) { Debug.LogError("[Demo] Adventure background missing: "+n); return; }
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            scenes[n] = t;
        }

        void Track(string message)
        {
            if(log.Count >= 100) log.RemoveAt(0);
            log.Add(DateTime.Now.ToString("HH:mm:ss") + "    " + message);
            Debug.Log("[Demo] Adventure " + message);
        }

        void Tip(string message)
        {
            notice = message;
            noticeEnd = Time.unscaledTime + 2.5f;
        }

        void Go(Page next)
        {
            keyboardIndex=-1;
            ResetInput();
            hits.Clear();
            page = next;
            notice = null;
            art.Music(sim == null && !classic);
        }

        void StartRun()
        {
            if (!HasHero(hero))
            {
                OpenStore();
                return;
            }
            if (stage > progress.unlocked)
            {
                Tip("先通关 " + BattleSim.StageNames[stage-1]);
                return;
            }
            BeginAdventure(stage, hero, "", 0);
        }

        void EnterBattle(int arena,int pilot,int seed)
        {
            LoadArt(arena+1);
            sim = new BattleSim(arena, pilot, DailyRun ? 0 : progress.attack,
                DailyRun ? 0 : progress.hull, seed, DailyRun);
            art.Reset();
            art.Tick(sim);
            accumulator = countdown = stateUntil = 0;
            Go(Page.Battle);
        }

        void ToLobby()
        {
            if(HasBattle) Track("放弃本局，不结算");
            art.Reset();
            sim = null;
            runDay = "";
            currentRun = null;
            Go(Page.Lobby);
            RefreshDay();
        }

        void Resume()
        {
            Go(Page.Battle);
            countdown = 3;
        }

        void OnStateChanged()
        {
            keyboardIndex=-1;
            ResetInput();
            hits.Clear();
            if (trial && sim.State!=BattleState.Choosing && sim.State!=BattleState.Running)
            {
                EndTrial();
                return;
            }
            if (sim.State==BattleState.Choosing || sim.State==BattleState.Down)
            {
                stateUntil=Time.unscaledTime+.18f;
                return;
            }
            if (sim.State==BattleState.Running || page==Page.Result) return;
            Go(Page.Result);
            FinishAdventure();
        }

        void Update()
        {
            if (!ready) return;
            sdk.Tick();
            store?.Tick();
            if (store?.Busy==true) { ResetInput(); hits.Clear(); return; }
#if COMBO_ADVENTURE_MAC
            // Do not also start or resume a run on the Submit that closed the panel.
            if (returnedFromClassicFrame == Time.frameCount) return;
            if (classic && Input.GetKeyDown(KeyCode.Tab)) FocusClassicAction();
#endif
#if UNITY_STANDALONE
            if (DesktopPanelActive()) return;
#endif
            if (classic || reporting || Suspended || (reporter && reporter.show)) return;
            if (sdk.Sharing)
            {
                ResetInput();
                hits.Clear();
                if (Input.GetKeyDown(KeyCode.Escape)) sdk.CloseShare();
                return;
            }
            TickLeague();
            TickBase();
            TickSocial();
            ui.Layout();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Back();
                return;
            }
            if (sdk.Busy) { HandlePointer(); return; }
            if (!Playing && HandleMenuKeys()) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                if(page==Page.Lobby){ StartRun(); return; }
                if(page==Page.Pause){ Resume(); return; }
            }
            if(Playing && Input.GetKeyDown(KeyCode.P)) { Go(Page.Pause); return; }
            if(page==Page.Battle && sim.State==BattleState.Choosing && Time.unscaledTime>stateUntil)
            {
                for(int i=0;i<sim.Choices.Count;i++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) { Choose(i); return; }
            }
            HandlePointer();
            if(!Playing || classic || sdk.Busy) return;
            if(countdown > 0) { countdown -= Time.unscaledDeltaTime; return; }

            var move=stick;
            if (!dragging)
            {
                int x = (Held(KeyCode.D,KeyCode.RightArrow)?1:0) - (Held(KeyCode.A,KeyCode.LeftArrow)?1:0);
                int y = (Held(KeyCode.S,KeyCode.DownArrow)?1:0) - (Held(KeyCode.W,KeyCode.UpArrow)?1:0);
                move = new Vector2(x,y).normalized;
            }
            accumulator = Mathf.Min(accumulator + Time.unscaledDeltaTime, BattleSim.StepSeconds*4);
            while(accumulator >= BattleSim.StepSeconds)
            {
                accumulator -= BattleSim.StepSeconds;
                sim.Step(move);
                if (trial && sim.Elapsed>=TrialDuration) { EndTrial(); break; }
                if (sim.State != BattleState.Running) { OnStateChanged(); break; }
            }
        }

        bool Held(KeyCode a,KeyCode b) => Input.GetKey(a)||Input.GetKey(b);

        bool HandleMenuKeys()
        {
            if(!trial && Input.GetKeyDown(KeyCode.F1) && (page==Page.Lobby || page==Page.Pause || page==Page.Settings))
            {
                Act("tools");
                return true;
            }
            if (page == Page.Lobby)
            {
                if (Input.GetKeyDown(KeyCode.F2)) { Act("daily"); return true; }
                if (Input.GetKeyDown(KeyCode.F3)) { Act("rank"); return true; }
                if (Input.GetKeyDown(KeyCode.F4)) { Act("share"); return true; }
            }
            if(hits.Count==0) return false;
            int delta=0;
            if(Input.GetKeyDown(KeyCode.Tab)) delta=Held(KeyCode.LeftShift,KeyCode.RightShift)?-1:1;
            else if(page!=Page.Index && page!=Page.Supply)
            {
                if(Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow)) delta=-1;
                if(Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow)) delta=1;
            }
            if(delta!=0)
            {
                keyboardIndex=keyboardIndex<0 ? (delta<0?hits.Count-1:0) : (keyboardIndex+delta+hits.Count)%hits.Count;
                return true;
            }
            if(keyboardIndex<0 || keyboardIndex>=hits.Count) return false;
            if(!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter)
                && (page==Page.Index || !Input.GetKeyDown(KeyCode.Space))) return false;
            string id=hits[keyboardIndex].Id;
            keyboardIndex=-1;
            art.Click();
            Act(id);
            return true;
        }

        void Back()
        {
            if (capturing || reporting) return;
            if (sdk.Busy) { sdk.CancelAd(); return; }
            if (IsBasePage) { BaseBack(); return; }
            switch (page)
            {
                case Page.Lobby: Go(Page.Settings); break;
                case Page.Pause: Resume(); break;
                case Page.Abandon: case Page.DebugMenu: Go(Page.Pause); break;
                case Page.Settings: case Page.Tools: Go(HasBattle?Page.Pause:Page.Lobby); break;
                case Page.Reset: Go(Page.Settings); break;
                case Page.Store: CloseStore(); break;
                case Page.Checkout: Go(Page.Store); break;
                case Page.Index: case Page.Logs: Go(Page.Tools); break;
                case Page.Result: ToLobby(); break;
                case Page.Social: SocialBack(); break;
                case Page.Board: Go(boardOrigin); break;
                case Page.Rival:
                    Go(Page.Board);
                    if (boardDay!="" && boardDay!=dayKey) LoadBoard(DailyStage,dayKey);
                    break;
                case Page.Report: Go(Page.Rival); break;
                case Page.Battle:
                    if(sim.State==BattleState.Down) EndDown();
                    else if(Playing) Go(Page.Pause);
                    break;
                default: Go(Page.Lobby); break;
            }
        }

        void ResetInput()
        {
            pressed=null; pointer=-1; dragging=false; stick=Vector2.zero;
        }

        string Pick(Vector2 pos)
        {
            for (int i=hits.Count-1;i>=0;i--) if(hits[i].Box.Contains(pos)) return hits[i].Id;
            return null;
        }

        void HandlePointer()
        {
            bool began=false, ended=false;
            Vector2 pos;
            if(Input.touchCount>0)
            {
                int index=-1;
                for(int i=0;i<Input.touchCount;i++)
                {
                    var item=Input.GetTouch(i);
                    if (pointer==item.fingerId || (pointer==-1 && item.phase==TouchPhase.Began)) {index=i;break;}
                }
                if(index<0) { ResetInput(); return; }
                var t=Input.GetTouch(index);
                if(t.phase==TouchPhase.Canceled) { ResetInput(); return; }
                pointer=t.fingerId;
                began=t.phase==TouchPhase.Began;
                ended=t.phase==TouchPhase.Ended;
                pos=ui.Position(t.position);
            }
            else
            {
                began=Input.GetMouseButtonDown(0);
                ended=Input.GetMouseButtonUp(0);
                if (!began && !ended && !Input.GetMouseButton(0)) { ResetInput(); return; }
                pos=ui.Position(Input.mousePosition);
            }
            DispatchPointer(pos,began,ended);
        }

        void DispatchPointer(Vector2 pos,bool began,bool ended)
        {
            if(began)
            {
                keyboardIndex=-1;
                pressed=Pick(pos);
                if(pressed==null && Playing && !sdk.Busy && Full.Contains(pos))
                {
                    dragging=true;
                    stickOrigin=pos;
                }
            }
            if(dragging)
            {
                var d=(pos-stickOrigin)/23;
                stick=d.sqrMagnitude<.0144f ? Vector2.zero : Vector2.ClampMagnitude(d,1);
            }
            if(!ended) return;
            var id=pressed;
            ResetInput();
            if(id==null || Pick(pos)!=id) return;
            art.Click();
            Act(id);
        }

        void OnApplicationPause(bool value) { background=value; Interrupt(value); }
        void OnApplicationFocus(bool value) { unfocused=!value; Interrupt(!value); }

        void Interrupt(bool lost)
        {
            if(!ready || !lost) return;
            ResetInput();
            if (Playing) Go(Page.Pause);
            if (save.Dirty) save.Save();
        }

        void OnDestroy()
        {
            if (!ready) return;
            ready=false;
#if UNITY_STANDALONE
            desktopLog?.Dispose();
#endif
            if (save.Dirty) save.Save();
            RestoreHost();
            store?.Dispose();
            showroom?.Dispose();
            sdk.Dispose();
            art.Dispose();
            ui.Dispose();
        }

        void Choose(int index)
        {
            if (index >= sim.Choices.Count || !sim.Choose(sim.Choices[index])) return;
            keyboardIndex=-1;
            stateUntil = Time.unscaledTime+.12f;
            hits.Clear();
        }
        void EndDown() { if(sim.GiveUp()) OnStateChanged(); }
    }
}
