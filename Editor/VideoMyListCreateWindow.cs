using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Wacon.VideoMyList.Editors
{
    /// <summary>作成ウィンドウ：接続先プレイヤーと配色を選んで生成。</summary>
    public class VideoMyListCreateWindow : EditorWindow
    {
        List<VideoMyListBuilder.Candidate> list;
        int selected;
        VideoMyListColors colors;

        public static void Open(List<VideoMyListBuilder.Candidate> candidates)
        {
            var w = GetWindow<VideoMyListCreateWindow>(true, "Video MyList", true);
            w.list = candidates;
            w.selected = candidates.Count > 0 ? 0 : -1;
            w.colors = VideoMyListColors.Load();
            w.minSize = new Vector2(340, 330);
            w.Show();
        }

        void OnGUI()
        {
            if (list == null || colors == null) { Close(); return; }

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

            // ---- 配色 ----
            EditorGUILayout.LabelField("配色", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("黒×オレンジ")) colors = VideoMyListColors.Default();
                if (GUILayout.Button("白×オレンジ")) colors = VideoMyListColors.Light();
            }
            colors.background = EditorGUILayout.ColorField("背景", colors.background);
            colors.row = EditorGUILayout.ColorField("行", colors.row);
            colors.accent = EditorGUILayout.ColorField("アクセント", colors.accent);
            colors.sub = EditorGUILayout.ColorField("削除ボタン", colors.sub);
            colors.text = EditorGUILayout.ColorField("文字", colors.text);
            colors.field = EditorGUILayout.ColorField("入力欄", colors.field);

            // 簡易プレビュー
            var r = GUILayoutUtility.GetRect(10, 44, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(r, colors.background);
            var row = new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12);
            EditorGUI.DrawRect(row, colors.row);
            var style = new GUIStyle(EditorStyles.label) { normal = { textColor = colors.text } };
            GUI.Label(new Rect(row.x + 6, row.y, row.width - 130, row.height), "1  動画タイトル", style);
            DrawBtn(new Rect(row.xMax - 120, row.y + 4, 36, row.height - 8), colors.accent, "▶");
            DrawBtn(new Rect(row.xMax - 80, row.y + 4, 36, row.height - 8), colors.accent, "＋");
            DrawBtn(new Rect(row.xMax - 40, row.y + 4, 36, row.height - 8), colors.sub, "✕");

            GUILayout.FlexibleSpace();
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

        static void DrawBtn(Rect r, Color c, string t)
        {
            EditorGUI.DrawRect(r, c);
            var s = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = VideoMyListColors.Contrast(c) }
            };
            GUI.Label(r, t, s);
        }
    }
}
