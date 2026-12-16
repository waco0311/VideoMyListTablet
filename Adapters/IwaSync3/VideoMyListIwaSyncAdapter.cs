#if WACON_MYLIST_IWASYNC3
using UnityEngine;
using VRC.SDKBase;
using HoshinoLabs.IwaSync3.Udon;

namespace Wacon.VideoMyList
{
    /// <summary>
    /// iwaSync3 用アダプタ。VideoCore を指定する。
    /// iwaSync3が入っている時だけ WACON_MYLIST_IWASYNC3 が自動定義されてコンパイルされる。
    /// </summary>
    [UdonSharp.UdonBehaviourSyncMode(UdonSharp.BehaviourSyncMode.None)]
    public class VideoMyListIwaSyncAdapter : VideoMyListPlayerAdapter
    {
        const uint ModeVideo = 0x00000010; // VideoCore._MODE_VIDEO

        [SerializeField] VideoCore core;

        // キューリスト連動時はキューへ、未連動なら即再生（iwaSyncの標準挙動）
        public override string _Enqueue(VRCUrl url, string title)
        {
            string err = Check(url);
            if (err != "") return err;
            core.TakeOwnership();
            core.PlayURL(ModeVideo, url);
            core.RequestSerialization();
            return "";
        }

        // キューを通さず即再生
        public override string _PlayNow(VRCUrl url, string title)
        {
            string err = Check(url);
            if (err != "") return err;
            core.TakeOwnership();
            core.PlayWithoutQueueURL(ModeVideo, url);
            core.RequestSerialization();
            return "";
        }

        string Check(VRCUrl url)
        {
            if (!Utilities.IsValid(core)) return "iwaSync3未設定";
            if (VRCUrl.IsNullOrEmpty(url)) return "URLが空";
            if (!core.IsValidURL(url.Get())) return "対応していないURL";
            if (core.locked)
            {
                var lp = Networking.LocalPlayer;
                bool master = Networking.IsMaster || (core.isAllowInstanceOwner && lp.isInstanceOwner);
                if (!master) return "プレイヤーがロック中";
            }
            return "";
        }
    }
}
#else
// プレイヤー未導入時のスタブ。Program Asset が参照先を失ってエラーにならないよう、空のクラスを残す。
namespace Wacon.VideoMyList
{
    [UdonSharp.UdonBehaviourSyncMode(UdonSharp.BehaviourSyncMode.None)]
    public class VideoMyListIwaSyncAdapter : VideoMyListPlayerAdapter { }
}
#endif
