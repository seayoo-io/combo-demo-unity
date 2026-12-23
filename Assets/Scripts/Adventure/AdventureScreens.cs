using System;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        void OnGUI()
        {
#if UNITY_STANDALONE
            if (browserOpen) return;
#endif
            if(!Active || (reporter && reporter.show)) return;
            if (page == Page.Supply && UnityEngine.Event.current.type != EventType.Repaint)
            {
                BaseFields();
                return;
            }
            if(page==Page.Index && UnityEngine.Event.current.type!=EventType.Repaint)
            {
                SearchField();
                return;
            }
            if(UnityEngine.Event.current.type!=EventType.Repaint) return;
            ui.Layout();
            hits.Clear();
            var matrix=GUI.matrix;
            var color=GUI.color;
            int depth=GUI.depth;
            GUI.depth=10;
            GUI.matrix=Matrix4x4.identity;
            ui.Fill(new Rect(0,0,Screen.width,Screen.height),Ink);
            GUI.matrix=ui.Matrix;
            var bg=scenes[sim==null?0:sim.Stage+1];
            if(bg) GUI.DrawTexture(Full,bg,ScaleMode.StretchToFill);
            if(sim!=null && page!=Page.Social) art.Draw(sim,SkinIndex);
            if (page==Page.Lobby) Lobby();
            else if (page==Page.Battle) Battle();
            else
            {
                ui.Fill(Full,Ink,.62f);
                if (page==Page.Result) Results();
                else if (page==Page.Social) DrawSocial();
                else if (page==Page.Daily) DrawDaily();
                else if (page==Page.Board) DrawBoard();
                else if (page==Page.Rival || page==Page.Report) DrawRival();
                else if (IsBasePage) DrawBase();
                else if (page==Page.Pause || page==Page.DebugMenu || page==Page.Abandon) PauseMenu();
                else if (page==Page.Tools || page==Page.Logs || page==Page.Index) Tools();
                else if (page==Page.Store || page==Page.Checkout) DrawStore();
                else Station();
            }
            if (sdk.Busy)
            {
                keyboardIndex=-1;
                hits.Clear();
                ui.Fill(Full,Ink,.78f);
                Panel(98,84,284,101,"激励广告");
                ui.Label(240,128,sdk.Status);
                Button("back",178,148,124,26,"放弃并返回");
            }
            if(keyboardIndex>=0 && keyboardIndex<hits.Count)
            {
                var r=hits[keyboardIndex].Box;
                ui.Fill(new Rect(r.x-1,r.y-1,r.width+2,2),Aqua);
                ui.Fill(new Rect(r.x-1,r.yMax-1,r.width+2,2),Aqua);
                ui.Fill(new Rect(r.x-1,r.y,2,r.height),Aqua);
                ui.Fill(new Rect(r.xMax-1,r.y,2,r.height),Aqua);
            }
            if(Time.unscaledTime<noticeEnd && !string.IsNullOrEmpty(notice))
            {
                ui.Plate(new Rect(98,35,284,25),3);
                ui.Label(240,47,notice,10);
            }
            GUI.matrix=matrix;
            GUI.color=color;
            GUI.depth=depth;
        }

        Rect Region(string id,int x,int y,int w,int h)
        {
            var r=new Rect(x,y,w,h);
            if(id!=null)
            {
                hits.Add(new Hit{Box=r, Id=id});
                if (pressed==id) r.y+=2;
            }
            return r;
        }

        void Button(string id,int x,int y,int w,int h,string label,int style=0,int size=11,string icon=null)
        {
            Rect r=Region(id,x,y,w,h);
            if(pressed==id && id!=null) style=3;
            ui.Plate(r,style);
            if(icon!=null) ui.Icon(icon,x+16,r.center.y,18);
            ui.Label(r.center.x+(icon!=null?9:0),r.center.y-1,label,size,style==1?0x552411:style==4?Ice:Snow);
        }

        void Panel(int x,int y,int w,int h,string title,bool back=false)
        {
            ui.Plate(new Rect(x,y,w,h),2);
            ui.Fill(new Rect(x+6,y+28,w-12,1),Blue);
            ui.Label(x+w/2,y+15,title,13,Gold);
            if(back) Button("back",x+w-47,y+4,42,22,"返回",0,9);
        }

        void IconButton(string id,string icon,int x,int y,int s=39)
        {
            Rect r=Region(id,x,y,s,s);
            ui.Plate(r,pressed==id?3:2);
            ui.Icon(icon,r.center.x,r.center.y,s-9);
        }

        void Gauge(int x,int y,int w,int h,float value,int color)
        {
            ui.Fill(new Rect(x,y,w,h),Ink);
            var fill=new Rect(x+1,y+1,Mathf.Round((w-2)*Mathf.Clamp01(value)),h-2);
            if(fill.width>0)
            {
                ui.Fill(fill,color);
                ui.Fill(new Rect(fill.x,fill.y,fill.width,1),Snow,.7f);
            }
        }

        void Arrow(string id,int x,int y,bool left,bool small=false)
        {
            Rect r=Region(id,x-16,y-16,32,32);
            if(small) GUI.color=new Color32(255,205,33,255);
            ui.Icon(left?"left":"right",r.center.x,r.center.y,(small?19:25)-(pressed==id?4:0));
            GUI.color=Color.white;
        }

        void Lobby()
        {
            float t=Time.unscaledTime;
            for(int i=0; i<12; i++)
            {
                float s=Mathf.Sin(t*2.7f+i*4);
                if(s>.58f) ui.Fill(new Rect(247+(i*47)%116,103+(i*13)%23,Mathf.Round(5*s),1),Snow,.72f);
            }
            DrawPilot(hero,236,121,118,t,SkinIndex);
            Arrow("prevHero",149,113,true);
            Arrow("nextHero",327,113,false);
            Region("hangar",180,53,112,122);
            if(!HasHero(hero))
            {
                ui.Plate(new Rect(168,129,144,25));
                ui.Icon("lock",182,141,16);
                ui.Label(248,141,"通关"+BattleSim.StageNames[hero-1]+"解锁",10);
            }

            var avatar=Region("profile",8,6,116,36);
            ui.Plate(new Rect(31,avatar.y+2,93,32));
            ui.Plate(new Rect(8,avatar.y,36,36),2);
            DrawPilot(hero,26,avatar.y+18,29,0,SkinIndex);
            ui.Plate(new Rect(129,9,133,26));
            ui.Label(195,21,"驾驶员  ·  " + roleTitle,10,StyleColors[FrameIndex],false,124);
            ui.Label(83,avatar.y+14,BattleSim.HeroNames[hero]+"  Lv."+(1+progress.attack+progress.hull),11);
            Gauge(51,(int)avatar.y+23,63,6,(1+progress.attack+progress.hull)/11f,Gold);
            Rect parts=Region("hangar",267,9,89,26);
            ui.Plate(parts);
            ui.Icon("parts",280,parts.center.y,23);
            ui.Label(314,parts.center.y-1,progress.parts.ToString(),12);
            ui.Label(345,parts.center.y-1,"+",13,Gold);
            Button("records",361,9,69,26,progress.victories.ToString(),0,11,"gem");
            IconButton("settings","gear",440,5,33);
            IconButton("mail","mail",10,62);
            if (BaseUnread) ui.Fill(new Rect(42,62,8,8),Red);
            IconButton("records","cup",10,106);
            IconButton("missions","gift",10,150);
            for(int n=0;n<3;n++) if(CanClaim(n)) {ui.Fill(new Rect(42,150,8,8),Red);break;}
            Button("shop",367,56,104,33,"机体商店",2,11,"shop");
            Button("daily",367,95,104,33,"每日挑战",1,11,"star");
            Button("rank",367,134,104,33,liveLeague?"排行榜":"个人纪录",0,11,"cup");
            Button("share",367,173,104,33,"战绩分享",0,11,"share");

            if (progress.records[stage]>0)
            {
                var score = Region("bestTarget",161,164,158,24);
                ui.Plate(score,0);
                ui.Label(240,score.center.y-1,"挑战个人纪录  "+progress.records[stage]+" 分",10,Gold);
            }
            ui.Plate(new Rect(156,190,168,26));
            ui.Label(240,202,BattleSim.StageNames[stage],13);
            Arrow("prevStage",173,203,true,true);
            Arrow("nextStage",307,203,false,true);
            bool owned=HasHero(hero);
            bool locked=stage>progress.unlocked;
            Button(owned?"start":"shop",150,218,180,42,!owned?"试驾与解锁":locked?"关卡未解锁":"开始冒险",owned && locked?4:1,19);
            if(owned && !locked)
            {
                ui.Icon("star",171,238,15);
                ui.Icon("star",309,238,15);
            }
            Button("tools",362,226,110,30,"SDK 工具箱",0,11,"tool");
            Button("hangar",10,226,87,30,"机体强化",0,11,"parts");
        }

        void Battle()
        {
            int remain=Mathf.CeilToInt(trial?TrialDuration-sim.Elapsed:sim.Remaining);
            ui.Plate(new Rect(9,6,159,28));
            ui.Plate(new Rect(6,4,32,32),2);
            DrawPilot(sim.Hero,22,20,25,0,SkinIndex);
            ui.Label(57,16,"Lv."+sim.Level,10);
            Gauge(76,11,85,10,sim.Hp/(float)sim.MaxHp,0x4CE938);
            Gauge(43,24,118,5,sim.Xp/(float)sim.NextXp,Aqua);
            ui.Plate(new Rect(201,6,78,24));
            ui.Label(240,17,(remain/60).ToString("00")+":"+(remain%60).ToString("00"),13,remain<15?Red:Snow);
            Button(null,371,6,66,24,sim.Kills.ToString(),0,11,"skull");
            if(sim.Combo>=3) ui.Label(404,39,sim.Combo+" 连击",11,Gold);
            if (sim.Boss!=null)
            {
                int y=sim.Player.y<68 && sim.Player.x>138 && sim.Player.x<342 ? 205 : 33;
                ui.Plate(new Rect(159,y,162,17));
                ui.Label(189,y+8,BattleSim.BossNames[sim.Stage],9);
                Gauge(215,y+5,99,7,sim.Boss.Hp/(float)sim.Boss.MaxHp,Red);
            }
            if(trial) ui.Label(55,46,"机体试驾",10,Gold);
            else if(DailyRun) ui.Label(55,46,"每日挑战",10,Gold);
            else if(sim.IsDebug) ui.Label(55,46,"调试局",10,Gold);
            if (targetScore>0) ui.Label(312,18,"目标 "+targetScore,9,Gold);
            int slot=0;
            for(int i=7;i>=0;i--) if(sim.Skills[i]>0)
            {
                int x=454-slot++*30;
                if(sim.Player.y>213 && Mathf.Abs(sim.Player.x-x)<33) continue;
                ui.Plate(new Rect(x-13,235,27,27),2);
                ui.Icon(SkillIds[i],x,248,20);
                ui.Fill(new Rect(x+4,252,10,11),Ink);
                ui.Label(x+9,257,sim.Skills[i].ToString(),9);
            }

            if(sim.State==BattleState.Choosing) { Cards(); return; }
            if(sim.State==BattleState.Down)
            {
                ui.Fill(Full,Ink,.64f);
                Panel(94,65,292,136,"机体损毁");
                ui.Label(240,118,CanRevive?"观看广告，恢复一半生命并获得 3 秒保护":"本局击毁 "+sim.Kills+"    ·    得分 "+sim.Score,11);
                if(CanRevive) Button("revive",112,145,123,32,"广告复活",1);
                Button("finish",CanRevive?244:178,145,124,32,"结束战斗",CanRevive?0:1);
                ui.Label(240,188,DailyRun?"公平挑战无法复活":sdk.Status,9,Ice);
                return;
            }
            if (page!=Page.Battle) return;
            IconButton("pause","pause",444,5,30);
            var origin=dragging ? stickOrigin : new Vector2(48,219);
            GUI.color=new Color(1,1,1,(sim.Player-origin).sqrMagnitude<2601?.19f:.52f);
            ui.Icon("pad",origin.x,origin.y,70);
            ui.Icon("knob",origin.x+stick.x*21,origin.y+stick.y*21,27);
            GUI.color=Color.white;
            if(countdown>0) ui.Label(240,115,Mathf.CeilToInt(countdown).ToString(),32,Gold);
            else if(sim.Elapsed<4)
            {
                ui.Plate(new Rect(116,215,248,24));
                ui.Label(240,226,Application.isMobilePlatform ? "拖动摇杆移动 · 自动攻击 · 收集晶体" : "WASD 或拖动移动 · 自动攻击 · 收集晶体",10);
            }
        }

        void Cards()
        {
            ui.Fill(Full,Ink,.65f);
            ui.Label(240,42,"机体升级   Lv."+sim.Level,18,Gold);
            ui.Label(240,65,"选择一项强化",11);
            int count=sim.Choices.Count;
            for(int i=0;i<count;i++)
            {
                int n=sim.Choices[i], x=240-count*74+4+i*148;
                Rect r=Region("pick"+i,x,84,140,128);
                ui.Plate(r,pressed=="pick"+i?3:2);
                ui.Plate(new Rect(x+49,97,42,42),3);
                ui.Icon(SkillIds[n],x+70,118,32);
                ui.Label(x+70,154,BattleSim.SkillNames[n],13);
                ui.Label(x+70,173,BattleSim.SkillDescriptions[n],9,Ice);
                ui.Label(x+70,193,"Lv."+sim.Skills[n]+"  >  "+(sim.Skills[n]+1),10,Gold);
            }
            if(!Application.isMobilePlatform)ui.Label(240,233,"点击卡片或按对应数字键",10,Ice);
        }
    }
}
