using System.Collections.Generic;
using UnityEngine;

namespace FCG.SkyRelay
{
    public sealed partial class SkyCanvas
    {
        static readonly Color32 Paper = new Color32(255, 242, 203, 255);
        static readonly Color32 Brass = new Color32(255, 208, 78, 255);
        static readonly Color32 Red = new Color32(185, 53, 48, 255);
        static readonly Color32 Teal = new Color32(24, 94, 106, 255);
        static readonly Color32 Aqua = new Color32(112, 246, 225, 255);
        static readonly Color32 Faded = new Color32(111, 132, 160, 230);
        static readonly string[] Chapters = { "潮汐群岛", "夜航群岛", "极光之北" };
        readonly Dictionary<char, Frame> alphabet = new Dictionary<char, Frame>();
        readonly List<Button> buttons = new List<Button>(5);
        struct Button { public string text; public float dx, y; public Command action; }
        public Command Primary => buttons.Count > 0 ? buttons[0].action : Command.None;
        string pageHeading, totals, status, mapInfo, chapter, receipt, mailHeading;

        // Use the same button model for hit areas and rendering, including optional save actions.
        void Add(string text, Command action, float y, float dx = 0) =>
            buttons.Add(new Button { text = text, action = action, y = y, dx = dx });

        public void BuildMenu()
        {
            buttons.Clear();
            int index = game.Index;
            var book = game.Book;
            var record = game.Record;
            chapter = Chapters[index / 4];
            pageHeading = $"{index + 1:00}  {game.Current.name}";
            totals = $"{book.Letters}/36";
            status = $"{book.Medals}/36";
            mapInfo = index > book.Unlocked ? "先送达上一站，才能解锁这段航线。" : game.HasRelay ? "邮箱已点亮，可从中继站继续。" :
                record.delivered ? $"漂流信 {record.Count}/3    最多晶石 {record.bestGems}    {(record.flawless ? "无伤送达" : "挑战无伤")}" : game.Current.tip;
            switch (game.Page)
            {
                case Page.Title:
                    if (book.Finished)
                    {
                        Add("航线图", Command.Map, 249);
                        Add("重读结局", Command.End, 297, -52);
                    }
                    else
                    {
                        Add(book.Unlocked > 0 || game.HasRelay ? "继续送信" : "开始送信", Command.Begin, 249);
                        Add("航线图", Command.Map, 297, -52);
                    }
                    Add("操作说明", Command.Help, 297, 52);
                    break;
                case Page.Map:
                    Add(index > book.Unlocked ? "未解锁" : "查看来信", index > book.Unlocked ? Command.None : Command.Brief, 308);
                    Add("返回标题", Command.Home, 307, -155);
                    Add("漂流信匣", Command.Read, 307, 155);
                    break;
                case Page.Mailbox:
                    mailHeading = $"{game.LetterPage + 1:00} / 12     {game.Routes[game.LetterPage].name}";
                    Add("返回", Command.Back, 292);
                    Add("上一站", Command.Older, 292, -154);
                    Add("下一站", Command.Newer, 292, 154);
                    break;
                case Page.Brief:
                    Add(game.HasRelay ? "中继出发" : "立即出发", Command.Depart, 292);
                    Add("航线图", Command.Map, 292, -154);
                    if (game.HasRelay) Add("从头出发", Command.Restart, 292, 154);
                    break;
                case Page.Pause:
                    Add("继续游戏", Command.Resume, 190);
                    Add("重新开始", Command.Restart, 240, -56);
                    Add("操作说明", Command.Help, 240, 56);
                    Add("航线图", Command.Map, 280, -56);
                    Add("返回标题", Command.Home, 280, 56);
                    break;
                case Page.Help: Add("知道了", Command.Back, 292); break;
                case Page.Result:
                    bool failed = game.Run.State == Phase.Failed;
                    receipt = $"晶石 {game.Run.Gems}/{game.Current.gems.Length}    本次受损 {game.Run.Hits} 次";
                    if (failed) Add(game.HasRelay ? "中继重试" : "重新挑战", Command.Depart, 292);
                    else if (game.JustUnlocked && !game.Last) Add("特别回信", Command.Bonus, 292);
                    else if (game.Last) Add("阅读结局", Command.End, 292);
                    else Add("下一站", Command.Next, 292);
                    Add("航线图", Command.Map, 292, -154);
                    if (failed) Add("从头出发", Command.Restart, 292, 154);
                    else Add("漂流信匣", Command.Read, 292, 154);
                    break;
                case Page.Ending:
                    if (book.Bonus) Add("特别回信", Command.Bonus, 292);
                    else Add("寻找遗信", Command.Map, 292);
                    Add("返回标题", Command.Home, 292, -154);
                    break;
                case Page.Bonus:
                    Add("返回标题", Command.Home, 292);
                    Add("航线图", Command.Map, 292, -154);
                    break;
            }
        }

        public Command ButtonAt(Vector2 point)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                var b = buttons[i];
                if (Mathf.Abs(point.y - b.y) < (i == 0 ? 23 : 18) &&
                    Mathf.Abs(point.x - Mid - b.dx) < (i == 0 ? 83 : 50)) return b.action;
            }
            return Command.None;
        }

        static float Advance(char c, float size) => c < 128 ? size * .59f : size;

        void Text(string text, float x, float y, float size, Color32 color, bool centered = true, bool shadow = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            float height = size * 1.13f;
            for (int start = 0; start < text.Length;)
            {
                int end = start;
                float length = 0;
                while (end < text.Length && text[end] != '\n') length += Advance(text[end++], size);
                float at = centered ? x - length * .5f : x;
                for (int j = start; j < end; j++)
                {
                    char c = text[j];
                    float width = Advance(c, size);
                    if (!char.IsWhiteSpace(c))
                    {
                        if (!alphabet.TryGetValue(c, out var frame)) frame = alphabet['?'];
                        float l = at + (width - height) * .5f, t = y - height * .5f;
                        if (shadow) Quad(frame, l + 1, t + 1, height, height, Ink);
                        Quad(frame, l, t, height, height, color);
                    }
                    at += width;
                }
                start = end + 1;
                y += size * 1.55f;
            }
        }

        void Controls()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                Button b = buttons[i];
                if (i == 0)
                {
                    Center("cta", Mid, b.y, 1, false, b.action == Command.None ? Faded : Color.white);
                    Text(b.text, Mid + 10, b.y - 3, 17, Ink);
                }
                else
                {
                    float x = Mid + b.dx;
                    Plate(x, b.y, 95, 29, Ink, new Color32(94, 150, 178, 255));
                    Text(b.text, x, b.y - 1, 13, Paper);
                }
            }
        }

        void Plate(float x, float y, int w, int h, Color32 body, Color32 rim)
        {
            float l = x - w / 2, t = y - h / 2;
            Fill(l + 3, t + 2, w - 6, h + 1, Ink);
            Fill(l, t + 3, w, h - 6, rim);
            Fill(l + 3, t, w - 6, h, rim);
            Fill(l + 2, t + 4, w - 4, h - 8, body);
            Fill(l + 4, t + 2, w - 8, h - 4, body);
        }

        Vector2 Node(int i)
        {
            int col = i % 6;
            return new Vector2(Mid + (i < 6 ? col - 2.5f : 2.5f - col) * 81,
                (i < 6 ? 91 : 171) + Mathf.Sin(i * 2.2f) * 9);
        }

        public int NodeAt(Vector2 point)
        {
            for (int i = 0; i < game.Routes.Length; i++) if (Vector2.Distance(point, Node(i)) < 34) return i;
            return -1;
        }

        void Map()
        {
            Fill(0, 0, Width, 360, new Color32(13, 31, 65, 155));
            Text("群岛邮路", Mid, 28, 23, Paper, true, true);
            Center("mail", Mid - 199, 27, .85f);
            Text(totals, Mid - 155, 27, 16, Paper, true, true);
            Center("medal", Mid + 139, 27, .9f);
            Text(status, Mid + 181, 27, 16, Brass, true, true);
            for (int i = 1; i < game.Routes.Length; i++)
            {
                var a = Node(i - 1); var b = Node(i);
                for (int j = 1; j < 10; j++)
                {
                    Vector2 v = Vector2.Lerp(a, b, j * .1f);
                    Fill(v.x - 2, v.y - 2, 5, 4, i <= game.Book.Unlocked ? Brass : Faded);
                }
            }
            for (int i = 0; i < game.Routes.Length; i++)
            {
                Vector2 v = Node(i);
                var record = game.Book.stages[i];
                bool focus = i == game.Index;
                bool locked = i > game.Book.Unlocked;
                Center(i % 4 == 3 ? "island0" : "island1", v.x, v.y + 6, .26f, false, locked ? Faded : Color.white);
                Plate(v.x, v.y - 3, 38, 32, focus ? Brass : Ink, focus ? Paper : record.delivered ? Aqua : Faded);
                if (locked) Center("lock", v.x, v.y - 3, .9f);
                else Text(StageNumbers[i], v.x, v.y - 4, 17, focus ? Ink : Paper);
                if (focus) Center("pilot6", v.x, v.y - 33 + 2 * Mathf.Sin(game.Clock * 3), .64f);
                for (int j = 0; j < 3; j++) Center("medal", v.x - 14 + 14 * j, v.y + 19, .62f, false, j < record.Medals ? Color.white : Faded);
            }
            Plate(Mid, 246, 461, 65, Ink, Teal);
            Text(chapter, Mid - 125, 233, 14, Aqua);
            Text(pageHeading, Mid, 233, 17, Brass);
            Letters(Mid + 126, 233, game.Record.letters);
            Text(mapInfo, Mid, 258, 13, Paper);
        }

        static readonly string[] StageNumbers = { "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12" };

        void Letters(float x, float y, int mask)
        {
            for (int j = 0; j < 3; j++) Center("mail", x - 25 + 25 * j, y, .68f, false, (mask & (1 << j)) != 0 ? Color.white : Faded);
        }

        void Stationery(string header, string sender, string icon)
        {
            Plate(Mid, 152, 456, 216, Paper, Ink);
            for (int i = 0; i < 24; i++)
                for (int k = 0; k < 5; k++)
                {
                    float x = Mid - 216 + 18 * i - k;
                    Fill(x, 50 + k, 10, 1, i % 2 == 0 ? Red : Teal);
                    Fill(x, 249 + k, 10, 1, i % 2 == 0 ? Red : Teal);
                }
            Text(header, Mid - 199, 81, 21, Ink, false);
            Text(sender, Mid - 198, 109, 14, Red, false);
            Fill(Mid - 198, 124, 396, 1, new Color32(216,183,134,255));
            float x0 = Mid + 164;
            Fill(x0 - 30, 63, 60, 54, Teal);
            for (int i = 0; i < 10; i++)
            {
                Fill(x0 - 29 + i * 6, 63, 3, 2, Paper); Fill(x0 - 29 + i * 6, 115, 3, 2, Paper);
                Fill(x0 - 30, 64 + i * 6, 2, 3, Paper); Fill(x0 + 28, 64 + i * 6, 2, 3, Paper);
            }
            Fill(x0 - 26, 67, 52, 46, new Color32(106, 207, 203, 255));
            Center(icon, x0, 91, 46f / frames[icon].w);
        }

        void Dialog()
        {
            Fill(0, 0, Width, 360, new Color32(8, 17, 48, 120));
            Route r = game.Current;
            if (game.Page == Page.Pause)
            {
                Plate(Mid, 180, 295, 261, Ink, Teal);
                Text("航行暂停", Mid, 85, 23, Brass);
                Text(pageHeading, Mid, 118, 15, Paper);
                Text(game.HasRelay ? "已保存至最近的中继站" : "尚未经过中继站", Mid, 146, 12, Aqua);
            }
            else if (game.Page == Page.Help)
            {
                Plate(Mid, 150, 470, 231, Ink, Teal);
                Text("信使手册", Mid, 60, 22, Brass);
                Text("左右移动  方向键或 A / D     暂停  Esc", Mid, 92, 14, Paper);
                Text("A / 空格   跳跃、二段跳，长按滑翔", Mid, 117, 14, Paper);
                Text("B / J   按住连发。六颗晶石换六秒三向脉冲。", Mid, 142, 14, Paper);
                Text("拾信补一颗心，路过小邮箱回满体力并保存。", Mid, 167, 14, Paper);
                Text("每站三枚星章：送达、找齐三封信、全程无伤。", Mid, 192, 14, Paper);
                Text("投递后可在信匣读信，集齐三十六封解锁特别回信。", Mid, 217, 14, Aqua);
                Text("巡航 / C   自动前进和连发，手动跳跃，方向键取消。", Mid, 239, 14, Aqua);
            }
            else if (game.Page == Page.Mailbox)
            {
                Stationery("漂流信匣", mailHeading, "mail");
                int letters = game.Book.stages[game.LetterPage].letters;
                for (int i = 0; i < 3; i++)
                {
                    bool read = (letters & (1 << i)) != 0;
                    Center(read ? "mail" : "lock", Mid - 184, 148 + 37 * i, .87f);
                    string line = read ? game.Routes[game.LetterPage].letters[i] : "尚未投递";
                    Text(line, Mid - 160, 148 + 37 * i, 13.5f, read ? Ink : Teal, false);
                }
            }
            else if (game.Page == Page.Brief)
            {
                Stationery(pageHeading, r.sender, r.Guardian == 0 ? "ship" : GuardianArt[r.Guardian]);
                Text(r.intro, Mid - 198, 144, 16, Ink, false);
                Text(r.tip, Mid, 230, 14, Teal);
            }
            else if (game.Page == Page.Result)
            {
                bool failed = game.Run.State == Phase.Failed;
                Stationery(failed ? "信号中断" : "投递成功", pageHeading, failed ? "bot0" : "mail");
                if (failed) Text(game.HasRelay ? "邮袋已留在上一站，可以从那里再出发。" : "再试一次，这趟邮路还在等你。", Mid, 149, 16, Ink);
                else Text(r.reply, Mid - 198, 143, 15, Ink, false);
                if (!failed)
                {
                    Badge(-131, "送达", true); Badge(0, "信件集齐", game.Record.letters == 7);
                    Badge(128, "无伤", game.Record.flawless);
                }
                else Text(r.tip, Mid, 185, 14, Teal);
                Letters(Mid - 125, 229, game.Run.Mail);
                Text(receipt, Mid + 55, 229, 14, Teal);
            }
            else if (game.Page == Page.Ending)
            {
                Stationery("风铃港的早班船", "终章  船长的签收单", "whale");
                Text("十七个人下了船。第十八个是妈妈。\n阿桐还没来得及抱她，怀里先多了一把扳手。\n“十七号的。跑一趟吧，老莫等急了。”", Mid - 198, 145, 16, Ink, false);
                Text(game.Book.Bonus ? "三十六封信都到了。还有一封，收件人是你。" : "邮船已归港。找齐三十六封信，再来拆最后一封。", Mid, 230, 14, Teal);
            }
            else
            {
                Stationery("给阿桐，亲启", "特别回信  寄件人：长鸣号全体乘客", "pilot6");
                Text("我们凑了三十六张回执，给你订了个靠窗的位子。\n船票夹在信里。明天早上八点，别迟到。\n还有，邮袋留在家里。明天你是乘客。", Mid - 198, 144, 15, Ink, false);
                Text("风铃港  /  极光天梯       座位 01       往返", Mid, 230, 15, Red);
            }
        }

        void Badge(int dx, string label, bool earned)
        {
            Center("medal", Mid + dx - 31, 199, .92f, false, earned ? Color.white : Faded);
            Text(label, Mid + dx + 13, 199, 13, earned ? Red : Teal);
        }
    }
}
