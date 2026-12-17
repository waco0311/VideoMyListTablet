using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.StringLoading;
using VRC.Udon.Common.Interfaces;

namespace Wacon.VideoMyList
{
    /// <summary>
    /// ローカル専用のマイリストUI（タブレット）。同期しない。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class VideoMyListTablet : UdonSharpBehaviour
    {
        const int SlotCount = VideoMyListData.SlotCount;
        const int MaxTitleLength = 40;
        const float LoadInterval = 5.5f; // StringDownloaderは5秒に1回まで

        [Header("Player")]
        public VideoMyListPlayerAdapter adapter;

        [Header("UI")]
        public Text[] slotTitleTexts = new Text[SlotCount];
        public GameObject[] slotButtonGroups = new GameObject[SlotCount];
        public VRCUrlInputField urlInput;
        public InputField titleInput;
        public Text statusText;
        [Tooltip("保存ボタンの文字（編集中は「更新」に変わる）")]
        public Text saveLabel;

        [Header("Debug")]
        [Tooltip("タイトル取得の経過をコンソールに出す")]
        public bool debugLog = false;

        [Header("Summon")]
        public Transform tabletRoot;
        public float summonDistance = 0.45f;

        VideoMyListData data;

        // タイトル自動取得キュー
        bool[] titlePending = new bool[SlotCount];
        VRCUrl[] titlePendingUrl = new VRCUrl[SlotCount];
        bool loading;

        // 編集中のスロット（-1 = 新規追加モード）
        int editingSlot = -1;
        int loadingSlot = -1;

        void Start()
        {
            SetStatus("読み込み中…");
            Refresh();
        }

        public void _Bind(VideoMyListData d)
        {
            data = d;
            SetStatus("");
            Refresh();
        }

        // ---------------- UI 更新 ----------------

        void Refresh()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                bool has = Utilities.IsValid(data) && !data.IsEmpty(i);
                if (Utilities.IsValid(slotTitleTexts[i]))
                    slotTitleTexts[i].text = has ? (i == editingSlot ? "✎ " : "") + Label(i) : "― 空き ―";
                if (Utilities.IsValid(slotButtonGroups[i]))
                    slotButtonGroups[i].SetActive(has);
            }
        }

        string Label(int i)
        {
            string t = data.titles[i];
            if (string.IsNullOrEmpty(t))
                t = titlePending[i] ? "（タイトル取得中…）" : ShortUrl(data.urls[i].Get());
            return Truncate(t, MaxTitleLength);
        }

        void SetStatus(string s)
        {
            if (Utilities.IsValid(statusText)) statusText.text = s;
        }

        // ---------------- 保存 ----------------

        public void _Save()
        {
            if (!Utilities.IsValid(data)) { SetStatus("まだ読み込み中です"); return; }
            VRCUrl url = urlInput.GetUrl();
            if (VRCUrl.IsNullOrEmpty(url)) { SetStatus("URLを入力してください"); return; }

            bool editing = editingSlot >= 0 && !data.IsEmpty(editingSlot);
            int slot = editing ? editingSlot : data.FindEmptySlot();
            if (slot < 0) { SetStatus("満杯です。削除してから追加してください"); return; }

            string title = Utilities.IsValid(titleInput) ? titleInput.text.Trim() : "";
            data._SetEntry(slot, url, Truncate(title, MaxTitleLength));
            titlePending[slot] = false;
            if (title == "") QueueTitleFetch(slot, url);

            ClearForm();
            SetStatus(editing ? $"{slot + 1}番を更新しました" : $"{slot + 1}番に保存しました");
            Refresh();
        }

        // ---------------- 編集 ----------------

        public void _Edit0() { Edit(0); }
        public void _Edit1() { Edit(1); }
        public void _Edit2() { Edit(2); }
        public void _Edit3() { Edit(3); }
        public void _Edit4() { Edit(4); }

        void Edit(int i)
        {
            if (!Utilities.IsValid(data) || data.IsEmpty(i)) return;
            if (editingSlot == i)
            {
                // もう一度タップで編集キャンセル
                ClearForm();
                SetStatus("編集をキャンセルしました");
                Refresh();
                return;
            }
            editingSlot = i;
            urlInput.SetUrl(data.urls[i]);
            if (Utilities.IsValid(titleInput)) titleInput.text = data.titles[i];
            if (Utilities.IsValid(saveLabel)) saveLabel.text = "更新";
            SetStatus($"{i + 1}番を編集中（もう一度タップでキャンセル）");
            Refresh();
        }

        void ClearForm()
        {
            editingSlot = -1;
            urlInput.SetUrl(VRCUrl.Empty);
            if (Utilities.IsValid(titleInput)) titleInput.text = "";
            if (Utilities.IsValid(saveLabel)) saveLabel.text = "保存";
        }

        // ---------------- スロット操作 ----------------

        public void _Play0() { Play(0); }
        public void _Play1() { Play(1); }
        public void _Play2() { Play(2); }
        public void _Play3() { Play(3); }
        public void _Play4() { Play(4); }

        public void _Queue0() { Enqueue(0); }
        public void _Queue1() { Enqueue(1); }
        public void _Queue2() { Enqueue(2); }
        public void _Queue3() { Enqueue(3); }
        public void _Queue4() { Enqueue(4); }

        public void _Delete0() { Delete(0); }
        public void _Delete1() { Delete(1); }
        public void _Delete2() { Delete(2); }
        public void _Delete3() { Delete(3); }
        public void _Delete4() { Delete(4); }

        void Play(int i)
        {
            if (!CanUse(i)) return;
            string err = adapter._PlayNow(data.urls[i], data.titles[i]);
            SetStatus(err == "" ? $"再生: {Label(i)}" : err);
        }

        void Enqueue(int i)
        {
            if (!CanUse(i)) return;
            string err = adapter._Enqueue(data.urls[i], data.titles[i]);
            SetStatus(err == "" ? $"追加: {Label(i)}" : err);
        }

        void Delete(int i)
        {
            if (!Utilities.IsValid(data)) return;
            data._Clear(i);
            titlePending[i] = false;
            if (editingSlot == i) ClearForm();
            SetStatus($"{i + 1}番を削除しました");
            Refresh();
        }

        bool CanUse(int i)
        {
            if (!Utilities.IsValid(data) || data.IsEmpty(i)) return false;
            if (!Utilities.IsValid(adapter)) { SetStatus("プレイヤー未設定"); return false; }
            return true;
        }

        // ---------------- 呼び出し ----------------

        public void _Summon()
        {
            if (!Utilities.IsValid(tabletRoot)) return;
            var head = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 fwd = head.rotation * Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();
            tabletRoot.position = head.position + fwd * summonDistance + Vector3.down * 0.15f;
            tabletRoot.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        }

        // ---------------- タイトル自動取得 ----------------

        void QueueTitleFetch(int slot, VRCUrl url)
        {
            titlePending[slot] = true;
            titlePendingUrl[slot] = url;
            if (!loading) _ProcessTitleQueue();
        }

        public void _ProcessTitleQueue()
        {
            loading = false;
            for (int i = 0; i < SlotCount; i++)
            {
                if (!titlePending[i]) continue;
                loading = true;
                loadingSlot = i;
                Log($"title fetch start slot={i + 1} url={titlePendingUrl[i].Get()}");
                VRCStringDownloader.LoadUrl(titlePendingUrl[i], (IUdonEventReceiver)this);
                return;
            }
        }

        public override void OnStringLoadSuccess(IVRCStringDownload result)
        {
            string html = result.Result;
            if (debugLog)
            {
                int len = html == null ? 0 : html.Length;
                Log($"load success length={len}");
                Log($"has og:title={html != null && html.IndexOf("og:title") >= 0} has <title>={html != null && html.IndexOf("<title>") >= 0}");
                if (len > 0) Log("head: " + html.Substring(0, Mathf.Min(300, len)).Replace("\n", " "));
            }
            string t = ExtractTitle(html);
            Log($"extracted title=\"{t}\"");
            FinishLoad(t);
        }

        public override void OnStringLoadError(IVRCStringDownload result)
        {
            Log($"load error code={result.ErrorCode} error={result.Error}");
            int slot = loadingSlot + 1;
            if (result.ErrorCode >= 300 && result.ErrorCode < 400)
                SetStatus($"{slot}番: 短縮URL(youtu.be等)はタイトルを自動取得できません");
            else
                SetStatus($"{slot}番: タイトルを取得できませんでした");
            FinishLoad("");
        }

        void Log(string msg)
        {
            if (debugLog) Debug.Log("[VideoMyList] " + msg);
        }

        void FinishLoad(string title)
        {
            int slot = loadingSlot;
            loadingSlot = -1;
            if (slot >= 0 && titlePending[slot])
            {
                titlePending[slot] = false;
                // 取得中に削除・上書きされていないか確認
                if (Utilities.IsValid(data) && !data.IsEmpty(slot)
                    && data.urls[slot].Get() == titlePendingUrl[slot].Get()
                    && string.IsNullOrEmpty(data.titles[slot])
                    && title != "")
                {
                    data._SetTitle(slot, Truncate(title, MaxTitleLength));
                }
                Refresh();
            }
            // 次の取得はレート制限を空けてから
            SendCustomEventDelayedSeconds(nameof(_ProcessTitleQueue), LoadInterval);
        }

        string ExtractTitle(string html)
        {
            if (string.IsNullOrEmpty(html)) return "";
            string t = Between(html, "<meta property=\"og:title\" content=\"", "\"");
            if (t == "") t = Between(html, "<meta name=\"title\" content=\"", "\"");
            if (t == "")
            {
                t = Between(html, "<title>", "</title>");
                if (t.EndsWith(" - YouTube")) t = t.Substring(0, t.Length - 10);
            }
            t = DecodeEntities(t).Trim();
            // 同意画面などで変なタイトルになったら捨てる
            if (t == "YouTube" || t == "Before you continue" || t.StartsWith("Before you continue")) return "";
            return t;
        }

        // ---------------- 文字列ユーティリティ ----------------

        static string Between(string s, string start, string end)
        {
            int a = s.IndexOf(start);
            if (a < 0) return "";
            a += start.Length;
            int b = s.IndexOf(end, a);
            if (b < 0 || b - a > 500) return "";
            return s.Substring(a, b - a);
        }

        static string DecodeEntities(string s)
        {
            return s.Replace("&quot;", "\"").Replace("&#39;", "'").Replace("&#x27;", "'")
                    .Replace("&lt;", "<").Replace("&gt;", ">").Replace("&amp;", "&");
        }

        static string Truncate(string s, int max)
        {
            if (s == null) return "";
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }

        static string ShortUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            int v = url.IndexOf("v=");
            if (v >= 0 && url.Length >= v + 13) return "YouTube " + url.Substring(v + 2, 11);
            int b = url.IndexOf("youtu.be/");
            if (b >= 0 && url.Length >= b + 20) return "YouTube " + url.Substring(b + 9, 11);
            int p = url.IndexOf("://");
            return p >= 0 ? url.Substring(p + 3) : url;
        }
    }
}
