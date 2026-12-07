using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// AAA Procedural UI Asset Factory:
    /// - 2-tone painted/shaded 64x64 Item & Dish Icons (NO flat 1-color blobs or 1-character text boxes!)
    /// - Crisp anti-aliased 64x64 Vector Action/HUD/Menu Icons (sword, dash, jump, parry, bow, skill, gear, bag, map, heal)
    /// - Frosted-glass Circle, Clean Joystick Ring/Knob, Chamfered Slate Panel & Alpha-Feathered Gradient Sprites.
    /// </summary>
    public static class UIItemIconFactory
    {
        private static Sprite _horizFadeSprite;
        private static Sprite _leftFadeSprite;
        private static Sprite _rightFadeSprite;
        private static Sprite _glassCircleSprite;
        private static Sprite _joystickRingSprite;
        private static Sprite _joystickKnobSprite;
        private static Sprite _chamferPanelSprite;
        private static Sprite _emptySlotSprite;
        private static Sprite _botwCornerBracketSprite;
        private static Sprite _botwDiamondSprite;
        private static Sprite _botwSlotTileSprite;
        private static Sprite _botwThinCircleSprite;

        private static readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> _actionCache = new Dictionary<string, Sprite>();

        public static Sprite GetHorizontalFadeSprite()
        {
            if (_horizFadeSprite != null) return _horizFadeSprite;
            const int w = 128, h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float d = Mathf.Abs(u - 0.5f) * 2f;
                float a = Mathf.SmoothStep(1f, 0f, Mathf.Pow(d, 1.45f));
                byte ab = (byte)Mathf.RoundToInt(a * 255f);
                for (int y = 0; y < h; y++) px[y * w + x] = new Color32(255, 255, 255, ab);
            }
            tex.SetPixels32(px);
            tex.Apply();
            _horizFadeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _horizFadeSprite;
        }

        public static Sprite GetLeftFadeSprite()
        {
            if (_leftFadeSprite != null) return _leftFadeSprite;
            const int w = 128, h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float a = Mathf.SmoothStep(1f, 0f, Mathf.Pow(u, 1.35f));
                byte ab = (byte)Mathf.RoundToInt(a * 255f);
                for (int y = 0; y < h; y++) px[y * w + x] = new Color32(255, 255, 255, ab);
            }
            tex.SetPixels32(px);
            tex.Apply();
            _leftFadeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _leftFadeSprite;
        }

        public static Sprite GetRightFadeSprite()
        {
            if (_rightFadeSprite != null) return _rightFadeSprite;
            const int w = 128, h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Pow(u, 1.35f));
                byte ab = (byte)Mathf.RoundToInt(a * 255f);
                for (int y = 0; y < h; y++) px[y * w + x] = new Color32(255, 255, 255, ab);
            }
            tex.SetPixels32(px);
            tex.Apply();
            _rightFadeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _rightFadeSprite;
        }

        public static Sprite GetGlassCircleSprite()
        {
            if (_glassCircleSprite != null) return _glassCircleSprite;
            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float fill = Mathf.Clamp01((0.97f - r) * 32f);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.94f) * 28f);
                    float topSheen = Mathf.Clamp01(dy * 0.5f + 0.5f) * 0.14f;
                    float a = Mathf.Clamp01(fill * (0.48f + topSheen) + rim * 0.65f);
                    byte lum = (byte)Mathf.RoundToInt(Mathf.Lerp(215f, 255f, rim) * 1f);
                    px[y * s + x] = new Color32(lum, lum, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _glassCircleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _glassCircleSprite;
        }

        public static Sprite GetCleanJoystickRingSprite()
        {
            if (_joystickRingSprite != null) return _joystickRingSprite;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float inner = Mathf.Clamp01((0.96f - r) * 36f) * 0.22f;
                    float outerRim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.94f) * 34f) * 0.62f;
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.62f) * 44f) * 0.18f;
                    float a = Mathf.Clamp01(inner + outerRim + innerRing);
                    px[y * s + x] = new Color32(235, 244, 252, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _joystickRingSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _joystickRingSprite;
        }

        public static Sprite GetCleanJoystickKnobSprite()
        {
            if (_joystickKnobSprite != null) return _joystickKnobSprite;
            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float body = Mathf.Clamp01((0.88f - r) * 28f);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) * 26f) * 0.85f;
                    float a = Mathf.Clamp01(body * 0.62f + rim);
                    px[y * s + x] = new Color32(246, 248, 252, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _joystickKnobSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _joystickKnobSprite;
        }

        public static Sprite GetChamferPanelSprite()
        {
            if (_chamferPanelSprite != null) return _chamferPanelSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - 31.5f) - 26f);
                    float dy = Mathf.Max(0f, Mathf.Abs(y - 31.5f) - 26f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((4.2f - d) * 1.4f);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _chamferPanelSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
            return _chamferPanelSprite;
        }

        public static Sprite GetEmptySlotSprite()
        {
            if (_emptySlotSprite != null) return _emptySlotSprite;
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - half) - (half - 4f);
                    float dy = Mathf.Abs(y - half) - (half - 4f);
                    float corner = Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f);
                    float edge = Mathf.Max(dx, dy);
                    if (corner > 5f || edge > 3.2f) { px[y * s + x] = new Color32(0, 0, 0, 0); continue; }
                    float rim = (edge > 1.2f || corner > 3.2f) ? 1f : 0f;
                    byte r = (byte)(rim > 0f ? 42 : 12);
                    byte g = (byte)(rim > 0f ? 52 : 17);
                    byte b = (byte)(rim > 0f ? 68 : 26);
                    byte a = (byte)(rim > 0f ? 155 : 135);
                    px[y * s + x] = new Color32(r, g, b, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _emptySlotSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
            return _emptySlotSprite;
        }

        /// <summary>
        /// Signature BOTW / TOTK 4-corner L-bracket selection frame (9-sliced, transparent center & edges).
        /// </summary>
        public static Sprite GetBotwCornerBracketSprite()
        {
            if (_botwCornerBracketSprite != null) return _botwCornerBracketSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            const int arm = 15, thick = 3;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    bool inH = dy < thick && dx < arm;
                    bool inV = dx < thick && dy < arm;
                    if (inH || inV)
                    {
                        float glow = (dx == 0 || dy == 0) ? 0.90f : 1f;
                        px[y * s + x] = new Color32(252, 244, 214, (byte)(245 * glow));
                    }
                    else
                    {
                        px[y * s + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _botwCornerBracketSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
            return _botwCornerBracketSprite;
        }

        /// <summary>
        /// Crisp 32x32 45-degree Zonai/Hyrule diamond (slider thumbs, active menu cursors, map pins).
        /// </summary>
        public static Sprite GetBotwDiamondSprite()
        {
            if (_botwDiamondSprite != null) return _botwDiamondSprite;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = (Mathf.Abs(x - c) + Mathf.Abs(y - c)) / c;
                    float a = Mathf.Clamp01((0.88f - d) * 14f);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _botwDiamondSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _botwDiamondSprite;
        }

        /// <summary>
        /// BOTW / TOTK translucent warm-stone square tile (2px micro-chamfer + 1px warm-cream hairline border).
        /// </summary>
        public static Sprite GetBotwSlotTileSprite()
        {
            if (_botwSlotTileSprite != null) return _botwSlotTileSprite;
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    if (dx + dy < 2) { px[y * s + x] = new Color32(0, 0, 0, 0); continue; }
                    bool border = dx == 0 || dy == 0 || (dx + dy == 2);
                    if (border)
                        px[y * s + x] = new Color32(255, 250, 236, 235);
                    else
                        px[y * s + x] = new Color32(255, 255, 255, 215);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _botwSlotTileSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            return _botwSlotTileSprite;
        }

        /// <summary>
        /// BOTW / TOTK translucent frosted-ivory circle with crisp 1.8px hairline rim (zero dark navy / neon).
        /// </summary>
        public static Sprite GetBotwThinCircleSprite()
        {
            if (_botwThinCircleSprite != null) return _botwThinCircleSprite;
            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    if (d > 1.0f) { px[y * s + x] = new Color32(0, 0, 0, 0); continue; }
                    float fillA = Mathf.Clamp01((0.97f - d) * 30f) * 0.56f;
                    float rimA = Mathf.Clamp01(1f - Mathf.Abs(d - 0.945f) * 44f) * 0.82f;
                    if (rimA >= fillA)
                        px[y * s + x] = new Color32(246, 241, 226, (byte)(rimA * 255f));
                    else
                        px[y * s + x] = new Color32(20, 21, 17, (byte)(fillA * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _botwThinCircleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            return _botwThinCircleSprite;
        }

        public static Sprite GetIconForItem(ItemId id)
        {
            switch (id)
            {
                case ItemId.Apple:        return GetIconForBadge("果");
                case ItemId.WildBerry:    return GetIconForBadge("莓");
                case ItemId.Sunshroom:    return GetIconForBadge("攻");
                case ItemId.Ironshroom:   return GetIconForBadge("防");
                case ItemId.SkyHerb:      return GetIconForBadge("速");
                case ItemId.RawMeat:      return GetIconForBadge("肉");
                case ItemId.LakeFish:     return GetIconForBadge("鱼");
                case ItemId.WildHoney:    return GetIconForBadge("蜜");
                case ItemId.AncientAmber: return GetIconForBadge("琥");
                default:                  return GetIconForBadge("食");
            }
        }

        /// <summary>
        /// Rich 2-tone painted/shaded 64x64 RGBA item & gear icons (NOT monochrome flat blobs).
        /// </summary>
        public static Sprite GetIconForBadge(string badge)
        {
            string key = string.IsNullOrEmpty(badge) ? "♦" : badge;
            if (_iconCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var cols = new Color32[s * s];

            for (int y = 0; y < s; y++)
            {
                float ny = ((y / (float)(s - 1)) * 2f - 1f) * 0.74f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x / (float)(s - 1)) * 2f - 1f) * 0.74f;
                    Color c = EvalTwoToneItem(key, nx, ny);
                    cols[y * s + x] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.a) * 255f));
                }
            }
            tex.SetPixels32(cols);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            _iconCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp anti-aliased pure-white vector HUD/Combat/Menu glyphs.
        /// </summary>
        public static Sprite GetActionIcon(string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) actionId = "skill_e";
            if (_actionCache.TryGetValue(actionId, out var cached) && cached != null) return cached;

            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float a = EvalActionGlyph(actionId, nx, ny);
                    cols[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(cols);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            _actionCache[actionId] = sp;
            return sp;
        }

        private static float SdfCircle(float x, float y, float cx, float cy, float r)
            => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        private static float SdfSegment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay;
            float bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(0.0001f, bax * bax + bay * bay));
            return Mathf.Sqrt((pax - bax * h) * (pax - bax * h) + (pay - bay * h) * (pay - bay * h)) - r;
        }

        private static float SdfBox(float x, float y, float cx, float cy, float hx, float hy)
        {
            float dx = Mathf.Abs(x - cx) - hx;
            float dy = Mathf.Abs(y - cy) - hy;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float Cov(float sdf) => Mathf.Clamp01(0.5f - sdf * 36f);

        private static Color BlendOver(Color dst, Color src, float cov)
        {
            float a = cov * src.a;
            return new Color(
                Mathf.Lerp(dst.r, src.r, a),
                Mathf.Lerp(dst.g, src.g, a),
                Mathf.Lerp(dst.b, src.b, a),
                Mathf.Max(dst.a, a));
        }

        private static Color EvalTwoToneItem(string key, float x, float y)
        {
            float shade = Mathf.Clamp01((x * -0.45f + y * 0.65f) * 0.35f + 0.72f);
            float spec = Mathf.Clamp01(1f - SdfCircle(x, y, -0.18f, 0.14f, 0.08f) * 4f) * 0.25f;
            Color res = new Color(0f, 0f, 0f, 0f);

            switch (key)
            {
                case "果": // Crimson apple + brown stem + green leaf
                {
                    float body = Mathf.Min(SdfCircle(x, y, -0.13f, -0.10f, 0.34f), SdfCircle(x, y, 0.13f, -0.10f, 0.34f));
                    body = Mathf.Min(body, SdfCircle(x, y, 0f, -0.16f, 0.37f));
                    float stem = SdfSegment(x, y, 0f, 0.20f, 0.08f, 0.50f, 0.048f);
                    float leaf = SdfCircle(x * 0.72f + y * 0.68f, y * 0.72f - x * 0.68f, 0.32f, 0.18f, 0.14f);
                    res = BlendOver(res, new Color(0.90f * shade + spec, 0.20f * shade + spec * 0.5f, 0.20f * shade, 1f), Cov(body));
                    res = BlendOver(res, new Color(0.48f, 0.30f, 0.16f, 1f), Cov(stem));
                    res = BlendOver(res, new Color(0.36f, 0.78f, 0.34f, 1f), Cov(leaf));
                    return res;
                }
                case "莓": // Plum-berry cluster + green leaf crown
                {
                    float berries = Mathf.Min(SdfCircle(x, y, -0.22f, -0.14f, 0.23f), SdfCircle(x, y, 0.22f, -0.14f, 0.23f));
                    berries = Mathf.Min(berries, SdfCircle(x, y, 0f, 0.12f, 0.25f));
                    float crown = Mathf.Min(SdfSegment(x, y, -0.22f, 0.38f, 0.22f, 0.38f, 0.055f), SdfSegment(x, y, 0f, 0.30f, 0f, 0.54f, 0.05f));
                    res = BlendOver(res, new Color(0.76f * shade + spec, 0.22f * shade, 0.62f * shade + spec, 1f), Cov(berries));
                    res = BlendOver(res, new Color(0.34f, 0.76f, 0.38f, 1f), Cov(crown));
                    return res;
                }
                case "攻": // Sunshroom (warm orange-red cap + cream stalk + spots)
                case "防": // Ironshroom (steel-cobalt cap + cream stalk)
                {
                    float stalk = SdfBox(x, y, 0f, -0.24f, 0.14f, 0.25f) - 0.04f;
                    float cap = Mathf.Max(SdfCircle(x, y, 0f, 0.04f, 0.45f), -y + 0.02f);
                    Color capCol = key == "攻"
                        ? new Color(0.96f * shade + spec, 0.44f * shade + spec * 0.5f, 0.18f * shade, 1f)
                        : new Color(0.28f * shade + spec * 0.5f, 0.58f * shade + spec, 0.94f * shade + spec, 1f);
                    res = BlendOver(res, new Color(0.92f * shade, 0.86f * shade, 0.74f * shade, 1f), Cov(stalk));
                    res = BlendOver(res, capCol, Cov(cap));
                    float spot = Mathf.Min(SdfCircle(x, y, -0.16f, 0.24f, 0.065f), SdfCircle(x, y, 0.18f, 0.18f, 0.055f));
                    res = BlendOver(res, new Color(0.98f, 0.94f, 0.82f, 0.9f), Cov(spot) * Cov(cap));
                    return res;
                }
                case "肉": // Terracotta meat + cream bone
                {
                    float bone = SdfSegment(x, y, -0.48f, -0.34f, 0.18f, 0.12f, 0.10f);
                    float meat = SdfCircle(x, y, 0.04f, 0.02f, 0.39f);
                    float marbling = SdfCircle(x, y, 0.04f, 0.02f, 0.14f);
                    res = BlendOver(res, new Color(0.94f * shade, 0.88f * shade, 0.78f * shade, 1f), Cov(bone));
                    res = BlendOver(res, new Color(0.84f * shade + spec, 0.28f * shade, 0.24f * shade, 1f), Cov(meat));
                    res = BlendOver(res, new Color(0.96f, 0.78f, 0.72f, 0.85f), Cov(marbling));
                    return res;
                }
                case "鱼": // Silver-cerulean carp + dark fin
                {
                    float body = SdfCircle(x * 0.68f, y * 1.25f, -0.05f, 0f, 0.34f);
                    float tail = Mathf.Min(SdfSegment(x, y, 0.24f, 0f, 0.54f, 0.24f, 0.075f), SdfSegment(x, y, 0.24f, 0f, 0.54f, -0.24f, 0.075f));
                    res = BlendOver(res, new Color(0.30f * shade, 0.60f * shade, 0.84f * shade, 1f), Cov(tail));
                    res = BlendOver(res, new Color(0.46f * shade + spec, 0.76f * shade + spec, 0.92f * shade + spec, 1f), Cov(body));
                    res = BlendOver(res, new Color(0.10f, 0.14f, 0.20f, 1f), Cov(SdfCircle(x, y, -0.26f, 0.05f, 0.045f)));
                    return res;
                }
                case "蜜": // Golden honey + amber core
                {
                    float drop = Mathf.Min(SdfCircle(x, y, 0f, -0.14f, 0.34f), SdfSegment(x, y, 0f, -0.04f, 0f, 0.48f, 0.16f));
                    res = BlendOver(res, new Color(0.98f * shade + spec, 0.72f * shade + spec * 0.6f, 0.18f * shade, 1f), Cov(drop));
                    return res;
                }
                case "速": // Emerald-jade 3-blade herb
                {
                    float blades = Mathf.Min(SdfSegment(x, y, 0f, -0.44f, 0f, 0.48f, 0.062f),
                        Mathf.Min(SdfSegment(x, y, 0f, -0.34f, -0.36f, 0.26f, 0.062f), SdfSegment(x, y, 0f, -0.34f, 0.36f, 0.26f, 0.062f)));
                    res = BlendOver(res, new Color(0.28f * shade + spec * 0.4f, 0.86f * shade + spec, 0.52f * shade, 1f), Cov(blades));
                    return res;
                }
                case "铁":
                case "琥":
                {
                    float c1 = SdfSegment(x, y, -0.16f, -0.42f, -0.04f, 0.48f, 0.13f);
                    float c2 = SdfSegment(x, y, 0.18f, -0.40f, 0.26f, 0.28f, 0.10f);
                    Color baseCol = key == "琥" ? new Color(0.95f * shade + spec, 0.64f * shade, 0.18f * shade, 1f) : new Color(0.56f * shade + spec, 0.68f * shade + spec, 0.82f * shade + spec, 1f);
                    res = BlendOver(res, baseCol * 0.82f, Cov(c2));
                    res = BlendOver(res, baseCol, Cov(c1));
                    return res;
                }
                case "剑":
                case "刃":
                {
                    float blade = SdfSegment(x, y, -0.26f, -0.26f, 0.48f, 0.48f, 0.065f);
                    float hilt = SdfSegment(x, y, -0.46f, -0.46f, -0.22f, -0.22f, 0.045f);
                    float guard = SdfSegment(x, y, -0.36f, -0.02f, -0.02f, -0.36f, 0.052f);
                    res = BlendOver(res, new Color(0.84f * shade + spec, 0.90f * shade + spec, 0.96f * shade + spec, 1f), Cov(blade));
                    res = BlendOver(res, new Color(0.92f, 0.76f, 0.38f, 1f), Cov(Mathf.Min(hilt, guard)));
                    return res;
                }
                case "药": // Emerald potion flask + cork
                {
                    float flask = Mathf.Min(SdfCircle(x, y, 0f, -0.14f, 0.34f), SdfBox(x, y, 0f, 0.26f, 0.10f, 0.16f));
                    float cork = SdfBox(x, y, 0f, 0.44f, 0.13f, 0.06f);
                    res = BlendOver(res, new Color(0.24f * shade + spec, 0.84f * shade + spec, 0.62f * shade, 1f), Cov(flask));
                    res = BlendOver(res, new Color(0.72f, 0.54f, 0.32f, 1f), Cov(cork));
                    return res;
                }
                case "焰":
                case "食": // Ceramic bowl + golden-amber stew + steam
                {
                    float bowl = Mathf.Max(SdfCircle(x, y, 0f, 0.04f, 0.44f), y - 0.04f);
                    float baseFoot = SdfBox(x, y, 0f, -0.36f, 0.18f, 0.05f);
                    float stew = SdfBox(x, y, 0f, 0.04f, 0.36f, 0.05f);
                    float steam = Mathf.Min(SdfSegment(x, y, -0.14f, 0.18f, -0.10f, 0.46f, 0.036f), SdfSegment(x, y, 0.14f, 0.18f, 0.10f, 0.46f, 0.036f));
                    res = BlendOver(res, new Color(0.88f * shade, 0.84f * shade, 0.76f * shade, 1f), Cov(Mathf.Min(bowl, baseFoot)));
                    res = BlendOver(res, new Color(0.96f, 0.58f, 0.20f, 1f), Cov(stew));
                    res = BlendOver(res, new Color(1f, 0.96f, 0.88f, 0.80f), Cov(steam));
                    return res;
                }
                default:
                {
                    float dm = (Mathf.Abs(x) + Mathf.Abs(y)) * 0.707f - 0.36f;
                    return BlendOver(res, new Color(0.92f * shade, 0.82f * shade, 0.48f * shade, 1f), Cov(dm));
                }
            }
        }

        private static float EvalActionGlyph(string id, float x, float y)
        {
            switch (id)
            {
                case "sword":
                {
                    float b = SdfSegment(x, y, -0.34f, -0.34f, 0.46f, 0.46f, 0.068f);
                    float g = SdfSegment(x, y, -0.34f, -0.02f, -0.02f, -0.34f, 0.055f);
                    float h = SdfSegment(x, y, -0.48f, -0.48f, -0.22f, -0.22f, 0.048f);
                    return Cov(Mathf.Min(b, Mathf.Min(g, h)));
                }
                case "dash":
                {
                    float w1 = SdfSegment(x, y, -0.44f, 0.20f, 0.26f, 0.20f, 0.055f);
                    float w2 = SdfSegment(x, y, -0.28f, 0.00f, 0.44f, 0.00f, 0.062f);
                    float w3 = SdfSegment(x, y, -0.44f, -0.20f, 0.26f, -0.20f, 0.055f);
                    float tip = Mathf.Min(SdfSegment(x, y, 0.22f, 0.22f, 0.46f, 0f, 0.055f), SdfSegment(x, y, 0.22f, -0.22f, 0.46f, 0f, 0.055f));
                    return Cov(Mathf.Min(Mathf.Min(w1, w2), Mathf.Min(w3, tip)));
                }
                case "jump":
                {
                    float l = SdfSegment(x, y, -0.32f, -0.08f, 0f, 0.34f, 0.068f);
                    float r = SdfSegment(x, y, 0.32f, -0.08f, 0f, 0.34f, 0.068f);
                    float b = SdfSegment(x, y, 0f, -0.38f, 0f, 0.26f, 0.060f);
                    return Cov(Mathf.Min(b, Mathf.Min(l, r)));
                }
                case "parry":
                {
                    float top = SdfSegment(x, y, -0.34f, 0.36f, 0.34f, 0.36f, 0.055f);
                    float lSide = SdfSegment(x, y, -0.34f, 0.36f, -0.26f, -0.06f, 0.055f);
                    float rSide = SdfSegment(x, y, 0.34f, 0.36f, 0.26f, -0.06f, 0.055f);
                    float lBot = SdfSegment(x, y, -0.26f, -0.06f, 0f, -0.44f, 0.055f);
                    float rBot = SdfSegment(x, y, 0.26f, -0.06f, 0f, -0.44f, 0.055f);
                    float core = (Mathf.Abs(x) + Mathf.Abs(y - 0.02f)) * 0.707f - 0.14f;
                    float shield = Mathf.Min(Mathf.Min(top, Mathf.Min(lSide, rSide)), Mathf.Min(lBot, rBot));
                    return Cov(Mathf.Min(shield, core));
                }
                case "bow":
                {
                    float arc = Mathf.Max(Mathf.Abs(SdfCircle(x, y, -0.24f, 0f, 0.56f)) - 0.055f, -x - 0.04f);
                    float str = SdfSegment(x, y, -0.02f, -0.46f, -0.02f, 0.46f, 0.028f);
                    float arr = SdfSegment(x, y, -0.26f, 0f, 0.48f, 0f, 0.042f);
                    float h1 = SdfSegment(x, y, 0.30f, 0.14f, 0.48f, 0f, 0.042f);
                    float h2 = SdfSegment(x, y, 0.30f, -0.14f, 0.48f, 0f, 0.042f);
                    return Cov(Mathf.Min(Mathf.Min(arc, str), Mathf.Min(arr, Mathf.Min(h1, h2))));
                }
                case "arrow":
                {
                    float shaft = SdfSegment(x, y, -0.40f, -0.40f, 0.40f, 0.40f, 0.055f);
                    float h1 = SdfSegment(x, y, 0.14f, 0.40f, 0.40f, 0.40f, 0.055f);
                    float h2 = SdfSegment(x, y, 0.40f, 0.14f, 0.40f, 0.40f, 0.055f);
                    return Cov(Mathf.Min(shaft, Mathf.Min(h1, h2)));
                }
                case "skill_e":
                {
                    float v = SdfSegment(x, y, 0f, -0.46f, 0f, 0.46f, 0.065f);
                    float h = SdfSegment(x, y, -0.46f, 0f, 0.46f, 0f, 0.065f);
                    float d = (Mathf.Abs(x) + Mathf.Abs(y)) * 0.707f - 0.22f;
                    return Cov(Mathf.Min(d, Mathf.Min(v, h)));
                }
                case "domain_q":
                {
                    // Radiant 4-point starburst + diagonal rays + inner diamond (distinct from lockon!)
                    float v = SdfSegment(x, y, 0f, -0.54f, 0f, 0.54f, 0.055f);
                    float h = SdfSegment(x, y, -0.54f, 0f, 0.54f, 0f, 0.055f);
                    float d1 = SdfSegment(x, y, -0.32f, -0.32f, 0.32f, 0.32f, 0.042f);
                    float d2 = SdfSegment(x, y, -0.32f, 0.32f, 0.32f, -0.32f, 0.042f);
                    float core = (Mathf.Abs(x) + Mathf.Abs(y)) * 0.707f - 0.22f;
                    return Cov(Mathf.Min(core, Mathf.Min(Mathf.Min(v, h), Mathf.Min(d1, d2))));
                }
                case "lockon":
                {
                    float r = Mathf.Abs(SdfCircle(x, y, 0f, 0f, 0.34f)) - 0.05f;
                    float c = SdfCircle(x, y, 0f, 0f, 0.09f);
                    return Cov(Mathf.Min(r, c));
                }
                case "gear":
                {
                    float ring = Mathf.Abs(SdfCircle(x, y, 0f, 0f, 0.28f)) - 0.09f;
                    float t1 = SdfSegment(x, y, 0f, -0.46f, 0f, 0.46f, 0.07f);
                    float t2 = SdfSegment(x, y, -0.46f, 0f, 0.46f, 0f, 0.07f);
                    return Cov(Mathf.Max(Mathf.Min(ring, Mathf.Min(t1, t2)), -SdfCircle(x, y, 0f, 0f, 0.14f)));
                }
                case "bag":
                {
                    float body = SdfBox(x, y, 0f, -0.08f, 0.34f, 0.28f) - 0.06f;
                    float handle = Mathf.Max(Mathf.Abs(SdfCircle(x, y, 0f, 0.20f, 0.18f)) - 0.055f, -y + 0.18f);
                    return Cov(Mathf.Min(body, handle));
                }
                case "map":
                {
                    float b = SdfBox(x, y, 0f, 0f, 0.40f, 0.32f) - 0.03f;
                    float pin = SdfCircle(x, y, 0.06f, 0.08f, 0.11f);
                    return Cov(Mathf.Max(b, -pin));
                }
                case "menu":
                {
                    float l1 = SdfSegment(x, y, -0.36f, 0.24f, 0.36f, 0.24f, 0.058f);
                    float l2 = SdfSegment(x, y, -0.36f, 0.00f, 0.36f, 0.00f, 0.058f);
                    float l3 = SdfSegment(x, y, -0.36f, -0.24f, 0.36f, -0.24f, 0.058f);
                    return Cov(Mathf.Min(l1, Mathf.Min(l2, l3)));
                }
                case "heal":
                {
                    float v = SdfSegment(x, y, 0f, -0.36f, 0f, 0.36f, 0.10f);
                    float h = SdfSegment(x, y, -0.36f, 0f, 0.36f, 0f, 0.10f);
                    return Cov(Mathf.Min(v, h));
                }
                case "character":
                {
                    float head = SdfCircle(x, y, 0f, 0.22f, 0.17f);
                    float sh = Mathf.Max(SdfCircle(x, y, 0f, -0.34f, 0.38f), -y - 0.36f);
                    return Cov(Mathf.Min(head, sh));
                }
                default:
                    return Cov((Mathf.Abs(x) + Mathf.Abs(y)) * 0.707f - 0.34f);
            }
        }
    }
}
