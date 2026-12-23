using System;
using System.Collections.Generic;
using UnityEngine;

namespace ComboAdventure
{
    // Draw once per repaint. Panel borders and pictograms snap to the same grid as the combat sprites.
    internal sealed class PixelHud : IDisposable
    {
        public const int Ink = 0x0C142F, Navy = 0x18284A, Blue = 0x274675, Gold = 0xFFCD21,
            Snow = 0xFFFDF2, Ice = 0xABC9F5, Aqua = 0x4CEBFF, Red = 0xFF5572;
        readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
        readonly Font font = Resources.Load<Font>("Fonts/RoundFonts");
        readonly GUIStyle text = new GUIStyle { alignment = TextAnchor.MiddleCenter, wordWrap = false, richText = false, clipping = TextClipping.Clip };
        readonly GUIContent content = new GUIContent();
        public float Scale;
        public Vector2 Offset;
        public Matrix4x4 Matrix { get; private set; }

        public void Layout()
        {
            Rect r = Screen.safeArea;
            if (r.width <= 0 || r.height <= 0) r = new Rect(0,0,Screen.width, Screen.height);
            Scale = Mathf.Min(r.width / 480, r.height / 270);
            Offset = new Vector2(Mathf.Round(r.center.x - 240 * Scale), Mathf.Round(Screen.height - r.center.y - 135 * Scale));
            Matrix = Matrix4x4.TRS(Offset, Quaternion.identity, new Vector3(Scale,Scale,1));
        }

        public Vector2 Position(Vector2 screen) => (new Vector2(screen.x, Screen.height - screen.y) - Offset) / Scale;
        static Color Tint(int rgb, float opacity = 1) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8),
            (byte)rgb, (byte)(255 * opacity));

        public void Fill(Rect rect, int rgb, float opacity = 1)
        {
            GUI.color = Tint(rgb, opacity);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public void Label(float x, float y, string label, int size = 10, int color = Snow, bool bold = false, float width = 468)
        {
            if (string.IsNullOrEmpty(label)) return;
            // Rasterize at display resolution rather than stretching a low-resolution glyph atlas.
            GUI.matrix = Matrix4x4.identity;
            text.font = font;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.fontSize = Mathf.Max(8, Mathf.RoundToInt(Scale * size));
            text.normal.textColor = Tint(color);
            var rect = new Rect(Mathf.Round(Offset.x + (x - width * .5f) * Scale),
                Mathf.Round(Offset.y + (y - size) * Scale), Mathf.Round(width * Scale), Mathf.Round(2 * size * Scale));
            content.text = label;
            if (width < 468 && text.CalcSize(content).x > rect.width)
                FitLabel(label, rect.width);
            GUI.Label(rect, content, text);
            GUI.matrix = Matrix;
        }

        // Measure with the rendered font. A server name may mix wide CJK and narrow Latin glyphs.
        void FitLabel(string label, float width)
        {
            var offsets = System.Globalization.StringInfo.ParseCombiningCharacters(label);
            int left = 0, right = offsets.Length;
            while (left + 1 < right)
            {
                int mid = (left + right) / 2;
                content.text = label.Substring(0, offsets[mid]) + "…";
                if (text.CalcSize(content).x <= width) left = mid;
                else right = mid;
            }
            content.text = label.Substring(0, offsets[left]) + "…";
        }

        Texture2D Create(string key, PixelStamp p)
        {
            var t = p.ToTexture();
            t.name = key;
            images.Add(key,t);
            return t;
        }

        public void Dispose()
        {
            foreach (var t in images.Values) UnityEngine.Object.Destroy(t);
            images.Clear();
        }

        static void Bevel(PixelStamp p, int margin, int cut, int rgb)
        {
            for (int y=margin; y<p.Height-margin; y++)
            {
                int x=margin+Math.Max(0,cut-Math.Min(y-margin,p.Height-1-margin-y));
                p.Box(rgb,x,y,p.Width-2*x,1);
            }
        }

        public void Plate(Rect r, int style = 0)
        {
            // 0 steel, 1 golden CTA, 2 gold trim, 3 selected, 4 subdued, 5 red
            int w=(int)r.width,h=(int)r.height;
            string key = "plate" + w + "_" + h + "_" + style;
            if (!images.TryGetValue(key, out var t))
            {
                var p = new PixelStamp(w,h);
                bool yellow = style == 1;
                int cut = Mathf.Clamp(Math.Min(w,h)/6,3,7);
                Bevel(p,0,cut,Ink);
                Bevel(p,1,cut,style==5 ? 0xF95856 : style==3 ? Aqua : style==4 ? 0x465887 : style==2||yellow ? Gold : 0x92ADDC);
                Bevel(p,2,cut-1,yellow ? 0xA84603 : style==2 && h<48 ? 0xDB8305 : style==5 ? 0x702439 : 0x0B1935);
                Bevel(p,3,cut-1,yellow ? 0xFA8D03 : style==5 ? 0xAE3547 : style==3 ? 0x176099 : style==4 ? 0x1A2544 : Navy);
                if (yellow)
                {
                    for(int row=3;row<h-6;row++)
                    {
                        int x=3+Math.Max(0,cut-Math.Min(row-3,h-6-row));
                        p.Box(row<6?0xFFF078:row<h*.55f?0xFFDE2F:0xFFC51A,x,row,w-2*x,1);
                    }
                    p.Box(0xFFAB06,6,h-7,w-12,2);
                    p.Box(Snow,cut+2,3,w/5,1);
                    p.Line(Snow,4,cut+1,cut+1,4);
                }
                else
                {
                    p.Box(style==4?Blue:style==2?0xFFFDB2:0xE2EFFF,cut+1,1,w-2*cut-2,1);
                    p.Box(style==3 ? Aqua : style==5 ? Red : Blue,cut+1,3,w-2*cut-2,1);
                    if(style==2 && h<48) p.Box(Gold,cut+1,2,w-2*cut-2,1);
                }
                t=Create(key,p);
            }
            GUI.DrawTexture(r,t);
        }

        public void Icon(string id, float x, float y, int size = 22)
        {
            if (!images.TryGetValue(id,out var t)) t = Create(id,MakeIcon(id));
            GUI.DrawTexture(new Rect(Mathf.Round(x-size*.5f), Mathf.Round(y-size*.5f),size,size),t);
        }

        static PixelStamp MakeIcon(string id)
        {
            var p=new PixelStamp(24,24);
            const int ochre=0xBE5106, light=0xFFF6A4, ruby=0xEE233D, wine=0x8A123D, cyan=0x0DAEFF;
            switch(id)
            {
                case "pad":
                    p.Oval(Ice,12,12,11,11); p.Oval(Navy,12,12,10,10);
                    p.Box(Snow,11,3,3,1);p.Box(Snow,11,21,3,1);p.Box(Snow,3,11,1,3);p.Box(Snow,21,11,1,3);
                    break;
                case "knob":
                    p.Oval(Snow,12,12,11,11); p.Oval(Ice,12,13,10,9);break;
                case "mail":
                    p.Box(0x8995BF,2,5,20,15); p.Box(0xE9F4FF,2,5,20,13);
                    p.Line(0x8592BA,2,17,11,10); p.Line(0x8592BA,21,17,12,10);
                    p.Poly(ruby,2,5,21,5,12,15); p.Poly(Snow,2,5,21,5,12,12); p.Oval(ruby,12,13,2,2);
                    break;
                case "cup":
                    for(int k=0;k<2;k++){int i=k*14;p.Box(Gold,1+i,5,8,6);p.Box(Navy,3+i,7,4,3);p.Box(ochre,3+i,11,5,2);}
                    p.Box(ochre,6,19,12,3); p.Box(Gold,7,18,10,2);p.Box(Gold,10,11,4,8);
                    p.Oval(ochre,12,10,6,5); p.Oval(Gold,12,9,6,5);p.Box(Gold,6,4,13,6);
                    p.Box(0xFF8B10,16,5,3,6);p.Box(light,7,4,2,6);p.Box(ochre,5,3,15,2);p.Box(light,5,2,15,2);
                    p.Oval(ochre,12,9,2,2);break;
                case "gift":
                    p.Box(wine,3,10,18,12); p.Box(ruby,3,10,17,10);p.Box(wine,2,8,20,5);
                    p.Box(ruby,2,8,20,3);p.Box(0xFF838C,2,8,20,1);
                    p.Oval(ochre,8,6,4,3);p.Oval(ochre,16,6,4,3);
                    p.Oval(Gold,8,5,4,3);p.Oval(Gold,16,5,4,3);p.Box(Navy,6,5,4,2);p.Box(Navy,14,5,4,2);
                    p.Box(Gold,10,8,4,14);p.Box(light,10,8,1,13);break;
                case "shop":
                    p.Box(ochre,4,10,16,11);p.Box(Gold,5,11,14,10);p.Box(0x692045,7,12,10,7);
                    p.Box(0xFF9836,3,19,18,3);p.Box(light,3,19,18,1);
                    for(int i=0;i<5;i++)
                    {
                        int c=i%2==0?ruby:Snow;
                        p.Poly(c,4+3*i,3,7+3*i,3,5+4*i,10,2+4*i,10);
                        p.Oval(i%2==0?wine:0x8897BC,4+i*4,11,2,2);p.Oval(c,4+i*4,9,2,2);
                    }
                    p.Box(light,11,13,2,5);p.Box(light,9,14,6,2);break;
                case "share":
                    p.Poly(cyan,2,21,3,14,7,10,13,8,13,4,22,12,13,20,13,15,7,16);
                    p.Poly(Aqua,2,20,4,12,8,8,13,7,13,2,22,10,13,17,13,12,7,13);
                    p.Line(Snow,5,11,12,7);p.Line(Snow,13,2,21,9);break;
                case "gear":
                    for(int i=0;i<8;i++)
                    {
                        float angle=i*Mathf.PI/4;
                        p.Box(Ice,10+Mathf.RoundToInt(8*Mathf.Sin(angle)),10+Mathf.RoundToInt(8*Mathf.Cos(angle)),5,5);
                    }
                    p.Oval(Snow,12,12,8,8);p.Oval(Blue,12,12,5,5);p.Oval(Navy,12,13,4,4);break;
                case "parts":
                    p.Poly(ochre,2,11,7,5,17,5,22,11,17,21,7,21);
                    p.Poly(Gold,2,10,7,3,17,3,22,10,17,17,7,17);
                    p.Box(light,7,3,10,2);p.Line(light,3,10,7,4);p.Oval(ochre,12,10,5,4);p.Oval(Navy,12,11,4,3);break;
                case "gem":
                    p.Poly(cyan,2,10,12,2,22,10,12,23);p.Poly(Aqua,2,10,12,2,13,22);p.Poly(Snow,6,9,12,2,9,9);
                    p.Line(Snow,3,10,21,10);p.Line(0x2574D6,17,11,12,22);break;
                case "pause":p.Box(Snow,5,4,5,16);p.Box(Snow,14,4,5,16);break;
                case "skull":
                    p.Oval(Ice,12,11,10,9);p.Oval(Snow,12,10,10,8);p.Box(Snow,7,15,11,6);
                    p.Box(Ink,5,9,6,5);p.Box(Ink,14,9,6,5);p.Box(ruby,7,11,3,2);p.Box(ruby,15,11,3,2);
                    p.Box(Ink,10,18,1,3);p.Box(Ink,14,18,1,3);break;
                case "tool": case "6":
                    if(id=="6"){p.Box(ruby,8,2,8,20);p.Box(ruby,2,8,20,8);p.Box(Snow,11,6,2,12);p.Box(Snow,6,11,12,2);break;}
                    p.Poly(Ice,1,18,12,7,17,12,6,23);p.Oval(Snow,16,8,6,6);
                    p.Poly(Navy,14,6,21,0,24,5,18,10,15,9);p.Oval(Snow,5,19,3,3);p.Dot(Blue,5,19);break;
                case "4":
                    p.Poly(0x2769D8,3,5,12,2,21,5,20,15,12,23,4,15);
                    p.Poly(Aqua,5,6,12,3,19,6,18,14,12,21,6,14);
                    p.Poly(cyan,12,4,18,6,17,14,12,20);p.Box(Snow,10,7,4,9);p.Box(Snow,8,9,8,4);break;
                case "1":case "5":
                    for(int n=0;n<(id=="1"?2:1);n++){
                        int ox=id=="1" ? 7*n-4:0;
                        p.Poly(cyan,11+ox,2,18+ox,2,13+ox,10,19+ox,10,6+ox,23,10+ox,14,5+ox,14);
                        p.Poly(Aqua,10+ox,2,17+ox,2,12+ox,9,18+ox,9,6+ox,21,10+ox,12,5+ox,12);
                        p.Line(Snow,11+ox,2,6+ox,11);}
                    break;
                case "7":
                    p.Oval(ruby,12,14,9,8);p.Oval(Navy,12,14,4,3);p.Box(Navy,2,3,20,12);
                    for(int i=3;i<=16;i+=13){p.Box(ruby,i,4,5,12);p.Box(Snow,i,3,5,5);}break;
                case "left": case "right":
                    for(int k=-8;k<=8;k++)p.Box(Snow,id=="left"?5+Math.Abs(k):15-Math.Abs(k),12+k,5,1);
                    break;
                case "0":
                    p.Poly(ochre,4,12,14,2,21,2,21,10,11,20);
                    p.Poly(Gold,5,11,14,2,21,2,21,8,11,18);
                    p.Line(light,6,11,15,2);p.Line(Snow,8,12,17,3);
                    p.Poly(ochre,1,14,3,12,11,20,9,22);p.Line(Gold,2,13,10,21);break;
                case "2":
                    p.Box(cyan,13,3,3,18);p.Box(Aqua,18,3,2,18);
                    p.Poly(Gold,2,10,10,10,10,6,23,12,10,18,10,14,2,14);p.Box(Snow,2,11,16,2);break;
                case "star":
                    p.Poly(ochre,12,2,15,9,23,9,17,14,19,22,12,18,5,22,7,14,1,9,9,9);break;
                case "lock":p.Oval(Ice,12,9,7,7);p.Oval(Navy,12,9,4,4);p.Box(Gold,4,9,17,12);p.Box(Navy,11,12,3,6);break;
                default: // shell or rocket
                    p.Poly(ruby,3,13,11,6,17,14,12,22,10,17,7,14);
                    p.Poly(Gold,2,22,5,13,11,18);p.Poly(light,4,20,6,15,9,17);
                    p.Poly(id=="3"?Snow:Gold,6,12,15,3,22,2,20,10,12,18);
                    p.Poly(ruby,14,4,22,2,20,10);p.Line(Snow,7,12,15,4);
                    p.Line(ochre,6,12,12,18);
                    break;
            }
            return p.Outline();
        }
    }
}
