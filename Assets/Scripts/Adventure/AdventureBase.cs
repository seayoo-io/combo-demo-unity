using System;
using System.Collections.Generic;
using Combo;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        readonly Stack<Page> baseParents = new Stack<Page>();
        Role baseRole;
        int baseSession, helpTopic;
        bool accountAvailable, supportAvailable, giftPending;
        string giftText = "";
        float giftDeadline;
        int giftRequest;
        bool CurrentPilot => this && ready && host && GameClient.HasSession &&
            GameClient.SessionVersion == baseSession && baseRole != null &&
            PlayerController.GetPlayer()?.role == baseRole;

        void SetupBase()
        {
            baseSession = GameClient.SessionVersion;
            baseRole = PlayerController.GetPlayer()?.role;
            reloadLetters = true;
            nextBaseCheck = Time.unscaledTime + 60;
            Track(CurrentPilot ? "基地通讯就绪 · 当前角色" : "基地通讯不可用 · 未绑定当前角色");
        }

        void TickBase()
        {
            TickInbox();
            if (giftPending && Time.unscaledTime >= giftDeadline)
            {
                giftPending = false;
                Track("礼包兑换未收到回调，请查看来信");
                if (page == Page.Supply) Tip("暂未收到结果，请先查看来信");
            }
        }

        void OpenBase(Page tab)
        {
            if (!IsBasePage) baseParents.Clear();
            if (baseParents.Contains(tab))
            {
                while (baseParents.Count > 0 && page != tab) BaseBack();
                if (page == Page.News) OpenInbox();
                return;
            }
            baseParents.Push(page);
            Go(tab);
            Track("进入基地 · " + tab);
            switch (tab)
            {
                case Page.Wardrobe: SelectCollection(0); break;
                case Page.News: OpenInbox(); break;
                case Page.Supply: giftText = ""; break;
                case Page.Profile: accountAvailable = CurrentPilot && ComboSDK.IsFeatureAvailable(Feature.SEAYOO_ACCOUNT); break;
                case Page.Support:
                    supportAvailable = CurrentPilot && ComboSDK.IsFeatureAvailable(Feature.CONTACT_SUPPORT);
                    helpTopic = baseParents.Peek() == Page.Supply ? 1 : 0;
                    break;
            }
        }

        void BaseBack()
        {
            if (page == Page.Wardrobe && confirmingStyle) { confirmingStyle = false; return; }
            if (page == Page.Supply) giftText = "";
            Go(baseParents.Count > 0 ? baseParents.Pop() : Page.Lobby);
        }

        void DrawBase()
        {
            switch (page)
            {
                case Page.Profile: DrawPilotProfile(); break;
                case Page.Wardrobe: DrawCollection(); break;
                case Page.News: DrawInbox(); break;
                case Page.Supply: DrawSupplies(); break;
                case Page.Support: DrawHelpDesk(); break;
            }
        }

        bool BaseAction(string id)
        {
            switch (id)
            {
                case "baseAccount":
                    if (!CurrentPilot) { Track("账号管理不可用 · 未绑定当前角色"); Tip("角色已变化，请重新进入"); }
                    else if (accountAvailable)
                    {
                        Track("打开 SDK 账号管理");
#if UNITY_STANDALONE
                        WatchDesktopPanel();
#endif
                        ComboSDK.SeayooAccount.ManageAccount();
                    }
                    else OpenModule(0);
                    break;
                case "baseSupport": OpenBase(Page.Support); break;
                case "baseProfile": OpenBase(Page.Profile); break;
                case "baseWardrobe": OpenBase(Page.Wardrobe); break;
                case "baseSupply": OpenBase(Page.Supply); break;
                case "baseNews": OpenBase(Page.News); break;
                case "baseHelp0": case "baseHelp1": case "baseHelp2": helpTopic = id[id.Length-1]-'0'; break;
                case "baseContact": ContactDesk(); break;
                case "baseRedeem": RedeemSupply(); break;
                default: return CollectionAction(id) || InboxAction(id);
            }
            return true;
        }

        void DrawPilotProfile()
        {
            Panel(32,13,416,244,"驾驶员档案",true);
            DrawIdentity(48,53,hero,SkinIndex,FrameIndex,PilotTitle);
            string server = GameManager.Instance.ServerName ?? baseRole?.serverName;
            ui.Label(319,62,server + "  /  角色 Lv." + baseRole?.roleLevel,11,Aqua,false,207);
            int favorite = -1, most = 0;
            var sorties = progress.sorties;
            if (sorties != null)
                for (int i=0; i<Math.Min(sorties.Length,BattleSim.HeroNames.Length); i++)
                    if (sorties[i] > most) { favorite = i; most = sorties[i]; }
            ui.Label(319,84,"常用机体    " + (favorite < 0 ? "暂无记录" : BattleSim.HeroNames[favorite] + "   × " + most),11);
            ui.Fill(new Rect(217,99,204,1),Blue);
            ui.Label(319,117,BattleSim.StageNames[stage] + "   /   最高 " + progress.records[stage] + " 分",11,Gold);
            ui.Label(319,140,"出击 " + progress.runs + "    通关 " + progress.victories + "    击毁 " + progress.kills,10);
            ui.Label(319,161,"永久强化    火力 +" + progress.attack + "    装甲 +" + progress.hull,10,Ice);
            ui.Label(319,182,"战斗等级仅在当局生效",9,Ice);
            Button("baseWardrobe",48,209,134,31,"成就与外观",1,11,"cup");
            Button("baseAccount",188,209,119,31,accountAvailable ? "账号管理" : "个人中心");
            Button("baseSupport",313,209,119,31,"联系基地");
        }

        void BaseFields()
        {
            if (page != Page.Supply || giftPending) return;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            var style = new GUIStyle(GUI.skin.textField) {
                font=Resources.Load<Font>("Fonts/RoundFonts"), fontSize=Mathf.Max(8,Mathf.RoundToInt(12*ui.Scale)),
                alignment=TextAnchor.MiddleCenter, richText=false
            };
            giftText = GUI.TextField(new Rect(ui.Offset.x+102*ui.Scale, ui.Offset.y+119*ui.Scale,
                276*ui.Scale,27*ui.Scale),giftText,128,style);
            GUI.matrix = matrix;
        }

        void DrawSupplies()
        {
            Panel(59,18,362,234,"基地补给",true);
            ui.Icon("gift",178,68,24);
            ui.Label(256,68,"当前角色   /   礼包码",12,Aqua);
            ui.Label(240,100,"填入礼包码，为当前角色兑换补给",10,Ice);
            BaseFields();
            if (giftPending) ui.Label(240,131,"等待 SDK 返回…",11,Gold);
            Button("baseSupport",102,157,118,28,"兑换帮助");
            Button(giftPending ? null : "baseRedeem",226,157,152,28,"提交兑换",giftPending ? 4 : 1);
            ui.Label(240,201,"实际发放以游戏服或邮件为准",10,Ice);
            Button("baseNews",159,215,162,25,"查看基地来信",0,10,"mail");
        }

        void RedeemSupply()
        {
            if (giftPending) { Track("礼包兑换仍在等待结果"); return; }
            string code = giftText.Trim();
            if (!CurrentPilot) { Track("礼包兑换失败 · 角色已变化"); Tip("角色已变化，请重新进入"); return; }
            if (code.Length == 0) { Track("未填写礼包码"); Tip("请先填入礼包码"); return; }
            Track("提交 SDK 礼包兑换");
            var options = new RedeemGiftCodeOptions {
                RoleId=baseRole.roleId, ServerId=baseRole.serverId, RoleName=baseRole.roleName,
                GiftCode=code, Width=80, Height=85
            };
            int request = ++giftRequest;
            giftText = "";
            giftPending = true;
            giftDeadline = Time.unscaledTime + 60;
            ComboSDK.RedeemGiftCode(options,result =>
            {
                if (!CurrentPilot || request != giftRequest || !giftPending) return;
                giftPending = false;
                bool accepted = result?.IsSuccess == true;
                Track(accepted ? "SDK 礼包兑换成功，等待游戏服发放" : "SDK 礼包兑换失败 · " + result?.Error?.Code);
                if (page == Page.Supply) Tip(accepted ? "请以游戏服发放结果为准" : "兑换未完成，请检查礼包码或稍后重试");
                if (accepted) RefreshParcels();
            });
        }

        static readonly string[] HelpTopics = { "机体未到账", "兑换与来信", "记录与等级" };
        static readonly string[] HelpFirst = {
            "先核对当前角色和区服，再到机体商店刷新权益。",
            "官方兑换结果由游戏服确认，部分奖励将寄至邮箱。",
            "角色等级、永久强化和战斗等级各自独立。"
        };
        static readonly string[] HelpSecond = {
            "付款后请勿重复下单。仍未到账时，请保留订单凭证。",
            "基地零件在来信中领取，测试金币在原邮箱中领取。",
            "试驾和调试局不计入个人纪录、成就或排行榜。"
        };

        void DrawHelpDesk()
        {
            Panel(43,26,394,218,"基地客服",true);
            for (int i=0;i<3;i++) Button("baseHelp"+i,59+i*122,65,118,27,HelpTopics[i],i==helpTopic?3:0,10);
            ui.Label(240,117,HelpFirst[helpTopic],11);
            ui.Label(240,141,HelpSecond[helpTopic],11,Ice);
            ui.Label(240,171,supportAvailable ? "联系客服时附带区服、角色信息和角色等级" : "当前渠道未提供在线客服",10,Aqua);
            bool linkStore = helpTopic == 0 && sim == null;
            Button(linkStore ? "shop" : helpTopic == 1 ? "baseNews" : "baseProfile",65,190,171,32,
                linkStore ? "检查机体商店" : helpTopic == 1 ? "查看基地来信" : "核对驾驶员档案",0,11);
            Button(supportAvailable ? "baseContact" : null,243,190,171,32,
                supportAvailable ? "打开在线客服" : "在线客服不可用",supportAvailable ? 1 : 4);
        }

        void ContactDesk()
        {
            if (!CurrentPilot || !supportAvailable) { Track("客服不可用 · 请核对角色或渠道"); Tip("当前角色无法联系客服"); return; }
            Track("打开 SDK 客服 · " + HelpTopics[helpTopic]);
#if UNITY_STANDALONE
            WatchDesktopPanel();
#endif
            ComboSDK.ContactSupport(new ContactSupportOptions { GameData = new Dictionary<string,string> {
                {"server_id",baseRole.serverId.ToString()},{"role_id",baseRole.roleId},
                {"role_name",baseRole.roleName},{"role_level",baseRole.roleLevel.ToString()}
            }});
        }
    }
}
