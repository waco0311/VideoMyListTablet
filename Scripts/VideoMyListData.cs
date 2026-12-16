using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wacon.VideoMyList
{
    /// <summary>
    /// PlayerObject上に置くマイリスト本体。VRCEnablePersistenceと併用してユーザーデータとして保存される。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class VideoMyListData : UdonSharpBehaviour
    {
        public const int SlotCount = 5;

        [UdonSynced] public VRCUrl[] urls = new VRCUrl[SlotCount];
        [UdonSynced] public string[] titles = new string[SlotCount];

        [Tooltip("シーン上のタブレット（PlayerObjectの複製でも参照は維持される）")]
        public VideoMyListTablet tablet;

        bool bound;

        void Start()
        {
            EnsureArrays();
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            if (!Networking.IsOwner(gameObject)) return; // 自分のPlayerObjectだけ
            EnsureArrays();
            if (!bound && Utilities.IsValid(tablet))
            {
                bound = true;
                tablet._Bind(this);
            }
        }

        public override void OnPreSerialization()
        {
            EnsureArrays();
        }

        // ---- 操作 API（タブレットから呼ぶ）----

        public bool IsEmpty(int i)
        {
            return VRCUrl.IsNullOrEmpty(urls[i]);
        }

        public int FindEmptySlot()
        {
            for (int i = 0; i < SlotCount; i++)
                if (IsEmpty(i)) return i;
            return -1;
        }

        public void _SetEntry(int i, VRCUrl url, string title)
        {
            if (i < 0 || i >= SlotCount) return;
            urls[i] = Utilities.IsValid(url) ? url : VRCUrl.Empty;
            titles[i] = title == null ? "" : title;
            Save();
        }

        public void _SetTitle(int i, string title)
        {
            if (i < 0 || i >= SlotCount) return;
            titles[i] = title == null ? "" : title;
            Save();
        }

        public void _Clear(int i)
        {
            if (i < 0 || i >= SlotCount) return;
            urls[i] = VRCUrl.Empty;
            titles[i] = "";
            Save();
        }

        void Save()
        {
            EnsureArrays();
            if (!Networking.IsOwner(gameObject)) return;
            RequestSerialization();
        }

        // 永続化はnullを保存できないので常に埋めておく
        void EnsureArrays()
        {
            if (urls == null || urls.Length != SlotCount)
            {
                var n = new VRCUrl[SlotCount];
                if (urls != null)
                    for (int i = 0; i < urls.Length && i < SlotCount; i++) n[i] = urls[i];
                urls = n;
            }
            if (titles == null || titles.Length != SlotCount)
            {
                var t = new string[SlotCount];
                if (titles != null)
                    for (int i = 0; i < titles.Length && i < SlotCount; i++) t[i] = titles[i];
                titles = t;
            }
            for (int i = 0; i < SlotCount; i++)
            {
                if (urls[i] == null) urls[i] = VRCUrl.Empty;
                if (titles[i] == null) titles[i] = "";
            }
        }
    }
}
