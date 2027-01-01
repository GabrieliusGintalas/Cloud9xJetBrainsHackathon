using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Flickstep.EditorTools
{
    /// <summary>Builds the HUD and finish screens, and the numbered signs in the level.</summary>
    public static class HudBuilder
    {
        static readonly Color PanelColor = new(0.035f, 0.055f, 0.095f, 0.95f);
        static readonly Color FieldColor = new(0.10f, 0.14f, 0.21f, 1f);
        static readonly Vector2 TopLeft = new(0f, 1f), TopRight = new(1f, 1f), Top = new(0.5f, 1f), Center = new(0.5f, 0.5f), Bottom = new(0.5f, 0f), Left = new(0f, 0.5f);

        /// <summary>In the same order as ShotGrade. The pop-up text and the charts share them.</summary>
        static readonly Color[] GradeColors = { Art.Hex("FF5A4D"), Color.white, Art.Cyan };
        static readonly Color HeadshotMark = Art.Hex("F0B429"), BodyMark = Art.Hex("8458F5");

        public const string LogoPath = "Assets/Brand/C9_Stacked_Mono_White.png";
        const string Disclaimer = "FAN-MADE HACKATHON PROJECT.  NOT OWNED OR ENDORSED BY CLOUD9 OR JETBRAINS.";

        static Font bold, plain;

        static void LoadFonts()
        {
            bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/BarlowCondensed-ExtraBoldItalic.ttf");
            plain = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/BarlowCondensed-SemiBold.ttf");
        }

        public static void Build(RunManager run, PlayerController player)
        {
            LoadFonts();
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var events = new GameObject("Event System", typeof(EventSystem));
            var inputModule = events.AddComponent<InputSystemUIInputModule>();

            BuildPlaying(canvasObject, run, player);
            BuildFinish(canvasObject, run, player, inputModule);
            BuildReplay(canvasObject, run, player);
        }

        /// <summary>Looks like the viewfinder of a camera that is recording.</summary>
        static void BuildReplay(GameObject canvas, RunManager run, PlayerController player)
        {
            var replay = canvas.AddComponent<ReplayView>();
            replay.run = run;
            replay.player = player;
            RectTransform frame = Group("Replay", canvas.transform);
            replay.frame = frame.gameObject;

            const float margin = 56f, length = 92f, width = 7f;
            foreach (Vector2 corner in new[] { Vector2.zero, Vector2.one, TopLeft, new Vector2(1f, 0f) })
            {
                Vector2 inset = (Vector2.one - corner * 2f) * margin;
                Box("Corner", frame, corner, inset, new Vector2(length, width), Color.white);
                Box("Corner", frame, corner, inset, new Vector2(width, length), Color.white);
            }

            Image dot = Box("Record Dot", frame, TopLeft, new Vector2(100f, -103f), Vector2.one * 38f, Art.Red);
            dot.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            replay.recordDot = dot;
            Text rec = Label("REC", frame, TopLeft, new Vector2(152f, -92f), new Vector2(200f, 60f), 60, TextAnchor.MiddleLeft, bold, Art.Red);
            rec.text = "REC";
            Shade(rec);

            replay.timecode = Clock(frame);
            var clock = (RectTransform)replay.timecode.transform;
            clock.pivot = Vector2.one;
            clock.localScale = Vector3.one * 0.6f;
            clock.anchoredPosition = new Vector2(-72f, -72f);

            replay.caption = Label("Caption", frame, Bottom, new Vector2(0f, 128f), new Vector2(1200f, 60f), 50, TextAnchor.MiddleCenter, bold, Color.white);
            Shade(replay.caption);
            Text play = Label("Play", frame, Bottom, new Vector2(0f, 80f), new Vector2(1200f, 44f), 34, TextAnchor.MiddleCenter, plain, Color.white);
            play.text = "PRESS ANYTHING TO PLAY";
            Shade(play);
            Dot("Crosshair", frame, 7f, Color.white);
            frame.gameObject.SetActive(false);
        }

        static void BuildPlaying(GameObject canvas, RunManager run, PlayerController player)
        {
            var hud = canvas.AddComponent<Hud>();
            hud.run = run;
            hud.player = player;
            RectTransform playing = Group("Playing", canvas.transform);
            hud.playing = playing.gameObject;

            hud.mouseControls = Controls("Mouse Controls", playing, ("MOUSE", "LOOK"), ("CLICK", "SHOOT"), ("R", "RESTART"), ("TAB", "SCORES"));
            hud.gamepadControls = Controls("Gamepad Controls", playing, ("R STICK", "LOOK"), ("RT", "SHOOT"), ("MENU", "RESTART"), ("VIEW", "SCORES"));
            hud.gamepadControls.SetActive(false);

            hud.clock = Clock(playing);
            hud.bestTime = Label("Best Time", playing, TopRight, new Vector2(-44f, -138f), new Vector2(500f, 44f), 38, TextAnchor.UpperRight, plain, Color.white);
            Shade(hud.bestTime);
            hud.rivalTime = Label("Rival Time", playing, TopRight, new Vector2(-44f, -184f), new Vector2(700f, 40f), 32, TextAnchor.UpperRight, bold, Art.Cyan);
            hud.rivalTime.text = "";
            Shade(hud.rivalTime);

            var arrow = new GameObject("Guide Arrow", typeof(RectTransform)).AddComponent<GuideArrow>();
            Place(arrow.rectTransform, playing, Center, Vector2.zero, Vector2.one * 48f);
            arrow.raycastTarget = false;
            arrow.color = Art.Red;
            arrow.run = run;
            arrow.view = player.GetComponent<Camera>();

            Image hint = Box("Hint", playing, Bottom, new Vector2(0f, 96f), new Vector2(700f, 68f), PanelColor);
            Box("Accent", hint.transform, Left, Vector2.zero, new Vector2(8f, 68f), Art.Cyan);
            Label("Text", hint.transform, Center, Vector2.zero, new Vector2(680f, 68f), 38, TextAnchor.MiddleCenter, bold, Color.white).text =
                "SHOOT THE HEAD.  HIT THE BULLSEYE.  ZIP.";
            hud.hint = hint.gameObject;
            Text disclaimer = Label("Disclaimer", hint.transform, Bottom, new Vector2(0f, -56f), new Vector2(1400f, 30f), 24, TextAnchor.MiddleCenter, plain, Color.white);
            disclaimer.text = Disclaimer;
            Shade(disclaimer);

            Dot("Crosshair", playing, 7f, Color.white);

            hud.callout = Label("Callout", playing, Center, new Vector2(0f, -200f), new Vector2(400f, 70f), 60, TextAnchor.MiddleCenter, bold, Art.Cyan);
            hud.callout.text = "";
            hud.gradeColors = GradeColors;
            hud.headshotColor = Art.Hex("A3000F");
            hud.calloutOutline = hud.callout.gameObject.AddComponent<Outline>();
            hud.calloutOutline.effectColor = Art.Hex("FFF1D0");
            hud.calloutOutline.effectDistance = new Vector2(2.5f, -2.5f);
            hud.calloutOutline.enabled = false;
            Shade(hud.callout);
        }

        static GameObject Controls(string name, Transform parent, params (string key, string action)[] rows)
        {
            RectTransform group = Group(name, parent);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = -40f - i * 52f;
                Image key = Box(rows[i].key, group, TopLeft, new Vector2(44f, y), new Vector2(124f, 42f), PanelColor);
                Label("Key", key.transform, Center, Vector2.zero, new Vector2(124f, 42f), 28, TextAnchor.MiddleCenter, plain, Color.white).text = rows[i].key;
                Text action = Label(rows[i].action, group, TopLeft, new Vector2(184f, y), new Vector2(260f, 42f), 32, TextAnchor.MiddleLeft, bold, Color.white);
                action.text = rows[i].action;
                Shade(action);
            }
            return group.gameObject;
        }

        static ClockText Clock(Transform parent)
        {
            RectTransform group = Group("Clock", parent);
            var clock = group.gameObject.AddComponent<ClockText>();
            clock.cells = new Text[8];
            const float digit = 54f, mark = 28f;
            float right = -40f;
            for (int i = 7; i >= 0; i--)
            {
                float width = i is 2 or 5 ? mark : digit;
                Text cell = Label($"Cell {i + 1}", group, TopRight, new Vector2(right, -24f), new Vector2(width, 116f), 116, TextAnchor.MiddleCenter, bold, Color.white);
                Shade(cell);
                clock.cells[i] = cell;
                right -= width;
            }
            return clock;
        }

        static void BuildFinish(GameObject canvas, RunManager run, PlayerController player, InputSystemUIInputModule inputModule)
        {
            var screen = canvas.AddComponent<FinishScreen>();
            screen.run = run;
            screen.player = player;
            screen.inputModule = inputModule;
            screen.aheadColor = Art.Cyan;
            screen.behindColor = Art.Muted;

            // First page: this run, then the name.
            Transform page = SplitPanel("Result", canvas.transform, new Vector2(1720f, 820f), 900f, out Transform right);
            screen.resultPage = page.parent.gameObject;
            Label("Title", right, Top, new Vector2(0f, -48f), new Vector2(720f, 50f), 44, TextAnchor.MiddleLeft, bold, Color.white).text = "YOUR RUN";
            screen.resultChart = Chart(right, 500f);
            screen.title = Label("Title", page, Top, new Vector2(0f, -44f), new Vector2(860f, 60f), 54, TextAnchor.MiddleCenter, bold, Art.Cyan);
            screen.resultTime = Label("Time", page, Top, new Vector2(0f, -96f), new Vector2(860f, 190f), 190, TextAnchor.MiddleCenter, bold, Color.white);
            screen.gap = Label("Gap", page, Top, new Vector2(0f, -286f), new Vector2(860f, 44f), 38, TextAnchor.MiddleCenter, plain, Art.Cyan);
            screen.shots = Stat(page, 0, "SHOTS", Art.Muted);
            screen.headshots = Stat(page, 1, "HEADSHOTS", HeadshotMark);
            screen.bodyHits = Stat(page, 2, "BODY HITS", BodyMark);
            screen.perfect = Stat(page, 3, "PERFECT", GradeColors[2]);
            screen.clean = Stat(page, 4, "CLEAN", GradeColors[1]);
            screen.hit = Stat(page, 5, "HIT", GradeColors[0]);

            Label("Name Label", page, Top, new Vector2(0f, -500f), new Vector2(560f, 34f), 28, TextAnchor.MiddleLeft, plain, Art.Muted).text = "ENTER YOUR NAME";
            Image field = Box("Name Field", page, Top, new Vector2(0f, -538f), new Vector2(560f, 84f), FieldColor);
            Box("Accent", field.transform, Bottom, Vector2.zero, new Vector2(560f, 5f), Art.Cyan);
            screen.nameField = Label("Name", field.transform, Center, new Vector2(12f, 0f), new Vector2(520f, 84f), 60, TextAnchor.MiddleLeft, bold, Color.white);
            screen.save = ButtonBox("Save", page, new Vector2(-105f, -646f), new Vector2(350f, 72f), Art.Cyan, Art.Ink, "SAVE SCORE", out _);
            screen.skip = ButtonBox("Skip", page, new Vector2(185f, -646f), new Vector2(190f, 72f), FieldColor, Color.white, "SKIP", out _);
            screen.entryHelp = Label("Help", page, Top, new Vector2(0f, -744f), new Vector2(860f, 34f), 26, TextAnchor.MiddleCenter, plain, Art.Muted);

            // Second page: the leaderboard.
            page = SplitPanel("Leaderboard", canvas.transform, new Vector2(1780f, 960f), 960f, out right);
            screen.leaderboardPage = page.parent.gameObject;
            screen.compareTitle = Label("Compare Title", right, Top, new Vector2(0f, -48f), new Vector2(720f, 50f), 44, TextAnchor.MiddleLeft, bold, Color.white);
            screen.compareHelp = Label("Compare Help", right, Top, new Vector2(0f, -48f), new Vector2(720f, 50f), 26, TextAnchor.MiddleRight, plain, Art.Muted);
            screen.compareChart = Chart(right, 620f);
            Label("Title", page, Top, new Vector2(0f, -34f), new Vector2(900f, 84f), 80, TextAnchor.MiddleLeft, bold, Color.white).text = "LEADERBOARD";
            screen.yourRun = Label("Your Run", page, Top, new Vector2(0f, -120f), new Vector2(900f, 48f), 40, TextAnchor.MiddleLeft, bold, Art.Cyan);

            const float top = -184f;
            Row(page, "Header", top, 32f, 26, plain, Art.Muted, out _, out Text rank, out Text playerName, out Text time, out Text shots);
            rank.text = "#";
            playerName.text = "NAME";
            time.text = "TIME";
            shots.text = "SHOTS";
            Label("Size", page, Top, new Vector2(0f, -56f), new Vector2(900f, 50f), 40, TextAnchor.MiddleRight, bold, Art.Muted).text = $"TOP {Leaderboard.Size}";
            screen.scrollbar = ScrollBar(page, new Vector2(464f, top - 38f), new Vector2(12f, 594f));
            screen.rows = new LeaderboardRow[10];
            for (int i = 0; i < screen.rows.Length; i++)
            {
                GameObject item = Row(page, $"Row {i + 1}", top - 38f - i * 60f, 54f, 38, plain, Color.white, out Image background, out rank, out playerName, out time, out shots);
                var row = item.AddComponent<LeaderboardRow>();
                row.background = background;
                background.raycastTarget = true;
                row.button = item.AddComponent<Button>();
                row.button.navigation = new Navigation { mode = Navigation.Mode.None };
                ColorBlock colors = row.button.colors;
                colors.highlightedColor = new Color(0.8f, 0.8f, 0.8f);
                colors.disabledColor = Color.white;
                row.button.colors = colors;
                row.selection = Box("Selection", item.transform, Left, Vector2.zero, new Vector2(8f, 54f), Color.white).gameObject;
                row.selection.SetActive(false);
                row.rank = rank;
                row.playerName = playerName;
                row.time = time;
                row.shots = shots;
                row.normalColor = new Color(FieldColor.r, FieldColor.g, FieldColor.b, i % 2 == 0 ? 0.9f : 0.45f);
                row.highlightColor = new Color(0f, 0.45f, 0.68f, 1f);
                screen.rows[i] = row;
            }
            screen.runAgain = ButtonBox("Run Again", page, new Vector2(-250f, -852f), new Vector2(400f, 74f), Art.Cyan, Art.Ink, "RUN AGAIN  [R]", out screen.runAgainLabel);
            screen.race = ButtonBox("Race", page, new Vector2(210f, -852f), new Vector2(480f, 74f), FieldColor, Color.white, "RACE", out screen.raceLabel);

            screen.celebration = BuildCelebration(canvas.transform, run);

            foreach (GameObject shown in new[] { screen.resultPage, screen.leaderboardPage })
                Label("Disclaimer", shown.transform, Bottom, new Vector2(0f, 6f), new Vector2(1400f, 24f), 20, TextAnchor.MiddleCenter, plain, Art.Muted).text = Disclaimer;
            screen.resultPage.SetActive(false);
            screen.leaderboardPage.SetActive(false);
        }

        static Celebration BuildCelebration(Transform canvas, RunManager run)
        {
            RectTransform page = Group("Celebration", canvas);
            var show = page.gameObject.AddComponent<Celebration>();
            show.sounds = run.sounds;
            show.group = page.gameObject.AddComponent<CanvasGroup>();
            show.colors = new[] { Color.white, Art.Cyan, Art.Hex("DCE6F0"), Art.Hex("FFC53D") };
            show.dim = Fill("Dim");

            show.band = Box("Band", page, Center, Vector2.zero, new Vector2(4000f, 520f), new Color(PanelColor.r, PanelColor.g, PanelColor.b, 0.97f)).rectTransform;
            show.edges = new[]
            {
                Box("Top Edge", show.band, Top, Vector2.zero, new Vector2(4000f, 12f), Color.white),
                Box("Bottom Edge", show.band, Bottom, Vector2.zero, new Vector2(4000f, 12f), Color.white)
            };
            show.confetti = new GameObject("Confetti", typeof(RectTransform)).AddComponent<Confetti>();
            Stretch(show.confetti.rectTransform);
            show.confetti.raycastTarget = false;

            // Not inside the band, which is squashed while it opens.
            show.rank = Label("Rank", page, Center, new Vector2(0f, 76f), new Vector2(1200f, 280f), 270, TextAnchor.MiddleCenter, bold, Color.white);
            show.headline = Label("Headline", page, Center, new Vector2(0f, -124f), new Vector2(1800f, 90f), 84, TextAnchor.MiddleCenter, bold, Color.white);
            show.time = Label("Time", page, Center, new Vector2(0f, -200f), new Vector2(1200f, 56f), 50, TextAnchor.MiddleCenter, plain, Color.white);
            foreach (Text text in new[] { show.rank, show.headline, show.time }) Shade(text);
            show.flash = Fill("Flash");
            page.gameObject.SetActive(false);
            return show;

            Image Fill(string name)
            {
                Image image = Box(name, page, Center, Vector2.zero, Vector2.zero, Color.clear);
                Stretch(image.rectTransform);
                return image;
            }

            void Stretch(RectTransform rect)
            {
                rect.SetParent(page, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
        }

        static Scrollbar ScrollBar(Transform page, Vector2 position, Vector2 size)
        {
            Image track = Box("Scrollbar", page, Top, position, size, FieldColor);
            track.raycastTarget = true;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            Image handle = Box("Handle", track.transform, Center, Vector2.zero, Vector2.zero, Art.Cyan);
            handle.raycastTarget = true;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.TopToBottom;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            return bar;
        }

        /// <summary>A panel in two parts: the numbers on the left and a chart on the right. Returns the left part.</summary>
        static Transform SplitPanel(string name, Transform canvas, Vector2 size, float leftWidth, out Transform right)
        {
            Transform panel = Panel(name, canvas, size);
            Transform left = Box("Left", panel, Left, Vector2.zero, new Vector2(leftWidth, size.y), Color.clear).transform;
            right = Box("Right", panel, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(size.x - leftWidth, size.y), Color.clear).transform;
            return left;
        }

        /// <summary>Sits under a page title, with room for labels on the left and below.</summary>
        static RunChart Chart(Transform parent, float height)
        {
            (string name, Color color, float x)[] keys =
            {
                ("PERFECT", GradeColors[2], -350f), ("CLEAN", GradeColors[1], -222f), ("HIT", GradeColors[0], -116f),
                ("HEADSHOT", HeadshotMark, -36f), ("BODY HIT", BodyMark, 108f)
            };
            const float legendY = -112f;
            for (int i = 0; i < keys.Length; i++)
            {
                // The marks have the shapes they have in the chart: dots, a diamond and a square.
                float x = keys[i].x;
                RectTransform mark = Box("Key", parent, Top, new Vector2(x, legendY - 9f), Vector2.one * (i < 3 ? 14f : 11f), keys[i].color).rectTransform;
                mark.pivot = Center;
                if (i == 3) mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
                if (i < 3) mark.GetComponent<Image>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                Text key = Label("Key Label", parent, Top, new Vector2(x + 76f, legendY), new Vector2(120f, 18f), 26, TextAnchor.MiddleLeft, plain, Art.Paper);
                key.text = keys[i].name;
            }

            var area = new GameObject("Chart", typeof(RectTransform));
            var chart = area.AddComponent<RunChart>();
            Place(chart.rectTransform, parent, Top, new Vector2(58f, -164f), new Vector2(610f, height));
            chart.raycastTarget = false;
            chart.gradeColors = GradeColors;
            chart.headshotColor = HeadshotMark;
            chart.bodyColor = BodyMark;
            chart.lineColor = new Color(0.75f, 0.82f, 0.9f);
            chart.otherLineColor = new Color(0.36f, 0.43f, 0.52f);
            chart.gridColor = new Color(0.16f, 0.21f, 0.29f);
            chart.surfaceColor = new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f);
            chart.sectionLabels = new Text[Course.Sections.Length];
            for (int i = 0; i < chart.sectionLabels.Length; i++)
            {
                chart.sectionLabels[i] = Label($"Section {i + 1}", area.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(110f, 30f), 20, TextAnchor.MiddleRight, plain, Art.Muted);
                chart.sectionLabels[i].text = Course.Sections[i].name;
            }
            chart.timeLabels = new Text[7];
            for (int i = 0; i < chart.timeLabels.Length; i++)
                chart.timeLabels[i] = Label($"Time {i + 1}", area.transform, Top, Vector2.zero, new Vector2(80f, 30f), 24, TextAnchor.UpperCenter, plain, Art.Muted);
            chart.lineName = LineName("Line Name", 60f, Color.white, chart.lineColor);
            chart.otherLineName = LineName("Other Line Name", 22f, Art.Muted, chart.otherLineColor);
            chart.readout = Label("Readout", parent, Top, new Vector2(0f, -164f - height - 48f), new Vector2(720f, 68f), 24, TextAnchor.UpperLeft, plain, Art.Paper);
            chart.readout.horizontalOverflow = HorizontalWrapMode.Wrap;
            return chart;

            // Bottom right is always empty, since every run ends at the top.
            Text LineName(string name, float y, Color color, Color line)
            {
                Text label = Label(name, area.transform, new Vector2(1f, 0f), new Vector2(-10f, y), new Vector2(170f, 34f), 28, TextAnchor.MiddleLeft, bold, color);
                Box("Line", label.transform, Left, new Vector2(-48f, 0f), new Vector2(36f, 4f), line);
                return label;
            }
        }

        static GameObject Row(Transform parent, string name, float y, float height, int size, Font font, Color color,
            out Image background, out Text rank, out Text playerName, out Text time, out Text shots)
        {
            background = Box(name, parent, Top, new Vector2(0f, y), new Vector2(900f, height), Color.clear);
            rank = Cell("Rank", background.transform, 24f, 60f, TextAnchor.MiddleLeft);
            playerName = Cell("Name", background.transform, 100f, 380f, TextAnchor.MiddleLeft);
            time = Cell("Time", background.transform, 500f, 200f, TextAnchor.MiddleRight);
            shots = Cell("Shots", background.transform, 726f, 150f, TextAnchor.MiddleRight);
            return background.gameObject;

            Text Cell(string cellName, Transform row, float x, float width, TextAnchor alignment) =>
                Label(cellName, row, Left, new Vector2(x, 0f), new Vector2(width, height), size, alignment, font, color);
        }

        /// <summary>One of six boxes in a row. The line under it is in the color the chart uses.</summary>
        static Text Stat(Transform page, int place, string label, Color color)
        {
            const float width = 134f, step = 142f;
            Image box = Box(label, page, Top, new Vector2((place - 2.5f) * step, -354f), new Vector2(width, 122f), FieldColor);
            Box("Line", box.transform, Bottom, Vector2.zero, new Vector2(width, 4f), color);
            Label("Label", box.transform, Bottom, new Vector2(0f, 12f), new Vector2(width, 30f), 26, TextAnchor.MiddleCenter, plain, Art.Muted).text = label;
            return Label("Value", box.transform, Top, new Vector2(0f, -6f), new Vector2(width, 74f), 64, TextAnchor.MiddleCenter, bold, Color.white);
        }

        static Transform Panel(string name, Transform canvas, Vector2 size)
        {
            Image panel = Box(name, canvas, Center, Vector2.zero, size, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Box("Accent", panel.transform, Top, Vector2.zero, new Vector2(size.x, 10f), Art.Cyan);
            return panel.transform;
        }

        static Button ButtonBox(string name, Transform page, Vector2 position, Vector2 size, Color color, Color textColor, string text, out Text label)
        {
            Image box = Box(name, page, Top, position, size, color);
            box.raycastTarget = true;
            var button = box.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.82f, 0.82f, 0.82f);
            colors.pressedColor = new Color(0.62f, 0.62f, 0.62f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            // Enter and the gamepad are read by FinishScreen, so buttons must not react to them as well.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            label = Label("Label", box.transform, Center, Vector2.zero, size, 40, TextAnchor.MiddleCenter, bold, textColor);
            label.text = text;
            return button;
        }

        /// <summary>A section number and name, painted on a wall that faces the start.</summary>
        public static void Sign(Transform parent, Vector3 position, int section, float height)
        {
            string number = section.ToString("00");
            string name = Course.Sections[section - 1].name;
            GameObject sign = Prefabs.Add("Props/Sign", parent, () =>
            {
                LoadFonts();
                var blank = new GameObject("Sign", typeof(Canvas));
                blank.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var area = (RectTransform)blank.transform;
                area.sizeDelta = new Vector2(600f, 300f);
                Label("Number", area, Top, Vector2.zero, new Vector2(600f, 210f), 230, TextAnchor.MiddleCenter, bold, Color.white).text = "00";
                Label("Name", area, Bottom, Vector2.zero, new Vector2(600f, 80f), 70, TextAnchor.MiddleCenter, bold, Art.Cyan).text = "SECTION";
                return blank;
            });
            sign.name = $"Sign {number}";
            sign.transform.position = position;
            sign.transform.localScale = Vector3.one * (height / 300f);
            Text[] labels = sign.GetComponentsInChildren<Text>();
            labels[0].text = number;
            labels[1].text = name;
        }

        /// <summary>Always the original file in its original proportions, and unlit so its color never changes.</summary>
        public static void Logo(Transform parent, Vector3 position, float width)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            GameObject logo = Prefabs.Add("Props/Cloud9 Logo", parent, () =>
            {
                var blank = new GameObject("Cloud9 Logo", typeof(Canvas));
                blank.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var area = (RectTransform)blank.transform;
                area.sizeDelta = sprite.rect.size;
                Box("Image", area, Center, Vector2.zero, sprite.rect.size, Color.white).sprite = sprite;
                return blank;
            });
            logo.transform.position = position;
            logo.transform.localScale = Vector3.one * (width / sprite.rect.width);
        }

        // ---------------------------------------------------------------- Pieces

        static RectTransform Group(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static Image Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            Place(image.rectTransform, parent, anchor, position, size);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Dot(string name, Transform parent, float size, Color color)
        {
            Image dot = Box(name, parent, Center, Vector2.zero, Vector2.one * size, color);
            dot.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        }

        static Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, Font font, Color color)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            Place(label.rectTransform, parent, anchor, position, size);
            label.font = font;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        /// <summary>Keeps white text readable over clouds and pale platforms.</summary>
        static void Shade(Text text)
        {
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.05f, 0.1f, 0.85f);
            shadow.effectDistance = new Vector2(3f, -3f);
        }
    }
}
