using Project.Scenes.Battle.Scripts.Model;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    // ボスの絵の切り替えを受け持つ敵が実装する (SetBossPose ノードから呼ばれる)
    public interface IBossPoseReceiver
    {
        // holdSeconds > 0 ならその秒数後に Idle へ戻す。0 以下なら戻さない
        void SetPose(BossPose pose, float holdSeconds);
    }
}
