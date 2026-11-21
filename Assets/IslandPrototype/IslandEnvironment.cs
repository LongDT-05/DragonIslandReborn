using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DragonIslandReborn
{
    sealed class IslandEnvironment : IDisposable
    {
        const string AssetFolder = "IslandPrototype/Environment/";
        const double LoopSeconds = 8;
        const double WeatherSeconds = 48;
        const double CloudSeconds = 96;
        static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int WeatherId = Shader.PropertyToID("_Weather");
        static readonly int CloudPhaseId = Shader.PropertyToID("_CloudPhase");
        static readonly int LightingId = Shader.PropertyToID("_Lighting");

        readonly Texture2D source;
        readonly Texture2D foreground;
        readonly Texture2D broadLeaf;
        readonly Texture2D narrowLeaf;
        readonly Texture2D fireflyGlow;
        readonly Layout layout;
        readonly Material water;
        readonly RenderTexture frame;
        bool eggNestConfigured;
        bool frameReady;
        float weather;
        float night;

        [Serializable]
        sealed class Layout
        {
            public Vector4 treeRect;
            public Vector4 boatRect;
            public Vector4 harbor;
            public Vector4 waterfall;
            public Vector4 lowerWaterfall;
            public Vector2[] leafOrigins;
            public Vector2[] fireflyOrigins;
        }

        public IslandEnvironment(Texture2D source, string islandId)
        {
            this.source = source;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
                return;

            string local = AssetFolder + islandId + "/";
            const string shared = AssetFolder + "Shared/";
            var shader = Resources.Load<Shader>(AssetFolder + "IslandWater");
            var layoutData = Resources.Load<TextAsset>(local + "Layout");
            foreground = Resources.Load<Texture2D>(local + "Foreground");
            var foregroundMask = Resources.Load<Texture2D>(local + "ForegroundMask");
            var mask = Resources.Load<Texture2D>(local + "WaterMask");
            var shore = Resources.Load<Texture2D>(local + "ShoreData");
            var horizonIsland = Resources.Load<Texture2D>(local + "HorizonIsland");
            var details = Resources.Load<Texture2D>(shared + "WaveDetail");
            var ocean = Resources.Load<Texture2D>(shared + "Ocean");
            var skyHorizon = Resources.Load<Texture2D>(shared + "SkyHorizon");
            var clouds = Resources.Load<Texture2D>(shared + "WindClouds");
            var moon = Resources.Load<Texture2D>(shared + "Moon");
            if (shader == null || !shader.isSupported || layoutData == null || foreground == null ||
                foregroundMask == null || mask == null || details == null || ocean == null ||
                skyHorizon == null || horizonIsland == null || clouds == null || moon == null)
                return;

            try
            {
                layout = JsonUtility.FromJson<Layout>(layoutData.text);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"Invalid island environment layout: {local}Layout");
                return;
            }
            if (layout == null)
                return;

            water = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            water.SetTexture("_ForegroundMask", foregroundMask);
            if (shore != null)
            {
                water.SetTexture("_ShoreData", shore);
                water.SetFloat("_ShoreEnabled", 1);
            }
            water.SetTexture("_WaterMask", mask);
            water.SetTexture("_WaveDetail", details);
            water.SetTexture("_Ocean", ocean);
            water.SetTexture("_SkyHorizon", skyHorizon);
            water.SetTexture("_HorizonIsland", horizonIsland);
            water.SetTexture("_WindClouds", clouds);
            water.SetTexture("_Moon", moon);
            SetProp("_GoldenTree", "_TreeRect", local + "GoldenTree", layout.treeRect);
            SetProp("_Boat", "_BoatRect", local + "Boat", layout.boatRect);
            water.SetVector("_Harbor", layout.harbor);
            water.SetVector("_UpperFall", layout.waterfall);
            water.SetVector("_LowerFall", layout.lowerWaterfall);
            broadLeaf = Resources.Load<Texture2D>(shared + "LeafBroad");
            narrowLeaf = Resources.Load<Texture2D>(shared + "LeafNarrow");
            fireflyGlow = Resources.Load<Texture2D>(shared + "Firefly");
            frame = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "Island 1 Water",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        void SetProp(string textureProperty, string rectProperty, string path, Vector4 rect)
        {
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null)
                return;

            water.SetTexture(textureProperty, texture);
            water.SetVector(rectProperty, rect);
        }

        public Texture Frame => frameReady && frame.IsCreated() ? frame : source;
        public bool DrawsEggNest => eggNestConfigured && frameReady && frame.IsCreated();
        public Color WorldTint => Color.Lerp(Color.white, new Color(.55f, .67f, .91f), frameReady ? night : 0);

        public void SetEggNest(Texture2D nest, Rect area)
        {
            if (water == null || nest == null || !water.HasProperty("_EggNestRect")) return;
            water.SetTexture("_EggNest",nest);
            water.SetVector("_EggNestRect",new Vector4(area.x,area.y,area.width,area.height));
            eggNestConfigured = true;
        }

        static Vector4 LightingAt(DateTimeOffset time)
        {
            float hour = (float)time.ToOffset(VietnamOffset).TimeOfDay.TotalHours;
            float sunrise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5 + 40f / 60, 6 + 20f / 60, hour));
            float sunset = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17 + 40f / 60, 18 + 20f / 60, hour));
            float daylight = sunrise * (1 - sunset);
            float sun = Mathf.InverseLerp(5.5f, 18.5f, hour);
            float moon = Mathf.InverseLerp(17.5f, 30.5f, hour < 12 ? hour + 24 : hour);
            float twilight = 1 - Mathf.Abs(daylight * 2 - 1);
            return new Vector4(1 - daylight, sun, moon, twilight);
        }

        public void Render(double time)
        {
            if (water == null)
                return;

            RenderTexture previous = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            try
            {
                if (!frame.IsCreated() && !frame.Create())
                {
                    frameReady = false;
                    return;
                }

                weather = (float)(time % WeatherSeconds / WeatherSeconds);
                float phase = (float)(time % LoopSeconds / LoopSeconds * 2 * Math.PI);
                water.SetFloat(PhaseId, phase);
                water.SetFloat(WeatherId, weather);
                water.SetFloat(CloudPhaseId, (float)(time % CloudSeconds / CloudSeconds));
                Vector4 lighting = LightingAt(DateTimeOffset.UtcNow);
                night = lighting.x;
                water.SetVector(LightingId, lighting);
                GL.sRGBWrite = frame.sRGB;
                Graphics.Blit(foreground, frame, water, 0);
                frameReady = true;
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgbWrite;
            }
        }

        public void DrawLeaves()
        {
            if (!frameReady || !frame.IsCreated() || Event.current.type != EventType.Repaint ||
                layout.leafOrigins == null || layout.leafOrigins.Length == 0)
                return;

            Matrix4x4 scene = GUI.matrix;
            Color tint = GUI.color;
            Color leafTint = tint * WorldTint;
            float breeze = Mathf.Sin(weather * Mathf.PI * 12);
            for (int i = 0; i < 16; i++)
            {
                Texture2D leaf = i % 2 == 0 ? broadLeaf : narrowLeaf;
                if (leaf == null)
                    continue;

                float progress = Mathf.Repeat(weather * (9 + i % 5) + i * .618034f, 1);
                float visibility = Mathf.SmoothStep(0, 1, progress * 11)
                    * Mathf.SmoothStep(0, 1, (1 - progress) * 5);
                Vector2 origin = layout.leafOrigins[i % layout.leafOrigins.Length];
                float flutter = progress * 12 + i * 2.4f;
                var position = new Vector2(
                    origin.x + (i % 4 - 1.5f) * 12 + progress * (44 + i % 5 * 10 + breeze * 10)
                        + Mathf.Sin(flutter) * 7 * progress,
                    origin.y + progress * (75 + i % 6 * 9) + Mathf.Sin(flutter + .7f) * 6 * progress);
                float size = 5 + i % 5;
                float face = .34f + .66f * Mathf.Abs(Mathf.Cos(flutter));
                float leafWidth = size * face;
                GUI.matrix = scene;
                GUIUtility.RotateAroundPivot(i * 43 + progress * (140 + i % 4 * 35), position);
                GUI.color = new Color(leafTint.r, leafTint.g, leafTint.b, tint.a * visibility * .92f);
                GUI.DrawTexture(new Rect(position.x - leafWidth * .5f, position.y - size * .5f,
                    leafWidth, size), leaf, ScaleMode.StretchToFill);
            }
            GUI.matrix = scene;
            GUI.color = tint;
        }

        public void DrawFireflies()
        {
            if (!frameReady || !frame.IsCreated() || night <= .16f || fireflyGlow == null ||
                Event.current.type != EventType.Repaint || layout.fireflyOrigins == null)
                return;

            Color oldTint = GUI.color;
            float visible = Mathf.SmoothStep(0, 1, (night - .16f) / .84f);
            float phase = weather * Mathf.PI * 2;
            for (int i = 0; i < layout.fireflyOrigins.Length * 2; i++)
            {
                Vector2 origin = layout.fireflyOrigins[i % layout.fireflyOrigins.Length];
                float seed = i * 2.399963f;
                float x = origin.x + Mathf.Sin(phase * (6 + i % 5) + seed) * (17 + i % 4 * 5)
                    + Mathf.Cos(phase * 13 + seed) * 7;
                float y = origin.y + Mathf.Cos(phase * (9 + i % 4) + seed) * (12 + i % 3 * 3)
                    + Mathf.Sin(phase * 17 + seed) * 4;
                float pulse = .5f + .5f * Mathf.Sin(phase * (14 + i % 6) + seed);
                pulse *= pulse;
                float radius = 6.5f + pulse * (3f + i % 4);
                GUI.color = new Color(.89f + i % 3 * .045f, .98f, .38f + i % 5 * .065f,
                    visible * (.10f + .88f * pulse));
                GUI.DrawTexture(new Rect(x - radius, y - radius, radius * 2, radius * 2),
                    fireflyGlow, ScaleMode.StretchToFill);
            }
            GUI.color = oldTint;
        }

        public void Dispose()
        {
            frameReady = false;
            if (frame != null)
            {
                frame.Release();
                UnityEngine.Object.Destroy(frame);
            }
            if (water != null)
                UnityEngine.Object.Destroy(water);
        }
    }
}
