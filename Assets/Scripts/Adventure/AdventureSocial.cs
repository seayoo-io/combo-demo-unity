using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        enum CardSource { Best, Recent, Current, Invite }
        enum SocialView { Card, Channels, Challenge }
        CardSource cardSource;
        SocialView socialView;
        RunRecord cardRun, resultRecord;
        SocialChallenge invitation;
        bool cardDebug, invitationFromPaste, cardHasChannels;
        int cardStage, cardScore;

        bool DailyResult => !string.IsNullOrEmpty(resultRecord?.day);
        int ShareStage => resultRecord?.stage ?? stage;
        RunRecord BestCard => DailyResult ? progress.today : progress.best?[ShareStage];
        int BestPoints => DailyResult ? progress.dailyBest : progress.records[ShareStage];
        bool HasBestCard => DailyResult ? resultRecord.day == dayKey && HasRecord(progress.today) :
            BestPoints > 0 || HasRecord(BestCard);
        string CardDay => InviteOnly ? resultRecord?.day : cardRun?.day;
        bool DailyCard => !string.IsNullOrEmpty(CardDay);
        bool ExpiredCard => DailyCard && CardDay != dayKey;
        bool InviteOnly => cardSource == CardSource.Invite;
        bool HasRecord(RunRecord record) => record != null && !string.IsNullOrEmpty(record.id) &&
            record.stage >= 0 && record.stage < BattleSim.StageNames.Length &&
            record.hero >= 0 && record.hero < BattleSim.HeroNames.Length;

        void OpenSocial(RunRecord record)
        {
            resultRecord = record;
            SelectCard(record != null ? CardSource.Current : HasBestCard ? CardSource.Best : CardSource.Invite);
        }

        void SelectCard(CardSource source)
        {
            // Query native targets when a card is opened, never in OnGUI.
            cardHasChannels = sdk.CanShare;
            cardSource = source;
            cardRun = source == CardSource.Current ? resultRecord : source == CardSource.Recent ? progress.recent :
                source == CardSource.Best ? BestCard : null;
            cardDebug = source == CardSource.Current && sim != null && sim.IsDebug;
            // Older saves have a score but no run details. Do not invent a hero or a result.
            if (source == CardSource.Best && (!HasRecord(cardRun) || cardRun.stage != ShareStage ||
                cardRun.score != BestPoints))
                cardRun = null;
            cardStage = cardRun?.stage ?? ShareStage;
            cardScore = cardRun?.score ?? (InviteOnly ? 0 : BestPoints);
            LoadArt(cardStage + 1);
            socialView = SocialView.Card;
            Go(Page.Social);
            Track("战绩分享 " + source + (cardDebug ? " 调试" : ""));
        }

        string SocialText()
        {
            var area = BattleSim.StageNames[cardStage];
            var lead = "Combo Adventure · " + (DailyCard ? "每日挑战 " + CardDay + " · " : "") + area + "\n";
            var score = cardRun != null ? "我用" + BattleSim.HeroNames[cardRun.hero] + "拿到 " + cardScore + " 分" :
                "我的纪录是 " + cardScore + " 分";
            if (cardDebug) return lead + "调试战绩 · " + score + "，不参与排名。";
            string text = InviteOnly ? "一起挑战首领，看看谁能坚持到最后！" : score + "，你能超过我吗？";
            if (ExpiredCard) return lead + (InviteOnly ? "" : score + "。") + "本期挑战已结束。";
            return lead + text + "\n" + new SocialChallenge(cardStage, cardScore, CardDay).Link;
        }

        void DrawSocial()
        {
            if (socialView == SocialView.Challenge) { DrawInvitation(); return; }
            if (socialView == SocialView.Channels) { DrawLocalChannels(); return; }
            DrawScoreCard();
            if (capturing) return;
            bool best = HasBestCard;
            bool recent = HasRecord(progress.recent);
            Button(best ? "socialBest" : null,28,9,87,26,DailyResult ? "今日最佳" : "本关最佳",!best ? 4 : cardSource == CardSource.Best ? 3 : 0,10);
            Button(recent ? "socialRecent" : null,119,9,87,26,"最近一局",!recent ? 4 : cardSource == CardSource.Recent ? 3 : 0,10);
            if (resultRecord != null)
                Button("socialCurrent",210,9,76,26,"本局",cardSource == CardSource.Current ? 3 : 0,10);
            Button("socialInvite",resultRecord == null ? 210 : 290,9,resultRecord == null ? 171 : 91,26,
                "邀请好友",InviteOnly ? 3 : 0,10);
            Button("back",390,9,62,26,"返回",0,10);
            string hint = cardDebug ? "调试局仅供展示，无法生成挑战邀请" :
                ExpiredCard ? "本期已结束，可复制战绩或保存图片" :
                "复制邀请发给好友，对方可在此粘贴并预览同关挑战";
            ui.Label(240,215,hint,10,Ice);
            Button("socialPaste",28,229,95,30,"粘贴邀请",0,10,"mail");
            Button("socialSave",127,229,95,30,"保存图片",0,10);
            Button("socialCopy",226,229,95,30,cardDebug || ExpiredCard ? "复制战绩" : "复制邀请",2,10);
            Button("socialShare",325,229,127,30,cardHasChannels ? "渠道分享" : "分享方式",1);
        }

        void DrawScoreCard()
        {
            int accent = cardDebug ? Red : StyleColors[FrameIndex];
            ui.Plate(new Rect(28,41,424,161),2);
            var preview = new Rect(35,48,148,147);
            ui.Fill(preview,Ink);
            var background = scenes[cardStage + 1];
            if (background) GUI.DrawTexture(preview,background,ScaleMode.ScaleAndCrop);
            ui.Fill(preview,Ink,.42f);
            for (int i=0;i<4;i++)
            {
                int x = i%2, y = i/2;
                ui.Fill(new Rect(35+x*124,48+y*144,24,3),accent);
                ui.Fill(new Rect(35+x*145,48+y*123,3,24),accent);
            }
            string pilot = null;
            if (cardRun != null || InviteOnly)
            {
                int choice = cardRun?.hero ?? resultRecord?.hero ?? hero;
                DrawPilot(choice,109,112,90,0,SkinIndex);
                pilot = BattleSim.HeroNames[choice];
            }
            else ui.Icon("cup",109,115,51);
            ui.Fill(new Rect(41,161,136,26),Ink,.91f);
            ui.Label(109,174,pilot == null ? "个人纪录" : pilot + "  ·  " + PilotTitle,10,accent,false,131);
            ui.Label(315,65,"COMBO    ADVENTURE",14,Gold,true);
            ui.Fill(new Rect(197,79,235,1),Blue);
            ui.Label(315,94,BattleSim.StageNames[cardStage]+"   /   "+
                (cardDebug ? "调试局" : DailyCard ? "每日挑战  "+CardDay :
                 InviteOnly ? "好友挑战" : cardSource == CardSource.Best ? "本关最佳" :
                 cardSource == CardSource.Current ? "本局战绩" : "最近一局"),11,cardDebug ? Red : Snow);
            ui.Label(315,122,InviteOnly ? "一起来挑战" : cardScore+" 分",23,Aqua,true);
            if (cardRun != null)
            {
                ui.Label(315,149,"击毁 "+cardRun.kills+"     连击 "+cardRun.combo+"     "+cardRun.seconds+" 秒",11);
                string outcome = cardRun.outcome == "Won" ? "通关" : cardRun.outcome == "Timeout" ? "超时" : "损毁";
                ui.Label(315,177,cardDebug ? "调试战绩  /  不计排名" :
                    outcome+"   ·   "+(cardRun.revived ? "复活一次" : "未复活")+
                    (cardRun.rank > 0 ? "   ·   结算时第 "+cardRun.rank+" 名" : ""),10,cardDebug ? Red : Ice);
            }
            else
            {
                ui.Label(315,152,InviteOnly ? "迎击首领，守住基地" : "能超过我的纪录吗？",12);
                ui.Label(315,177,"好友挑战   /   第 "+(cardStage+1)+" 关",10,Ice);
            }
        }

        void DrawLocalChannels()
        {
            Panel(57,38,366,194,"分享方式",true);
            ui.Icon("mail",103,110,43);
            ui.Label(271,94,BattleSim.StageNames[cardStage]+"  ·  "+
                (InviteOnly ? "好友邀请" : (cardDebug ? "调试 " : "")+cardScore+" 分"),14,Aqua);
            ui.Label(271,119,"当前 SDK 未提供可用分享渠道",10,Ice);
            ui.Label(240,151,"保存战绩卡或复制文案，可通过其他应用分享",10);
            Button("socialCancel",74,180,96,31,"取消");
            Button("socialCopy",179,180,96,31,"复制文案",2);
            Button("socialSave",284,180,122,31,"保存图片",1);
        }

        void TickSocial()
        {
            if (!Active || Suspended || page != Page.Lobby || sdk.Busy || store?.Busy == true ||
                (reporter && reporter.show) || !DeepLinkHandler.Instance) return;
            var pending = DeepLinkHandler.Instance.TakeChallenge();
            if (pending == null) return;
            resultRecord = null;
            ShowInvitation(pending,false);
        }

        void ShowInvitation(SocialChallenge value, bool fromPaste)
        {
            invitation = value;
            invitationFromPaste = fromPaste;
            socialView = SocialView.Challenge;
            Go(Page.Social);
            Track("预览好友挑战 第 "+(value.Stage+1)+" 关");
        }

        string ChallengeProblem()
        {
            if (invitation.Day.Length > 0)
                return invitation.Day != dayKey || invitation.Stage != DailyStage ? "不在今日挑战范围内" : "";
            return invitation.Stage > progress.unlocked ? "先通关 "+BattleSim.StageNames[invitation.Stage-1]+" 解锁" : "";
        }

        void DrawInvitation()
        {
            bool daily = invitation.Day.Length > 0;
            var issue = ChallengeProblem();
            int best = daily ? progress.dailyBest : progress.records[invitation.Stage];
            int target = invitation.Score;
            Panel(56,25,368,220,daily ? "好友邀请  /  每日挑战" : "好友邀请  /  普通冒险",true);
            ui.Icon("cup",131,108,48);
            ui.Label(288,77,BattleSim.StageNames[invitation.Stage],15,Gold);
            ui.Label(288,108,target == 0 ? "一起出击" : "挑战 "+target+" 分",18,Aqua);
            ui.Label(288,135,issue.Length > 0 ? issue : "个人最佳 "+best+" 分"+
                (target == 0 ? "" : best > target ? "  ·  已超过" : "  ·  再得 "+(target-best+1)+" 分可超越"),
                10,issue.Length > 0 ? Red : Ice);
            ui.Fill(new Rect(82,154,316,1),Blue);
            ui.Label(240,172,daily ? invitation.Day+"   统一机体和强化，无法复活" : "好友自定目标，挑战结果以实际战绩为准",10);
            Button("socialCancel",82,194,145,32,"稍后再说");
            Button(issue.Length == 0 ? "socialStart" : null,233,194,165,32,issue.Length == 0 ? "接受挑战" :
                daily ? "本期不可用" : "关卡未解锁",issue.Length == 0 ? 1 : 4);
        }

        void SocialBack()
        {
            if (socialView == SocialView.Channels || (socialView == SocialView.Challenge && invitationFromPaste))
            {
                socialView = SocialView.Card;
                Go(Page.Social);
                return;
            }
            Go(resultRecord == null ? Page.Lobby : Page.Result);
        }

        bool SocialAction(string id)
        {
            if (page != Page.Social || capturing) return false;
            switch (id)
            {
                case "socialBest": SelectCard(CardSource.Best); break;
                case "socialRecent": SelectCard(CardSource.Recent); break;
                case "socialCurrent": SelectCard(CardSource.Current); break;
                case "socialInvite": SelectCard(CardSource.Invite); break;
                case "socialCancel": SocialBack(); break;
                case "socialCopy":
                    try
                    {
                        GUIUtility.systemCopyBuffer = SocialText();
                        Track("已复制分享文案");
                        Tip("已复制到剪贴板");
                    }
                    catch (Exception e) { Track("复制失败 "+e.GetType().Name); Tip("复制失败，请保存图片"); }
                    break;
                case "socialPaste":
                    try
                    {
                        if (GUIUtility.systemCopyBuffer.TryReadChallenge(out var value,true))
                        {
                            ShowInvitation(value,true);
                        }
                        else { Track("无效挑战邀请"); Tip("未找到有效的挑战邀请"); }
                    }
                    catch (Exception e) { Track("读取失败 "+e.GetType().Name); Tip("无法读取剪贴板"); }
                    break;
                case "socialStart":
                    if (socialView != SocialView.Challenge || invitation == null) return false;
                    string issue = ChallengeProblem();
                    if (issue.Length > 0) { Track(issue); Tip(issue); break; }
                    Track("接受好友挑战");
                    StartChallenge(invitation.Stage,invitation.Score,invitation.Day);
                    break;
                case "socialShare":
                    cardHasChannels = sdk.CanShare;
                    if (!cardHasChannels)
                    {
                        socialView = SocialView.Channels;
                        Go(Page.Social);
                        Track("SDK 无可用分享目标，提供本地保存和复制");
                    }
                    else StartCoroutine(ExportSocialCard(true));
                    break;
                case "socialSave":
                    socialView = SocialView.Card;
                    StartCoroutine(ExportSocialCard(false));
                    break;
                default: return false;
            }
            return true;
        }

        IEnumerator ExportSocialCard(bool share)
        {
            capturing = true;
            notice = null;
            Track("生成战绩卡");
            yield return new WaitForEndOfFrame();
            Texture2D image = null;
            try
            {
                if (page != Page.Social || !Active || Suspended || (reporter && reporter.show)) yield break;
                int w = Mathf.FloorToInt(ui.Scale*424), h = Mathf.FloorToInt(ui.Scale*161);
                image = new Texture2D(w,h,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(Mathf.Round(ui.Offset.x+28*ui.Scale),
                    Screen.height-Mathf.Round(ui.Offset.y+202*ui.Scale),w,h),0,0);
                string dir = Path.Combine(Application.persistentDataPath,"Adventure","Cards");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir,"ComboAdventure-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".png");
                File.WriteAllBytes(file,image.EncodeToPNG());
                Track("战绩卡已保存");
                if (share)
                {
                    sdk.Share(file,cardScore,SocialText());
                    if (!sdk.Sharing) Tip(sdk.Status+"，可保存图片或复制文案");
                }
                else
                {
                    try { GUIUtility.systemCopyBuffer = file; Tip("战绩卡已保存，路径已复制"); }
                    catch (Exception) { Tip("已保存至 Adventure/Cards"); }
                }
            }
            catch (Exception e) { Track("保存战绩卡失败 "+e.GetType().Name); Tip("保存失败，可复制文案"); }
            finally { if (image) Destroy(image); capturing = false; }
        }
    }
}
