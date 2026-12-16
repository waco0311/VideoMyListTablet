#if WACON_MYLIST_YAMAPLAYER
using UnityEngine;
using VRC.SDKBase;
using Yamadev.YamaStream;
using Yamadev.YamaStream.UI;

namespace Wacon.VideoMyList
{
    /// <summary>
    /// YamaPlayer 用アダプタ。Controller を指定する（UIController は任意、権限モジュール連携用）。
    /// YamaPlayerが入っている時だけ WACON_MYLIST_YAMAPLAYER が自動定義されてコンパイルされる。
    /// </summary>
    [UdonSharp.UdonBehaviourSyncMode(UdonSharp.BehaviourSyncMode.None)]
    public class VideoMyListYamaPlayerAdapter : VideoMyListPlayerAdapter
    {
        [SerializeField] Controller controller;
        [Tooltip("権限管理モジュール(PermissionManagement)を尊重するために使う。無くても動く")]
        [SerializeField] UIController ui;

        public override string _PlayNow(VRCUrl url, string title)
        {
            string err = Check(url);
            if (err != "") return err;
            if (Utilities.IsValid(ui) && !ui.InvokeBeforeEvent("BeforeUserPlayTrack")) return "再生の権限がありません";
            controller.TakeOwnership();
            controller.PlayTrack(TrackUtils.NewTrack(controller.Handler.Type, title, url));
            return "";
        }

        public override string _Enqueue(VRCUrl url, string title)
        {
            string err = Check(url);
            if (err != "") return err;
            // 停止中はキューに積んでも始まらないので即再生
            if (controller.Stopped && !controller.IsLoading) return _PlayNow(url, title);
            if (Utilities.IsValid(ui) && !ui.InvokeBeforeEvent("BeforeUserAddTrackToQueue")) return "キュー追加の権限がありません";
            controller.TakeOwnership();
            controller.Queue.AddTrack(TrackUtils.NewTrack(controller.Handler.Type, title, url));
            return "";
        }

        string Check(VRCUrl url)
        {
            if (!Utilities.IsValid(controller)) return "YamaPlayer未設定";
            if (VRCUrl.IsNullOrEmpty(url)) return "URLが空";
            if (controller.FindHandlerIndexForUrl(url) < 0) return "対応していないURL";
            return "";
        }
    }
}
#else
// プレイヤー未導入時のスタブ。Program Asset が参照先を失ってエラーにならないよう、空のクラスを残す。
namespace Wacon.VideoMyList
{
    [UdonSharp.UdonBehaviourSyncMode(UdonSharp.BehaviourSyncMode.None)]
    public class VideoMyListYamaPlayerAdapter : VideoMyListPlayerAdapter { }
}
#endif
