using System;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        static readonly string[] CollectionTabs = { "机体涂装", "战绩边框", "成就称号" };
        static readonly string[][] CollectionNames = {
            new[] { "出厂原色", "潮汐蓝", "日珥金", "夜航紫" },
            new[] { "标准", "冰川", "耀阳", "星云" },
            new[] { "见习驾驶员", "破晓先锋", "百机猎手", "全域王牌" }
        };
        static readonly int[] StyleColors = { Ice, Aqua, Gold, 0xCE9BFF };
        int collectionTab, selectedStyle;
        bool confirmingStyle;
        int SkinIndex => Mathf.Clamp(progress.skin,0,3);
        int FrameIndex => Mathf.Clamp(progress.frame,0,3);
        string PilotTitle => CollectionNames[2][Mathf.Clamp(progress.title,0,3)];
        int EquippedStyle => collectionTab == 0 ? SkinIndex : collectionTab == 1 ? FrameIndex : progress.title;

        void SelectCollection(int tab)
        {
            collectionTab = tab;
            selectedStyle = Mathf.Clamp(EquippedStyle,0,3);
            confirmingStyle = false;
        }

        int StyleBit(int n) => 1 << (collectionTab*4 + n);
        int StylePrice(int n) => collectionTab == 0 && n == 1 ? 60 :
            collectionTab == 0 && n == 3 ? 180 : collectionTab == 1 && n == 1 ? 40 : 0;

        bool StyleOwned(int n)
        {
            if (n == 0) return true;
            if (StylePrice(n) > 0) return (progress.cosmetics & StyleBit(n)) != 0;
            if (collectionTab == 0) return progress.victories >= 1;
            if (collectionTab == 1) return n == 2 ? progress.longest >= 30 : progress.victories >= 3;
            return n == 1 ? progress.runs >= 1 : n == 2 ? progress.kills >= 100 : progress.unlocked >= 3;
        }

        string StyleGoal(int n)
        {
            if (n == 0) return "初始配备";
            if (StylePrice(n) > 0) return StyleOwned(n) ? "已兑换" : StylePrice(n) + " 零件";
            if (collectionTab == 0) return "首次通关";
            if (collectionTab == 1) return n == 2 ? "连击 " + Math.Min(30,progress.longest) + "/30" :
                "通关 " + Math.Min(3,progress.victories) + "/3";
            return n == 1 ? "完成首战" : n == 2 ? "击毁 " + Math.Min(100,progress.kills) + "/100" :
                "通关 " + progress.unlocked + "/3 关";
        }

        bool CollectionAction(string id)
        {
            switch (id)
            {
                case "looks0": case "looks1": case "looks2": SelectCollection(id[5]-'0'); break;
                case "style0": case "style1": case "style2": case "style3":
                    selectedStyle = id[5]-'0';
                    confirmingStyle = false;
                    break;
                case "wearStyle": case "buyStyle":
                    int n = selectedStyle;
                    int price = StylePrice(n);
                    if (!StyleOwned(n))
                    {
                        if (price <= 0 || progress.parts < price)
                        {
                            Track("外观未解锁 · 条件不满足");
                            Tip(price > 0 ? "零件不足，完成对局和任务可获得零件" : "请先完成成就");
                            break;
                        }
                        if (id != "buyStyle" || !confirmingStyle) { confirmingStyle = true; break; }
                        progress.parts -= price;
                        progress.cosmetics |= StyleBit(n);
                        Track("兑换 " + CollectionNames[collectionTab][n] + " · 消耗 " + price + " 零件");
                    }
                    confirmingStyle = false;
                    if (collectionTab == 0) progress.skin = n;
                    else if (collectionTab == 1) progress.frame = n;
                    else progress.title = n;
                    Track("装备 " + CollectionNames[collectionTab][n]);
                    Tip(save.Save() ? "已装备 " + CollectionNames[collectionTab][n] : save.Error);
                    break;
                default: return false;
            }
            return true;
        }

        void DrawIdentity(int x,int y,int pilot,int paint,int border,string title)
        {
            int shade = StyleColors[border];
            ui.Plate(new Rect(x,y,154,143),2);
            ui.Fill(new Rect(x+7,y+6,140,131),Ink);
            for (int i=0;i<9;i++)
            {
                ui.Fill(new Rect(x+12+i*16,y+10,1,121),Blue,.3f);
                ui.Fill(new Rect(x+11,y+10+i*15,132,1),Blue,.3f);
            }
            ui.Fill(new Rect(x+9,y+95,136,39),Navy);
            for (int i=0;i<4;i++)
            {
                int dx=i%2,dy=i/2;
                ui.Fill(new Rect(x+6+dx*118,y+6+dy*128,24,3),shade);
                ui.Fill(new Rect(x+6+dx*139,y+6+dy*111,3,20),shade);
                ui.Fill(new Rect(x+12+dx*127,y+12+dy*116,3,3),Snow);
            }
            DrawPilot(pilot,x+77,y+52,74,Time.unscaledTime,paint);
            ui.Label(x+77,y+106,title,10,shade);
            ui.Label(x+77,y+123,roleTitle ?? "",11,Snow,true,125);
        }

        void DrawCollection()
        {
            Panel(26,10,428,250,"成就与外观",true);
            for (int i=0;i<3;i++)
                Button("looks"+i,42+i*133,45,128,25,CollectionTabs[i],i==collectionTab ? 3 : 0,10);
            int n = selectedStyle;
            DrawIdentity(42,77,hero,collectionTab==0 ? n : SkinIndex,collectionTab==1 ? n : FrameIndex,
                collectionTab==2 ? CollectionNames[2][n] : PilotTitle);
            ui.Icon("parts",72,236,17);
            ui.Label(133,236,"零件  " + progress.parts,11,Gold);
            for (int i=0;i<4;i++)
            {
                var r=Region("style"+i,204,77+i*32,233,30);
                ui.Plate(r,n==i ? 3 : 0);
                ui.Fill(new Rect(r.x+10,r.y+9,10,10),StyleColors[i]);
                ui.Fill(new Rect(r.x+11,r.y+10,7,2),Snow,.6f);
                ui.Label(269,r.center.y,CollectionNames[collectionTab][i],11);
                ui.Label(366,r.center.y,i==EquippedStyle ? "已装备" : StyleGoal(i),10,
                    i==EquippedStyle ? Aqua : StyleOwned(i) ? Gold : Ice);
                if (i != EquippedStyle) ui.Icon(StyleOwned(i) ? "star" : "lock",420,r.center.y,15);
            }
            int price = StylePrice(n);
            bool owned = StyleOwned(n);
            string label = n==EquippedStyle ? "使用中" : owned ? "装备" : price==0 ? "成就未达成" :
                price>progress.parts ? "前往基地任务" : confirmingStyle ? "确认消耗 " + price + " 零件并装备" : "兑换并装备";
            string action = n==EquippedStyle || (!owned && price==0) ? null : owned ? "wearStyle" :
                price>progress.parts ? "missions" : confirmingStyle ? "buyStyle" : "wearStyle";
            Button(action,204,212,233,32,label,action==null ? 4 : 1,11);
        }
    }
}
