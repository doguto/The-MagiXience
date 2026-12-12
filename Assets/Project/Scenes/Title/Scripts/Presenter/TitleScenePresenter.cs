using Cysharp.Threading.Tasks;
using Project.Scripts.Model;
using Project.Scenes.Title.Scripts.Model;
using Project.Scenes.Title.Scripts.Repository.ModelRepository;
using Project.Scenes.Title.Scripts.View;
using Project.Scripts.Extensions;
using Project.Scripts.Extensions.Message;
using Project.Scripts.Presenter;
using Project.Scripts.Repository.ModelRepository;
using UniRx;
using UnityEngine;

namespace Project.Scenes.Title.Scripts.Presenter
{
    public class TitleScenePresenter : MonoPresenter
    {
        [SerializeField] TitleMenuView titleMenuView;

        TitleModelRepository titleModelRepository;
        TitleModel titleModel;


        void Awake()
        {
            titleModelRepository = TitleModelRepository.Instance;
            titleModel = titleModelRepository.Get();

            titleMenuView.Init(titleModel.GetBackGroundSprites());
        }

        protected override void Start()
        {
            base.Start();
            titleMenuView.InitStart();

            // タイトルに戻ってきた時点で通しプレイは終了扱いにする
            RuntimeModelRepository.Get().ExitRush();

            titleMenuView.OnPressedRush.SubscribeBlocking(async _ =>
            {
                soundManager.PlaySEAsync(SeType.Click).Forget();
                await StartRush();
            }).AddTo(this);

            // titleMenuView.OnPressedStartMain.Subscribe(_ => { StartMain(_).Forget(); });
            // スタートとサウンドルームは別の購読なので、SubscribeBlocking だけでは両方の遷移が走りうる。遷移中は無視する
            titleMenuView.OnPressedStart.SubscribeBlocking(async x =>
            {
                if (globalScenePresenter.SceneNavigator.IsNavigating) return;
                soundManager.PlaySEAsync(SeType.Click).Forget();
                await StartGame(x);
            }).AddTo(this);
            titleMenuView.OnPressedSoundRoom.SubscribeBlocking(async _ =>
            {
                if (globalScenePresenter.SceneNavigator.IsNavigating) return;
                soundManager.PlaySEAsync(SeType.Click).Forget();
                titleModelRepository.Refresh();
                await globalScenePresenter.SceneNavigator.NavigateTo(SceneRouterModel.SoundRoom, gameObject.scene.name);
            }).AddTo(this);
            titleMenuView.OnPressedOption.Subscribe(async _ =>
            {
                soundManager.PlaySEAsync(SeType.Click).Forget();
                titleMenuView.SetInteractable(false);
                var optionModal = globalScenePresenter.OptionModalPresenter;
                optionModal.Open();

                // Esc(UI Cancel)でもオプションを閉じられるようにする
                using var cancelSubscription = MessageBroker.Default.Receive<UICancelMessage>()
                    .Where(_ => optionModal.IsOpen)
                    .Subscribe(_ => optionModal.Close());

                await globalScenePresenter.OptionModalPresenter.OnClosed.ToUniTask(true);

                titleMenuView.SetInteractable(true);
                titleMenuView.InitStart();
            });

            titleMenuView.OnPressedExit.Subscribe(_ =>
            {
                soundManager.PlaySE(SeType.Cancel);
                ExitGame();
            });

            var bgmType = UserModelRepository.Instance.Get().TitleBgmType;
            soundManager!.PlayBGMAsync(SceneType.Title, bgmType, skipIfSamePlaying: true).Forget();
        }

        async UniTask StartMain(Unit _)
        {
            soundManager.PlaySEAsync(SeType.Click).Forget();

            titleModelRepository.Refresh();

            var runtimeModel = RuntimeModelRepository.Get();
            runtimeModel.CurrentStageType = BattleStageType.Stage1;
            runtimeModel.CheckpointSection = 0;

            await globalScenePresenter.SceneNavigator.NavigateTo(SceneRouterModel.Battle, gameObject.scene.name);
        }

        // 通しプレイ: 1面道中から開始し、クリアごとに体力を引き継いで次の面へ進む
        async UniTask StartRush()
        {
            titleModelRepository.Refresh();

            RuntimeModelRepository.Get().StartRush(BattleStageType.Stage1);

            await globalScenePresenter.SceneNavigator.NavigateTo(SceneRouterModel.Battle, gameObject.scene.name);
        }

        async UniTask StartGame(Unit _)
        {
            // TitleScene 以外で TitleModel は使用しないのでクリアする
            titleModelRepository.Refresh();

            await globalScenePresenter.SceneNavigator.NavigateTo(SceneRouterModel.StageList, gameObject.scene.name);
        }

        void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(); //ゲームプレイ終了
#endif
        }
    }
}
