using System;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        string query="";
        int scroll;
        bool capturing;
        bool CanClaim(int n) => progress.Goal(n)>=ProgressData.Targets[n] && (progress.claimed & (1<<n))==0;
        bool ClassicDefault => PlayerPrefs.GetInt(Pref+"classic")==1;

        void Station()
        {
            switch(page)
            {
                case Page.Guide:
                    Panel(65,28,350,212,"基地来信",true);
                    ui.Icon("mail",240,83,34);
                    ui.Label(240,117,"驾驶员，欢迎来到晨光基地！",13);
                    ui.Label(240,143,"拖动或使用方向键移动，武器会自动瞄准。",11,Ice);
                    ui.Label(240,163,"拾取晶体升级，躲开红色子弹和地面预警。",11,Ice);
                    ui.Label(240,183,"坚持 120 秒，再用 60 秒击败首领。",11,Ice);
                    Button("start",178,201,124,29,"开始冒险",1);
                    break;
                case Page.Records:
                    Panel(54,26,372,215,"冒险纪录",true);
                    ui.Label(240,76,"总场次 "+progress.runs+"      胜利 "+progress.victories+"      击毁 "+progress.kills+"      最高连击 "+progress.longest,11,Ice);
                    for(int i=0;i<3;i++)
                    {
                        int y=105+i*34;
                        ui.Plate(new Rect(76,y-13,328,27),i==stage?3:0);
                        ui.Icon(i<=progress.unlocked?"cup":"lock",94,y,18);
                        ui.Label(154,y,BattleSim.StageNames[i],12);
                        ui.Label(263,y,"最佳  "+progress.records[i],10,Gold);
                        ui.Label(364,y,i<progress.unlocked?"已通关":i==progress.unlocked?"挑战中":"未解锁",10);
                    }
                    Button("rank",80,202,150,28,liveLeague?"排行榜与挑战":"个人挑战");
                    Button("missions",249,202,150,28,"查看任务");
                    break;
                case Page.Missions:
                    Panel(48,28,384,213,"基地任务",true);
                    for(int i=0;i<3;i++)
                    {
                        int y=89+i*42;
                        bool claimed=(progress.claimed & (1<<i))!=0;
                        ui.Label(124,y-6,i==0?"首次完成对局":i==1?"累计击毁敌机":"赢得三次胜利",11);
                        int goal=ProgressData.Targets[i];
                        Gauge(73,y+5,103,6,progress.Goal(i)/(float)goal,Aqua);
                        ui.Label(205,y,Math.Min(goal,progress.Goal(i))+"/"+goal,10,Ice);
                        ui.Icon("parts",257,y,21);
                        ui.Label(287,y,"+"+ProgressData.Prizes[i],11,Gold);
                        Button(CanClaim(i)?"claim"+i:null,321,y-14,85,28,claimed?"已领取":CanClaim(i)?"领奖":"进行中",CanClaim(i)?1:4);
                    }
                    Button("gift",80,203,145,28,"兑换补给",0,11,"gift");
                    Button("hangar",255,203,145,28,"前往强化",0,11,"parts");
                    break;
                case Page.Hangar:
                    Panel(30,15,420,240,"机体强化",true);
                    DrawPilot(hero,126,111,92,Time.unscaledTime,SkinIndex);
                    Arrow("prevHero",57,112,true);
                    Arrow("nextHero",195,112,false);
                    ui.Label(126,176,BattleSim.HeroNames[hero],15,Gold);
                    ui.Label(126,196,HeroNotes[hero],10,Ice);
                    Button("shop",54,209,144,29,HasHero(hero)?"机体商店":"试驾与解锁",HasHero(hero)?0:1,11,"shop");
                    ui.Icon("parts",268,61,21);
                    ui.Label(334,61,"零件  "+progress.parts,12,Gold);
                    for(int i=0;i<2;i++)
                    {
                        int y=86+70*i;
                        int v=i==0?progress.attack:progress.hull;
                        ui.Label(276,y+4,(i==0?"攻击":"生命")+"   +"+v*4+"%",12);
                        for(int a=0;a<5;a++)ui.Fill(new Rect(230+a*19,y+19,16,7),a<v?Gold:Blue);
                        Button(v<5?(i==0?"attack":"hull"):null,334,y-1,94,29,v==5?"已满级":(v+1)*50+" 升级",v<5&&progress.parts>=(v+1)*50?1:4,10);
                    }
                    Button("baseWardrobe",228,209,96,29,"涂装与称号");
                    Button("missions",331,209,96,29,"获取零件");
                    break;
                case Page.Settings:
                    Panel(56,20,368,230,"设置",true);
                    Button("sound",77,61,157,29,"声音  "+(art.Muted?"关":"开"));
                    Button("damage",246,61,157,29,"伤害数字  "+(art.ShowDamage?"开":"关"));
                    Button("default",77,98,326,29,"登录后首屏    "+(ClassicDefault?"经典测试面板":"冒险大厅"));
                    if(!HasBattle)
                    {
                        Button("reset",77,135,157,29,"重置冒险进度",5);
                        Button("guide",246,135,157,29,"操作指南");
                    }
                    else ui.Label(240,149,BattleSim.StageNames[sim.Stage]+"   /   "+BattleSim.HeroNames[sim.Hero],11,Ice);
                    Button("tools",77,172,157,29,"SDK 工具箱");
                    if(save.Dirty) Button("retry",246,172,157,29,"重试存档",1);
                    else Button("sdkSettings",246,172,157,29,"账号与 SDK 设置");
                    ui.Label(158,224,"当前角色   "+roleTitle,10,Ice,false,154);
                    if (!HasBattle) Button("baseSupport",246,210,157,27,"帮助与客服");
                    else ui.Label(324,224,"战斗暂停中",10,Aqua);
                    break;
                case Page.Reset:
                    Panel(93,75,294,120,"重置冒险进度");
                    ui.Label(240,116,"清除战绩、强化、外观和零件？",11);
                    ui.Label(240,136,"已领补给不能重复领取",10,Gold);
                    Button("back",111,150,120,28,"取消");
                    Button("erase",249,150,120,28,"确认清除",5);
                    break;
            }
        }

        void PauseMenu()
        {
            if (trial)
            {
                Panel(88,72,304,123,"机体试驾");
                ui.Label(240,126,"试驾不消耗零件，也不计入战绩",11,Ice);
                Button("resume",108,150,123,29,"继续试驾",1);
                Button("endTrial",249,150,123,29,"返回商店");
                return;
            }
            if(page==Page.Abandon)
            {
                Panel(88,72,304,123,"放弃本局？");
                ui.Label(240,126,"本局成绩和零件将不会保存",11,Ice);
                Button("back",108,150,123,29,"取消");
                Button("lobby",249,150,123,29,"放弃战斗",5);
                return;
            }
            if(page==Page.DebugMenu)
            {
                Panel(75,53,330,164,"战斗调试",true);
                ui.Label(240,104,"使用后本局不保存进度、不自动上报",11,Ice);
                Button("debug0",96,124,138,29,"立即升级");
                Button("debug1",246,124,138,29,"召唤首领");
                Button("debug2",96,164,138,29,"立即死亡");
                Button("debug3",246,164,138,29,"立即胜利");
                return;
            }
            Panel(85,36,310,199,"战斗暂停");
            ui.Label(240,86,BattleSim.StageNames[sim.Stage]+"   /   Lv."+sim.Level+"   /   "+sim.Kills+" 击毁",11,Ice);
            Button("resume",106,104,268,33,"继续战斗",1,14);
            Button("settings",106,146,129,29,"设置");
            Button("tools",245,146,129,29,"SDK 工具箱");
            if (!DailyRun) Button("debug",106,185,129,29,"战斗调试");
            else ui.Label(170,199,"每日挑战 · 公平模式",10,Aqua);
            Button("abandon",245,185,129,29,"放弃本局",5);
        }

        void SearchField()
        {
            GUI.matrix=Matrix4x4.identity;
            var style=new GUIStyle(GUI.skin.textField){font=Resources.Load<Font>("Fonts/RoundFonts"),
                fontSize=Mathf.RoundToInt(11*ui.Scale),alignment=TextAnchor.MiddleLeft};
            query=GUI.TextField(new Rect(ui.Offset.x+64*ui.Scale,ui.Offset.y+44*ui.Scale,352*ui.Scale,21*ui.Scale),query,36,style);
        }

        void Tools()
        {
            if(page==Page.Logs)
            {
                Panel(35,15,410,240,"本次操作",true);
                int end=Mathf.Max(0,log.Count-scroll);
                for(int n=end-1;n>=Math.Max(0,end-9);n--) ui.Label(240,60+(end-n-1)*17,log[n],10,Ice);
                Button("older",66,215,102,27,"较早");
                Button("copy",189,215,102,27,"复制记录");
                Button("newer",312,215,102,27,"较新");
                return;
            }
            if(page==Page.Index)
            {
                Panel(42,7,396,256,"搜索功能或 API",true);
                SearchField();
                GUI.matrix=ui.Matrix;
                int n=0;
                for(int i=0;i<Modules.Length;i++)
                {
                    if((Modules[i]+" "+Keywords[i]).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                    Button("mod"+i,64+n%3*120,76+n/3*34,112,28,Modules[i],0,10);
                    n++;
                }
                if(n==0) ui.Label(240,136,"没有匹配的功能",12);
                return;
            }
            Panel(46,21,388,228,"SDK 工具箱",true);
            ui.Label(240,67,"保留原测试面板与独立参数输入",11,Ice);
            Button("classic",67,84,346,34,"打开经典测试面板",1,14);
            Button("index",67,127,166,30,"功能与 API 索引");
            Button("logs",247,127,166,30,"本次操作");
            Button("mod11",67,166,166,30,"API 状态检测");
            var m=GameManager.Instance;
            Button("config",247,166,166,30,m.sdkConfig!=null?"发行配置已就绪":m.IsSDKConfigLoading?"正在加载发行配置":"重试发行配置");
            ui.Label(240,222,HasBattle?"原测试面板可切换角色或登出，切换后本局结束":"登录前测试保留在原登录页",10,Gold);
        }

        void Results()
        {
            bool win = sim.State==BattleState.Won;
            bool next = !DailyRun && win && !sim.IsDebug && sim.Stage<2 && progress.unlocked>sim.Stage;
            string title = sim.IsDebug ? "调试结算" : win ? "冒险胜利" :
                sim.State==BattleState.Timeout ? "时间耗尽" : "冒险结束";
            Panel(28,7,424,256,DailyRun ? "每日挑战  /  "+title : title);
            DrawPilot(sim.Hero,115,92,90,Time.unscaledTime,SkinIndex);
            ui.Label(115,150,BattleSim.StageNames[sim.Stage]+"  /  "+BattleSim.HeroNames[sim.Hero],11,Ice);
            ui.Label(312,56,sim.Score+" 分",19,Gold);
            ui.Label(312,80,"击毁 "+sim.Kills+"   连击 "+sim.BestCombo+"   存活 "+(int)sim.Elapsed+" 秒",11);
            int gain = sim.Score - previousBest;
            string best = gain>0 ? "新纪录  +"+gain : "最佳 "+previousBest;
            string goal = targetScore==0 ? "" : sim.Score>targetScore ? "   已超越 "+targetScore : "   超越目标还差 "+(targetScore-sim.Score+1);
            ui.Label(312,100,sim.IsDebug ? "调试局不计入战绩" : best + goal,10,Aqua);
            ui.Label(312,120,rankingNote,10,Ice);
            int cost = (Math.Min(progress.attack,progress.hull)+1)*50;
            string hint = cost>250 ? "强化已满" : cost>progress.parts ? "强化还差 "+(cost-progress.parts) : "可强化";
            ui.Label(312,142,sim.IsDebug ? "本局无奖励" :
                "零件 +"+sim.Parts*(progress.doubled?2:1)+"   持有 "+progress.parts+"   "+hint,11,Gold);
            Button("rank",47,164,136,29,liveLeague?"排行榜":"个人纪录",0,11,"cup");
            bool tasks = CanClaim(0) || CanClaim(1) || CanClaim(2);
            Button("endHangar",187,164,103,29,"前往强化",0,10);
            if (CanDouble) Button("double",294,164,139,29,"看广告双倍 +"+sim.Parts,2,10);
            else if (liveLeague && !sim.IsDebug && !submitted && !submitting && (!DailyRun || runDay==dayKey))
                Button("retrySubmit",294,164,139,29,"重新提交",2);
            else if (sdk.CanReport) Button("sendRound",294,164,139,29,"上报本局",0,11);
            else ui.Label(364,178,sim.IsDebug ? "调试模式" : progress.doubled ? "已领取双倍零件" :
                next ? "下一关已开放" : "本局已结算",10,Ice);
            string reminder = DailyRun ? "每日挑战按最高分结算，次日到基地通讯查收奖励" :
                sim.IsDebug ? "本局成绩仅供调试" : next ? "已解锁下一关与新机体，回大厅可切换" :
                tasks ? "有任务奖励待领取，可到基地任务查看" : "前往机库可强化机体或更换涂装";
            if (!liveLeague && DailyRun) reminder="今日挑战仅记录个人成绩";
            if (sim.IsDebug || sdk.ReportRequested) reminder = sdk.ReportPreview;
            ui.Label(240,205,string.IsNullOrEmpty(sdk.Status)?reminder:sdk.Status,9,Ice);
            Button("lobby",47,218,88,31,"回大厅");
            Button("card",139,218,92,31,"战绩卡",0,11,"share");
            Button(DailyRun?"dailyStart":"start",235,218,96,31,"再来一局",next?0:1);
            if (next) Button("next",335,218,98,31,"下一关",1);
            else Button("endMissions",335,218,98,31,tasks?"任务领奖":"基地任务",tasks?2:0);
        }
    }
}
