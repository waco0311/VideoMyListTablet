using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace Wacon.VideoMyList.Editors
{
    /// <summary>
    /// 対応ビデオプレイヤーの一覧と、Scripting Define Symbols の自動管理。
    /// 新しいプレイヤーに対応する時はここに1行足して、アダプタを1ファイル追加する。
    /// </summary>
    [InitializeOnLoad]
    public static class VideoMyListPlayers
    {
        public class Info
        {
            public string label;        // 表示名
            public string playerType;   // シーン上で探すプレイヤー本体の型 (FullName)
            public string define;       // 存在時に定義するシンボル
            public string adapterType;  // 作るアダプタの型 (FullName)
            public string adapterField; // アダプタ側の参照フィールド名
            public string extraType;    // 任意: 同じプレイヤー内から探して入れる追加コンポーネント
            public string extraField;
            public Info(string label, string playerType, string define, string adapterType, string adapterField,
                        string extraType = null, string extraField = null)
            {
                this.label = label; this.playerType = playerType; this.define = define;
                this.adapterType = adapterType; this.adapterField = adapterField;
                this.extraType = extraType; this.extraField = extraField;
            }
        }

        public static readonly Info[] All =
        {
            new Info("VizVid", "JLChnToZ.VRC.VVMW.FrontendHandler", "WACON_MYLIST_VIZVID",
                     "Wacon.VideoMyList.VideoMyListVizVidAdapter", "handler"),
            new Info("iwaSync3", "HoshinoLabs.IwaSync3.Udon.VideoCore", "WACON_MYLIST_IWASYNC3",
                     "Wacon.VideoMyList.VideoMyListIwaSyncAdapter", "core"),
            new Info("YamaPlayer", "Yamadev.YamaStream.Controller", "WACON_MYLIST_YAMAPLAYER",
                     "Wacon.VideoMyList.VideoMyListYamaPlayerAdapter", "controller",
                     "Yamadev.YamaStream.UI.UIController", "ui"),
        };

        static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Standalone, NamedBuildTarget.Android };

        static VideoMyListPlayers()
        {
            EditorApplication.delayCall += SyncDefines;
        }

        public static Type FindType(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        [MenuItem("Tools/Wacon/Video MyList/Refresh Player Defines")]
        public static void SyncDefines()
        {
            foreach (var target in Targets)
            {
                string current;
                try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
                catch { continue; } // モジュール未インストール
                var set = new List<string>(current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
                bool changed = false;
                foreach (var p in All)
                {
                    bool want = FindType(p.playerType) != null;
                    bool has = set.Contains(p.define);
                    if (want && !has) { set.Add(p.define); changed = true; }
                    if (!want && has) { set.Remove(p.define); changed = true; }
                }
                if (changed) PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", set));
            }
        }
    }
}
