using System;
using System.Collections.Generic;
using System.Globalization;

namespace DinoRescue
{
    public struct Cell
    {
        public int X,
            Y,
            W,
            H;
        public float Advance;
    }

    public sealed class Atlas
    {
        private readonly Dictionary<string, Cell> cells = new Dictionary<string, Cell>();
        private readonly Dictionary<string, Cell[]> fonts = new Dictionary<string, Cell[]>();

        public Atlas(string csv)
        {
            foreach (string raw in csv.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;
                string[] c = raw.Trim().Split(',');
                var cell = new Cell
                {
                    X = int.Parse(c[1]),
                    Y = int.Parse(c[2]),
                    W = int.Parse(c[3]),
                    H = int.Parse(c[4]),
                    Advance = float.Parse(c[5], CultureInfo.InvariantCulture),
                };
                cells.Add(c[0], cell);
            }
            foreach (string name in new[] { "mini", "body", "score", "heading" })
            {
                Cell[] glyphs = new Cell[127];
                for (int i = 32; i < 127; i++)
                    glyphs[i] = cells[name + "_" + i];
                fonts.Add(name, glyphs);
            }
        }

        public Cell this[string key]
        {
            get { return cells[key]; }
        }

        public Cell[] Font(string key)
        {
            return fonts[key];
        }
    }

    public interface IFrameCanvas
    {
        // Virtual coordinates start at the upper left. Colour is 0xRRGGBBAA.
        void Quad(Cell cell, float x, float y, float width, float height, uint colour);
    }

    public struct Box
    {
        public readonly int X,
            Y,
            W,
            H;

        public Box(int x, int y, int w, int h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public bool Contains(float x, float y)
        {
            return x >= X && x < X + W && y >= Y && y < Y + H;
        }
    }
}
