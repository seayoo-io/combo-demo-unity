// Imported only into the disposable QA copy. Never part of the delivery build.
#if ADVENTURE_SMOKE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        static bool classicPass;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TestPlayer()
        {
            var dir = Environment.GetEnvironmentVariable("ADVENTURE_SMOKE_DIR");
            if (String.IsNullOrEmpty(dir)) return;
            Application.runInBackground=true;
            var runner=FindObjectOfType<Login>();
            if (!runner || FindObjectOfType<AdventureRoot>()) throw new Exception("SDK Login must be first");
            runner.enabled = false;
            SceneManager.sceneLoaded += LoadFixture;
            SceneManager.LoadScene("Game");
        }

        static IEnumerator Inspect(string dir)
        {
            yield return new WaitForSecondsRealtime(2);
            var app=FindObjectOfType<AdventureRoot>();
            if(!app || !app.ready) { Debug.LogError("Smoke: missing player"); Application.Quit(1); yield break; }
            app.art.Muted=true;
            // Use the actual Unity JSON backend to read an older schema.
            string previous="legacy-"+Guid.NewGuid();
            var oldFile=Path.Combine(Application.persistentDataPath,"Adventure",Hash128.Compute(previous)+".1");
            Directory.CreateDirectory(Path.GetDirectoryName(oldFile));
            File.WriteAllText(oldFile,"{\"version\":1,\"revision\":1,\"parts\":5,\"records\":[300,0,0]}");
            var legacy=new AdventureSave(previous);
            File.Delete(oldFile);
            if (legacy.Data.records[0]!=300 || legacy.Data.best.Length!=3 || legacy.Data.sorties.Length!=3 ||
                legacy.Data.received.Length!=0 || legacy.Data.parts!=5) throw new Exception("Legacy save migration");
            app.unfocused=false;
            app.background=false;
            yield return app.Capture(dir,"lobby");
            app.ClickAction("hangar");
            yield return app.Capture(dir,"hangar");
            app.ClickAction("shop");
            yield return app.Capture(dir,"mech-store");
            if (app.offer!=1 || app.store.Enabled || app.hits.Exists(h => h.Id=="previewOrder"))
                throw new Exception("Empty session offered payment");
            yield return app.Tap("catalog","shelf1","shelf2","shelf3","shelf4","shelf0");
            if (!app.catalogOpen || app.hits.Exists(h => h.Id.StartsWith("supply")))
                throw new Exception("Catalog manufactured an offer");
            app.Back();
            yield return new WaitForEndOfFrame();
            app.ClickAction("offer2");
            yield return app.Capture(dir,"mech-armor");
            app.ClickAction("trial");
            yield return app.Capture(dir,"trial");
            if (!app.trial || app.sim.Hero!=2 || app.hero!=0) throw new Exception("Trial changed hero");
            app.ClickAction("pause");
            yield return new WaitForEndOfFrame();
            app.ClickAction("endTrial");
            yield return new WaitForEndOfFrame();
            app.ClickAction("trial");
            app.sim.DebugDeath();
            app.OnStateChanged();
            if (app.page!=Page.Store || app.trial || app.sim!=null || app.progress.runs!=0 ||
                app.progress.parts!=0 || app.HasHero(2)) throw new Exception("Trial persisted");
            app.Back();
            if (app.page!=Page.Hangar) throw new Exception("Trial return route");
            yield return new WaitForEndOfFrame();
            app.ClickAction("back");
            app.hero=2;
            app.StartRun();
            if (app.page!=Page.Store || app.offer!=2 || app.sim!=null) throw new Exception("Locked run");
            app.Back();
            app.hero=0;
            Debug.Log("ADVENTURE_TRIAL_SMOKE_OK");
            yield return new WaitForEndOfFrame();
            app.ClickAction("tools");
            yield return app.Capture(dir,"tools");
            app.ClickAction("index");
            yield return app.Capture(dir,"index");
            app.Back();
            app.Back();
            yield return new WaitForEndOfFrame();
            app.ClickAction("start");
            yield return app.Capture(dir,"start");
            app.ClickAction("pause");
            yield return app.Capture(dir,"pause");
            app.ClickAction("tools");
            yield return new WaitForEndOfFrame();
            app.Back();
            if(app.page!=Page.Pause)throw new Exception("Not paused");
            app.Act("resume");
            app.countdown=0;
            bool cards=false, battle=false, boss=false;
            for (int steps=0;steps<12000 && app.page==Page.Battle;steps++)
            {
                var s=app.sim;
                if(s.State==BattleState.Choosing)
                {
                    if(!cards){ yield return app.Capture(dir,"cards"); cards=true; }
                    app.Choose(0);
                    continue;
                }
                if(s.State==BattleState.Down) {app.EndDown(); break;}
                float t=s.Elapsed*.56f;
                s.Step((new Vector2(240+194*Mathf.Cos(t),145+90*Mathf.Sin(t))-s.Player).normalized);
                if(s.State!=BattleState.Running)app.OnStateChanged();
                if(!battle && s.Elapsed>=96) {yield return app.Capture(dir,"battle");battle=true;}
                if(!boss && s.Elapsed>=124) {yield return app.Capture(dir,"boss");boss=true;}
                if(steps%240==0)yield return null;
            }
            yield return app.Capture(dir,"result");
            if(app.progress.runs!=1 || app.page!=Page.Result)throw new Exception("Broken settlement");
            app.ClickAction("card");
            yield return app.Capture(dir,"card");
            app.Back();
            app.ToLobby();
            app.Act("missions");
            app.Act("claim0");
            var parts=app.progress.parts;
            app.Act("claim0");
            if(parts<50||parts!=app.progress.parts)throw new Exception("Mission reward duplicated");
            app.Act("attack");
            if(app.progress.parts!=parts-50 || app.progress.attack!=1)throw new Exception("upgrade");
            for(int i=0;i<10;i++)
            {
                app.StartRun();
                app.Act("pause");
                app.Act("debug");
                app.Act("debug3");
                if(app.page!=Page.Result || app.progress.runs!=1)throw new Exception("Debug run persisted");
                app.ToLobby();
                yield return null;
            }
            if(FindObjectsOfType<AdventureRoot>().Length!=1) throw new Exception("Duplicate roots");
            app.progress.unlocked=2;
            for(int n=1;n<=2;n++)
            {
                app.stage=app.hero=n;
                app.StartRun();
                for(int i=0;i<1100 && app.Playing;i++)
                {
                    app.sim.Step(new Vector2(Mathf.Cos(i*.013f),Mathf.Sin(i*.013f)));
                    if(app.sim.State==BattleState.Choosing)app.Choose(0);
                }
                yield return app.Capture(dir,"arena"+(n+1));
                app.ToLobby();
            }
            app.StartRun();
            app.Act("pause");
            app.Act("debug2");
            if(app.sim.State!=BattleState.Down)throw new Exception("Missing defeat prompt");
            yield return app.Capture(dir,"down");
            app.ClickAction("finish");
            if(app.page!=Page.Result || app.progress.runs!=1)throw new Exception("Invalid defeat");
            yield return app.Capture(dir,"defeat");
            app.ToLobby();
            yield return app.InspectLeague(dir);
            Debug.Log("ADVENTURE_PLAYER_SMOKE_OK");
            classicPass=true;
            SceneManager.sceneLoaded += LoadFixture;
            SceneManager.LoadScene("Game");
        }

        // Exercise the actual scene and legacy UI, with no sign-in, server, or transaction.
        static void LoadFixture(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= LoadFixture;
            var game=FindObjectOfType<Game>();
            game.enabled=false;
            foreach(var socket in FindObjectsOfType<WebSocketComponent>()) socket.enabled=false;
            foreach(var panel in FindObjectsOfType<PlayerPanel>()) panel.enabled=false;
            var player=Instantiate(Resources.Load<GameObject>("Prefabs/Player")).GetComponent<Player>();
            player.role=PlayerController.GetDefaultRole();
            GameManager.Instance.config=new GameConfig();
            Attach(game,"fixture-"+Guid.NewGuid(),player.role);
            var app=game.GetComponent<AdventureRoot>();
            app.art.Muted=true;
            if (app.classic) app.SetClassic(false);
            var dir = Environment.GetEnvironmentVariable("ADVENTURE_SMOKE_DIR");
            app.StartCoroutine(classicPass ? app.InspectClassic(dir) : Inspect(dir));
        }

        IEnumerator InspectClassic(string dir)
        {
            if (classic) SetClassic(false);
            yield return InspectStore(dir);
            bool redacted=false;
            Application.LogCallback listener=(message,stack,type) => redacted |= message=="[ComboSDK] Web ticket created (redacted)";
            Application.logMessageReceived+=listener;
            Debug.Log("[ComboSDK] Test: CreateGiftCodeTicket success: fixture");
            Application.logMessageReceived-=listener;
            if (!redacted) throw new Exception("Unfiltered SDK ticket log");
            WatchDesktopPanel();
            var overlay=new GameObject("ComboWebView(Clone)");
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!browserOpen || hits.Count!=0) throw new Exception("WebView left adventure buttons active");
            Destroy(overlay);
            yield return null;
            yield return null;
            if (browserOpen) throw new Exception("WebView blocked adventure after close");
            Debug.Log("ADVENTURE_PANEL_SMOKE_OK");
            yield return Capture(dir,"host");
            ClickAction("start");
            yield return new WaitForEndOfFrame();
            ClickAction("pause");
            yield return new WaitForEndOfFrame();
            ClickAction("tools");
            yield return Capture(dir,"toolbox");
            ClickAction("classic");
            yield return Capture(dir,"classic");
            if(!classic || original.alpha!=1 || !original.blocksRaycasts || !returnButton.IsInteractable())throw new Exception("Classic unavailable");
            returnButton.onClick.Invoke();
            if(page!=Page.Pause || classic || original.blocksRaycasts)throw new Exception("Did not return paused");
            var before=sim.Elapsed;
            Act("tools");
            Act("index");
            query="Purchase";
            yield return Capture(dir,"query");
            ClickAction("mod1");
            yield return Capture(dir,"shop");
            var shop=FindObjectOfType<CategoryView>();
            if(!shop || FindObjectsOfType<CategoryItemView>().Length!=6)throw new Exception("Missing shop categories");
            shop.homeBtn.onClick.Invoke();
            yield return null;
            returnButton.onClick.Invoke();
            if(page!=Page.Pause || classic || sim.Elapsed!=before)throw new Exception("Round changed under classic");
            foreach(var index in new[]{4,9})
            {
                OpenModule(index);
                yield return null;
                var view=FindObjectOfType<WebViewParameterView>();
                if(!view || view.webViewType!=(index==4?WebViewType.ANNOUNCEMENT:WebViewType.GIFT))
                    throw new Exception("Incorrect legacy form");
                view.closeBtn.onClick.Invoke();
                yield return null;
                returnButton.onClick.Invoke();
                if(page!=Page.Pause || classic || sim.Elapsed!=before)throw new Exception("Round not paused");
            }
            Debug.Log("ADVENTURE_CLASSIC_SMOKE_OK");
            Application.Quit();
        }

        // The Game fixture has no real login. Only the store boundary is replaced.
        // Neither the SDK nor the network can receive orders from this fixture.
        sealed class StoreFixture : IMechStore
        {
            public bool Enabled => true;
            public bool Busy => false;
            public bool Presenting => false;
            public bool Loading => false;
            public string Status => "仅供验收";
            public int requests, delivered;
            public bool Owned(int h) => h!=0 && delivered==h;
            public bool CanBuy(int h) => requests==0 && !Owned(h);
            public ListProduct Product(int h) => new ListProduct {
                productId=h==1?"limit_01":"limit_06",productName=h==1?"限购商品":"限购6元",price=600
            };
            public void Buy(int h) { requests++; }
            public void Refresh() {}
            public void Tick() {}
            public void Dispose() {}
        }

        IEnumerator InspectStore(string dir)
        {
            var originalStore=store;
            var fixture=new StoreFixture();
            store=fixture;
            yield return new WaitForEndOfFrame();
            ClickAction("shop");
            yield return new WaitForEndOfFrame();
            ClickAction("offer2");
            yield return new WaitForEndOfFrame();
            ClickAction("review");
            yield return Capture(dir,"checkout-fixture");
            ClickAction("back");
            if (fixture.requests!=0 || page!=Page.Store) throw new Exception("Checkout cancel");
            yield return new WaitForEndOfFrame();
            ClickAction("review");
            yield return new WaitForEndOfFrame();
            ClickAction("confirmOrder");
            Act("confirmOrder");
            if (fixture.requests!=1 || HasHero(2)) throw new Exception("Order triggered twice or granted early");
            fixture.delivered=2;
            yield return new WaitForEndOfFrame();
            ClickAction("equip");
            if (page!=Page.Lobby || hero!=2 || HasHero(1) || progress.unlocked!=0)
                throw new Exception("Wrong hero entitlement");
            stage=1;
            StartRun();
            if (sim!=null) throw new Exception("Entitlement bypassed level lock");
            stage=0;
            StartRun();
            if (sim==null || sim.Hero!=2 || sim.Stage!=0) throw new Exception("Equipped hero missing");
            ToLobby();
            hero=0;
            store=originalStore;
            if (HasHero(2)) throw new Exception("Entitlement leaked");
            Debug.Log("ADVENTURE_STORE_FIXTURE_OK");
        }

        // Use actual hit boxes from OnGUI. Test profile, store and rewards in a disposable partition.
        IEnumerator Tap(params string[] names)
        {
            foreach (string name in names)
            {
                yield return new WaitForEndOfFrame();
                ClickAction(name);
            }
        }

        void AutoFight()
        {
            for (int n=0;n<11500;n++)
            {
                if (sim.State==BattleState.Choosing) { Choose(0); continue; }
                if (sim.State!=BattleState.Running) break;
                sim.Step(Vector2.zero);
            }
            OnStateChanged();
        }

        IEnumerator InspectLeague(string dir)
        {
            stage=hero=0;
            progress.unlocked=0;
            yield return Tap("mail");
            yield return Capture(dir,"inbox");
            int parts=progress.parts;
            if (hits.Exists(h=>h.Id=="mailClaim")) throw new Exception("Manufactured mailbox gift");
            yield return Tap("newsTab");
            yield return Capture(dir,"bulletin");
            yield return Tap("baseSupply");
            yield return Capture(dir,"supply");
            yield return Tap("baseRedeem");
            if (progress.parts!=parts || giftPending) throw new Exception("Unauthenticated gift");
            progress.parts += 100;
            yield return Tap("back","back","profile");
            yield return Capture(dir,"profile");
            yield return Tap("baseWardrobe","style1");
            yield return Capture(dir,"wardrobe");
            yield return Tap("wearStyle","buyStyle","looks1","style1","wearStyle","buyStyle","looks2","style1","wearStyle");
            if (progress.parts!=parts || SkinIndex!=1 || FrameIndex!=1 || progress.title!=1)
                throw new Exception("Cosmetic grant");
            yield return Tap("back","baseSupport","baseHelp1");
            yield return Capture(dir,"help");
            yield return Tap("back","back","shop","baseSupport","shop");
            if (page!=Page.Store || storeOrigin!=Page.Lobby) throw new Exception("Help return cycle");
            if (HasHero(1) || HasHero(2)) throw new Exception("Free paid mech");
            yield return Tap("back");
            Debug.Log("ADVENTURE_BASE_SMOKE_OK");
            yield return Tap("start");
            AutoFight();
            if (CanRevive || sim.State!=BattleState.Down) throw new Exception("Unsupported revive");
            yield return Capture(dir,"no-revive");
            Act("revive");
            if (sim.Revived || page!=Page.Battle) throw new Exception("Unsupported revive granted");
            yield return Tap("finish");
            if (page!=Page.Result || CanDouble || progress.recent.id!=runId || progress.recent.revived)
                throw new Exception("Incorrect normal settlement");
            parts=progress.parts;
            Act("double");
            ApplyReward(runId,false);
            if (progress.doubled || progress.parts!=parts) throw new Exception("Unverified reward granted");
            Debug.Log("ADVENTURE_AD_SMOKE_OK");
            yield return Tap("rank");
            yield return Capture(dir,"board-me");
            if (table.rows.Length!=1 || table.me.rank!=0) throw new Exception("Manufactured ranking");
            yield return Tap("rival0");
            yield return Capture(dir,"rival");
            if (hits.Exists(h=>h.Id=="report")) throw new Exception("Self report available");
            yield return Tap("back","back","lobby");
            yield return Capture(dir,"pilot-lobby");
            yield return Tap("rank");
            yield return Capture(dir,"board");
            yield return Tap("tabRank2","rankStart");
            if (page!=Page.Board || sim!=null) throw new Exception("Board bypassed lock");
            yield return Tap("tabRank0","rival0","rivalStart");
            if (!Playing || targetScore<=0) throw new Exception("Rival target");
            ToLobby();
            yield return Tap("daily");
            yield return Capture(dir,"daily");
            int oldBest=progress.records[DailyStage];
            yield return Tap("rank","back","dailyStart");
            if (sim.Stage!=DailyStage || sim.Hero!=DailyHero || sim.MaxHp!=BattleSim.HeroHealth[DailyHero])
                throw new Exception("Daily lineup");
            yield return Capture(dir,"daily-battle");
            yield return Tap("pause");
            Act("debug");
            if (page!=Page.Pause) throw new Exception("Daily debug");
            yield return Tap("resume");
            AutoFight();
            if (CanRevive) throw new Exception("Daily revive");
            if (sim.State==BattleState.Down) EndDown();
            if (page!=Page.Result || !DailyRun || progress.records[DailyStage]!=oldBest ||
                progress.unlocked!=0 || progress.dailyBest!=sim.Score || progress.dailyAttempts!=1 ||
                progress.today.attack!=0 || progress.today.hull!=0 || hero!=0 || stage!=0 || CanDouble)
                throw new Exception("Daily settlement or unlock");
            yield return Capture(dir,"daily-result");
            yield return Tap("card");
            yield return Capture(dir,"daily-card");
            string clipboard=GUIUtility.systemCopyBuffer;
            try
            {
                yield return Tap("socialCopy","socialPaste");
                yield return Capture(dir,"invite");
                yield return Tap("socialCancel","socialSave");
                yield return null;
                yield return new WaitForEndOfFrame();
                var png=GUIUtility.systemCopyBuffer;
                if (!png.EndsWith(".png") || !File.Exists(png)) throw new Exception("PNG save");
                File.Copy(png, Path.Combine(dir,"exported.png"),true);
                yield return Tap("socialShare");
                yield return Capture(dir,"share-options");
                if (hits.Exists(h=>h.Id=="socialSend") || sdk.Sharing) throw new Exception("Unsupported channel");
                yield return Tap("socialCancel","socialCopy","socialPaste","socialStart");
            }
            finally { GUIUtility.systemCopyBuffer=clipboard; }
            if (!Playing || !DailyRun || targetScore!=progress.dailyBest) throw new Exception("Invitation lost");
            ToLobby();
            StartChallenge(DailyStage,123,"2020-01-01");
            if (sim!=null) throw new Exception("Expired day");
            // Simulate a return visit using yesterday's saved data without touching the system clock.
            progress.dailyDate=DateTime.UtcNow.AddHours(8).AddDays(-1).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            progress.today.day=progress.dailyDate;
            RefreshDay();
            RefreshDay();
            if (progress.dailyBest!=0 || progress.dailyAttempts!=0 || progress.today!=null)
                throw new Exception("Rollover");
            yield return Tap("mail");
            yield return Capture(dir,"daily-mail");
            if (hits.Exists(h=>h.Id=="mailClaim")) throw new Exception("Local daily prize offered");
            yield return Tap("back","share","socialBest","socialRecent","socialInvite","back");
            if (page!=Page.Lobby) throw new Exception("Share close");
            progress.doubled=false;
            int beforeReconcile=progress.parts;
            string receipt=Channel.Service + ":double-" + progress.lastRun;
            ApplyParcel(receipt,15,false);
            ApplyParcel(receipt,15,false);
            if (!progress.doubled || progress.parts!=beforeReconcile+15) throw new Exception("Double receipt replay");
            Debug.Log("ADVENTURE_DAILY_SOCIAL_SMOKE_OK");
        }

        void ClickAction(string id)
        {
            foreach(var hit in hits)
                if(hit.Id==id && Pick(hit.Box.center)==id)
                {
                    var r=hit.Box.center*ui.Scale+ui.Offset;
                    var pos=ui.Position(new Vector2(r.x,Screen.height-r.y));
                    DispatchPointer(pos,true,false);
                    if(pressed!=id) throw new Exception("Mismatched input coordinates for "+id);
                    DispatchPointer(pos,false,true);
                    return;
                }
            throw new Exception("Unavailable button "+id);
        }

        IEnumerator Capture(string dir, string id)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,id+".png"),image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            Debug.Log("Smoke screenshot "+id);
        }
    }
}
#endif
