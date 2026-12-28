using System;
using System.Runtime.InteropServices;

namespace DinoRescue.Desktop
{
    internal static class SDL
    {
        public const uint Rgba32 = 0x16762004; // SDL_PIXELFORMAT_ABGR8888 on little-endian Windows and Linux.

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int x,
                y,
                w,
                h;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FRect
        {
            public float x,
                y,
                w,
                h;
        }

        [StructLayout(LayoutKind.Explicit, Size = 56)]
        public struct Event
        {
            [FieldOffset(0)]
            public uint type;

            [FieldOffset(8)]
            public int which;

            [FieldOffset(12)]
            public byte windowOrButton;

            [FieldOffset(13)]
            public byte repeat;

            [FieldOffset(16)]
            public byte mouseButton;

            [FieldOffset(20)]
            public int keyOrX;

            [FieldOffset(24)]
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct AudioSpec
        {
            public int freq;
            public ushort format;
            public byte channels,
                silence;
            public ushort samples,
                padding;
            public uint size;
            public IntPtr callback,
                userdata;
        }

        private const string L = "SDL2";

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_SetMainReady();

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_Init(uint flags);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_InitSubSystem(uint flags);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_Quit();

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr SDL_GetError();

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_SetHint(string key, string value);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr SDL_CreateWindow(string title, int x, int y, int w, int h, uint flags);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_DestroyWindow(IntPtr window);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_GetWindowSize(IntPtr window, out int w, out int h);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_SetWindowMinimumSize(IntPtr window, int w, int h);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr SDL_CreateRenderer(IntPtr window, int index, uint flags);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_GetRendererOutputSize(IntPtr renderer, out int w, out int h);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_DestroyRenderer(IntPtr renderer);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr SDL_CreateTexture(IntPtr r, uint fmt, int access, int w, int h);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_UpdateTexture(IntPtr t, IntPtr rect, byte[] pixels, int pitch);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_SetTextureBlendMode(IntPtr t, int mode);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_SetTextureColorMod(IntPtr t, byte r, byte g, byte b);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_SetTextureAlphaMod(IntPtr t, byte a);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_DestroyTexture(IntPtr t);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_SetRenderDrawColor(
            IntPtr r,
            byte red,
            byte green,
            byte blue,
            byte alpha
        );

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_RenderClear(IntPtr r);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_RenderSetClipRect(IntPtr r, ref Rect viewport);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_RenderSetClipRect")]
        public static extern int ClearClip(IntPtr r, IntPtr none);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_RenderCopyF(IntPtr r, IntPtr t, ref Rect src, ref FRect dst);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_RenderPresent(IntPtr r);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_PollEvent(out Event evt);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_Delay(uint ms);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_NumJoysticks();

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_IsGameController(int index);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr SDL_GameControllerOpen(int index);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr SDL_GameControllerGetJoystick(IntPtr gamepad);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_JoystickInstanceID(IntPtr joystick);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_GameControllerClose(IntPtr gamepad);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint SDL_OpenAudioDevice(
            IntPtr dev,
            int capture,
            ref AudioSpec desired,
            out AudioSpec actual,
            int changes
        );

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_PauseAudioDevice(uint dev, int pause);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_QueueAudio(uint device, byte[] data, uint len);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_ClearQueuedAudio(uint device);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SDL_CloseAudioDevice(uint device);

        [DllImport(L, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SDL_ShowSimpleMessageBox(
            uint flags,
            string title,
            string msg,
            IntPtr window
        );
    }
}
