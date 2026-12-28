using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using static DinoRescue.Desktop.SDL;

namespace DinoRescue.Desktop
{
    internal sealed class Player : IFrameCanvas, IDisposable
    {
        internal readonly GameSession Game;
        internal readonly IntPtr Window,
            Renderer;
        private readonly TrailView view;
        private readonly IntPtr texture;
        private readonly uint audio;
        private readonly Dictionary<SoundCue, byte[]> clips = new Dictionary<SoundCue, byte[]>();
        private readonly Dictionary<int, IntPtr> controllers = new Dictionary<int, IntPtr>();
        private readonly string saveFile;
        private float scale = 1,
            ox,
            oy;
        private int renderW = 640,
            renderH = 360;
        private uint lastColour;
        private bool colourSet;
        internal bool Open = true;

        internal Player(string data, string prefs, bool hidden = false)
        {
            SDL_SetMainReady();
            if (SDL_Init(0x20) != 0)
                throw Error("Initialising video");
            // Keyboard and pointer input remain available even without a controller driver.
            SDL_InitSubSystem(0x2000);
            SDL_SetHint("SDL_RENDER_SCALE_QUALITY", "0");
            Window = SDL_CreateWindow(
                "Dino Rescue - Ashfall Valley",
                0x2fff0000,
                0x2fff0000,
                hidden ? 640 : 1280,
                hidden ? 360 : 720,
                0x20u | 0x2000u | (hidden ? 8u : 4u)
            );
            if (Window == IntPtr.Zero)
                throw Error("Opening the game window");
            SDL_SetWindowMinimumSize(Window, 400, 225);
            Renderer = SDL_CreateRenderer(Window, -1, 2 | 4);
            if (Renderer == IntPtr.Zero)
                Renderer = SDL_CreateRenderer(Window, -1, 1);
            if (Renderer == IntPtr.Zero)
                throw Error("Opening the renderer");
            using (var source = File.OpenRead(Path.Combine(data, "valley.rgba.gz")))
            using (var gz = new GZipStream(source, CompressionMode.Decompress))
            using (var reader = new BinaryReader(gz))
            {
                int w = reader.ReadInt32(),
                    h = reader.ReadInt32();
                if (w != 2048 || h != 2048)
                    throw new InvalidDataException("Unexpected atlas dimensions.");
                byte[] bytes = reader.ReadBytes(w * h * 4);
                if (bytes.Length != w * h * 4)
                    throw new InvalidDataException("Incomplete artwork.");
                texture = SDL_CreateTexture(Renderer, Rgba32, 0, w, h);
                if (texture == IntPtr.Zero || SDL_UpdateTexture(texture, IntPtr.Zero, bytes, w * 4) != 0)
                    throw Error("Loading the valley artwork");
                SDL_SetTextureBlendMode(texture, 1);
            }
            if (SDL_InitSubSystem(0x10) == 0)
            {
                AudioSpec desired = new AudioSpec
                {
                    freq = 22050,
                    format = 0x8010,
                    channels = 1,
                    samples = 512,
                };
                audio = SDL_OpenAudioDevice(IntPtr.Zero, 0, ref desired, out _, 0);
                if (audio != 0)
                {
                    foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
                        if (cue != SoundCue.None)
                            clips[cue] = ReadWav(
                                Path.Combine(data, "Audio", cue.ToString().ToLowerInvariant() + ".wav")
                            );
                    SDL_PauseAudioDevice(audio, 0);
                }
            }
            saveFile = prefs;
            int best = 0,
                brood = 0;
            bool mute = false;
            try
            {
                if (File.Exists(prefs))
                {
                    string[] fields = File.ReadAllLines(prefs);
                    if (fields.Length == 3)
                    {
                        int.TryParse(fields[0], out best);
                        int.TryParse(fields[1], out brood);
                        bool.TryParse(fields[2], out mute);
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Game = new GameSession(
                new Trail(File.ReadAllText(Path.Combine(data, "Route.csv"))),
                best,
                brood,
                mute
            );
            view = new TrailView(new Atlas(File.ReadAllText(Path.Combine(data, "cells.csv"))), this);
            Layout();
            for (int i = 0; i < SDL_NumJoysticks(); i++)
                OpenPad(i);
        }

        private static Exception Error(string action)
        {
            return new InvalidOperationException(action + ": " + Marshal.PtrToStringAnsi(SDL_GetError()));
        }

        private static byte[] ReadWav(string path)
        {
            using (var reader = new BinaryReader(File.OpenRead(path)))
            {
                reader.BaseStream.Position = 12;
                while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
                {
                    string id = Encoding.ASCII.GetString(reader.ReadBytes(4));
                    int length = reader.ReadInt32();
                    if (id == "data")
                        return reader.ReadBytes(length);
                    reader.BaseStream.Seek(length + (length & 1), SeekOrigin.Current);
                }
            }
            throw new InvalidDataException("No PCM data in " + path);
        }

        private void OpenPad(int index)
        {
            if (SDL_IsGameController(index) == 0)
                return;
            IntPtr pad = SDL_GameControllerOpen(index);
            if (pad == IntPtr.Zero)
                return;
            int id = SDL_JoystickInstanceID(SDL_GameControllerGetJoystick(pad));
            if (controllers.ContainsKey(id))
                SDL_GameControllerClose(pad);
            else
                controllers.Add(id, pad);
        }

        private void Layout()
        {
            SDL_GetRendererOutputSize(Renderer, out renderW, out renderH);
            scale = Math.Min(renderW / (float)TrailView.Width, renderH / (float)TrailView.Height);
            ox = (renderW - TrailView.Width * scale) * .5f;
            oy = (renderH - TrailView.Height * scale) * .5f;
        }

        public void Quad(Cell cell, float x, float y, float w, float h, uint color)
        {
            if (!colourSet || lastColour != color)
            {
                SDL_SetTextureColorMod(texture, (byte)(color >> 24), (byte)(color >> 16), (byte)(color >> 8));
                SDL_SetTextureAlphaMod(texture, (byte)color);
                lastColour = color;
                colourSet = true;
            }
            var src = new Rect
            {
                x = cell.X,
                y = cell.Y,
                w = cell.W,
                h = cell.H,
            };
            var dst = new FRect
            {
                x = ox + x * scale,
                y = oy + y * scale,
                w = w * scale,
                h = h * scale,
            };
            SDL_RenderCopyF(Renderer, texture, ref src, ref dst);
        }

        internal void Draw(bool present = true)
        {
            Layout();
            ClearClip(Renderer, IntPtr.Zero);
            SDL_SetRenderDrawColor(Renderer, 21, 37, 38, 255);
            SDL_RenderClear(Renderer);
            var clip = new Rect
            {
                x = (int)Math.Round(ox),
                y = (int)Math.Round(oy),
                w = (int)Math.Round(TrailView.Width * scale),
                h = (int)Math.Round(TrailView.Height * scale),
            };
            SDL_RenderSetClipRect(Renderer, ref clip);
            view.Draw(Game);
            if (present)
                SDL_RenderPresent(Renderer);
        }

        internal void Input(Event e, ref SoundCue cue)
        {
            switch (e.type)
            {
                case 0x100:
                    Open = false;
                    break;
                case 0x200:
                    if (e.windowOrButton == 13 || e.windowOrButton == 7)
                        Game.Suspend();
                    else if (e.windowOrButton == 14)
                        Open = false;
                    break;
                case 0x300:
                    if (e.repeat != 0)
                        break;
                    switch (e.keyOrX)
                    {
                        case 32:
                        case 13:
                        case 1073741906:
                        case 119:
                            cue |= Game.Primary();
                            break;
                        case 27:
                        case 112:
                            Game.PauseOrResume();
                            break;
                        case 114:
                            if (Game.Run.Phase != RunPhase.Running && Game.Run.Phase != RunPhase.Menu)
                                cue |= Game.Restart();
                            break;
                        case 109:
                            Game.ToggleSound();
                            break;
                    }
                    break;
                case 0x401:
                    if (e.mouseButton == 1)
                    {
                        Layout();
                        SDL_GetWindowSize(Window, out int w, out int h);
                        if (w > 0 && h > 0 && scale > 0)
                        {
                            float x = (e.keyOrX * (float)renderW / w - ox) / scale,
                                y = (e.y * (float)renderH / h - oy) / scale;
                            if (x >= 0 && x < TrailView.Width && y >= 0 && y < TrailView.Height)
                                cue |= Game.Pointer(x, y);
                        }
                    }
                    break;
                case 0x651:
                    if (e.windowOrButton == 0)
                        cue |= Game.Primary();
                    else if (e.windowOrButton == 6)
                        Game.PauseOrResume();
                    break;
                case 0x653:
                    OpenPad(e.which);
                    break;
                case 0x654:
                    if (controllers.TryGetValue(e.which, out var pad))
                    {
                        SDL_GameControllerClose(pad);
                        controllers.Remove(e.which);
                    }
                    break;
            }
        }

        internal void Frame(double delta, bool present = true)
        {
            SoundCue cue = SoundCue.None;
            RunPhase before = Game.Run.Phase;
            while (SDL_PollEvent(out var e) != 0)
                Input(e, ref cue);
            if (before == RunPhase.Running || Game.Run.Phase != RunPhase.Running)
                cue |= Game.Advance(delta);
            if (audio != 0)
            {
                if (Game.Muted)
                    SDL_ClearQueuedAudio(audio);
                else if (cue != SoundCue.None)
                {
                    foreach (var pair in clips)
                        if ((cue & pair.Key) != 0)
                            SDL_QueueAudio(audio, pair.Value, (uint)pair.Value.Length);
                }
            }
            if (Game.SettingsChanged)
                Save();
            Draw(present);
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(saveFile));
                string temp = saveFile + "." + Environment.ProcessId + ".tmp";
                File.WriteAllLines(
                    temp,
                    new[] { Game.BestTicks.ToString(), Game.BestBrood.ToString(), Game.Muted.ToString() }
                );
                File.Move(temp, saveFile, true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Game.Saved();
        }

        public void Dispose()
        {
            foreach (var p in controllers.Values)
                SDL_GameControllerClose(p);
            if (audio != 0)
                SDL_CloseAudioDevice(audio);
            SDL_DestroyTexture(texture);
            SDL_DestroyRenderer(Renderer);
            SDL_DestroyWindow(Window);
            SDL_Quit();
        }
    }

    internal static class Program
    {
        [STAThread]
        internal static int Main()
        {
            try
            {
                string data = Path.Combine(AppContext.BaseDirectory, "Data");
                string prefs = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AshfallValley",
                    "DinoRescue",
                    "playtest.dat"
                );
                using (var player = new Player(data, prefs))
                {
                    var clock = Stopwatch.StartNew();
                    double last = clock.Elapsed.TotalSeconds;
                    while (player.Open)
                    {
                        double now = clock.Elapsed.TotalSeconds;
                        player.Frame(now - last);
                        last = now;
                        double spare = 1.0 / 60 - (clock.Elapsed.TotalSeconds - now);
                        if (spare > .001)
                            SDL_Delay((uint)(spare * 1000));
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    SDL_ShowSimpleMessageBox(0x10, "Dino Rescue", ex.Message, IntPtr.Zero);
                }
                catch (DllNotFoundException) { }
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }
    }
}
