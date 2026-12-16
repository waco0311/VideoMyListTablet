#if WACON_MYLIST_VIZVID
using UnityEngine;
using VRC.SDKBase;
using JLChnToZ.VRC.VVMW;

namespace Wacon.VideoMyList
{
    /// <summary>
    /// VizVid (VVMW) 用アダプタ。FrontendHandler を指定する。
    /// VizVidが入っている時だけ WACON_MYLIST_VIZVID が自動定義されてコンパイルされる。
    /// </summary>
    [UdonSharp.UdonBehaviourSyncMode(UdonSharp.BehaviourSyncMode.None)]
    public class VideoMyListVizVidAdapter : VideoMyListPlayerAdapter
    {
        [SerializeField] FrontendHandler handler;
        [Tooltip("再生に使うプレイヤー番号(1始まり)。VizVidのプレイヤー選択と同じ並び")]
        [SerializeField] byte playerIndex = 1;

        public override string _Enqueue(VRCUrl url, string title)
        {
            string err = Check(url);
            if (err != "") return err;
            // キュー有効＆再生中ならキュー追加、停止中なら即再生（VizVidの標準挙動）
            handler.PlayUrl(url, null, title, playerIndex);
            return "";
        }

        public override string _PlayNow(VRCUrl url, string title)
        {
            string err = Check(url);
            if (err != "") return err;

            int before = 0;
            if (handler.HasQueueList && handler.PlayListIndex == 0)
                before = handler.QueueUrls.Length;

            handler.PlayUrl(url, null, title, playerIndex);

            // キューに積まれた場合は、その項目を即再生する
            if (handler.HasQueueList)
            {
                VRCUrl[] q = handler.QueueUrls;
                if (q.Length > before) handler.PlayAt(0, q.Length - 1, false);
            }
            return "";
        }

        string Check(VRCUrl url)
        {
            if (!Utilities.IsValid(handler)) return "VizVid未設定";
            if (handler.Locked) return "プレイヤーがロック中";
            if (VRCUrl.IsNullOrEmpty(url)) return "URLが空";
            return "";
        }
    }
}
#else
// プレイヤー未導入時のスタブ。Program Asset が参照先を失ってエラーにならないよう、空のクラスを残す。
namespace Wacon.VideoMyList
{
    [UdonSharp.UdonBehaviourSyncMode(UdonSharp.BehaviourSyncMode.None)]
    public class VideoMyListVizVidAdapter : VideoMyListPlayerAdapter { }
}
#endif
