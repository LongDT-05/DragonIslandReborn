using System;
using System.Globalization;
using UnityEngine;

namespace DragonIslandReborn
{
    public sealed partial class IslandConstruction : MonoBehaviour
    {
        const int MaxLevel = BuildingEconomy.MaxLevel;
        const int StartingGold = 50000;
        const string SaveKey = "DragonIsland.Reborn.Construction.v1";
        static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        static readonly string[] names =
        {
            "Gốc Cây Vàng", "Nấm Thông Thái", "Mỏ Hổ Phách", "Mỏ Thạch Anh"
        };
        static readonly string[] produces =
        {
            "Sinh vàng", "Sinh kinh nghiệm cho người chơi",
            "Hổ Phách · lai rồng 1–15 sao", "Thạch Anh · lai rồng 16–24 sao"
        };
        static readonly int[] milestones = { 1, 5, 10, 15, 20, 25, 30 };
        static readonly int[] prices = BuildingEconomy.BuildPrices;
        static readonly string[] units = { "vàng", "EXP", "Hổ Phách", "Thạch Anh" };
        static readonly string[] keys = { "gold", "wisdom", "amber", "quartz" };
        static readonly Vector2[] anchors =
        {
            new Vector2(.233f, .506f), new Vector2(.641f, .355f),
            new Vector2(.801f, .498f), new Vector2(.735f, .657f)
        };
        static readonly Color[] startColors =
        {
            new Color(1f,.94f,.55f), new Color(.48f,.86f,1f),
            new Color(1f,.86f,.44f), new Color(.70f,1f,.81f)
        };
        static readonly Color[] endColors =
        {
            new Color(1f,.65f,.27f), new Color(.77f,.55f,1f),
            new Color(1f,.42f,.17f), new Color(.11f,.88f,.85f)
        };

        [Serializable]
        public sealed class Plot
        {
            public int kind = -1;
            public int level;
            public long stored;
            public long since;
        }

        [Serializable]
        public sealed class SaveData
        {
            public long gold = StartingGold;
            public long diamonds;
            public long xp;
            public long amber;
            public long quartz;
            public Plot[] plots = { new Plot(), new Plot(), new Plot(), new Plot() };
        }

        SaveData save;
        Texture2D island;
        IslandEnvironment environment;
        Texture2D sign;
        readonly Texture2D[,] art = new Texture2D[4, 7];
        readonly Texture2D[,] accentArt = new Texture2D[4, 7];
        readonly Texture2D[,] idleArt = new Texture2D[2, 7];
        readonly Texture2D[,] idleAccentArt = new Texture2D[2, 7];
        const int IdleColumns = 6;
        const int IdleRows = 4;
        const int IdlePadding = 12;
        enum Window { None, Catalog, Build, Radial, Info, Upgrade, Sell, Breeding }
        Window window;
        int choice = -1;
        readonly float[] effectUntil = new float[4];
        readonly int[] formerLevel = new int[4];
        const float BuildEffectDuration = 2.04f;
        const float RevealTime = .82f;
        string announcement;
        float announcementUntil;
        GUIStyle systemNotice;
        int pressedPlot = -1;
        int harvestedPlot = -1;
        Vector2 pressOrigin;
        float pressStarted;
        const float HoldSeconds = .36f;
        long now;
        static readonly Color edge = new Color(.80f,.65f,.34f);
        static readonly Color paper = new Color(.061f,.16f,.125f,.99f);
        static readonly Color well = new Color(.092f,.238f,.186f);
        static readonly Color cream = new Color(1f,.95f,.82f);

        readonly RectInt[,] visible = new RectInt[4, 7];
        readonly System.Collections.Generic.Dictionary<string, Texture2D> interfaceArt = new();
        [Serializable] sealed class VisualBounds { public int[] pixels; }
        GUIStyle action;
        GUIStyle center;
        GUIStyle bigIcon;
        GUIStyle headingStyle;

        GUIStyle title;
        GUIStyle detail;
        GUIStyle buildingLabel;
        GUIStyle signLabel;
        GUIStyle panel;
        Font displayFont;
        Font bodyFont;
        Font noticeFont;
        GUIStyle closeLabel;
        int selected = -1;

        void Awake()
        {
            save = Load();
            now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var plot in save.plots)
                if (plot.kind >= 0 && plot.since == 0) plot.since = now;
            Refresh(now);
            Store();
            island = Resources.Load<Texture2D>("IslandPrototype/Island");
            if (island != null)
                environment = new IslandEnvironment(island, "Island01");
            sign = Resources.Load<Texture2D>("IslandPrototype/Interface/empty-plot");
            LoadBreedingArt();
            environment?.SetEggNest(breedingArt["EggNestClean"],EggNestBounds);
            displayFont = Resources.Load<Font>("IslandPrototype/Interface/Baloo2-ExtraBold");
            bodyFont = Resources.Load<Font>("IslandPrototype/Interface/Nunito-SemiBold");
            noticeFont = Resources.Load<Font>("IslandPrototype/Interface/Nunito-SemiBoldItalic");
            var boundsFile = Resources.Load<TextAsset>("IslandPrototype/VisualBounds");
            var bounds = boundsFile == null ? null : JsonUtility.FromJson<VisualBounds>(boundsFile.text)?.pixels;
            foreach (string key in new[] { "panel",
                "info", "upgrade", "sell", "ready", "diamond", "goldcoin",
                "burst-glow", "burst-spark", "burst-ring", "heaven-beam",
                "plinth", "control-bevel", "card-waves", "corner-vine", "title-plaque", "button-gold", "button-violet" })
                interfaceArt[key] = Resources.Load<Texture2D>("IslandPrototype/Interface/" + key);
            for (int kind = 0; kind < keys.Length; kind++)
                for (int tier = 0; tier < milestones.Length; tier++)
                {
                    string path = $"IslandPrototype/{keys[kind]}-lv{milestones[tier]:00}";
                    art[kind, tier] = Resources.Load<Texture2D>(path);
                    accentArt[kind, tier] = Resources.Load<Texture2D>(path + "-accent");
                    var texture = art[kind, tier];
                    int i = (kind * milestones.Length + tier) * 4;
                    if (texture != null)
                        visible[kind,tier] = bounds != null && i + 3 < bounds.Length
                            ? new RectInt(bounds[i],bounds[i+1],bounds[i+2],bounds[i+3])
                            : new RectInt(0,0,texture.width,texture.height);
                }
        }

        void LateUpdate()
        {
            environment?.Render(Time.unscaledTimeAsDouble);
        }

        void OnDestroy()
        {
            environment?.Dispose();
        }

        static SaveData Load()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                return IsValid(data) ? data : new SaveData();
            }
            catch (ArgumentException)
            {
                return new SaveData();
            }
        }

        static bool IsValid(SaveData data)
        {
            if (data == null || data.gold < 0 || data.diamonds < 0 || data.xp < 0 || data.amber < 0 || data.quartz < 0 || data.plots == null || data.plots.Length != 4)
                return false;
            var counts = new int[4];
            foreach (var plot in data.plots)
            {
                if (plot == null || plot.stored < 0 || plot.since < 0) return false;
                if (plot.kind == -1)
                {
                    if (plot.level != 0) return false;
                    continue;
                }
                if (plot.kind < 0 || plot.kind >= counts.Length ||
                    plot.level < 1 || plot.level > MaxLevel || ++counts[plot.kind] > 2)
                    return false;
            }
            return true;
        }

        void Store()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        int Count(int kind)
        {
            int count = 0;
            foreach (var plot in save.plots)
                if (plot.kind == kind) count++;
            return count;
        }

        void Update()
        {
            long time = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (time == now) return;
            now = time;
            Refresh(now);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && save != null) Store();
        }

        void OnApplicationQuit()
        {
            if (save != null) Store();
        }

        void Refresh(long time)
        {
            bool changed = false;
            foreach (var plot in save.plots)
            {
                if (plot.kind < 0) continue;
                var result = BuildingEconomy.Accrue(plot.kind, plot.level, plot.stored, plot.since, time);
                changed |= result.amount != plot.stored;
                plot.stored = result.amount;
                plot.since = result.since;
            }
            if (changed) Store();
        }

        void Open(Window next)
        {
            if (window == Window.Breeding && next != Window.Breeding)
                breeding.CancelCast();
            window = next;
            pressedPlot = -1;
            if (next == Window.None) selected = -1;
        }

        void Celebrate(int previousLevel)
        {
            formerLevel[selected] = previousLevel;
            effectUntil[selected] = Time.unscaledTime + BuildEffectDuration;
        }

        bool CanBuild(int kind) => Count(kind) < 2 && save.gold >= prices[kind];

        void Build(int kind)
        {
            if (selected < 0 || save.plots[selected].kind != -1 || !CanBuild(kind)) return;
            save.plots[selected] = new Plot { kind = kind, level = 1, since = now };
            save.gold -= prices[kind];
            Store();
            Celebrate(0);
            Open(Window.None);
        }

        void Upgrade(bool diamonds)
        {
            var plot = save.plots[selected];
            if (plot.kind < 0 || plot.level >= MaxLevel) return;
            int price = BuildingEconomy.Price(plot.level, diamonds);
            if ((diamonds ? save.diamonds : save.gold) < price) return;

            if (diamonds) save.diamonds -= price;
            else save.gold -= price;
            int chance = BuildingEconomy.Chance(plot.level, diamonds);
            bool success = UnityEngine.Random.Range(0, 100) < chance;
            if (success)
            {
                Refresh(now);
                plot.level++;
                plot.since = now;
                Celebrate(plot.level - 1);
                Open(Window.None);
            }
            else
            {
                Announce("Nâng cấp thất bại");
            }
            Store();
        }

        void Harvest(Plot plot)
        {
            if (plot.stored <= 0) return;
            bool full = plot.stored >= BuildingEconomy.Capacity(plot.kind, plot.level);
            switch (plot.kind)
            {
                case 0: save.gold += plot.stored; break;
                case 1: save.xp += plot.stored; break;
                case 2: save.amber += plot.stored; break;
                case 3: save.quartz += plot.stored; break;
            }
            plot.stored = 0;
            if (full) plot.since = now;
        }

        void Sell()
        {
            var plot = save.plots[selected];
            if (plot.kind < 0) return;
            Harvest(plot);
            save.gold += prices[plot.kind];
            save.plots[selected] = new Plot();
            harvestedPlot = -1;
            Store();
            Open(Window.None);
            Announce("Bán công trình thành công");
        }

#if UNITY_EDITOR
        public void CreditTestFunds()
        {
            save.gold += 12000000000L;
            save.diamonds += 20000;
            Store();
        }
#endif

        void SetUpStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 29, fontStyle = FontStyle.Bold };
            detail = new GUIStyle(GUI.skin.label) { fontSize = 17 };
            buildingLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f,.96f,.83f) }
            };
            signLabel = new GUIStyle(buildingLabel)
            {
                fontSize = 11,
                normal = { textColor = new Color(1f,.91f,.71f) }
            };

            action = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold,
                normal = { textColor = cream }
            };
            panel = new GUIStyle { border = new RectOffset(38,38,38,38) };
            panel.normal.background = interfaceArt["panel"];
            closeLabel = new GUIStyle(action)
            {
                fontSize = 26,
                normal = { textColor = Color.white }
            };
            if (displayFont != null)
            {
                title.font = displayFont;
                title.fontStyle = FontStyle.Normal;
                action.font = displayFont;
                action.fontStyle = FontStyle.Normal;
            }
            if (bodyFont != null)
            {
                detail.font = bodyFont;
                buildingLabel.font = bodyFont;
                buildingLabel.fontStyle = FontStyle.Normal;
            }
            if (displayFont != null)
            {
                signLabel.font = displayFont;
                signLabel.fontStyle = FontStyle.Normal;
            }
            center = new GUIStyle(buildingLabel) { fontSize = 16 };
            systemNotice = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Italic,
                normal = { textColor = Color.white }
            };
            if (noticeFont != null)
            {
                systemNotice.font = noticeFont;
                systemNotice.fontStyle = FontStyle.Normal;
            }
            bigIcon = new GUIStyle(buildingLabel) { fontSize = 24 };
            title.normal.textColor = cream;
            headingStyle = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter };
            detail.normal.textColor = cream;
        }

        void OnGUI()
        {
            SetUpStyles();
            var oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var margin = new Vector2((Screen.width - 1280 * scale) * .5f, (Screen.height - 720 * scale) * .5f);
            GUI.matrix = Matrix4x4.TRS(margin, Quaternion.identity, new Vector3(scale, scale, 1));

            Texture background = environment?.Frame ?? island;
            if (background != null)
                GUI.DrawTexture(new Rect(0, 0, 1280, 720), background, ScaleMode.StretchToFill);
            DrawIslandEgg(background != null);
            environment?.DrawLeaves();
            DrawWallet();
            for (int i = 0; i < anchors.Length; i++)
            {
                var plot = save.plots[i];
                Rect area = PlotArea(i);
                float elapsed = EffectElapsed(i);
                if (plot.kind < 0)
                {
                    DrawEmptyPlot(i);
                    continue;
                }

                Rect target = FitBuilding(plot.kind,plot.level,area,i);
                bool playingEffect = elapsed < BuildEffectDuration;
                if (playingEffect) DrawEffect(target,elapsed,false);
                int displayedLevel = elapsed < RevealTime ? formerLevel[i] : plot.level;
                Rect painted = displayedLevel == plot.level || displayedLevel == 0
                    ? target : FitBuilding(plot.kind,displayedLevel,area,i);
                if (displayedLevel > 0)
                    DrawPlot(i,displayedLevel,painted,elapsed);
                if (playingEffect) DrawEffect(target,elapsed,true);
            }
            environment?.DrawFireflies();
            if (window == Window.Radial) DrawRadial();
            else if (window != Window.None)
            {
                Fill(new Rect(0,0,1280,720),new Color(.01f,.035f,.045f,.38f));
                Matrix4x4 sceneMatrix = GUI.matrix;
                GUI.matrix = sceneMatrix * Matrix4x4.TRS(new Vector3(38.4f,21.6f,0),
                    Quaternion.identity,new Vector3(.94f,.94f,1));
                DrawMenu();
                GUI.matrix = sceneMatrix;
            }
            else
            {
                if (DrawBreedingTrigger())
                    Open(Window.Breeding);
                else
                {
                    HandleIslandPress(Event.current);
                    if (pressedPlot >= 0 && Time.unscaledTime - pressStarted >= HoldSeconds)
                        DrawStock(pressedPlot);
                }
            }
            DrawAnnouncement();
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Open(Window.None);
                Event.current.Use();
            }
            GUI.matrix = oldMatrix;
        }

        void DrawEmptyPlot(int index)
        {
            Vector2 anchor = Anchor(index);
            if (sign != null)
            {
                Color previous = GUI.color;
                GUI.color = previous * (environment?.WorldTint ?? Color.white);
                GUI.DrawTexture(new Rect(anchor.x-44,anchor.y-50,88,58),sign);
                GUI.color = previous;
                GUI.Label(new Rect(anchor.x-41,anchor.y-43,82,24),"ĐẤT TRỐNG",signLabel);
            }
            else
                GUI.Label(PlotArea(index),"ĐẤT TRỐNG",buildingLabel);
        }

        void DrawPlot(int index,int displayedLevel,Rect painted,float elapsed)
        {
            var plot = save.plots[index];
            bool idle = elapsed >= BuildEffectDuration;
            float shadowWidth = painted.width*.70f;
            Circle(new Rect(painted.center.x-shadowWidth/2,painted.yMax-12,shadowWidth,13),
                new Color(.10f,.19f,.06f,.31f));
            Color previous = GUI.color;
            GUI.color = previous * (environment?.WorldTint ?? Color.white);
            DrawBuildingSprite(plot.kind,displayedLevel,painted,idle ? index : -1);
            GUI.color = previous;
            if (idle && plot.kind == 1) DrawSpore(painted,index);
            if (idle && plot.stored >= BuildingEconomy.Capacity(plot.kind,plot.level))
                Icon(ReadyRect(painted,index),"ready");
        }

        static Rect ReadyRect(Rect painted,int index)
        {
            float y = painted.y - 25 + 3f*Mathf.Sin(Time.unscaledTime*5.75f+index);
            return new Rect(painted.center.x-15,y,30,30);
        }

        int PlotAt(Vector2 position)
        {
            for (int i = anchors.Length-1; i >= 0; i--)
            {
                var plot = save.plots[i];
                var area = PlotArea(i);
                if (plot.kind < 0)
                {
                    if (area.Contains(position)) return i;
                    continue;
                }
                var painted = FitBuilding(plot.kind,plot.level,area,i);
                if (EffectElapsed(i) < RevealTime) continue;
                if (painted.Contains(position) ||
                    (plot.stored >= BuildingEconomy.Capacity(plot.kind,plot.level) &&
                    ReadyRect(painted,i).Contains(position))) return i;
            }
            return -1;
        }

        void HandleIslandPress(Event input)
        {
            if (input.type == EventType.MouseLeaveWindow)
            {
                pressedPlot = -1;
                return;
            }
            if (input.button != 0) return;
            if (input.type == EventType.MouseDown)
            {
                pressedPlot = PlotAt(input.mousePosition);
                if (pressedPlot < 0) return;
                pressOrigin = input.mousePosition;
                pressStarted = Time.unscaledTime;
                input.Use();
            }
            else if (input.type == EventType.MouseDrag && pressedPlot >= 0 &&
                (pressOrigin-input.mousePosition).sqrMagnitude > 144)
            {
                pressedPlot = -1;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && pressedPlot >= 0)
            {
                int index = pressedPlot;
                pressedPlot = -1;
                if (PlotAt(input.mousePosition) == index &&
                    Time.unscaledTime-pressStarted < HoldSeconds)
                    ClickPlot(index);
                input.Use();
            }
        }

        void ClickPlot(int index)
        {
            var plot = save.plots[index];
            bool afterHarvest = harvestedPlot == index;
            harvestedPlot = -1;
            if (plot.kind >= 0 && plot.stored > 0 && !afterHarvest)
            {
                Harvest(plot);
                Store();
                harvestedPlot = index;
                return;
            }
            selected = index;
            Open(plot.kind < 0 ? Window.Catalog : Window.Radial);
        }

        void DrawStock(int index)
        {
            var plot = save.plots[index];
            if (plot.kind < 0) return;
            var target = FitBuilding(plot.kind,plot.level,PlotArea(index),index);
            float x = Mathf.Clamp(target.center.x-134,12,1000);
            float y = target.yMax+10;
            var box = new Rect(x,y,268,76);
            Frame(box);
            GUI.Label(new Rect(x+12,y+7,244,27),$"{names[plot.kind]} · Cấp {plot.level}",center);
            GUI.Label(new Rect(x+12,y+36,244,24),$"Đã tích lũy: {Number(plot.stored)} {units[plot.kind]}",center);
        }

        static int Tier(int level)
        {
            int tier = 0;
            while (tier + 1 < milestones.Length && level >= milestones[tier + 1]) tier++;
            return tier;
        }

        static Rect PlotArea(int index)
        {
            Vector2 p = Anchor(index);
            return new Rect(p.x-81,p.y-110,162,120);
        }

        Rect FitBuilding(int kind, int level, Rect area, int plotIndex)
        {
            RectInt mask = visible[kind,Tier(level)];
            float aspect = mask.height > 0 ? mask.width/(float)mask.height : 1f;
            float scale = plotIndex >= 0 ? Mathf.Lerp(.86f,1f,(level-1f)/29) : 1f;
            float width = Mathf.Min(area.width,area.height*aspect)*scale;
            float height = width/aspect;
            return new Rect(area.center.x-width/2,area.yMax-height,width,height);
        }

        void DrawBuilding(int kind,int level,Rect rect)
        {
            DrawBuildingSprite(kind,level,FitBuilding(kind,level,rect,-1),-1);
        }

        void DrawBuildingSprite(int kind,int level,Rect destination,int plotIndex)
        {
            if (Event.current.type != EventType.Repaint) return;
            int tier = Tier(level);
            var sprite = art[kind,tier];
            if (sprite == null) return;
            RectInt crop = visible[kind,tier];
            var sample = new Rect(crop.x/(float)sprite.width,
                1f-(crop.y+crop.height)/(float)sprite.height,
                crop.width/(float)sprite.width,crop.height/(float)sprite.height);
            float phase = (Time.unscaledTime+Mathf.Max(plotIndex,0)*.69f)*Mathf.PI*.5f;
            var accents = accentArt[kind,tier];
            float step = tier == milestones.Length-1 ? 0 :
                (level-milestones[tier])/(float)(milestones[tier+1]-milestones[tier]);

            if (plotIndex >= 0 && kind < 2)
            {
                string path = $"IslandPrototype/IdleFrames/{keys[kind]}-lv{milestones[tier]:00}";
                idleArt[kind,tier] ??= Resources.Load<Texture2D>(path);
                Texture2D animated = idleArt[kind,tier];
                if (animated != null && animated.width == (crop.width+2*IdlePadding)*IdleColumns &&
                    animated.height == (crop.height+2*IdlePadding)*IdleRows)
                {
                    float swing = Mathf.Sin(phase);
                    int frame = Mathf.RoundToInt(12+swing*(swing < 0 ? 12 : 11));
                    float padX = IdlePadding*destination.width/crop.width;
                    float padY = IdlePadding*destination.height/crop.height;
                    destination = new Rect(destination.x-padX,destination.y-padY,
                        destination.width+2*padX,destination.height+2*padY);
                    sample = new Rect((frame%IdleColumns)/(float)IdleColumns,
                        1-(frame/IdleColumns+1)/(float)IdleRows,1f/IdleColumns,1f/IdleRows);
                    sprite = animated;
                    if (step > 0)
                    {
                        idleAccentArt[kind,tier] ??= Resources.Load<Texture2D>(path+"-accent");
                        accents = idleAccentArt[kind,tier];
                    }
                }
            }
            GUI.DrawTextureWithTexCoords(destination,sprite,sample);
            if (accents == null) return;
            Color previous = GUI.color;
            if (step > 0)
            {
                Color tint = Color.Lerp(startColors[kind],endColors[kind],(level-1f)/29);
                tint.a = (kind >= 2 ? .85f : .54f)*step*previous.a;
                GUI.color = tint;
                GUI.DrawTextureWithTexCoords(destination,accents,sample);
            }
            if (plotIndex >= 0 && kind >= 2)
            {
                float sweep = Mathf.Repeat(phase/(Mathf.PI*2)+.19f*kind,1f)*1.70f-.35f;
                for (int i = 0; i < 9; i++)
                {
                    float start = i/9f;
                    float alpha = .48f*Mathf.Exp(-Mathf.Pow((start+.0556f-sweep)*8,2));
                    if (alpha < .012f) continue;
                    Color gleam = kind == 2 ? new Color(1f,.84f,.49f) : new Color(.64f,1f,.93f);
                    gleam.a = alpha*previous.a;
                    GUI.color = gleam;
                    GUI.DrawTextureWithTexCoords(new Rect(destination.x+destination.width*start,destination.y,
                        destination.width/9f,destination.height),accents,
                        new Rect(sample.x+sample.width*start,sample.y,sample.width/9f,sample.height));
                }
            }
            GUI.color = previous;
        }

        static string Number(long value) => value.ToString("N0", Vietnamese);

        internal static string CurrencyAmount(long value)
        {
            decimal magnitude = Math.Abs((decimal)value);
            if (magnitude < 1_000_000) return Number(value);
            decimal divisor = magnitude >= 1_000_000_000 ? 1_000_000_000 : 1_000_000;
            decimal scaled = decimal.Truncate(value/divisor*1000)/1000;
            return scaled.ToString("0.###", CultureInfo.InvariantCulture)+(divisor == 1_000_000 ? "M" : "B");
        }
        static Vector2 Anchor(int index) => Vector2.Scale(anchors[index], new Vector2(1280, 720));

        static void Fill(Rect rect, Color color, float line = 0, float radius = 0)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, line, radius);
        }

        static void Circle(Rect rect, Color color, float width = 0) =>
            Fill(rect, color, width, Mathf.Min(rect.width, rect.height) * .5f);

        void Frame(Rect rect)
        {
            if (panel.normal.background != null) GUI.Box(rect,GUIContent.none,panel);
            else
            {
                Fill(rect,edge,0,13);
                Fill(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),paper,0,11);
            }
        }

        void Icon(Rect rect,string key)
        {
            if (interfaceArt[key] != null) GUI.DrawTexture(rect,interfaceArt[key],ScaleMode.ScaleToFit);
        }

        void DrawWallet()
        {
            var gold = new GUIContent(CurrencyAmount(save.gold));
            var diamonds = new GUIContent(CurrencyAmount(save.diamonds));
            float diamondX = 125 + detail.CalcSize(gold).x + 18;
            float width = diamondX + 27 + detail.CalcSize(diamonds).x + 18;
            var backdrop = new Rect(18,16,width-18,46);
            Fill(backdrop,edge,0,10);
            Fill(new Rect(19,17,backdrop.width-2,44),new Color(.053f,.145f,.18f,.96f),0,9);
            GUI.Label(new Rect(26,16,65,46),"Đảo 1",center);
            Fill(new Rect(93,28,1,22),edge);
            Icon(new Rect(103,28,20,22),"goldcoin");
            GUI.Label(new Rect(125,26,detail.CalcSize(gold).x+2,27),gold,detail);
            Icon(new Rect(diamondX,28,20,22),"diamond");
            GUI.Label(new Rect(diamondX+25,26,detail.CalcSize(diamonds).x+2,27),diamonds,detail);
        }

        GUIStyle buttonLabel;

        bool Button(Rect rect,string caption,Color color,string currency = null,string buttonArt = null)
        {
            Rect hitArea = rect;
            var art = interfaceArt[buttonArt ?? (currency == "diamond" ? "button-violet"
                : currency == "goldcoin" ? "button-gold" : "control-bevel")];
            if (art != null)
            {
                float scale = Mathf.Min(rect.width/art.width,rect.height/art.height);
                float width = art.width*scale;
                float height = art.height*scale;
                rect = new Rect(rect.center.x-width/2,rect.center.y-height/2,width,height);
            }
            Color previous = GUI.color;
            bool hovered = GUI.enabled && hitArea.Contains(Event.current.mousePosition);
            Color tint = GUI.enabled ? (hovered ? new Color(1.16f,1.14f,1.08f) : Color.white)
                : new Color(.62f,.62f,.62f,.8f);
            if (art != null)
            {
                GUI.color = tint;
                GUI.DrawTexture(rect,art,ScaleMode.ScaleToFit);
                GUI.color = previous;
            }
            else
                Fill(rect,color,0,8);
            if (buttonLabel == null) buttonLabel = new GUIStyle(action) { wordWrap = false, clipping = TextClipping.Clip };
            var label = new GUIContent(caption);
            float contentWidth = rect.width*.75f;
            float iconSize = currency == null ? 0 : Mathf.Min(23,rect.height*.43f);
            float gap = currency == null ? 0 : 5;
            buttonLabel.fontSize = action.fontSize;
            float textWidth = buttonLabel.CalcSize(label).x+2;
            while (textWidth+iconSize+gap > contentWidth && buttonLabel.fontSize > 10)
            {
                buttonLabel.fontSize--;
                textWidth = buttonLabel.CalcSize(label).x+2;
            }
            float labelWidth = Mathf.Min(textWidth,Mathf.Max(0,contentWidth-iconSize-gap));
            float left = rect.center.x-(iconSize+gap+labelWidth)/2;
            if (currency != null) Icon(new Rect(left,rect.center.y-iconSize/2,iconSize,iconSize),currency);
            GUI.Label(new Rect(left+iconSize+gap,rect.y+1,labelWidth,rect.height),label,buttonLabel);
            return GUI.Button(hitArea,GUIContent.none,GUIStyle.none);
        }

        void DrawRadial()
        {
            var plot = save.plots[selected];
            var painted = FitBuilding(plot.kind,plot.level,PlotArea(selected),selected);
            Vector2 anchor = painted.center;
            float radius = Mathf.Max(painted.width,painted.height)*.52f+10;
            var ring = new Rect(anchor.x-radius,anchor.y-radius,radius*2,radius*2);
            Circle(new Rect(ring.x,ring.y+2,ring.width,ring.height),new Color(.05f,.12f,.13f,.90f),8);
            Circle(ring,new Color(.43f,.26f,.13f),7);
            Circle(new Rect(ring.x+2,ring.y+2,ring.width-4,ring.height-4),
                new Color(.97f,.72f,.39f),3);
            for (int i = 0; i < 6; i++)
            {
                float angle = (i+.5f)*Mathf.PI/3;
                Vector2 stud = anchor+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(radius-3);
                Circle(new Rect(stud.x-2,stud.y-2,4,4),new Color(1f,.89f,.65f));
            }
            if (RadialButton(anchor.x,anchor.y-radius,"info")) Open(Window.Info);
            if (RadialButton(anchor.x+radius,anchor.y,"upgrade")) Open(Window.Upgrade);
            if (RadialButton(anchor.x,anchor.y+radius,"sell")) Open(Window.Sell);
            if (window == Window.Radial && Event.current.type == EventType.MouseDown &&
                Vector2.Distance(anchor,Event.current.mousePosition) > radius+26)
            {
                Open(Window.None);
                Event.current.Use();
            }
        }

        bool RadialButton(float x,float y,string icon)
        {
            var rect = new Rect(x-25,y-25,50,50);
            bool hover = rect.Contains(Event.current.mousePosition);
            Circle(new Rect(rect.x,rect.y+2,rect.width,rect.height),new Color(.05f,.045f,.025f,.70f));
            Circle(rect,hover ? new Color(1f,.89f,.60f) : new Color(.39f,.23f,.12f));
            Color previous = GUI.color;
            GUI.color = hover ? new Color(1.18f,1.16f,1.12f) : Color.white;
            Icon(new Rect(rect.x+2,rect.y+2,46,46),icon);
            GUI.color = previous;
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void Announce(string message)
        {
            announcement = message;
            announcementUntil = Time.unscaledTime+1.75f;
        }

        void DrawAnnouncement()
        {
            float remaining = announcementUntil-Time.unscaledTime;
            if (remaining <= 0 || string.IsNullOrEmpty(announcement)) return;
            float elapsed = 1.75f-remaining;
            float alpha = Mathf.Min(Mathf.SmoothStep(0,1,elapsed/.14f),Mathf.Clamp01(remaining/.28f));
            var old = GUI.color;
            float width = systemNotice.CalcSize(new GUIContent(announcement)).x + 32;
            var rect = new Rect(640-width/2,345,width,30);
            GUI.color = Color.white;
            Fill(rect,new Color(.26f,.27f,.28f,.76f*alpha),0,5);
            GUI.color = new Color(1,1,1,alpha);
            GUI.Label(rect,announcement,systemNotice);
            GUI.color = old;
        }

        float EffectElapsed(int index) => effectUntil[index] > Time.unscaledTime
            ? Time.unscaledTime - (effectUntil[index] - BuildEffectDuration)
            : BuildEffectDuration;

        void DrawEffect(Rect sprite,float time,bool foreground)
        {
            if (Event.current.type != EventType.Repaint) return;
            float elapsed = time-RevealTime;
            float centerX = sprite.center.x;
            float foot = sprite.yMax;
            float radius = sprite.width*.58f+9;
            float ignition = Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.48f));
            float ringFade = 1-Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-.10f)/.40f));
            Color previous = GUI.color;

            if (!foreground)
            {
                const float beamStart = .57f;
                float descent = Mathf.SmoothStep(0,1,Mathf.Clamp01((time-beamStart)/(RevealTime-beamStart)));
                float retreat = Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-.16f)/.38f));
                float height = sprite.height*descent*(1-.46f*retreat);
                if (height > 0 && retreat < 1)
                {
                    float width = sprite.width*Mathf.Lerp(.54f,1f,descent);
                    GUI.color = new Color(1f,.89f,.59f,(1-retreat)*Mathf.Clamp01((time-beamStart)/.11f));
                    IconEffect(new Rect(centerX-width/2,sprite.y,width,height),"heaven-beam");
                }
            }

            if (!foreground && Mathf.Abs(elapsed) < .30f)
            {
                float glow = Mathf.Exp(-Mathf.Abs(elapsed)*11);
                float depth = Mathf.Min(sprite.height*.32f,radius*.50f);
                GUI.color = new Color(1f,.82f,.42f,glow*.72f);
                IconEffect(new Rect(centerX-radius,foot-depth,radius*2,depth*2),"burst-glow");
            }

            if (ringFade > 0 && interfaceArt["burst-ring"] != null)
            {
                float depth = Mathf.Clamp(radius*.24f,8,22);
                GUI.color = new Color(1f,.88f,.54f,ignition*ringFade*(foreground ? .95f : .72f));
                GUI.DrawTextureWithTexCoords(new Rect(centerX-radius,foreground ? foot : foot-depth,radius*2,depth),
                    interfaceArt["burst-ring"],new Rect(0,foreground ? 0 : .5f,1,.5f));
            }

            if (foreground)
            {
                if (Mathf.Abs(elapsed) < .18f)
                {
                    float flash = Mathf.Exp(-Mathf.Abs(elapsed)*14);
                    float size = Mathf.Min(sprite.width,sprite.height)*(.29f+.22f*flash);
                    GUI.color = new Color(1f,.96f,.74f,flash);
                    IconEffect(new Rect(centerX-size/2,foot-size*.73f,size,size),"burst-spark");
                }

                for (int i = 0; i < 16; i++)
                {
                    float angle = i*2.39996f;
                    float t = elapsed < 0 ? Mathf.Repeat(time*.85f+i*.13f,1f)
                        : (elapsed-(i%4)*.028f)/(1.04f+(i%3)*.12f);
                    if (t < 0 || t >= 1) continue;
                    float spread = elapsed < 0 ? 1 : Mathf.Lerp(.40f,1.15f,Mathf.SmoothStep(0,1,t));
                    float opacity = elapsed < 0 ? ignition*Mathf.Pow(Mathf.Sin(t*Mathf.PI),3)*.60f
                        : Mathf.Pow(1-t,1.55f)*(.73f+.27f*Mathf.Sin(elapsed*27+i));
                    float x = centerX+Mathf.Cos(angle)*radius*spread;
                    float y = foot+Mathf.Sin(angle)*radius*.18f-t*Mathf.Min(sprite.height,39+i%4*13);
                    float size = i%5 == 0 ? 10 : 4;
                    GUI.color = new Color(1f,.94f,.71f,opacity);
                    IconEffect(new Rect(x-size/2,y-size/2,size,size),"burst-spark");
                }
            }
            GUI.color = previous;
        }

        void IconEffect(Rect rect,string key)
        {
            if (interfaceArt[key] != null) GUI.DrawTexture(rect,interfaceArt[key]);
        }

        void DrawSpore(Rect area, int index)
        {
            float phase = (Time.unscaledTime + index * .69f) % 4f;
            if (phase > 1.7f) return;
            float t = phase / 1.7f;
            float x = area.center.x + 14 + 9 * t;
            float y = area.yMax - 43 - t * 22;
            Circle(new Rect(x, y, 3, 3), new Color(.56f,.86f,1f,Mathf.Sin(t*Mathf.PI)*.55f));
        }

        Rect Panel(float width, float height, string heading)
        {
            var box = new Rect((1280 - width) / 2, (720 - height) / 2, width, height);
            Frame(box);
            var vines = interfaceArt["corner-vine"];
            if (vines != null)
            {
                GUI.DrawTexture(new Rect(box.x-8,box.y-8,90,60),vines);
                GUI.DrawTextureWithTexCoords(new Rect(box.xMax-82,box.y-8,90,60),vines,new Rect(1,0,-1,1));
                GUI.DrawTextureWithTexCoords(new Rect(box.x-8,box.yMax-52,90,60),vines,new Rect(0,1,1,-1));
                GUI.DrawTextureWithTexCoords(new Rect(box.xMax-82,box.yMax-52,90,60),vines,new Rect(1,1,-1,-1));
            }
            float plaqueWidth = Mathf.Min(box.width-100,Mathf.Max(290,headingStyle.CalcSize(new GUIContent(heading)).x+70));
            var plaque = new Rect(box.center.x-plaqueWidth/2,box.y-25,plaqueWidth,82);
            var plaqueArt = interfaceArt["title-plaque"];
            if (plaqueArt != null)
                GUI.DrawTexture(plaque,plaqueArt,ScaleMode.StretchToFill);
            GUI.Label(new Rect(box.x+42,box.y-2,box.width-84,51),heading,headingStyle);
            if (CloseButton(new Rect(box.xMax-46,box.y-9,44,44)))
                Open(Window.None);
            return box;
        }

        bool CloseButton(Rect rect)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            // Bronze collar overlaps both the stone frame and the enamel button.
            Fill(new Rect(rect.x-12,rect.y+12,rect.width+14,24),new Color(.17f,.12f,.09f),0,9);
            Fill(new Rect(rect.x-10,rect.y+13,rect.width+10,20),new Color(.86f,.62f,.30f),0,8);
            Fill(new Rect(rect.x-8,rect.y+16,rect.width+7,13),new Color(.35f,.23f,.16f),0,7);
            Circle(new Rect(rect.x,rect.y+3,rect.width,rect.height),new Color(.04f,.025f,.025f,.8f));
            Circle(rect,new Color(.87f,.66f,.36f));
            Circle(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),new Color(.35f,.055f,.07f));
            Circle(new Rect(rect.x+5,rect.y+4,rect.width-10,rect.height-10),
                hovered ? new Color(.82f,.22f,.23f) : new Color(.62f,.11f,.14f));
            GUI.Label(new Rect(rect.x,rect.y-1,rect.width,rect.height),"×",closeLabel);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void DrawMenu()
        {
            if (window == Window.Breeding)
            {
                DrawBreedingReview();
                return;
            }
            var plot = save.plots[selected];
            switch (window)
            {
                case Window.Catalog: DrawCatalog(); break;
                case Window.Build: DrawBuild(); break;
                case Window.Info: DrawInfo(plot); break;
                case Window.Upgrade: DrawUpgrade(plot); break;
                case Window.Sell: DrawSell(plot); break;
            }
        }

        void Recess(Rect rect,bool hovered,bool upcoming = false)
        {
            Color rim = hovered ? edge : upcoming ? new Color(.38f,.60f,.54f) : new Color(.30f,.45f,.48f);
            Color surface = upcoming ? new Color(.08f,.23f,.24f)
                : hovered ? new Color(.11f,.25f,.29f) : new Color(.07f,.17f,.21f);
            Fill(rect,rim,0,10);
            Fill(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),surface,0,9);
            var waves = interfaceArt["card-waves"];
            if (waves != null)
            {
                var inset = new Rect(rect.x+8,rect.y+8,rect.width-16,rect.height-16);
                GUI.DrawTexture(inset,waves,ScaleMode.StretchToFill);
            }
        }

        void DrawPlinth(Rect rect)
        {
            if (interfaceArt["plinth"] == null) return;
            GUI.DrawTexture(rect,interfaceArt["plinth"],ScaleMode.ScaleToFit);
        }

        void DrawCatalog()
        {
            var box = Panel(760, 319, "Xây công trình");
            if (window != Window.Catalog) return;
            for (int kind = 0; kind < names.Length; kind++)
            {
                var card = new Rect(box.x+35+kind*175,box.y+61,165,226);
                bool hovered = card.Contains(Event.current.mousePosition);
                if (hovered)
                    Fill(card,new Color(.30f,.55f,.49f,.18f),0,10);

                GUI.Label(new Rect(card.x,card.y+2,card.width,27),names[kind],action);
                Fill(new Rect(card.center.x-43,card.y+35,86,1),new Color(.82f,.65f,.37f,.82f));
                Circle(new Rect(card.center.x-3,card.y+32,6,6),new Color(1f,.81f,.42f));

                DrawPlinth(new Rect(card.x+9,card.y+119,card.width-18,46));
                DrawBuilding(kind,1,new Rect(card.x+10,card.y+39,card.width-20,106));
                var cost = new Rect(card.center.x-62,card.yMax-63,124,61);
                bool limit = Count(kind) >= 2;
                bool clicked = Button(cost,limit ? "Đã đủ 2" : CurrencyAmount(prices[kind]),well,
                    limit ? null : "goldcoin");
                if (clicked || GUI.Button(card,GUIContent.none,GUIStyle.none))
                {
                    choice = kind;
                    Open(Window.Build);
                    return;
                }
            }
        }

        void DrawBuild()
        {
            var box = Panel(550, 319, names[choice]);
            if (window != Window.Build) return;
            DrawBuilding(choice,1,new Rect(box.x+30,box.y+69,163,118));
            GUI.Label(new Rect(box.x+213,box.y+68,310,27),"Cấp xây: 1", detail);
            GUI.Label(new Rect(box.x+213,box.y+101,310,27), Production(choice,1), detail);
            GUI.Label(new Rect(box.x+213,box.y+133,310,27), $"Kho tối đa: {Number(BuildingEconomy.Capacity(choice,1))} {units[choice]}", detail);
            if (Button(new Rect(box.x+40,box.yMax-112,148,72),"Quay lại",well))
            {
                Open(Window.Catalog);
                return;
            }
            GUI.enabled = CanBuild(choice);
            if (Button(new Rect(box.xMax-188,box.yMax-112,148,72), $"Xây · {CurrencyAmount(prices[choice])}", new Color(.16f,.43f,.29f),"goldcoin"))
                Build(choice);
            GUI.enabled = true;
        }

        static string Production(int kind, int level) =>
            $"{Number(BuildingEconomy.Output(kind, level))} {units[kind]} / {BuildingEconomy.Cycle[kind]/60} phút";

        void DrawInfo(Plot plot)
        {
            var box = Panel(510, 224, $"{names[plot.kind]} · Cấp {plot.level}");
            if (window != Window.Info) return;
            DrawBuilding(plot.kind, plot.level, new Rect(box.x+27,box.y+72,150,122));
            GUI.Label(new Rect(box.x+192,box.y+72,300,25), Production(plot.kind,plot.level), detail);
            GUI.Label(new Rect(box.x+192,box.y+105,300,25),produces[plot.kind], detail);
            long cap = BuildingEconomy.Capacity(plot.kind, plot.level);
            GUI.Label(new Rect(box.x+192,box.y+138,300,25), $"Kho: {Number(plot.stored)} / {Number(cap)}", detail);
            var track = new Rect(box.x+196,box.y+174,281,7);
            Fill(track,new Color(.08f,.13f,.11f),0,4);
            if (plot.stored > 0)
                Fill(new Rect(track.x,track.y,track.width*(float)((double)plot.stored/cap),7),new Color(.48f,.74f,.38f),0,4);

        }

        void DrawUpgrade(Plot plot)
        {
            bool maxed = plot.level >= MaxLevel;
            var box = Panel(maxed ? 451 : 680, maxed ? 133 : 450, $"Nâng cấp {names[plot.kind]}");
            if (window != Window.Upgrade) return;
            if (maxed)
            {
                GUI.Label(new Rect(box.x+26,box.y+71,box.width-52,29),"Đã đạt cấp tối đa",center);
                return;
            }

            int kind = plot.kind;
            int nextLevel = plot.level + 1;
            int gain = BuildingEconomy.Output(kind,nextLevel) - BuildingEconomy.Output(kind,plot.level);
            long extraCapacity = BuildingEconomy.Capacity(kind,nextLevel) - BuildingEconomy.Capacity(kind,plot.level);
            int minutes = BuildingEconomy.Cycle[kind] / 60;
            float left = box.x + 38;
            float right = box.xMax - 320;
            DrawUpgradeCard(new Rect(left,box.y+73,282,183),kind,plot.level,false);
            DrawUpgradeCard(new Rect(right,box.y+73,282,183),kind,nextLevel,true);
            GUI.Label(new Rect(box.center.x-16,box.y+138,32,34),"›",bigIcon);

            var gains = new Rect(left,box.y+267,box.width-76,35);
            Fill(gains,new Color(.31f,.48f,.43f),0,9);
            Fill(new Rect(gains.x+1,gains.y+1,gains.width-2,gains.height-2),new Color(.07f,.19f,.19f),0,8);
            Fill(new Rect(gains.center.x,gains.y+9,1,20),new Color(.31f,.48f,.43f));
            Color previous = GUI.color;
            GUI.color = new Color(.75f,1f,.9f,previous.a);
            GUI.Label(new Rect(gains.x,gains.y,gains.width/2,gains.height),
                $"+{Number(gain)} {units[kind]} / {minutes} phút",center);
            GUI.Label(new Rect(gains.center.x,gains.y,gains.width/2,gains.height),
                $"+{Number(extraCapacity)} sức chứa",center);
            GUI.color = previous;

            for (int i = 0; i < 2; i++)
            {
                bool diamond = i == 1;
                float x = diamond ? right : left;
                int price = BuildingEconomy.Price(plot.level,diamond);
                int chance = BuildingEconomy.Chance(plot.level,diamond);
                GUI.Label(new Rect(x,box.y+309,282,27),$"Tỉ lệ thành công  {chance}%",center);
                GUI.enabled = (diamond ? save.diamonds : save.gold) >= price;
                bool clicked = Button(new Rect(x+63,box.y+338,156,76),CurrencyAmount(price),well,
                    diamond ? "diamond" : "goldcoin");
                GUI.enabled = true;
                if (clicked)
                {
                    Upgrade(diamond);
                    return;
                }
            }
        }

        void DrawUpgradeCard(Rect rect,int kind,int level,bool upcoming)
        {
            Recess(rect,false,upcoming);

            GUI.Label(new Rect(rect.x+16,rect.y+9,184,28),upcoming ? "Sau nâng cấp" : "Hiện tại",detail);
            GUI.Label(new Rect(rect.xMax-84,rect.y+9,72,28),$"Cấp {level}",center);
            var preview = new Rect(rect.center.x-104,rect.y+33,208,75);
            DrawPlinth(new Rect(rect.center.x-63,rect.y+91,126,29));
            DrawBuilding(kind,level,preview);
            Fill(new Rect(rect.x+16,rect.y+121,rect.width-32,1),new Color(.22f,.34f,.36f));
            GUI.Label(new Rect(rect.x+16,rect.y+122,rect.width-32,24),Production(kind,level),detail);
            GUI.Label(new Rect(rect.x+16,rect.y+147,rect.width-32,25),
                $"Sức chứa: {Number(BuildingEconomy.Capacity(kind,level))}",detail);
        }

        void DrawSell(Plot plot)
        {
            var box = Panel(480, 254, "Bán công trình?");
            if (window != Window.Sell) return;
            GUI.Label(new Rect(box.x+23,box.y+66,430,26), $"{names[plot.kind]} · Cấp {plot.level}", detail);
            GUI.Label(new Rect(box.x+23,box.y+98,430,26), $"Nhận lại {CurrencyAmount(prices[plot.kind])} vàng. Ô đất sẽ trống.", detail);
            if (Button(new Rect(box.x+40,box.yMax-111,148,75),"Giữ lại",well))
            {
                Open(Window.Radial);
                return;
            }
            if (Button(new Rect(box.xMax-188,box.yMax-111,148,75),"Xác nhận bán",new Color(.50f,.19f,.15f)))
                Sell();
        }
    }
}
