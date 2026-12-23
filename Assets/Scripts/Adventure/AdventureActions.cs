using System;
using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        void Act(string id)
        {
            if(capturing || reporting || store?.Busy==true || (sdk.Busy && id!="back")) return;
            if (CatalogAction(id) || BaseAction(id) || SocialAction(id) || LeagueAction(id)) return;
            if(id.StartsWith("mod",StringComparison.Ordinal)){OpenModule(int.Parse(id.Substring(3)));return;}
            switch(id)
            {
                case "bestTarget": StartChallenge(stage,progress.records[stage],"");break;
                case "start": StartRun(); break;
                case "next": stage++; StartRun(); break;
                case "back": Back(); break;
                case "profile": OpenBase(Page.Profile); break;
                case "mail": OpenBase(Page.News);break;
                case "shop": OpenStore();break;
                case "offer1": case "offer2": offer=id[5]-'0';break;
                case "refresh": store.Refresh();break;
                case "equip": Equip();break;
                case "review": ReviewPurchase();break;
                case "confirmOrder": ConfirmPurchase();break;
                case "trial": StartTrial();break;
                case "endTrial": EndTrial();break;
                case "gift": OpenBase(Page.Supply);break;
                case "share": OpenSocial(null);break;
                case "sdkSettings": OpenModule(13);break;
                case "prevHero": hero=(hero+2)%3;break;
                case "nextHero": hero=(hero+1)%3;break;
                case "prevStage": stage=(stage+2)%3;break;
                case "nextStage": stage=(stage+1)%3;break;
                case "hangar": Go(Page.Hangar);break;
                case "guide": Go(Page.Guide);break;
                case "records": Go(Page.Records);break;
                case "missions": Go(Page.Missions);break;
                case "claim0": case "claim1": case "claim2":
                    int n=id[5]-'0';
                    if(!CanClaim(n)) return;
                    progress.claimed |= 1<<n;
                    progress.parts += ProgressData.Prizes[n];
                    Track("领取任务奖励 "+(n+1));
                    Tip(save.Save()?"获得 "+ProgressData.Prizes[n]+" 零件":save.Error);
                    break;
                case "hull": case "attack":
                    int level=id=="attack"?progress.attack:progress.hull;
                    int cost=(level+1)*50;
                    if(level>=5)return;
                    if(progress.parts<cost){Tip("零件不足，完成对局和任务可获得零件");return;}
                    progress.parts-=cost;
                    if(id=="attack")progress.attack++;else progress.hull++;
                    Track("强化机体 "+id+" Lv."+(level+1));
                    Tip(save.Save()?"机体强化成功":save.Error);
                    break;
                case "settings": Go(Page.Settings);break;
                case "reset": Go(Page.Reset);break;
                case "erase":
                    hero=stage=0;
                    save.Reset();
                    Go(Page.Settings);
                    Track("重置本地冒险进度");
                    Tip(string.IsNullOrEmpty(save.Error)?"已重置":save.Error);
                    break;
                case "retry": Tip(save.Save()?"进度已保存":save.Error); break;
                case "damage":
                    art.ShowDamage=!art.ShowDamage;
                    SetPref("damage",art.ShowDamage);
                    break;
                case "sound":
                    art.Muted=!art.Muted;
                    SetPref("mute",art.Muted);
                    break;
                case "default": SetPref("classic",!ClassicDefault);break;
                case "tools": Go(Page.Tools);break;
                case "classic": SetClassic(true);break;
                case "index": query=""; Go(Page.Index);break;
                case "logs": scroll=0; Go(Page.Logs);break;
                case "copy": GUIUtility.systemCopyBuffer=string.Join("\n",log);Tip("已复制本次操作");break;
                case "older": if(scroll+9<log.Count) scroll+=9;break;
                case "newer": scroll=Math.Max(0,scroll-9);break;
                case "config":
                    if(GameManager.Instance.sdkConfig==null)GameManager.Instance.RetrySDKConfig();
                    else Tip("已加载 "+GameManager.Instance.sdkConfig.domains.Count+" 个模块");
                    break;
                case "pause": Go(Page.Pause);break;
                case "resume": Resume();break;
                case "abandon": Go(Page.Abandon);break;
                case "pick0": case "pick1": case "pick2":
                    if(Time.unscaledTime>=stateUntil) Choose(id[4]-'0');
                    break;
                case "debug": if (!DailyRun) Go(Page.DebugMenu);break;
                case "debug0": case "debug1": case "debug2": case "debug3":
                    if (DailyRun) return;
                    Go(Page.Battle);
                    Track("战斗调试 "+id);
                    if(id=="debug0")sim.DebugLevel();
                    if(id=="debug1")sim.DebugBoss();
                    if(id=="debug2")sim.DebugDeath();
                    if(id=="debug3")sim.DebugWin();
                    OnStateChanged();
                    break;
                case "finish": EndDown();break;
                case "revive": WatchAd(true); break;
                case "double": WatchAd(false); break;
                case "sendRound":
                    if (page==Page.Result && sdk.CanReport) sdk.SendReport();
                    break;
                case "card": OpenSocial(currentRun);break;
                case "endMissions": ToLobby();Go(Page.Missions);break;
                case "lobby": ToLobby();break;
                case "endHangar": ToLobby();Go(Page.Hangar);break;
            }
        }

        void SetPref(string key,bool value)
        {
            PlayerPrefs.SetInt(Pref+key,value?1:0);
            PlayerPrefs.Save();
        }
    }
}
