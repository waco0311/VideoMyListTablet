using UdonSharp;
using VRC.SDKBase;

namespace Wacon.VideoMyList
{
    /// <summary>
    /// ビデオプレイヤーごとのアダプタの基底。VizVid / iwaSync などはこれを継承する。
    /// </summary>
    public class VideoMyListPlayerAdapter : UdonSharpBehaviour
    {
        /// <summary>今すぐ再生。失敗時はエラーメッセージ、成功時は空文字を返す。</summary>
        public virtual string _PlayNow(VRCUrl url, string title)
        {
            return "プレイヤー未設定";
        }

        /// <summary>再生リスト（キュー）に追加。失敗時はエラーメッセージ。</summary>
        public virtual string _Enqueue(VRCUrl url, string title)
        {
            return "プレイヤー未設定";
        }
    }
}
