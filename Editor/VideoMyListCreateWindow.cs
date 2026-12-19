using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Wacon.VideoMyList.Editors
{
    /// <summary>作成ウィンドウ：接続先プレイヤーと見た目を選んで生成。右側に完成イメージのプレビュー。</summary>
    public class VideoMyListCreateWindow : EditorWindow
    {
        const float SettingsWidth = 360f;
        const int Slots = VideoMyListData.SlotCount;

        List<VideoMyListBuilder.Candidate> list;
        int selected;
        VideoMyListColors colors;
        Vector2 scroll;

        public static void Open(List<VideoMyListBuilder.Candidate> candidates)
        {
            var w = GetWindow<VideoMyListCreateWindow>(true, "Video MyList", true);
            w.list = candidates;
            w.selected = candidates.Count > 0 ? 0 : -1;
            w.colors = VideoMyListColors.Load();
            w.minSize = new Vector2(SettingsWidth + 320, 520);
            w.Show();
        }

        void OnGUI()
        {
            if (list == null || colors == null) { Close(); return; }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(SettingsWidth)))
                {
                    scroll = EditorGUILayout.BeginScrollView(scroll);
                    DrawSettings();
                    EditorGUILayout.EndScrollView();

                    if (GUILayout.Button("作成", GUILayout.Height(30)))
                    {
                        colors.Save();
                        var cand = selected >= 0 && list[selected].player ? list[selected] : null;
                        var c = colors;
                        Close();
                        VideoMyListBuilder.Build(cand, c);
                        GUIUtility.ExitGUI();
                    }
                }

                // ---- プレビュー ----
                var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                if (Event.current.type == EventType.Repaint) DrawPreview(area);
            }
        }

        void DrawSettings()
        {
            // ---- 接続先 ----
            EditorGUILayout.LabelField("接続するビデオプレイヤー", EditorStyles.boldLabel);
            var names = list.Select(c => c.player ? c.Name : "(削除済み)").ToList();
            names.Add("なし（後で手動設定）");
            int idx = selected < 0 ? names.Count - 1 : selected;
            idx = EditorGUILayout.Popup(idx, names.ToArray());
            selected = idx >= list.Count ? -1 : idx;
            if (list.Count == 0)
                EditorGUILayout.HelpBox("シーン内に対応プレイヤーが見つかりません。", MessageType.Info);
            if (GUILayout.Button("再検索", GUILayout.Width(80)))
            {
                list = VideoMyListBuilder.FindCandidates();
                selected = list.Count > 0 ? 0 : -1;
            }

            EditorGUILayout.Space(8);

            // ---- 見た目 ----
            EditorGUILayout.LabelField("見た目", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("黒×オレンジ")) colors = Keep(VideoMyListColors.Default());
                if (GUILayout.Button("白×オレンジ")) colors = Keep(VideoMyListColors.Light());
                if (GUILayout.Button("白枠×透明")) colors = Keep(VideoMyListColors.Glass());
            }
            colors.layout = EditorGUILayout.Popup("レイアウト", colors.layout, new[] { "横長", "縦長" });
            colors.style = EditorGUILayout.Popup("スタイル", colors.style, new[] { "塗り", "枠線（透明）" });
            colors.radius = EditorGUILayout.Slider("角丸", colors.radius, 0f, 30f);
            bool outline = colors.style == VideoMyListColors.StyleOutline;
            using (new EditorGUI.DisabledScope(!outline))
            {
                colors.borderWidth = EditorGUILayout.Slider("枠の太さ", colors.borderWidth, 1f, 6f);
                colors.border = EditorGUILayout.ColorField("枠の色", colors.border);
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("配色", EditorStyles.boldLabel);
            colors.background = EditorGUILayout.ColorField("背景", colors.background);
            colors.row = EditorGUILayout.ColorField("行", colors.row);
            colors.accent = EditorGUILayout.ColorField("アクセント", colors.accent);
            colors.sub = EditorGUILayout.ColorField("削除ボタン", colors.sub);
            colors.text = EditorGUILayout.ColorField("文字", colors.text);
            colors.field = EditorGUILayout.ColorField("入力欄", colors.field);
            if (outline)
                EditorGUILayout.HelpBox("枠線スタイルでは、背景・行・入力欄の不透明度(A)を下げると透明感が出ます。", MessageType.None);

            if (GUI.changed) Repaint();
        }

        // プリセット選択時もレイアウトは維持する
        VideoMyListColors Keep(VideoMyListColors preset)
        {
            preset.layout = colors.layout;
            return preset;
        }

        // ================= プレビュー =================
        // Builder と同じ寸法で描き、エリアに収まるよう縮小する

        float s;        // 縮小率
        Vector2 origin; // タブレット左上
        bool outlineStyle;

        void DrawPreview(Rect area)
        {
            var c = colors;
            outlineStyle = c.style == VideoMyListColors.StyleOutline;

            // ワールドの代わりの背景（透明感が分かるように少し模様を入れる）
            EditorGUI.DrawRect(area, new Color(0.16f, 0.17f, 0.2f));
            for (float x = area.x - area.height; x < area.xMax; x += 40)
                GUI.DrawTexture(new Rect(x, area.y, 18, area.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                    new Color(1, 1, 1, 0.025f), Vector4.zero, Vector4.zero);

            bool portrait = c.layout == VideoMyListColors.LayoutPortrait;
            float W = portrait ? 380 : 560;
            float rowH = portrait ? 80 : 50;
            float rowStep = rowH + 8;
            float rowW = W - 32;
            float fy = -60 - Slots * rowStep - 6;
            float H = -fy + 132;
            float gripGap = 20, gripH = 35;

            float pad = 16;
            s = Mathf.Min((area.width - pad * 2) / W, (area.height - pad * 2) / (H + gripGap + gripH));
            origin = new Vector2(area.x + (area.width - W * s) / 2, area.y + (area.height - (H + gripGap + gripH) * s) / 2);

            // 本体
            Box(0, 0, W, H, c.background, c.radius, c.border);
            Text(20, 12, W - 40, 40, "MY LIST", 30, c.accent, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 行（1〜2行目は登録済み、3行目は編集中、それ以降は空き）
            string[] titles = { "お気に入りの動画タイトル", "作業用BGM 2時間", "✎ 編集中の動画", null, null };
            for (int i = 0; i < Slots; i++)
            {
                float y = 60 + i * rowStep;
                Box(16, y, rowW, rowH, c.row, c.radius * 0.6f, Fade(c.border, 0.5f));
                float lineH = portrait ? 40 : rowH;
                float titleW = portrait ? rowW - 48 : rowW - 228;
                Text(16 + 8, y, 28, lineH, (i + 1).ToString(), 22, c.accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                bool has = titles[i] != null;
                Text(16 + 40, y, titleW, lineH, has ? titles[i] : "― 空き ―", 20, c.text, TextAnchor.MiddleLeft, FontStyle.Normal);
                if (!has) continue;

                float bx = portrait ? 16 + rowW - 188 : 16 + rowW - 184;
                float by = portrait ? y + 38 : y + 5;
                float bh = portrait ? 36 : 40;
                Button(bx, by, 56, bh, "▶", c.accent);
                Button(bx + 62, by, 56, bh, "＋", c.accent);
                Button(bx + 124, by, 56, bh, "✕", c.sub);
            }

            // 入力フォーム
            float f = -fy;
            Field(16, f, rowW, 40, "動画のURLを貼り付け");
            Field(16, f + 46, rowW - 128, 40, "タイトル（空欄なら自動取得）");
            Button(16 + rowW - 120, f + 46, 120, 40, "保存", c.accent);
            Text(16, f + 92, rowW, 28, "1番に保存しました", 18, Fade(c.text, 0.7f), TextAnchor.MiddleLeft, FontStyle.Normal);

            // 取っ手
            Box(W / 2 - 150, H + gripGap, 300, gripH, c.accent, 0, c.accent, forceSolid: true);

            // サイズ表記
            var info = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1, 1, 1, 0.5f) } };
            GUI.Label(new Rect(area.x + 6, area.yMax - 18, 300, 16), $"{(portrait ? "縦長" : "横長")}  {W / 1000f:0.00}m × {H / 1000f:0.00}m", info);
        }

        Rect R(float x, float y, float w, float h) => new Rect(origin.x + x * s, origin.y + y * s, w * s, h * s);

        void Box(float x, float y, float w, float h, Color fill, float radius, Color border, bool forceSolid = false)
        {
            var r = R(x, y, w, h);
            bool outline = outlineStyle && !forceSolid;
            float rad = Mathf.Max(radius, outline ? 2f : 0f) * s;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, Vector4.zero, Vector4.one * rad);
            if (outline)
            {
                float bw = Mathf.Max(colors.borderWidth * s, 1f);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, border, Vector4.one * bw, Vector4.one * rad);
            }
        }

        void Button(float x, float y, float w, float h, string label, Color c)
        {
            if (outlineStyle)
            {
                Box(x, y, w, h, Fade(c, 0.1f), colors.radius * 0.5f, c);
                Text(x, y, w, h, label, 22, c, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else
            {
                Box(x, y, w, h, c, colors.radius * 0.5f, c);
                Text(x, y, w, h, label, 22, VideoMyListColors.Contrast(c), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        void Field(float x, float y, float w, float h, string placeholder)
        {
            Box(x, y, w, h, colors.field, colors.radius * 0.5f, Fade(colors.border, 0.7f));
            Text(x + 10, y, w - 20, h, placeholder, 18, Fade(colors.TextOn(colors.field), 0.4f), TextAnchor.MiddleLeft, FontStyle.Italic);
        }

        void Text(float x, float y, float w, float h, string t, int size, Color c, TextAnchor anchor, FontStyle fs)
        {
            var st = new GUIStyle(EditorStyles.label)
            {
                fontSize = Mathf.Max(6, Mathf.RoundToInt(size * s)),
                alignment = anchor,
                fontStyle = fs,
                clipping = TextClipping.Clip,
                normal = { textColor = c },
            };
            GUI.Label(R(x, y, w, h), t, st);
        }

        static Color Fade(Color c, float k) { c.a *= k; return c; }
    }
}
