using System;
using System.Collections.Generic;
using Combo;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        enum Channel { Service, System, Notice }
        sealed class Dispatch
        {
            internal string id, title;
            internal string[] lines;
            internal Channel source;
            internal int parts;
            internal string Key => source + ":" + id;
        }

        readonly List<Dispatch> letters = new List<Dispatch>(), bulletin = new List<Dispatch>();
        SupplyMail[] parcels = new SupplyMail[0];
        string inboxError, bulletinStatus;
        bool showingNews, gettingBulletin, gettingMail, claiming, reloadLetters, firstSync = true;
        int letterIndex, lineIndex, bulletinRequest, parcelRequest;
        float nextBaseCheck, bulletinDeadline, parcelDeadline;
        bool NoticeDot => host && host.AdventureAnnouncementsUnread;
        bool LetterDot => letters.Exists(m => !Received(m.Key));
        bool BaseUnread => NoticeDot || LetterDot;
        List<Dispatch> Entries => showingNews ? bulletin : letters;
        Dispatch SelectedLetter => Entries.Count > letterIndex ? Entries[letterIndex] : null;
        bool Received(string key) => progress.received != null && Array.IndexOf(progress.received,key) >= 0;

        // Called by the websocket after the legacy event and the existing mail file have been updated.
        internal bool NotifyBaseMail()
        {
            reloadLetters = true;
            return ready && !classic && HasBattle;
        }

        void TickInbox()
        {
            float now = Time.unscaledTime;
            if (gettingBulletin && now >= bulletinDeadline)
            {
                gettingBulletin = false;
                bulletinStatus = "公告获取超时，点击刷新重试";
                Track("公告请求超时");
            }
            if ((gettingMail || claiming) && now >= parcelDeadline)
            {
                gettingMail = claiming = false;
                inboxError = "补给同步超时，请刷新";
                Track("补给同步超时");
            }
            if (page != Page.Lobby && page != Page.News) return;
            if (reloadLetters)
            {
                LoadLetters();
                if (firstSync) { firstSync = false; RefreshParcels(); }
            }
            if (page == Page.Lobby && now >= nextBaseCheck && CurrentPilot)
            {
                nextBaseCheck = now + 60;
                host.CheckAnnouncements(baseRole.roleId,baseRole.roleLevel,true);
                LoadLetters();
                RefreshParcels();
            }
        }

        void OpenInbox()
        {
            showingNews = false;
            firstSync = false;
            letterIndex = lineIndex = 0;
            LoadLetters();
            int first = letters.FindIndex(m => !Received(m.Key));
            if (first >= 0) letterIndex = first;
            RefreshParcels();
        }

        void LoadLetters()
        {
            string current = showingNews ? null : SelectedLetter?.Key;
            letters.Clear();
            reloadLetters = false;
            if (CurrentPilot)
            {
                foreach (var mail in parcels)
                {
                    if (mail == null || string.IsNullOrEmpty(mail.id) || mail.parts < 0) continue;
                    letters.Add(new Dispatch { source=Channel.Service,id=mail.id,title=mail.title,lines=mail.body.BaseLines(),parts=mail.parts });
                }
                try
                {
                    MailListManager.Instance.RefreshPath();
                    foreach (var mail in MailListManager.Instance.LoadMails())
                    {
                        if (mail == null || mail.roleId != baseRole.roleId || mail.serverId != baseRole.serverId.ToString()) continue;
                        string id = mail.referenceId ?? Hash128.Compute(mail.title + "|" + mail.content).ToString();
                        letters.Add(new Dispatch { source=Channel.System,id=id,title=mail.title,lines=mail.content.BaseLines() });
                    }
                }
                catch (Exception) { Track("系统邮箱读取失败"); inboxError = "系统邮箱读取失败"; }
            }
            if (!showingNews)
            {
                int index = letters.FindIndex(m => m.Key == current);
                letterIndex = Math.Max(0,index);
                if (index < 0) lineIndex = 0;
            }
        }

        void RefreshParcels()
        {
            if (gettingMail || claiming || !liveLeague || !CurrentPilot || !AdventureService.Enabled) return;
            Track("同步角色补给");
            int request = ++parcelRequest;
            gettingMail = true;
            parcelDeadline = Time.unscaledTime + 25;
            AdventureService.Inbox(result =>
            {
                if (!CurrentPilot || request != parcelRequest || !gettingMail) return;
                gettingMail = false;
                inboxError = "";
                parcels = result;
                // A response can be lost after the server accepted a claim. Only reconcile confirmed grants.
                foreach (var grant in parcels)
                    if (grant != null && grant.claimed && grant.parts > 0 && !string.IsNullOrEmpty(grant.id))
                        ApplyParcel(Channel.Service + ":" + grant.id,grant.parts,false);
                Track("同步角色补给完成 · " + parcels.Length);
                reloadLetters = true;
            },error => ParcelFailure(request,error));
        }

        void ParcelFailure(int request,string error)
        {
            if (!CurrentPilot || request != parcelRequest || (!gettingMail && !claiming)) return;
            gettingMail = claiming = false;
            inboxError = error;
            Track("角色补给同步失败");
            if (page == Page.News) Tip(error);
        }

        void ClaimLetter()
        {
            var m = SelectedLetter;
            if (m == null || showingNews || Received(m.Key) || claiming) return;
            if (!CurrentPilot) { Track("处理来信失败 · 角色已变化"); Tip("角色已变化，请重新进入"); return; }
            if (m.source != Channel.Service)
            {
                // Legacy mail attachments continue to grant test coins only in the original SDK mailbox.
                ApplyParcel(m.Key,0,true);
                return;
            }
            if (gettingMail || !liveLeague || !AdventureService.Enabled)
            {
                Track("领取补给失败 · 角色或服务未就绪");
                Tip("请等待同步完成或刷新来信");
                return;
            }
            int request = ++parcelRequest;
            claiming = true;
            parcelDeadline = Time.unscaledTime + 25;
            Track("向游戏服确认领取补给");
            AdventureService.Claim(m.id,result =>
            {
                if (!CurrentPilot || request != parcelRequest || !claiming) return;
                claiming = false;
                inboxError = "";
                ApplyParcel(m.Key,result.parts,page == Page.News);
            },error => ParcelFailure(request,error));
        }

        void ApplyParcel(string key,int parts,bool notify)
        {
            if (Received(key)) { if (notify) Tip("已领取，请勿重复操作"); return; }
            if (parts < 0 || parts > int.MaxValue-progress.parts)
            {
                Track("补给数量异常");
                if (notify) Tip("补给数量异常，请联系客服");
                return;
            }
            // Both receipt and currency belong to the same alternating save revision.
            int before = progress.received?.Length ?? 0;
            Array.Resize(ref progress.received,before+1);
            progress.received[before] = key;
            if (key == Channel.Service + ":double-" + progress.lastRun) progress.doubled = true;
            progress.parts += parts;
            bool saved = save.Save();
            Track((parts == 0 ? "来信已读" : "领取零件 +" + parts) + (saved ? "" : " · 保存失败"));
            if (notify || !saved) Tip(!saved ? save.Error : parts == 0 ? "已标记为已读" : "获得 " + parts + " 零件");
        }

        void ReadBulletin()
        {
            showingNews = true;
            letterIndex = lineIndex = 0;
            if (gettingBulletin) return;
            bulletin.Clear();
            if (!CurrentPilot) { bulletinStatus = "角色已变化，请重新进入"; Track("无法读取公告 · 角色已变化"); return; }
            int request = ++bulletinRequest;
            gettingBulletin = true;
            bulletinDeadline = Time.unscaledTime + 25;
            bulletinStatus = "正在获取公告…";
            Track("请求当前角色公告");
            ComboSDK.GetAnnouncements(new GetAnnouncementsOptions { Profile=baseRole.roleId,Level=baseRole.roleLevel },result =>
            {
                if (!CurrentPilot || request != bulletinRequest || !gettingBulletin) return;
                gettingBulletin = false;
                if (result?.IsSuccess != true || result.Data?.Announcements == null)
                {
                    bulletinStatus = "未能取得公告，请点击刷新";
                    Track("公告获取失败 · " + result?.Error?.Code);
                    return;
                }
                foreach (var note in result.Data.Announcements)
                {
                    if (note == null) continue;
                    string body = string.IsNullOrEmpty(note.Subtitle) ? note.Content : note.Subtitle + "\n" + note.Content;
                    bulletin.Add(new Dispatch { source=Channel.Notice,id=note.Id,title=note.Title,lines=body.BaseLines(note.Format=="html") });
                }
                host.MarkAnnouncementsRead();
                bulletinStatus = "当前暂无公告";
                Track("已获取公告 · " + bulletin.Count);
            });
        }

        bool InboxAction(string id)
        {
            switch (id)
            {
                case "newsTab": ReadBulletin(); break;
                case "mailTab": OpenInbox(); break;
                case "mailClaim": ClaimLetter(); break;
                case "mailPrevious": case "mailNext":
                    if (Entries.Count > 0)
                        letterIndex = (letterIndex+Entries.Count+(id=="mailPrevious"?-1:1))%Entries.Count;
                    lineIndex = 0;
                    break;
                case "mailMore":
                    if (SelectedLetter != null) lineIndex = lineIndex+4 >= SelectedLetter.lines.Length ? 0 : lineIndex+4;
                    break;
                case "mailOriginal":
                    // The classic mailbox may delete mail or claim attachments before returning.
                    reloadLetters = true;
                    OpenModule(10);
                    break;
                default: return false;
            }
            return true;
        }

        void DrawInbox()
        {
            Panel(28,9,424,252,"基地通讯",true);
            Button("mailTab",44,46,133,26,"基地来信"+(LetterDot?"  · 新":""),showingNews?0:3,10,"mail");
            Button("newsTab",183,46,133,26,"活动公告"+(NoticeDot?"  · 新":""),showingNews?3:0,10);
            Button("mailOriginal",322,46,114,26,"原邮箱与附件",0,10,"gift");
            ui.Fill(new Rect(45,81,390,127),Ink,.72f);
            var message = SelectedLetter;
            if (message == null)
            {
                ui.Icon("mail",240,121,33);
                ui.Label(240,163,showingNews ? bulletinStatus : gettingMail ? "正在同步…" : "暂无来信",11,Ice);
            }
            else
            {
                string source = message.source == Channel.Service ? "游戏服" : message.source == Channel.System ? "系统邮件" : "官方公告";
                ui.Label(92,98,source,10,Aqua);
                ui.Label(243,98,message.title,12,Gold,true,216);
                ui.Label(393,98,(letterIndex+1)+" / "+Entries.Count,10,Ice);
                ui.Fill(new Rect(57,111,365,1),Blue);
                for (int i=0;i<4 && lineIndex+i<message.lines.Length;i++)
                    ui.Label(240,124+i*15,message.lines[lineIndex+i],10,Snow,false,360);
                if (message.lines.Length>4) Button("mailMore",350,181,74,22,lineIndex+4>=message.lines.Length?"回到开头":"下一页",0,9);
                if (message.parts > 0)
                {
                    ui.Icon("parts",171,191,16);
                    ui.Label(246,191,"零件  +" +message.parts+ (Received(message.Key)?"    已领取":"    可领取"),10,Gold);
                }
                else if (message.source == Channel.System) ui.Label(213,191,"附件请前往原邮箱领取",10,Ice);
            }
            if (Entries.Count > 1) { Arrow("mailPrevious",66,231,true,true); Arrow("mailNext",414,231,false,true); }
            Button(showingNews?"newsTab":"mailTab",92,218,96,27,"刷新",0,10);
            bool done = message != null && Received(message.Key);
            bool hasParts = message != null && message.parts > 0;
            if (showingNews || message == null) Button("baseSupply",195,218,191,27,"前往基地补给",1,10);
            else if (done) Button(hasParts?"hangar":"baseSupply",195,218,191,27,hasParts?"前往机库强化":"已读   /   前往补给",0,10);
            else Button(claiming ? null : "mailClaim",195,218,191,27,claiming ? "确认中…" : hasParts ? "领取零件" : "标为已读",claiming?4:1,10);
            if (!showingNews && !string.IsNullOrEmpty(inboxError)) ui.Label(240,251,inboxError,8,Red);
        }
    }

    internal static class BaseMessageExtensions
    {
        // Render SDK HTML as inert text. Each page contains four lines on the pixel grid.
        internal static string[] BaseLines(this string text,bool html=false)
        {
            if (string.IsNullOrEmpty(text)) return new string[0];
            if (html)
            {
                var plain = new System.Text.StringBuilder();
                for (int i=0;i<text.Length;i++)
                {
                    if (text[i]!='<') { plain.Append(text[i]); continue; }
                    int end = text.IndexOf('>',i+1);
                    if (end<0) break;
                    string tag = text.Substring(i+1,end-i-1).Trim().ToLowerInvariant();
                    if (tag.StartsWith("br",StringComparison.Ordinal) || tag=="/p" || tag=="/div") plain.Append('\n');
                    i = end;
                }
                text = System.Net.WebUtility.HtmlDecode(plain.ToString());
            }
            var lines = new List<string>();
            foreach (string line in text.Replace("\r","").Split('\n'))
            {
                for (int i=0;i<line.Length;)
                {
                    int count = Math.Min(line.Length-i,32);
                    if (i+count < line.Length && "，。？！、：；）】".IndexOf(line[i+count])>=0) count--;
                    if (count>1 && char.IsHighSurrogate(line[i+count-1])) count--;
                    lines.Add(line.Substring(i,count));
                    i+=count;
                }
            }
            return lines.ToArray();
        }
    }
}
