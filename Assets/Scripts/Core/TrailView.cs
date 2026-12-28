using System;
using System.Globalization;

namespace DinoRescue
{
    public sealed class TrailView
    {
        public const int Width = 640,
            Height = 360,
            Ground = 263;
        public const float Metre = 37f,
            RunnerX = 143f;
        public static readonly Box StartBox = new Box(30, 246, 164, 37),
            PauseBox = new Box(589, 5, 47, 43),
            MenuSound = new Box(584, 6, 50, 40);
        public static readonly Box ActionBox = new Box(223, 211, 194, 32),
            SecondBox = new Box(223, 249, 194, 30);

        // Keep the family and the cave visible on the victory screen.
        public static int PanelOffset(RunPhase phase)
        {
            return phase == RunPhase.Sheltered ? 116 : 0;
        }

        private const uint White = 0xffffffff,
            Cream = 0xffedc8ff,
            Gold = 0xf4be72ff,
            Ink = 0x1b3033ff,
            Pale = 0xbfcec0ff;
        private const uint Card = 0x213638ff;
        private static readonly string[] Zones = { "FERN FLATS", "CINDER BLUFF", "LANTERN HOLLOW" };
        private static readonly string[] RockArt = { "rock", "log", "thorns", "boulders" };
        private static readonly string[] RunArt =
        {
            "runner0",
            "runner1",
            "runner2",
            "runner3",
            "runner4",
            "runner5",
        };
        private static readonly string[] BroodArt = { "hatch0", "hatch1", "hatch2" };
        private readonly Atlas atlas;
        private readonly IFrameCanvas canvas;
        private readonly Cell pixel;
        private int lastDistance = -1,
            lastTime = -1;
        private string distanceLabel = "",
            timeLabel = "";

        public TrailView(Atlas atlas, IFrameCanvas canvas)
        {
            this.atlas = atlas;
            this.canvas = canvas;
            pixel = atlas["pixel"];
        }

        private void Img(string n, float x, float y, float w, float h, uint color = White)
        {
            if (x + w > 0 && y + h > 0 && x < Width && y < Height && w > 0 && h > 0)
                canvas.Quad(atlas[n], x, y, w, h, color);
        }

        private void Rect(float x, float y, float w, float h, uint color)
        {
            if (w > 0 && h > 0)
                canvas.Quad(pixel, x, y, w, h, color);
        }

        private void Text(
            string value,
            string font,
            float x,
            float y,
            uint color,
            int align = 0,
            float tracking = 0
        )
        {
            Cell[] glyph = atlas.Font(font);
            if (align != 0)
            {
                float width = 0;
                foreach (char c in value)
                    width += glyph[c].Advance + tracking;
                x -= (width - tracking) * (align == 1 ? .5f : 1f);
            }
            foreach (char c in value)
            {
                var g = glyph[c];
                if (c != ' ')
                    canvas.Quad(g, (float)Math.Round(x), y, g.W, g.H, color);
                x += g.Advance + tracking;
            }
        }

        public static string Clock(int seconds)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", seconds / 60, seconds % 60);
        }

        private static int Stage(double x)
        {
            return Math.Min(2, (int)(x / 400));
        }

        private static readonly string[] FernArt = { "fern0", "fern1", "fern2", "fern3" };
        private static readonly string[] Gliding = { "glider0", "glider1", "glider2", "glider1" };
        private static readonly string[] NestScores = { "0/3", "1/3", "2/3", "3/3" };
        private static readonly string[] Sky = { "sky0", "sky1", "sky2" };
        private static readonly string[] Mountains = { "ridge0", "ridge1", "ridge2" };
        private static readonly string[] Trees = { "trees0", "trees1", "trees2" };
        private static readonly string[] Copse = { "copse0", "copse1", "copse2" };
        private static readonly string[] Soil = { "soil0", "soil1", "soil2" };
        private static readonly uint[] Mist = { 0xb7a191ff, 0xb39a91ff, 0xab9b92ff };
        private static readonly uint[] Woods = { 0x587774ff, 0x526f73ff, 0x526e74ff };

        private void Repeat(string name, int y, int h, int period, double scroll)
        {
            float first = -(int)(scroll % period);
            for (float x = first; x < Width; x += period)
                Img(name, x, y, period, h);
        }

        private void Layers(int zone, double x, double time)
        {
            Img(Sky[zone], 0, 0, Width, 279);
            Repeat(Mountains[zone], 70, 153, 800, x * Metre * .075);
            Rect(0, 223, Width, Ground - 223, Mist[zone]);
            // Distant fliers stay above the playable area and have no colliders.
            for (int i = 0; i < 3; i++)
            {
                float birdX = (float)((time * 18 + 298 + 1340 - i * 26) % 1340) - 105;
                float birdY = 89 + i * 6 + (float)Math.Sin(time * .7 + i) * 4;
                float birdW = 31 - i * 5;
                Img(Gliding[((int)(time * 3) + i) % 4], birdX, birdY, birdW, birdW * .475f, 0xffffffac);
            }
            Repeat(Trees[zone], 126, 112, 720, x * Metre * .18);
            Rect(0, 238, Width, Ground - 238, Woods[zone]);
            Repeat(Copse[zone], 166, 98, 720, x * Metre * .35);
            Repeat("bank", Ground - 9, 9, 164, x * Metre * .85);
            Repeat(Soil[zone], Ground, Height - Ground + 2, 320, x * Metre);
        }

        private void Ash(RunModel run)
        {
            // Ash drifts behind the trail so it never conceals a hazard or blocks input.
            float progress = (float)run.Ticks / RunModel.Limit;
            float seconds = run.Ticks / (float)RunModel.Hz;
            Rect(0, 0, Width, Ground, 0x563a3300u | (uint)(progress * 42));
            int count = 6 + (int)(progress * progress * 40);
            for (int i = 0; i < count; i++)
            {
                float x = (i * 197 + seconds * (22 + i % 5 * 4)) % (Width + 12) - 6;
                float y = (i * 71 + seconds * (9 + i % 7)) % (Ground + 12) - 12;
                Rect(x, y, i % 4 == 0 ? 3 : 1, 1, i % 3 == 0 ? 0x4635377au : 0xffda9d95u);
            }
        }

        private void World(RunModel run)
        {
            Layers(Stage(run.X), run.X, run.Ticks / (double)RunModel.Hz);
            Ash(run);
            float caveX = RunnerX + (float)(Trail.Length - run.X) * Metre;
            if (caveX < Width + 160)
                Img("cave", caveX - 156, Ground - 162, 298, 165);
            // Last direction marker stands on the far edge of the path, past the final rock.
            float signX = caveX - Metre * 15;
            Img("caveSign", signX - 20, Ground - 42, 41, 36);
            int firstVisible = Math.Max(0, run.NextItem - 2);
            for (int i = firstVisible; i < run.Trail.Items.Length; i++)
            {
                TrailItem item = run.Trail.Items[i];
                float sx = RunnerX + (float)(item.X - run.X) * Metre;
                if (sx > Width + 55)
                    break;
                if (sx < -60)
                    continue;
                if (item.IsNest)
                {
                    Img("nest", sx - 19, Ground - 27, 38, 28);
                    if (!run.Rescued(item.NestIndex))
                    {
                        int bob = (int)(1 + Math.Sin(run.Ticks * .09));
                        Img(BroodArt[item.NestIndex], sx - 12, Ground - 43 - bob, 25, 20);
                        Img("spark", sx - 3, Ground - 54 - bob, 7, 8, Gold);
                        if (sx > RunnerX + 50 && sx < Width - 54)
                        {
                            Rect(sx - 49, Ground - 78, 98, 18, 0x203c35ee);
                            Text("JUMP TO RESCUE", "mini", sx, Ground - 75, Gold, 1);
                        }
                    }
                }
                else
                {
                    float w = (float)item.Width * Metre + 5,
                        h = (float)item.Height * Metre + 4;
                    Img("shadow", sx - w * .56f, Ground - 4, w * 1.12f, 9);
                    Img(RockArt[(int)item.Kind], sx - w / 2, Ground - h + 2, w, h);
                }
            }
            DrawHatchlings(run, firstVisible);
            float y = (float)run.Y * Metre;
            Img("shadow", RunnerX - 17, Ground - 3, 35 - Math.Min(12, y * .15f), 7);
            float slip = run.Stumble > 0 && run.Y < .12 ? (float)Math.Sin(run.Stumble * .15) * 1.4f : 0;
            string frame = run.Y > .035 ? "air" : RunArt[(int)(run.X * 2.15) % 6];
            Img(frame, RunnerX - 43, Ground - 46 - y + slip, 81, 50);
            if (run.Stumble > 80)
            {
                for (int k = 0; k < 3; k++)
                {
                    float t = (120 - run.Stumble) / 40f;
                    float x = RunnerX - 14 - k * 5 - t * 14;
                    Rect(x, Ground - 2 - t * (6 + k), 3, 2, 0xdbb886bb);
                }
            }
            int scroll = (int)(run.X * Metre * 1.05);
            int seed = scroll / 178;
            for (int i = seed; i <= seed + 4; i++)
            {
                float x = i * 178 - scroll;
                float h = 24 + (i * 11) % 27;
                Img(FernArt[i % 4], x, Height - h + 2, h * 1.9f, h);
            }
        }

        private void DrawHatchlings(RunModel run, int firstVisible)
        {
            int rank = 0;
            foreach (TrailItem nest in run.Trail.Nests)
            {
                if (!run.Rescued(nest.NestIndex))
                    continue;
                rank++;
                // Wait at the nest until the parent has made room for the new follower.
                float gap = 32 + rank * 21;
                double position = Math.Max(nest.X, run.X - gap / Metre);
                float x = RunnerX + (float)(position - run.X) * Metre;
                float hop = (float)Math.Abs(Math.Sin(run.Ticks * .13 - rank * .8)) * 2.5f;
                // Place each leap by trail distance. A stumble can change the parent's speed
                // while a hatchling is still mid-jump over an earlier obstacle.
                for (int i = firstVisible; i < run.Trail.Items.Length; i++)
                {
                    TrailItem item = run.Trail.Items[i];
                    double offset = (item.X - position) / 1.75;
                    if (offset > 1)
                        break;
                    if (offset < -1)
                        continue;
                    float clearance = (float)(item.Height * Metre + 15);
                    hop += clearance * (1 - (float)(offset * offset));
                }
                Img("shadow", x - 10, Ground - 2, 18, 5);
                Img(BroodArt[nest.NestIndex], x - 12, Ground - 20 - hop, 24, 20);
            }
        }

        private void Hud(GameSession game)
        {
            RunModel r = game.Run;
            Rect(12, 12, 101, 38, 0x1e3336ed);
            Rect(12, 12, 3, 38, r.SecondsLeft <= 30 ? 0xe68f6aff : Gold);
            Text("TIME LEFT", "mini", 21, 14, Pale);
            if (r.SecondsLeft != lastTime)
            {
                lastTime = r.SecondsLeft;
                timeLabel = Clock(lastTime);
            }
            Text(timeLabel, "score", 21, 20, r.SecondsLeft <= 30 ? 0xffa47bff : Cream);
            Rect(121, 12, 320, 38, 0x1e3336ed);
            Text(Zones[Stage(r.X)], "mini", 131, 15, Cream, 0, .3f);
            int metres = (int)Math.Ceiling(Math.Max(0, Trail.Length - r.X) - .000001);
            if (metres != lastDistance)
            {
                lastDistance = metres;
                distanceLabel = "CAVE  " + metres.ToString(CultureInfo.InvariantCulture) + " m";
            }
            Text(distanceLabel, "mini", 431, 15, Pale, 2);
            Rect(132, 36, 298, 3, 0x506365ff);
            Rect(132, 36, Math.Max(1, 298 * (float)(r.X / Trail.Length)), 3, Gold);
            foreach (TrailItem a in r.Trail.Nests)
            {
                float xx = 132 + 298 * (float)(a.X / Trail.Length);
                Rect(xx, 34, 3, 7, r.Rescued(a.NestIndex) ? Gold : 0x97a799ff);
            }
            Rect(449, 12, 137, 38, 0x1e3336ed);
            Text("HATCHLINGS", "mini", 458, 15, Pale);
            for (int i = 0; i < 3; i++)
                Img(BroodArt[i], 457 + i * 17, 29, 16, 13, r.Rescued(i) ? White : 0x718582e0);
            Text(NestScores[r.Rescues], "body", 577, 26, Cream, 2);
            Rect(594, 12, 34, 38, 0x1e3336ed);
            Rect(605, 25, 4, 12, Cream);
            Rect(614, 25, 4, 12, Cream);
            if (r.Stumble > 0)
            {
                Rect(229, 60, 182, 23, 0x352e2aeb);
                Text("STUMBLED   /   SLOW FOR 2s", "mini", 320, 65, 0xffc68dff, 1);
            }
            else if (r.Ticks - r.LastRescueTick < 110)
            {
                Rect(240, 60, 160, 23, 0x203c35eb);
                Text("HATCHLING RESCUED", "mini", 320, 65, Gold, 1, .3f);
            }
            if (r.X < 27 && r.Ticks > 15)
            {
                Rect(150, 308, 340, 23, 0x233734eb);
                Text(
                    game.TouchHints ? "TAP THE TRAIL TO JUMP" : "SPACE / UP / GAMEPAD A  TO JUMP",
                    "mini",
                    320,
                    313,
                    Cream,
                    1,
                    .25f
                );
            }
        }

        private void Button(Box box, string label, bool primary, int offset = 0)
        {
            box = new Box(box.X + offset, box.Y, box.W, box.H);
            Rect(box.X, box.Y + 2, box.W, box.H, 0x14292dbb);
            Rect(box.X, box.Y, box.W, box.H, primary ? Gold : 0x384e50ff);
            Text(
                label,
                "body",
                box.X + box.W / 2f,
                box.Y + (box.H - 17) / 2f,
                primary ? Ink : Cream,
                1,
                .35f
            );
        }

        private void Sound(bool muted)
        {
            Rect(592, 12, 35, 28, 0x203639eb);
            Rect(600, 24, 3, 5, Cream);
            Rect(603, 22, 2, 9, Cream);
            Rect(605, 20, 3, 13, Cream);
            if (muted)
            {
                Rect(612, 24, 2, 2, Gold);
                Rect(614, 26, 2, 2, Gold);
                Rect(616, 24, 2, 2, Gold);
                Rect(612, 28, 2, 2, Gold);
                Rect(616, 28, 2, 2, Gold);
            }
            else
            {
                Rect(611, 23, 2, 7, Gold);
                Rect(615, 21, 2, 11, Gold);
            }
        }

        private void Title(GameSession s)
        {
            double t = s.MenuTime;
            Layers(0, 82, t);
            Img("cave", 505, 158, 169, 106, 0xabc4b7ec);
            Img("shadow", 388, 254, 136, 14);
            Img("runner0", 330, 113 + (float)Math.Sin(t * 1.6), 240, 160);
            Img("hatch0", 366, 231, 41, 32);
            Img("hatch1", 337, 242, 29, 23);
            Img("fern2", 463, 277, 174, 90);
            Img("fern0", 557, 247, 207, 111);
            Img("shade", 0, 0, 410, 360);
            Rect(32, 33, 16, 2, Gold);
            Text("ASHFALL VALLEY", "mini", 54, 27, Gold, 0, 1.2f);
            Img("titleDino", 27, 50, atlas["titleDino"].W, atlas["titleDino"].H, Cream);
            Img("titleRescue", 28, 110, atlas["titleRescue"].W, atlas["titleRescue"].H, Gold);
            Text("Reach the cave in five minutes.", "body", 31, 186, Cream);
            Text("Jump over rocks and rescue hatchlings.", "body", 31, 205, Cream);
            Button(StartBox, "START RUN", true);
            Text(s.TouchHints ? "TAP TO BEGIN" : "ENTER / SPACE / GAMEPAD A", "mini", 31, 291, Pale, 0, .25f);
            if (s.BestTicks > 0)
                Text(
                    "BEST  " + Clock((s.BestTicks + 59) / 60) + "     BROOD  " + s.BestBrood + "/3",
                    "mini",
                    31,
                    324,
                    Cream
                );
            Sound(s.Muted);
        }

        private void Modal(GameSession s)
        {
            RunModel r = s.Run;
            bool pause = r.Phase == RunPhase.Paused;
            bool safe = r.Phase == RunPhase.Sheltered;
            int offset = PanelOffset(r.Phase),
                center = 320 + offset;
            if (!safe)
                Rect(0, 0, 640, 360, 0x10232982);
            Rect(150 + offset, 65, 340, 225, 0x0d202662);
            Rect(148 + offset, 61, 344, 228, Card);
            Rect(148 + offset, 61, 344, 3, Gold);
            Text("ASHFALL VALLEY", "mini", center, 77, Gold, 1, 1.1f);
            Text(
                pause ? "Trail paused"
                    : safe ? "Shelter reached"
                    : "Time ran out",
                "heading",
                center,
                92,
                Cream,
                1
            );
            if (pause)
            {
                Text("Outrun the ash. Reach the cave in five minutes.", "body", center, 150, Pale, 1);
                Text(
                    s.TouchHints
                        ? "Tap the trail to jump obstacles and collect hatchlings."
                        : "Space / Up / A jumps.  P / Esc pauses.",
                    "mini",
                    center,
                    173,
                    Pale,
                    1
                );
                Sound(s.Muted);
                Button(ActionBox, "RESUME RUN", true);
                Button(SecondBox, "RESTART RUN", false);
            }
            else
            {
                string first = safe
                    ? (
                        r.Rescues == 3
                            ? "The whole family made it to shelter!"
                            : "You made it. Find all three nests next time."
                    )
                    : "The ash caught up. Jump to keep your speed.";
                Text(first, "body", center, 148, Pale, 1);
                if (safe)
                    Text(
                        "TIME  " + Clock((r.Ticks + 59) / 60) + "     HATCHLINGS  " + r.Rescues + "/3",
                        "mini",
                        center,
                        176,
                        Gold,
                        1,
                        .2f
                    );
                else
                    Text(
                        "DISTANCE  " + (int)r.X + " / 1200 m     HATCHLINGS  " + r.Rescues + "/3",
                        "mini",
                        center,
                        176,
                        Gold,
                        1,
                        .15f
                    );
                Button(ActionBox, "RUN AGAIN", true, offset);
                Button(SecondBox, "MAIN MENU", false, offset);
            }
        }

        public void Draw(GameSession s)
        {
            if (s.Run.Phase == RunPhase.Menu)
            {
                Title(s);
                return;
            }
            World(s.Run);
            if (s.Run.Phase == RunPhase.Running)
                Hud(s);
            else
                Modal(s);
        }
    }
}
