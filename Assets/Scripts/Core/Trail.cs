using System;
using System.Collections.Generic;
using System.Globalization;

namespace DinoRescue
{
    public enum TrailKind
    {
        Rock,
        Log,
        Thorns,
        Boulders,
        Nest,
    }

    public struct TrailItem
    {
        public readonly TrailKind Kind;
        public readonly double X,
            Width,
            Height;
        public readonly int NestIndex;
        public bool IsNest
        {
            get { return Kind == TrailKind.Nest; }
        }

        public TrailItem(TrailKind kind, double x, double width, double height, int nestIndex)
        {
            Kind = kind;
            X = x;
            Width = width;
            Height = height;
            NestIndex = nestIndex;
        }
    }

    public sealed class Trail
    {
        public const double Length = 1200;
        public readonly TrailItem[] Items;
        public readonly TrailItem[] Nests;

        public Trail(string csv)
        {
            var items = new List<TrailItem>();
            double previous = -20;
            var nests = new List<TrailItem>();
            foreach (string raw in csv.Split('\n'))
            {
                string row = raw.Trim();
                if (row.Length == 0 || row[0] == '#')
                    continue;
                string[] fields = row.Split(',');
                if (fields.Length != 4)
                    throw new FormatException("Route needs kind, metres, width, height: " + row);
                TrailKind kind = (TrailKind)Enum.Parse(typeof(TrailKind), fields[0], true);
                double x = double.Parse(fields[1], CultureInfo.InvariantCulture);
                double w = double.Parse(fields[2], CultureInfo.InvariantCulture);
                double h = double.Parse(fields[3], CultureInfo.InvariantCulture);
                if (
                    !Enum.IsDefined(typeof(TrailKind), kind)
                    || !(
                        x - previous >= 7
                        && x >= 12
                        && x <= Length - 12
                        && w > 0
                        && h > 0
                        && w <= 1.5
                        && h <= 1.1
                    )
                )
                    throw new FormatException("Unsafe route spacing or dimensions: " + row);
                var item = new TrailItem(kind, x, w, h, kind == TrailKind.Nest ? nests.Count : -1);
                items.Add(item);
                if (item.IsNest)
                    nests.Add(item);
                previous = x;
            }
            if (nests.Count != 3)
                throw new FormatException("The rescue route needs three hatchling nests.");
            Items = items.ToArray();
            Nests = nests.ToArray();
        }
    }

    public enum RunPhase
    {
        Menu,
        Running,
        Paused,
        Sheltered,
        OutOfTime,
    }

    [Flags]
    public enum SoundCue
    {
        None = 0,
        Jump = 1,
        Stumble = 2,
        Rescue = 4,
        Win = 8,
        Lose = 16,
        Start = 32,
    }

    public sealed class RunModel
    {
        public const int Hz = 60,
            Limit = 300 * Hz,
            StumbleLength = 120;
        public const double Speed = 5.0,
            JumpSpeed = 8.6,
            Gravity = 22.0,
            BodyHalfWidth = .24;
        private const int BufferLength = 7;
        public readonly Trail Trail;
        public RunPhase Phase { get; private set; }
        public int Ticks { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Velocity { get; private set; }
        public int Stumble { get; private set; }
        public int Hits { get; private set; }
        public int Rescues { get; private set; }
        public int RescueMask { get; private set; }
        public int LastRescueTick { get; private set; }
        public int NextItem { get; private set; }
        public bool Grounded
        {
            get { return Y <= 0 && Velocity <= 0; }
        }
        public int SecondsLeft
        {
            get { return (Math.Max(0, Limit - Ticks) + Hz - 1) / Hz; }
        }
        private int jumpBuffer;

        public RunModel(Trail trail)
        {
            Trail = trail;
            Phase = RunPhase.Menu;
        }

        public void Start()
        {
            Phase = RunPhase.Running;
            X = 0;
            Y = 0;
            Velocity = 0;
            Ticks = 0;
            Stumble = 0;
            Hits = 0;
            Rescues = 0;
            RescueMask = 0;
            NextItem = 0;
            jumpBuffer = 0;
            LastRescueTick = -1000;
        }

        public void Pause()
        {
            if (Phase == RunPhase.Running)
            {
                Phase = RunPhase.Paused;
                jumpBuffer = 0;
            }
        }

        public void Resume()
        {
            if (Phase == RunPhase.Paused)
                Phase = RunPhase.Running;
        }

        public void ReturnToMenu()
        {
            Phase = RunPhase.Menu;
        }

        public void QueueJump()
        {
            if (Phase == RunPhase.Running)
                jumpBuffer = BufferLength;
        }

        public bool Rescued(int nest)
        {
            return (RescueMask & (1 << nest)) != 0;
        }

        public SoundCue Step()
        {
            if (Phase != RunPhase.Running)
                return SoundCue.None;
            SoundCue cue = SoundCue.None;
            if (jumpBuffer > 0 && Grounded)
            {
                Velocity = JumpSpeed;
                jumpBuffer = 0;
                cue |= SoundCue.Jump;
            }
            if (jumpBuffer > 0)
                jumpBuffer--;
            Ticks++;
            double speed = Stumble > 0 ? Speed * .22 : Speed;
            if (Stumble > 0)
                Stumble--;
            X = Math.Min(Trail.Length, X + speed / Hz);
            Y += Velocity / Hz - Gravity / (2.0 * Hz * Hz);
            Velocity -= Gravity / Hz;
            if (Y <= 0)
            {
                Y = 0;
                Velocity = 0;
            }
            if (NextItem < Trail.Items.Length)
            {
                TrailItem item = Trail.Items[NextItem];
                double halfSpan = item.Width * .5 + BodyHalfWidth;
                double dx = X - item.X;
                if (dx > halfSpan)
                    NextItem++;
                else if (dx >= -halfSpan)
                {
                    if (item.IsNest && Y >= item.Height)
                    {
                        RescueMask |= 1 << item.NestIndex;
                        Rescues++;
                        NextItem++;
                        LastRescueTick = Ticks;
                        cue |= SoundCue.Rescue;
                    }
                    else if (!item.IsNest && Y < item.Height)
                    {
                        Hits++;
                        Stumble = StumbleLength;
                        NextItem++;
                        cue |= SoundCue.Stumble;
                    }
                }
            }
            if (X >= Trail.Length - .000001)
            {
                X = Trail.Length;
                Y = 0;
                Velocity = 0;
                Phase = RunPhase.Sheltered;
                cue |= SoundCue.Win;
            }
            else if (Ticks >= Limit)
            {
                Phase = RunPhase.OutOfTime;
                cue |= SoundCue.Lose;
            }
            return cue;
        }
    }
}
