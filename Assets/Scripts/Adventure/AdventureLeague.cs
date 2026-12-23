using System;
using System.Globalization;
using Combo;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        Page boardOrigin;
        int boardStage, boardOffset, boardRequest;
        bool loadingBoard, reporting;
        string boardDay, boardError;
        BoardReply table;
        RunRecord rival;
        const int RowsPerPage = 5;

        void DrawDaily()
        {
            Panel(29,12,422,246,"每日挑战",true);
            var remaining = TimeSpan.FromDays(1) - DateTime.UtcNow.AddHours(8).TimeOfDay;
            ui.Label(116,56,dayKey + "  /  北京时间",10,Ice);
            ui.Plate(new Rect(47,68,139,106),3);
            DrawPilot(DailyHero,116,119,86,Time.unscaledTime,SkinIndex);
            ui.Label(116,189,BattleSim.HeroNames[DailyHero] + "   ·   限时免费",11,Aqua);
            ui.Label(316,62,BattleSim.StageNames[DailyStage],17,Gold);
            ui.Label(316,89,"固定波次   /   零强化   /   无复活",11);
            ui.Label(316,109,"每日不限次数，取当天最高分",10,Ice);
            ui.Label(316,134,"已挑战 " + progress.dailyAttempts + " 次     最佳 " + progress.dailyBest + " 分",12,Aqua);
            ui.Label(316,156,liveLeague ? "成绩上榜后，次日可领至少 10 零件" : "本机挑战仅记录个人成绩",10,Ice);
            ui.Label(316,174,liveLeague ? "冠军 100   /   前三 60   /   前十 30" : "不影响冒险关卡解锁",10,Gold);
            ui.Label(316,193,remaining.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)+" 后刷新",10,Ice);
            Button("rank",47,210,139,32,liveLeague ? "今日排行" : "今日纪录",0,11,"cup");
            Button("dailyStart",201,210,232,32,"开始今日挑战",1,14);
        }

        // A personal record has no server rank, even when shown after a failed request.
        BoardReply LocalBoard(int arena, string day)
        {
            bool daily = !string.IsNullOrEmpty(day);
            var mine = daily ? progress.today : progress.best[arena];
            int best = daily ? progress.dailyBest : progress.records[arena];
            if (!HasRecord(mine) && best <= 0) return new BoardReply { rows = Array.Empty<RunRecord>() };
            var me = HasRecord(mine) ? JsonUtility.FromJson<RunRecord>(JsonUtility.ToJson(mine))
                : new RunRecord { stage = arena, score = best, hero = -1 };
            me.name = "我";
            me.rank = 0;
            return new BoardReply { me = me, rows = new[] { me } };
        }

        string Gap(BoardReply reply)
        {
            if (reply.me == null || reply.rows == null) return "";
            int distance = BoardTarget(reply) - reply.me.score;
            return distance == 0 ? "" : "  距前一名 " + distance + " 分";
        }

        void OpenBoard()
        {
            boardOrigin = page;
            bool daily = page == Page.Daily || (page == Page.Result && DailyRun);
            Go(Page.Board);
            LoadBoard(daily ? DailyStage : stage, daily ? dayKey : "");
        }

        void LoadBoard(int arena, string day)
        {
            boardDay = day;
            boardStage = arena;
            boardOffset = 0;
            table = null;
            boardError = "";
            int request = ++boardRequest;
            loadingBoard = liveLeague;
            Track((liveLeague ? "查询本服排行 " : "查看个人纪录 ") + (arena+1) + " " + day);
            if (!liveLeague) { table = LocalBoard(arena,day); return; }
            AdventureService.Board(arena,day, reply => {
                if (!this || boardRequest != request) return;
                loadingBoard = false;
                table = reply;
                hits.Clear();
                ResetInput();
                Track("本服榜已刷新");
            }, error => {
                if (!this || boardRequest != request) return;
                loadingBoard = false;
                boardError = "刷新失败，仅显示个人纪录";
                table = LocalBoard(arena,day);
                Track(boardError);
            });
        }

        void DrawBoard()
        {
            bool daily = boardDay != "";
            bool solo = boardError != "" || !liveLeague;
            Panel(19,6,442,258,solo ? "个人纪录" : "本服排行榜",true);
            if (liveLeague) Button(loadingBoard ? null : "reloadBoard",26,10,63,22,"刷新",0,9);
            for (int i=0;i<4;i++)
            {
                bool chosen = daily ? i==3 : i==boardStage;
                Button("tabRank"+i,31+i*106,40,100,24,i==3 ? "每日挑战" : BattleSim.StageNames[i],chosen ? 3 : 0,10);
            }
            var rows = table?.rows;
            var me = table?.me;
            if (rows == null || rows.Length == 0) ui.Label(240,125,loadingBoard ? "正在查询排行" : "暂无战绩，来完成第一局吧",12,Ice);
            else for (int i=boardOffset;i<Math.Min(rows.Length,boardOffset+RowsPerPage);i++)
            {
                var row = rows[i];
                bool self = me != null && row.roleId == me.roleId;
                int y = 68 + (i-boardOffset)*24;
                var r = Region("rival"+i,31,y,418,22);
                ui.Fill(r,self ? Blue : i%2==0 ? Navy : Ink,.88f);
                ui.Label(53,y+11,solo ? "-" : row.rank.ToString(),11,row.rank<=3 ? Gold : Ice);
                ui.Label(123,y+11,self ? "我" : row.name,10,self ? Aqua : Snow,false,91);
                if (row.hero>=0 && row.hero<3)
                {
                    DrawPilot(row.hero,193,y+10,18,0,self ? SkinIndex : 0);
                    ui.Label(223,y+11,BattleSim.HeroNames[row.hero],10,Ice);
                }
                ui.Label(278,y+11,row.revived ? "复活" : "",9,Gold);
                ui.Label(352,y+11,row.score+" 分",11,Gold);
                ui.Label(423,y+11,"查看",9,Aqua);
            }
            string status = boardError != "" ? boardError : solo ? "本服排行未开启，仅显示个人纪录" :
                loadingBoard ? "" : me == null ? (daily ? "今日还未上榜" : "本关还未上榜") :
                "我的排名 " + me.rank + "    " + me.score+" 分" + Gap(table);
            ui.Label(240,200,status,11,Aqua);
            int count = rows?.Length ?? 0;
            if (!solo)
            {
                Button(boardOffset>0?"earlierRank":null,31,218,61,31,"上一页",boardOffset>0?0:4,10);
                ui.Label(117,233,(boardOffset/RowsPerPage+1)+"/"+Math.Max(1,(count+4)/RowsPerPage),10,Ice);
                Button(boardOffset+RowsPerPage<count?"laterRank":null,143,218,61,31,"下一页",boardOffset+RowsPerPage<count?0:4,10);
                if (me != null) Button("myRank",211,218,80,31,"我的位置",0,10);
            }
            int goal = BoardTarget(table);
            string label = goal>0 ? "挑战 "+goal+" 分" : daily ? "挑战今日纪录" : "挑战本关纪录";
            Button("rankStart",solo ? 164 : 298,218,151,31,label,1);
        }

        int BoardTarget(BoardReply reply)
        {
            if (reply?.me == null) return 0;
            int best = reply.me.score, next = int.MaxValue;
            foreach (var row in reply.rows)
                if (row.score>best) next=Math.Min(next,row.score);
            return next==int.MaxValue ? best : next;
        }

        void DrawRival()
        {
            if (page == Page.Report)
            {
                Panel(75,63,330,144,"举报战绩");
                ui.Label(240,113,"目标  " + rival.name + "    /    " + rival.score + " 分",11,Gold,false,295);
                ui.Label(240,137,"即将打开 SDK 举报页，请核对后操作",10,Ice);
                Button("back",95,160,130,30,"取消");
                Button("sendReport",239,160,146,30,"打开举报页",5);
                return;
            }
            Panel(55,30,370,210,BattleSim.StageNames[rival.stage]+(boardDay!="" ? " · 每日挑战" : " · 冒险"),true);
            if (rival.hero>=0 && rival.hero<3) DrawPilot(rival.hero,138,121,88,0,rival.roleId==table.me?.roleId ? SkinIndex : 0);
            else ui.Icon("cup",138,121,60);
            ui.Label(303,83,rival.name,13,Ice,false,177);
            ui.Label(303,108,rival.score+" 分",18,Gold);
            if (HasRecord(rival))
            {
                ui.Label(303,134,"击毁 "+rival.kills+"    连击 "+rival.combo,11);
                ui.Label(303,155,"存活 "+rival.seconds+" 秒   /   "+(rival.revived?"已复活":"未复活"),10,Ice);
            }
            else ui.Label(303,142,"旧纪录仅保留分数",10,Ice);
            if (liveLeague && rival.roleId != table.me?.roleId) Button("report",79,186,119,33,"举报战绩",5);
            Button("rivalStart",209,186,192,33,"挑战 "+rival.score+" 分",1,12);
        }

        void ReportRival()
        {
            if (page!=Page.Report || reporting || rival==null || rival.roleId==table.me?.roleId) return;
            if (!liveLeague || !CurrentPilot || string.IsNullOrEmpty(rival.roleId))
            {
                Track("举报对象或当前角色无效");
                Tip("当前角色已变化，请重新查询");
                return;
            }
            var opts = new ComplainOptions {
                TargetType = "role", TargetId = rival.roleId, TargetName = rival.name,
                RoleId = baseRole.roleId, RoleName = baseRole.roleName, ServerId = baseRole.serverId.ToString(),
                Context = JsonUtility.ToJson(rival), Width = 100, Height = 100
            };
            Track("打开战绩举报");
            reporting = true;
            try
            {
#if UNITY_STANDALONE
                WatchDesktopPanel();
#endif
                ComboSDK.Complain(opts, result => {
                    if (!this) return;
                    reporting = false;
                    if (!CurrentPilot) return;
                    Go(Page.Board);
                    bool success = result?.IsSuccess == true;
                    string note = success ? "举报页已打开" : "举报页面打开失败";
                    Track(success ? note : note + " · " + result?.Error?.Code);
                    Tip(note);
                });
            }
            catch (Exception ex)
            {
                reporting = false;
                Track("举报页面异常 " + ex.GetType().Name);
                Tip("无法打开举报页");
            }
        }

        bool LeagueAction(string id)
        {
            if (page == Page.Board && id.StartsWith("rival",StringComparison.Ordinal) && int.TryParse(id.Substring(5),out int index))
            {
                if (table?.rows == null || index<0 || index>=table.rows.Length) return true;
                rival = table.rows[index];
                Go(Page.Rival);
                return true;
            }
            switch (id)
            {
                case "daily": RefreshDay(); Go(Page.Daily); break;
                case "dailyStart": StartChallenge(DailyStage,progress.dailyBest,dayKey); break;
                case "rank": OpenBoard(); break;
                case "reloadBoard": LoadBoard(boardStage,boardDay); break;
                case "retrySubmit": SubmitScore(); break;
                case "tabRank0": case "tabRank1": case "tabRank2": LoadBoard(id[7]-'0',""); break;
                case "tabRank3": LoadBoard(DailyStage,dayKey); break;
                case "earlierRank": boardOffset -= RowsPerPage; break;
                case "laterRank": boardOffset += RowsPerPage; break;
                case "myRank":
                    int row = Array.FindIndex(table.rows,r => r.roleId == table.me.roleId);
                    boardOffset = Math.Max(0,row / RowsPerPage) * RowsPerPage;
                    break;
                case "rankStart": StartChallenge(boardStage,BoardTarget(table),boardDay); break;
                case "rivalStart": StartChallenge(boardStage,rival.score,boardDay); break;
                case "report": Go(Page.Report); break;
                case "sendReport": ReportRival(); break;
                default: return false;
            }
            return true;
        }
    }
}
