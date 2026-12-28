using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DinoRescue.UnityPlayer
{
    [DisallowMultipleComponent]
    public sealed class TrailGame : MonoBehaviour, IFrameCanvas
    {
        private readonly List<Vector3> vertices = new List<Vector3>(1800);
        private readonly List<Vector2> uv = new List<Vector2>(1800);
        private readonly List<Color32> colours = new List<Color32>(1800);
        private readonly List<int> triangles = new List<int>(2700);
        private readonly Dictionary<SoundCue, AudioClip> sounds = new Dictionary<SoundCue, AudioClip>();
        private Camera viewCamera;
        private Mesh mesh;
        private Material material;
        private Texture2D sheet;
        private AudioSource soundSource;
        private GameSession game;
        private TrailView view;
        private Rect display;
        private bool consumeFirstDelta;
        private const string Pref = "AshfallValley.";

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Input.simulateMouseWithTouches = false;
            sheet = Resources.Load<Texture2D>("Art/valley");
            TextAsset cells = Resources.Load<TextAsset>("Art/cells"),
                route = Resources.Load<TextAsset>("Route");
            var shader = Resources.Load<Shader>("TrailAtlas");
            if (!sheet || !cells || !route || !shader)
                throw new InvalidOperationException(
                    "Dino Rescue is missing a resource. Restore Assets/Resources from the project archive."
                );
            sheet.filterMode = FilterMode.Point;
            sheet.wrapMode = TextureWrapMode.Clamp;
            material = new Material(shader);
            material.mainTexture = sheet;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            mesh = new Mesh { name = "Ashfall Valley frame" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Camera matte = new GameObject("Letterbox").AddComponent<Camera>();
            matte.transform.SetParent(transform, false);
            matte.clearFlags = CameraClearFlags.SolidColor;
            matte.backgroundColor = new Color32(21, 37, 38, 255);
            matte.cullingMask = 0;
            matte.depth = -2;
            matte.allowHDR = false;
            viewCamera = new GameObject("Trail camera").AddComponent<Camera>();
            viewCamera.tag = "MainCamera";
            viewCamera.transform.SetParent(transform, false);
            viewCamera.transform.localPosition = new Vector3(0, 0, -10);
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = TrailView.Height * .5f;
            viewCamera.nearClipPlane = .1f;
            viewCamera.farClipPlane = 20;
            viewCamera.clearFlags = CameraClearFlags.SolidColor;
            viewCamera.backgroundColor = new Color32(29, 49, 49, 255);
            viewCamera.allowHDR = false;
            viewCamera.allowMSAA = false;
            viewCamera.depth = 0;
            viewCamera.gameObject.AddComponent<AudioListener>();
            soundSource = gameObject.AddComponent<AudioSource>();
            soundSource.playOnAwake = false;
            soundSource.spatialBlend = 0;
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
                if (cue != SoundCue.None)
                    sounds[cue] = Resources.Load<AudioClip>("Audio/" + cue.ToString().ToLowerInvariant());
            game = new GameSession(
                new Trail(route.text),
                PlayerPrefs.GetInt(Pref + "Ticks"),
                PlayerPrefs.GetInt(Pref + "Brood"),
                PlayerPrefs.GetInt(Pref + "Muted") != 0
            );
            game.TouchHints = Application.isMobilePlatform;
            view = new TrailView(new Atlas(cells.text), this);
            Layout();
            DrawFrame();
        }

        private void Layout()
        {
            if (Screen.width <= 0 || Screen.height <= 0)
                return;
            Rect safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1)
                safe = new Rect(0, 0, Screen.width, Screen.height);
            float scale = Mathf.Min(safe.width / TrailView.Width, safe.height / TrailView.Height);
            float w = TrailView.Width * scale,
                h = TrailView.Height * scale;
            display = new Rect(safe.center.x - w * .5f, safe.center.y - h * .5f, w, h);
            viewCamera.pixelRect = display;
            viewCamera.aspect = TrailView.Width / (float)TrailView.Height;
        }

        private void Update()
        {
            Layout();
            RunPhase before = game.Run.Phase;
            SoundCue cue = SoundCue.None;
            if (Input.GetKeyDown(KeyCode.M))
                game.ToggleSound();
            if (
                Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.P)
                || Input.GetKeyDown(KeyCode.JoystickButton7)
            )
                game.PauseOrResume();
            else if (Input.GetKeyDown(KeyCode.R) && before != RunPhase.Running && before != RunPhase.Menu)
                cue |= game.Restart();
            else if (
                Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetKeyDown(KeyCode.W)
                || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.JoystickButton0)
            )
                cue |= game.Primary();
            else if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began)
                    {
                        game.TouchHints = true;
                        cue |= Tap(touch.position);
                        break;
                    }
                }
            }
            else if (Input.GetMouseButtonDown(0))
                cue |= Tap(Input.mousePosition);
            bool justStarted = before != RunPhase.Running && game.Run.Phase == RunPhase.Running;
            if (!justStarted && !consumeFirstDelta)
                cue |= game.Advance(Time.unscaledDeltaTime);
            consumeFirstDelta = false;
            if (!game.Muted)
            {
                foreach (var pair in sounds)
                    if ((cue & pair.Key) != 0 && pair.Value)
                        soundSource.PlayOneShot(pair.Value, .7f);
            }
            else if (soundSource.isPlaying)
                soundSource.Stop();
            if (game.SettingsChanged)
                Save();
            DrawFrame();
        }

        private SoundCue Tap(Vector2 point)
        {
            if (display.width <= 0 || !display.Contains(point))
                return SoundCue.None;
            float x = (point.x - display.x) * TrailView.Width / display.width;
            float y = (display.yMax - point.y) * TrailView.Height / display.height;
            return game.Pointer(x, y);
        }

        public void Quad(Cell cell, float x, float y, float w, float h, uint colour)
        {
            int at = vertices.Count;
            float x0 = x - TrailView.Width * .5f,
                y0 = TrailView.Height * .5f - y;
            vertices.Add(new Vector3(x0, y0));
            vertices.Add(new Vector3(x0 + w, y0));
            vertices.Add(new Vector3(x0 + w, y0 - h));
            vertices.Add(new Vector3(x0, y0 - h));
            float u0 = cell.X / (float)sheet.width,
                u1 = (cell.X + cell.W) / (float)sheet.width;
            float v0 = 1f - cell.Y / (float)sheet.height,
                v1 = 1f - (cell.Y + cell.H) / (float)sheet.height;
            uv.Add(new Vector2(u0, v0));
            uv.Add(new Vector2(u1, v0));
            uv.Add(new Vector2(u1, v1));
            uv.Add(new Vector2(u0, v1));
            var c = new Color32(
                (byte)(colour >> 24),
                (byte)(colour >> 16),
                (byte)(colour >> 8),
                (byte)colour
            );
            for (int i = 0; i < 4; i++)
                colours.Add(c);
            triangles.Add(at);
            triangles.Add(at + 1);
            triangles.Add(at + 2);
            triangles.Add(at);
            triangles.Add(at + 2);
            triangles.Add(at + 3);
        }

        private void DrawFrame()
        {
            vertices.Clear();
            uv.Clear();
            colours.Clear();
            triangles.Clear();
            view.Draw(game);
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1800, 900, 1));
        }

        private void Save()
        {
            PlayerPrefs.SetInt(Pref + "Ticks", game.BestTicks);
            PlayerPrefs.SetInt(Pref + "Brood", game.BestBrood);
            PlayerPrefs.SetInt(Pref + "Muted", game.Muted ? 1 : 0);
            PlayerPrefs.Save();
            game.Saved();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && game != null)
                game.Suspend();
            consumeFirstDelta = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && game != null)
                game.Suspend();
            consumeFirstDelta = true;
        }

        private void OnDestroy()
        {
            if (mesh)
                Destroy(mesh);
            if (material)
                Destroy(material);
        }
    }
}
