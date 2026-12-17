using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UdonSharp;
using UdonSharpEditor;
using VRC.SDK3.Components;
using VRC.Udon;

namespace Wacon.VideoMyList.Editors
{
    /// <summary>
    /// メニュー「Tools/Wacon/Video MyList/Create Tablet」でタブレット一式をシーンに生成する。
    /// </summary>
    public static class VideoMyListBuilder
    {
        const int Slots = VideoMyListData.SlotCount;

        static VideoMyListColors C = VideoMyListColors.Default();

        static Font font;

        public class Candidate
        {
            public VideoMyListPlayers.Info info;
            public Component player;
            public string Name => $"{info.label} : {player.gameObject.name}";
        }

        [MenuItem("Tools/Wacon/Video MyList/Create Tablet")]
        public static void Create()
        {
            VideoMyListPlayers.SyncDefines();
            if (EditorApplication.isCompiling)
            {
                EditorUtility.DisplayDialog("Video MyList", "コンパイル中です。終わってからもう一度実行してください。", "OK");
                return;
            }
            if (!EnsureProgramAssets()) return;
            VideoMyListCreateWindow.Open(FindCandidates());
        }

        public static System.Collections.Generic.List<Candidate> FindCandidates()
        {
            var result = new System.Collections.Generic.List<Candidate>();
            foreach (var info in VideoMyListPlayers.All)
            {
                var pt = VideoMyListPlayers.FindType(info.playerType);
                var at = VideoMyListPlayers.FindType(info.adapterType);
                if (pt == null || at == null) continue; // アダプタ未コンパイル(define待ち)も除外
                foreach (var o in UnityEngine.Object.FindObjectsOfType(pt, true))
                    result.Add(new Candidate { info = info, player = (Component)o });
            }
            return result;
        }

        public static void Build(Candidate cand, VideoMyListColors colors)
        {
            C = colors ?? VideoMyListColors.Default();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            // ---- タブレット本体（Pickup、物理なし）----
            var root = new GameObject("VideoMyList Tablet");
            Undo.RegisterCreatedObjectUndo(root, "Create VideoMyList");
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var pickup = root.AddComponent<VRCPickup>();
            pickup.AutoHold = VRC.SDKBase.VRC_Pickup.AutoHoldMode.Yes;
            pickup.orientation = VRC.SDKBase.VRC_Pickup.PickupOrientation.Any;
            pickup.InteractionText = "マイリスト";

            // 掴む部分（キャンバスの下の取っ手）。UIのレイキャストを邪魔しない位置に置く
            var grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            grip.name = "Grip";
            grip.transform.SetParent(root.transform, false);
            grip.transform.localPosition = new Vector3(0f, -0.27f, 0f);
            grip.transform.localScale = new Vector3(0.3f, 0.035f, 0.02f);
            UnityEngine.Object.DestroyImmediate(grip.GetComponent<BoxCollider>());
            var gripMat = SaveMaterial(new Material(Shader.Find("Unlit/Color")) { color = C.accent });
            grip.GetComponent<MeshRenderer>().sharedMaterial = gripMat;
            var col = root.AddComponent<BoxCollider>();
            col.center = grip.transform.localPosition;
            col.size = grip.transform.localScale;

            // ---- Canvas ----
            var canvasGo = new GameObject("Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(VRCUiShape), typeof(BoxCollider));
            canvasGo.layer = 0;
            var crt = canvasGo.GetComponent<RectTransform>();
            crt.SetParent(root.transform, false);
            crt.localScale = Vector3.one * 0.001f;
            crt.sizeDelta = new Vector2(560, 500);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;
            scaler.referencePixelsPerUnit = 100f;
            var ccol = canvasGo.GetComponent<BoxCollider>();
            ccol.isTrigger = true;
            ccol.size = new Vector3(560, 500, 1);

            var bg = Panel(crt, "Background", C.background);
            Stretch(bg.rectTransform);

            Label(crt, "Header", "MY LIST", 30, C.accent, new Vector2(20, -12), new Vector2(520, 40), TextAnchor.MiddleLeft, FontStyle.Bold);

            // ---- スロット行 ----
            var titleTexts = new Text[Slots];
            var editBtns = new Button[Slots];
            var groups = new GameObject[Slots];
            var playBtns = new Button[Slots];
            var queueBtns = new Button[Slots];
            var delBtns = new Button[Slots];
            for (int i = 0; i < Slots; i++)
            {
                float y = -60 - i * 58;
                var rowImg = Panel(crt, $"Slot{i}", C.row);
                Place(rowImg.rectTransform, new Vector2(16, y), new Vector2(528, 50));
                var rrt = rowImg.rectTransform;

                Label(rrt, "No", (i + 1).ToString(), 22, C.accent, new Vector2(8, 0), new Vector2(28, 50), TextAnchor.MiddleCenter, FontStyle.Bold);
                // タイトル部分は透明ボタン（タップで編集）
                var tb = Panel(rrt, "TitleButton", new Color(0, 0, 0, 0));
                Place(tb.rectTransform, new Vector2(40, 0), new Vector2(300, 50));
                editBtns[i] = tb.gameObject.AddComponent<Button>();
                var tcb = editBtns[i].colors;
                tcb.highlightedColor = new Color(1, 1, 1, 0.08f);
                tcb.pressedColor = new Color(1, 1, 1, 0.15f);
                editBtns[i].colors = tcb;
                titleTexts[i] = Label(tb.rectTransform, "Title", "― 空き ―", 20, C.text, Vector2.zero, new Vector2(300, 50), TextAnchor.MiddleLeft, FontStyle.Normal);

                var g = new GameObject("Buttons", typeof(RectTransform));
                var grt = g.GetComponent<RectTransform>();
                grt.SetParent(rrt, false);
                Place(grt, new Vector2(344, -5), new Vector2(180, 40));
                groups[i] = g;
                playBtns[i] = MakeButton(grt, "Play", "▶", C.accent, new Vector2(0, 0), new Vector2(56, 40));
                queueBtns[i] = MakeButton(grt, "Queue", "＋", C.accent, new Vector2(62, 0), new Vector2(56, 40));
                delBtns[i] = MakeButton(grt, "Delete", "✕", C.sub, new Vector2(124, 0), new Vector2(56, 40));
            }

            // ---- 入力フォーム ----
            float fy = -60 - Slots * 58 - 6;
            var urlField = MakeUrlField(crt, new Vector2(16, fy), new Vector2(528, 40));
            var titleField = MakeTitleField(crt, new Vector2(16, fy - 46), new Vector2(400, 40));
            var saveBtn = MakeButton(crt, "Save", "保存", C.accent, new Vector2(424, fy - 46), new Vector2(120, 40));
            var status = Label(crt, "Status", "", 18, new Color(C.text.r, C.text.g, C.text.b, 0.7f), new Vector2(16, fy - 92), new Vector2(528, 28), TextAnchor.MiddleLeft, FontStyle.Normal);

            // ---- Udon ----
            var tablet = UdonSharpUndo.AddComponent<VideoMyListTablet>(root);
            var so = new SerializedObject(tablet);
            SetArray(so, "slotTitleTexts", titleTexts);
            so.FindProperty("saveLabel").objectReferenceValue = saveBtn.GetComponentInChildren<Text>();
            SetArray(so, "slotButtonGroups", groups);
            so.FindProperty("urlInput").objectReferenceValue = urlField;
            so.FindProperty("titleInput").objectReferenceValue = titleField;
            so.FindProperty("statusText").objectReferenceValue = status;
            so.FindProperty("tabletRoot").objectReferenceValue = root.transform;
            VideoMyListPlayerAdapter adapter = null;
            if (cand != null)
            {
                var ago = new GameObject($"Adapter ({cand.info.label})");
                ago.transform.SetParent(root.transform, false);
                adapter = AddUdonSharp(ago, VideoMyListPlayers.FindType(cand.info.adapterType)) as VideoMyListPlayerAdapter;
                if (adapter)
                {
                    var aso = new SerializedObject(adapter);
                    var fp = aso.FindProperty(cand.info.adapterField);
                    if (fp != null) fp.objectReferenceValue = cand.player;
                    if (!string.IsNullOrEmpty(cand.info.extraField))
                    {
                        var et = VideoMyListPlayers.FindType(cand.info.extraType);
                        var ep = aso.FindProperty(cand.info.extraField);
                        if (et != null && ep != null)
                            ep.objectReferenceValue = FindNearby(cand.player.transform, et);
                    }
                    aso.ApplyModifiedPropertiesWithoutUndo();
                    UdonSharpEditorUtility.CopyProxyToUdon(adapter);
                    so.FindProperty("adapter").objectReferenceValue = adapter;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(tablet);
            for (int i = 0; i < Slots; i++)
            {
                Bind(playBtns[i], udon, $"_Play{i}");
                Bind(queueBtns[i], udon, $"_Queue{i}");
                Bind(delBtns[i], udon, $"_Delete{i}");
            }
            Bind(saveBtn, udon, "_Save");
            for (int i = 0; i < Slots; i++) Bind(editBtns[i], udon, $"_Edit{i}");

            // ---- データ（PlayerObject + Persistence）----
            var dataGo = new GameObject("VideoMyList Data (PlayerObject)");
            Undo.RegisterCreatedObjectUndo(dataGo, "Create VideoMyList");
            var data = UdonSharpUndo.AddComponent<VideoMyListData>(dataGo);
            var dso = new SerializedObject(data);
            dso.FindProperty("tablet").objectReferenceValue = tablet;
            dso.ApplyModifiedPropertiesWithoutUndo();
            bool okPO = AddByName(dataGo, "VRCPlayerObject");
            bool okPe = AddByName(dataGo, "VRCEnablePersistence");

            UdonSharpEditorUtility.CopyProxyToUdon(tablet);
            UdonSharpEditorUtility.CopyProxyToUdon(data);

            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = root;

            string msg = "タブレットとデータを生成しました。";
            if (adapter) msg += $"\n接続先: {cand.Name}";
            else msg += "\n\n※ アダプタ未設定：プレイヤーを置いてから作り直すか、手動でアダプタを追加してください。";
            if (!okPO || !okPe) msg += "\n\n※ VRCPlayerObject / VRCEnablePersistence を自動追加できませんでした。Data オブジェクトに手動で追加してください。";
            EditorUtility.DisplayDialog("Video MyList", msg, "OK");
        }

        // プレイヤーから親方向にたどって、最初に見つかった同種コンポーネントを返す
        static Component FindNearby(Transform from, Type t)
        {
            for (var p = from; p != null; p = p.parent)
            {
                var c = p.GetComponentInChildren(t, true);
                if (c) return c;
            }
            return null;
        }

        static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        static Material SaveMaterial(Material m)
        {
            // このパッケージの置き場所に依存しないよう、Builderスクリプトの位置から決める
            string root = "Assets";
            var guid = AssetDatabase.FindAssets("VideoMyListBuilder t:MonoScript").FirstOrDefault();
            if (guid != null)
            {
                var editorDir = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guid));
                root = Path.GetDirectoryName(editorDir).Replace('\\', '/');
            }
            string dir = root + "/Generated";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(root, "Generated");
            AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(dir + "/TabletGrip.mat"));
            return m;
        }

        static UdonSharpBehaviour AddUdonSharp(GameObject go, Type t)
        {
            if (t == null) return null;
            var m = typeof(UdonSharpUndo).GetMethods()
                .FirstOrDefault(x => x.Name == "AddComponent" && x.IsGenericMethodDefinition && x.GetParameters().Length == 1);
            if (m == null) return null;
            return m.MakeGenericMethod(t).Invoke(null, new object[] { go }) as UdonSharpBehaviour;
        }

        // ---------- U# Program Asset ----------

        static bool EnsureProgramAssets()
        {
            bool created = false;
            created |= EnsureAsset(typeof(VideoMyListTablet));
            created |= EnsureAsset(typeof(VideoMyListData));
            foreach (var t in TypeCache.GetTypesDerivedFrom<VideoMyListPlayerAdapter>())
                created |= EnsureAsset(t);
            created |= EnsureAsset(typeof(VideoMyListPlayerAdapter));
            if (created)
            {
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Video MyList",
                    "UdonSharp Program Asset を作成しました。コンパイル完了後にもう一度メニューを実行してください。", "OK");
                return false;
            }
            return true;
        }

        static bool EnsureAsset(Type type)
        {
            var existing = AssetDatabase.FindAssets("t:UdonSharpProgramAsset")
                .Select(g => AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(AssetDatabase.GUIDToAssetPath(g)))
                .Any(a => a && a.sourceCsScript && a.sourceCsScript.GetClass() == type);
            if (existing) return false;
            var script = AssetDatabase.FindAssets($"t:MonoScript {type.Name}")
                .Select(g => AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(s => s && s.GetClass() == type);
            if (!script) return false;
            var asset = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            asset.sourceCsScript = script;
            AssetDatabase.CreateAsset(asset, Path.ChangeExtension(AssetDatabase.GetAssetPath(script), ".asset"));
            return true;
        }

        // ---------- UI helpers ----------

        static Image Panel(RectTransform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 0;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = c;
            return img;
        }

        static Text Label(RectTransform parent, string name, string text, int size, Color c,
            Vector2 pos, Vector2 sz, TextAnchor anchor, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 0;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Place(rt, pos, sz);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(RectTransform parent, string name, string text, Color c, Vector2 pos, Vector2 sz)
        {
            var img = Panel(parent, name, c);
            Place(img.rectTransform, pos, sz);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.highlightedColor = new Color(1, 1, 1, 0.85f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            b.colors = cb;
            var t = Label(img.rectTransform, "Text", text, 22, VideoMyListColors.Contrast(c), Vector2.zero, sz, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            return b;
        }

        static VRCUrlInputField MakeUrlField(RectTransform parent, Vector2 pos, Vector2 sz)
        {
            var img = Panel(parent, "UrlInput", C.field);
            Place(img.rectTransform, pos, sz);
            var (text, ph) = FieldTexts(img.rectTransform, sz, "動画のURLを貼り付け");
            var f = img.gameObject.AddComponent<VRCUrlInputField>();
            f.textComponent = text;
            f.placeholder = ph;
            f.lineType = VRCUrlInputField.LineType.SingleLine;
            return f;
        }

        static InputField MakeTitleField(RectTransform parent, Vector2 pos, Vector2 sz)
        {
            var img = Panel(parent, "TitleInput", C.field);
            Place(img.rectTransform, pos, sz);
            var (text, ph) = FieldTexts(img.rectTransform, sz, "タイトル（空欄なら自動取得）");
            var f = img.gameObject.AddComponent<InputField>();
            f.textComponent = text;
            f.placeholder = ph;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = 40;
            return f;
        }

        static (Text, Text) FieldTexts(RectTransform parent, Vector2 sz, string placeholder)
        {
            var ph = Label(parent, "Placeholder", placeholder, 18, WithAlpha(VideoMyListColors.Contrast(C.field), 0.4f), new Vector2(10, 0), new Vector2(sz.x - 20, sz.y), TextAnchor.MiddleLeft, FontStyle.Italic);
            var tx = Label(parent, "Text", "", 18, VideoMyListColors.Contrast(C.field), new Vector2(10, 0), new Vector2(sz.x - 20, sz.y), TextAnchor.MiddleLeft, FontStyle.Normal);
            tx.supportRichText = false;
            tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            return (tx, ph);
        }

        // 左上基準で配置（pos.y は下方向がマイナス）
        static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Bind(Button b, UdonBehaviour udon, string evt)
        {
            UnityEventTools.AddStringPersistentListener(b.onClick, new UnityAction<string>(udon.SendCustomEvent), evt);
        }

        static void SetArray(SerializedObject so, string prop, UnityEngine.Object[] items)
        {
            var p = so.FindProperty(prop);
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        static bool AddByName(GameObject go, string typeName)
        {
            var t = TypeCache.GetTypesDerivedFrom<Component>().FirstOrDefault(x => x.Name == typeName);
            if (t == null) return false;
            if (!go.GetComponent(t)) Undo.AddComponent(go, t);
            return true;
        }
    }
}
