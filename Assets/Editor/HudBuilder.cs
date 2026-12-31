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
            scaler.matchWidthOrHeight = 1f;
            var events = new GameObject("Event System", typeof(EventSystem));
            var inputModule = events.AddComponent<InputSystemUIInputModule>();

            BuildPlaying(canvasObject, run, player);
            BuildFinish(canvasObject, run, player, inputModule);
        }

        static void BuildPlaying(GameObject canvas, RunManager run, PlayerController player)
        {
            var hud = canvas.AddComponent<Hud>();
            hud.run = run;
            hud.player = player;
            RectTransform playing = Group("Playing", canvas.transform);
            hud.playing = playing.gameObject;

            hud.mouseControls = Controls("Mouse Controls", playing, ("MOUSE", "LOOK"), ("CLICK", "SHOOT"), ("R", "RESTART"));
            hud.gamepadControls = Controls("Gamepad Controls", playing, ("R STICK", "LOOK"), ("RT", "SHOOT"), ("MENU", "RESTART"));
            hud.gamepadControls.SetActive(false);

            hud.clock = Clock(playing);
            hud.bestTime = Label("Best Time", playing, TopRight, new Vector2(-44f, -138f), new Vector2(500f, 44f), 38, TextAnchor.UpperRight, plain, Color.white);
            Shade(hud.bestTime);

            Image hint = Box("Hint", playing, Bottom, new Vector2(0f, 96f), new Vector2(700f, 68f), PanelColor);
            Box("Accent", hint.transform, Left, Vector2.zero, new Vector2(8f, 68f), Art.Cyan);
            Label("Text", hint.transform, Center, Vector2.zero, new Vector2(680f, 68f), 38, TextAnchor.MiddleCenter, bold, Color.white).text =
                "SHOOT THE HEAD.  HIT THE BULLSEYE.  ZIP.";
            hud.hint = hint.gameObject;

            hud.crosshair = Group("Crosshair", playing).gameObject.AddComponent<CanvasGroup>();
            Dot("Outline", hud.crosshair.transform, 11f, Art.Ink);
            Dot("Dot", hud.crosshair.transform, 7f, Color.white);

            hud.hitMark = Group("Hit Mark", playing).gameObject.AddComponent<CanvasGroup>();
            hud.hitMark.alpha = 0f;
            hud.hitMarkBars = new Graphic[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + 90f * i;
                Image bar = Box($"Bar {i + 1}", hud.hitMark.transform, Center, Quaternion.Euler(0f, 0f, angle) * Vector2.right * 22f, new Vector2(18f, 5f), Color.white);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                bar.gameObject.AddComponent<Outline>().effectColor = Art.Ink;
                hud.hitMarkBars[i] = bar;
            }
            hud.headshotColor = Art.Red;
            hud.callout = Label("Callout", playing, Center, new Vector2(0f, -190f), new Vector2(400f, 70f), 60, TextAnchor.MiddleCenter, bold, Art.Cyan);
            hud.callout.text = "";
            hud.gradeColors = new[] { Art.Muted, Color.white, Art.Cyan };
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
            Transform page = Panel("Result", canvas.transform, new Vector2(920f, 820f));
            screen.resultPage = page.gameObject;
            screen.title = Label("Title", page, Top, new Vector2(0f, -44f), new Vector2(860f, 60f), 54, TextAnchor.MiddleCenter, bold, Art.Cyan);
            screen.resultTime = Label("Time", page, Top, new Vector2(0f, -96f), new Vector2(860f, 190f), 190, TextAnchor.MiddleCenter, bold, Color.white);
            screen.gap = Label("Gap", page, Top, new Vector2(0f, -286f), new Vector2(860f, 44f), 38, TextAnchor.MiddleCenter, plain, Art.Cyan);
            screen.shots = Stat(page, -270f, "SHOTS");
            screen.headshots = Stat(page, 0f, "HEADSHOTS");
            screen.bullseyes = Stat(page, 270f, "PERFECT");

            Label("Name Label", page, Top, new Vector2(0f, -500f), new Vector2(560f, 34f), 28, TextAnchor.MiddleLeft, plain, Art.Muted).text = "ENTER YOUR NAME";
            Image field = Box("Name Field", page, Top, new Vector2(0f, -538f), new Vector2(560f, 84f), FieldColor);
            Box("Accent", field.transform, Bottom, Vector2.zero, new Vector2(560f, 5f), Art.Cyan);
            screen.nameField = Label("Name", field.transform, Center, new Vector2(12f, 0f), new Vector2(520f, 84f), 60, TextAnchor.MiddleLeft, bold, Color.white);
            screen.save = ButtonBox("Save", page, new Vector2(-105f, -646f), new Vector2(350f, 72f), Art.Cyan, Art.Ink, "SAVE SCORE", out _);
            screen.skip = ButtonBox("Skip", page, new Vector2(185f, -646f), new Vector2(190f, 72f), FieldColor, Color.white, "SKIP", out _);
            screen.entryHelp = Label("Help", page, Top, new Vector2(0f, -744f), new Vector2(860f, 34f), 26, TextAnchor.MiddleCenter, plain, Art.Muted);

            // Second page: the leaderboard.
            page = Panel("Leaderboard", canvas.transform, new Vector2(1000f, 960f));
            screen.leaderboardPage = page.gameObject;
            Label("Title", page, Top, new Vector2(0f, -34f), new Vector2(900f, 84f), 80, TextAnchor.MiddleLeft, bold, Color.white).text = "LEADERBOARD";
            screen.yourRun = Label("Your Run", page, Top, new Vector2(0f, -120f), new Vector2(900f, 48f), 40, TextAnchor.MiddleLeft, bold, Art.Cyan);

            const float top = -184f;
            Row(page, "Header", top, 32f, 26, plain, Art.Muted, out _, out Text rank, out Text playerName, out Text time, out Text shots);
            rank.text = "#";
            playerName.text = "NAME";
            time.text = "TIME";
            shots.text = "SHOTS";
            screen.rows = new LeaderboardRow[Leaderboard.Size];
            for (int i = 0; i < screen.rows.Length; i++)
            {
                GameObject item = Row(page, $"Row {i + 1}", top - 38f - i * 60f, 54f, 38, plain, Color.white, out Image background, out rank, out playerName, out time, out shots);
                var row = item.AddComponent<LeaderboardRow>();
                row.background = background;
                row.rank = rank;
                row.playerName = playerName;
                row.time = time;
                row.shots = shots;
                row.normalColor = new Color(FieldColor.r, FieldColor.g, FieldColor.b, i % 2 == 0 ? 0.9f : 0.45f);
                row.highlightColor = new Color(0f, 0.45f, 0.68f, 1f);
                screen.rows[i] = row;
            }
            screen.runAgain = ButtonBox("Run Again", page, new Vector2(0f, -852f), new Vector2(420f, 74f), Art.Cyan, Art.Ink, "RUN AGAIN  [R]", out screen.runAgainLabel);

            screen.resultPage.SetActive(false);
            screen.leaderboardPage.SetActive(false);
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

        static Text Stat(Transform page, float x, string label)
        {
            Image box = Box(label, page, Top, new Vector2(x, -354f), new Vector2(250f, 122f), FieldColor);
            Label("Label", box.transform, Bottom, new Vector2(0f, 12f), new Vector2(250f, 30f), 26, TextAnchor.MiddleCenter, plain, Art.Muted).text = label;
            return Label("Value", box.transform, Top, new Vector2(0f, -6f), new Vector2(250f, 74f), 64, TextAnchor.MiddleCenter, bold, Color.white);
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
        public static void Sign(Transform parent, Vector3 position, string number, string name, float height)
        {
            LoadFonts();
            var sign = new GameObject($"Sign {number}", typeof(Canvas));
            sign.transform.SetParent(parent, false);
            var rect = (RectTransform)sign.transform;
            rect.position = position;
            rect.sizeDelta = new Vector2(600f, 300f);
            rect.localScale = Vector3.one * (height / 300f);
            sign.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            Label("Number", rect, Top, Vector2.zero, new Vector2(600f, 210f), 230, TextAnchor.MiddleCenter, bold, Color.white).text = number;
            Label("Name", rect, Bottom, Vector2.zero, new Vector2(600f, 80f), 70, TextAnchor.MiddleCenter, bold, Art.Cyan).text = name;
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
