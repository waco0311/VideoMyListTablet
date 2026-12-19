using System;
using UnityEditor;
using UnityEngine;

namespace Wacon.VideoMyList.Editors
{
    /// <summary>作成時の見た目設定（配色・スタイル・レイアウト）</summary>
    [Serializable]
    public class VideoMyListColors
    {
        public const int StyleSolid = 0;   // 塗りつぶし
        public const int StyleOutline = 1; // 枠線（透明パネル）
        public const int LayoutLandscape = 0; // 横長
        public const int LayoutPortrait = 1;  // 縦長

        public Color background;
        public Color row;
        public Color accent; // 見出し・番号・再生/追加/保存ボタン・取っ手
        public Color sub;    // 削除ボタン
        public Color text;
        public Color field;  // 入力欄
        public Color border = new Color(0.78f, 0.82f, 0.9f, 1f); // 枠線スタイル時の枠の色

        public int style = StyleSolid;
        public int layout = LayoutLandscape;
        public float radius = 10f;     // 角丸（パネル単位。ボタン等は自動で小さめ）
        public float borderWidth = 2f; // 枠線の太さ

        const string PrefKey = "Wacon.VideoMyList.Colors";

        public static VideoMyListColors Default() => new VideoMyListColors
        {
            background = new Color(0.06f, 0.06f, 0.06f, 0.96f),
            row = new Color(0.14f, 0.14f, 0.14f, 1f),
            accent = new Color(1f, 0.55f, 0.1f, 1f),
            sub = new Color(0.3f, 0.3f, 0.3f, 1f),
            text = Color.white,
            field = Color.white,
        };

        public static VideoMyListColors Light() => new VideoMyListColors
        {
            background = new Color(0.96f, 0.96f, 0.96f, 0.97f),
            row = Color.white,
            accent = new Color(1f, 0.5f, 0.05f, 1f),
            sub = new Color(0.75f, 0.75f, 0.75f, 1f),
            text = new Color(0.1f, 0.1f, 0.1f, 1f),
            field = new Color(0.9f, 0.9f, 0.9f, 1f),
        };

        /// <summary>白枠×透明（カード風）</summary>
        public static VideoMyListColors Glass() => new VideoMyListColors
        {
            background = new Color(0.05f, 0.06f, 0.08f, 0.35f),
            row = new Color(1f, 1f, 1f, 0.04f),
            accent = new Color(0.82f, 0.86f, 0.94f, 1f),
            sub = new Color(0.6f, 0.64f, 0.72f, 1f),
            text = new Color(0.9f, 0.92f, 0.96f, 1f),
            field = new Color(1f, 1f, 1f, 0.06f),
            border = new Color(0.78f, 0.82f, 0.9f, 1f),
            style = StyleOutline,
            radius = 16f,
            borderWidth = 2f,
        };

        public static VideoMyListColors Load()
        {
            var json = EditorPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(json)) return Default();
            try { return JsonUtility.FromJson<VideoMyListColors>(json) ?? Default(); }
            catch { return Default(); }
        }

        public void Save() => EditorPrefs.SetString(PrefKey, JsonUtility.ToJson(this));

        /// <summary>背景色に対して読みやすい文字色（黒 or 白）</summary>
        public static Color Contrast(Color bg)
        {
            float l = 0.2126f * bg.linear.r + 0.7152f * bg.linear.g + 0.0722f * bg.linear.b;
            return l > 0.35f ? Color.black : Color.white;
        }

        /// <summary>塗り色の上に置く文字色。ほぼ透明なら通常の文字色を使う</summary>
        public Color TextOn(Color fill) => fill.a < 0.5f ? text : Contrast(fill);
    }
}
