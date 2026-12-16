using System;
using UnityEditor;
using UnityEngine;

namespace Wacon.VideoMyList.Editors
{
    [Serializable]
    public class VideoMyListColors
    {
        public Color background;
        public Color row;
        public Color accent; // 見出し・番号・再生/追加/保存ボタン・取っ手
        public Color sub;    // 削除ボタン
        public Color text;
        public Color field;  // 入力欄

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
    }
}
