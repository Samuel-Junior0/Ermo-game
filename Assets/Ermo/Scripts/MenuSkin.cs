using UnityEngine;

namespace Ermo
{
    // The front screen and the pause screen use the menu language of an old
    // Sony Cyber-shot: deep blue screen, plain white type, yellow selection
    // and a quiet viewfinder frame. Everything is composed in a 4:3 canvas
    // so a wide window only adds side bars, never stretches the UI.
    public static class MenuSkin
    {
        public const float CanvasWidth = 1000f;
        public const float CanvasHeight = 750f;

        public static readonly Color Ink = new Color(.92f, .95f, .98f, 1f);
        public static readonly Color InkDim = new Color(.92f, .95f, .98f, .46f);
        static readonly Color Line = new Color(.82f, .90f, .97f, .18f);
        static readonly Color Accent = new Color(1f, .80f, .27f, 1f);
        static readonly Color Deep = new Color(.012f, .045f, .095f, 1f);

        const float Margin = 56f;

        static Matrix4x4 previousMatrix;
        static GUIStyle title, section, nav, navDisabled, small, metaRight;
        static GUIStyle segment, segmentSelected, hiddenSlider, hiddenThumb;
        static Texture2D glow, vignette, grain;

        // ---------------------------------------------------------------- frame

        public static void Begin(float dim)
        {
            previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(Deep.r, Deep.g, Deep.b, Mathf.Clamp01(dim));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (Screen.width <= 0 || Screen.height <= 0) return;
            float scale = Mathf.Min(Screen.width / CanvasWidth, Screen.height / CanvasHeight);
            if (scale <= 0f) return;
            float width = CanvasWidth * scale, height = CanvasHeight * scale;
            var offset = new Vector3((Screen.width - width) * .5f, (Screen.height - height) * .5f, 0f);
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one * scale);
        }

        public static void End()
        {
            GUI.matrix = previousMatrix;
            GUI.color = Color.white;
        }

        // The cold blue camera screen: light from the top, grain and vignette.
        public static void Frame()
        {
            EnsureStyles();
            const int bands = 64;
            var top = new Color(.075f, .205f, .380f, 1f);
            var bottom = new Color(.012f, .045f, .095f, 1f);
            for (int i = 0; i < bands; i++)
            {
                float t = i / (float)(bands - 1);
                Fill(new Rect(0f, CanvasHeight * i / bands, CanvasWidth,
                    CanvasHeight / bands + 1f), Color.Lerp(top, bottom, t));
            }

            GUI.color = new Color(.30f, .55f, .85f, .10f);
            GUI.DrawTexture(new Rect(CanvasWidth * .5f - 430f, -280f, 860f, 780f), Glow());
            GUI.color = new Color(1f, 1f, 1f, .040f);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, CanvasWidth, CanvasHeight), Grain(),
                new Rect(0f, 0f, 10f, 7.5f));
            GUI.color = new Color(0f, 0f, 0f, .42f);
            GUI.DrawTexture(new Rect(0f, 0f, CanvasWidth, CanvasHeight), Vignette());
            GUI.color = Color.white;
        }

        // ---------------------------------------------------------------- type

        public static void Title(string text)
        {
            EnsureStyles();
            GUI.Label(new Rect(Margin, 30f, 700f, 42f), text.ToUpperInvariant(), title);
            Hairline(Margin, 78f, 118f, 2f, Accent);
        }

        public static void Credit()
        {
            EnsureStyles();
            GUI.Label(new Rect(CanvasWidth - Margin - 200f, CanvasHeight - 44f, 200f, 22f),
                "dptm team", metaRight);
        }

        // A quiet frame on the right, where the camera would show its preview.
        public static void Viewfinder(Rect rect)
        {
            Border(rect, new Color(.80f, .89f, .97f, .10f), 1.5f);
            var corner = new Color(.80f, .89f, .97f, .28f);
            const float length = 16f;
            Hairline(rect.x, rect.y, length, 2f, corner);
            Hairline(rect.x, rect.y, 2f, length, corner);
            Hairline(rect.xMax - length, rect.y, length, 2f, corner);
            Hairline(rect.xMax - 2f, rect.y, 2f, length, corner);
            Hairline(rect.x, rect.yMax - 2f, length, 2f, corner);
            Hairline(rect.x, rect.yMax - length, 2f, length, corner);
            Hairline(rect.xMax - length, rect.yMax - 2f, length, 2f, corner);
            Hairline(rect.xMax - 2f, rect.yMax - length, 2f, length, corner);
            Fill(new Rect(rect.center.x - 6f, rect.center.y - .75f, 12f, 1.5f), new Color(.80f, .89f, .97f, .22f));
            Fill(new Rect(rect.center.x - .75f, rect.center.y - 6f, 1.5f, 12f), new Color(.80f, .89f, .97f, .22f));
        }

        // --------------------------------------------------------------- buttons

        public static bool Nav(Rect rect, string label, bool enabled = true)
        {
            EnsureStyles();
            Hairline(rect.x, rect.yMax, rect.width, 1.5f, enabled ? Line : new Color(.82f, .90f, .97f, .06f));

            bool wasEnabled = GUI.enabled;
            GUI.enabled = enabled;
            bool clicked = GUI.Button(rect, label.ToUpperInvariant(), enabled ? nav : navDisabled);
            GUI.enabled = wasEnabled;
            return clicked && enabled;
        }

        public static bool SmallNav(Rect rect, string label)
        {
            EnsureStyles();
            return GUI.Button(rect, label, small);
        }

        // --------------------------------------------------------------- options

        // A compact options page: three graphics tabs and two volume lines.
        public static bool DrawOptions()
        {
            EnsureStyles();
            Title("Opções");

            bool back = SmallNav(new Rect(Margin, 92f, 130f, 30f), "<  Voltar");

            Section("Gráficos", 146f);
            float x = Margin;
            DrawSegment(new Rect(x, 174f, 118f, 32f), GraphicsPreset.Baixo);
            DrawSegment(new Rect(x + 126f, 174f, 118f, 32f), GraphicsPreset.Medio);
            DrawSegment(new Rect(x + 252f, 174f, 118f, 32f), GraphicsPreset.Ermos);

            Section("Áudio", 240f);
            DrawVolume(268f, "Música", GameAudio.MusicVolume, value => GameAudio.MusicVolume = value);
            DrawVolume(312f, "Efeitos", GameAudio.SfxVolume, value => GameAudio.SfxVolume = value);

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                back = true;
                Event.current.Use();
            }

            Credit();
            return back;
        }

        static void DrawSegment(Rect rect, GraphicsPreset preset)
        {
            bool selected = GraphicsPresets.Current == preset;
            string label = preset == GraphicsPreset.Ermos ? "Ermos" : GraphicsPresets.Label(preset);
            if (GUI.Button(rect, label.ToUpperInvariant(), selected ? segmentSelected : segment))
                GraphicsPresets.Set(preset);
            if (selected) Hairline(rect.x, rect.yMax - 2f, rect.width, 2f, Accent);
        }

        static void DrawVolume(float y, string label, float value, System.Action<float> apply)
        {
            GUI.Label(new Rect(Margin, y, 120f, 24f), label.ToUpperInvariant(), section);
            float updated = Slider(new Rect(Margin + 132f, y, 470f, 24f), value);
            if (!Mathf.Approximately(updated, value)) apply(updated);
            GUI.Label(new Rect(Margin + 610f, y, 52f, 24f),
                Mathf.RoundToInt(updated * 100f) + "%", metaRight);
        }

        // The track and thumb are painted here; the invisible native slider
        // handles dragging, including under the scaled GUI matrix.
        static float Slider(Rect rect, float value)
        {
            float updated = GUI.HorizontalSlider(rect, value, 0f, 1f, hiddenSlider, hiddenThumb);
            float center = rect.y + rect.height * .5f;
            float usable = rect.width - 10f;
            var track = new Rect(rect.x + 5f, center - 1f, usable, 2f);
            Fill(track, Line);
            Fill(new Rect(track.x, track.y, usable * updated, 2f), Accent);
            Fill(new Rect(track.x + usable * updated - 3f, center - 7f, 6f, 14f), Accent);
            return updated;
        }

        static void Section(string text, float y)
        {
            GUI.Label(new Rect(Margin, y, 300f, 22f), text.ToUpperInvariant(), section);
            Hairline(Margin + 100f, y + 11f, 166f, 1.5f, Line);
        }

        // ---------------------------------------------------------------- pieces

        public static void Hairline(float x, float y, float width, float thickness, Color color)
        {
            Fill(new Rect(x, y, width, thickness), color);
        }

        public static void Border(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void EnsureStyles()
        {
            if (nav != null) return;

            title = Label(28, Ink, TextAnchor.MiddleLeft);
            section = Label(11, InkDim, TextAnchor.MiddleLeft);
            metaRight = Label(11, new Color(Ink.r, Ink.g, Ink.b, .64f), TextAnchor.MiddleRight);

            nav = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(14, 14, 0, 0),
                border = new RectOffset()
            };
            nav.normal.background = Clear();
            nav.hover.background = Solid(Accent);
            nav.active.background = Solid(new Color(.90f, .72f, .24f, 1f));
            nav.focused.background = Clear();
            nav.normal.textColor = InkDim;
            nav.hover.textColor = Deep;
            nav.active.textColor = Deep;

            navDisabled = new GUIStyle(nav);
            navDisabled.normal.background = Clear();
            navDisabled.hover.background = Clear();
            navDisabled.active.background = Clear();
            Color disabled = new Color(Ink.r, Ink.g, Ink.b, .20f);
            navDisabled.normal.textColor = disabled;
            navDisabled.hover.textColor = disabled;
            navDisabled.active.textColor = disabled;

            small = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 8, 0, 0),
                border = new RectOffset()
            };
            small.normal.background = Clear();
            small.hover.background = Clear();
            small.active.background = Clear();
            small.normal.textColor = InkDim;
            small.hover.textColor = Accent;
            small.active.textColor = Accent;

            segment = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 0, 0),
                border = new RectOffset()
            };
            segment.normal.background = Clear();
            segment.hover.background = Solid(new Color(.92f, .95f, .98f, .10f));
            segment.active.background = Solid(new Color(.92f, .95f, .98f, .16f));
            segment.normal.textColor = InkDim;
            segment.hover.textColor = Ink;
            segment.active.textColor = Ink;

            segmentSelected = new GUIStyle(segment);
            segmentSelected.normal.background = Clear();
            segmentSelected.hover.background = Clear();
            segmentSelected.active.background = Clear();
            segmentSelected.normal.textColor = Accent;
            segmentSelected.hover.textColor = Accent;
            segmentSelected.active.textColor = Accent;

            hiddenSlider = new GUIStyle(GUI.skin.horizontalSlider)
            {
                fixedHeight = 2f,
                border = new RectOffset(),
                margin = new RectOffset(),
                padding = new RectOffset()
            };
            hiddenSlider.normal.background = Clear();
            hiddenSlider.hover.background = Clear();
            hiddenSlider.active.background = Clear();

            hiddenThumb = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 8f,
                fixedHeight = 8f,
                border = new RectOffset(),
                margin = new RectOffset(),
                padding = new RectOffset()
            };
            hiddenThumb.normal.background = Clear();
            hiddenThumb.hover.background = Clear();
            hiddenThumb.active.background = Clear();
        }

        static GUIStyle Label(int size, Color color, TextAnchor anchor)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                alignment = anchor,
                fontStyle = FontStyle.Normal,
                wordWrap = false
            };
            style.normal.textColor = color;
            return style;
        }

        static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            return texture;
        }

        static Texture2D Clear()
        {
            return Solid(new Color(0f, 0f, 0f, 0f));
        }

        static Texture2D Glow()
        {
            if (glow != null) return glow;
            const int size = 128;
            var texture = SoftTexture(size, "Camera menu glow");
            var pixels = new Color32[size * size];
            float half = size * .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(half, half)) / half;
                float alpha = Mathf.Clamp01(1f - distance);
                alpha = alpha * alpha * (3f - 2f * alpha);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return glow = texture;
        }

        static Texture2D Vignette()
        {
            if (vignette != null) return vignette;
            const int size = 128;
            var texture = SoftTexture(size, "Camera menu vignette");
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + .5f) / size) * 2f - 1f;
                float ny = ((y + .5f) / size) * 2f - 1f;
                float distance = Mathf.Sqrt(nx * nx + ny * ny) / 1.4142f;
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1f, distance));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return vignette = texture;
        }

        static Texture2D Grain()
        {
            if (grain != null) return grain;
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var random = new System.Random(1307);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, (byte)random.Next(0, 256));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return grain = texture;
        }

        static Texture2D SoftTexture(int size, string name)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }
    }
}
