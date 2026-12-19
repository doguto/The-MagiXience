using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using Project.Scenes.Battle.Scripts.Model;
using Project.Scenes.Battle.Scripts.Presenter;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scenes.Global.Scripts.Presenter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using BtNode = Project.Scenes.Battle.Scripts.BehaviorTree.Node;

namespace Project.Scenes.Battle.Editor
{
    // 弾 1 種か攻撃ツリーを任意の位置・方向へ撃って動きを見る。Global だけを Play し、本番と同じ BattleWorld で弾を動かす
    public sealed class BulletLabWindow : EditorWindow
    {
        const float PanelWidth = 330f;
        const float ViewMargin = 1.15f;
        const float HandleRadius = 7f;
        const float DirectionHandleLength = 1.5f;
        const int MaxStepsPerUpdate = 16;

        enum Handle
        {
            None,
            Origin,
            Direction,
            Player,
        }

        enum Subject
        {
            [InspectorName("弾")] Bullet,
            [InspectorName("ツリー")] Tree,
        }

        [SerializeField] Subject subject;
        [SerializeField] BehaviorTreeAsset loadSource;
        [SerializeField] BulletConfig bullet = new();
        [SerializeField] CommonTreeAsset attackTree;
        [SerializeField] List<TreeParameter> treeOverrides = new();
        [SerializeField, Tooltip("-1 = ツリー全体")] int treeNode = -1;
        [SerializeField] Vector2 origin = new(5f, 0f);
        [SerializeField] float angle = 180f;
        [SerializeField] bool aimAtPlayer;
        [SerializeField] Vector2 playerPosition = new(-6f, 0f);
        [SerializeField] float rotationOffset;
        [SerializeField] bool autoFire;
        [SerializeField, Min(1)] int autoFireInterval = 30;
        [SerializeField] float speed = 1f;
        [SerializeField] bool paused;
        [SerializeField] bool showTrail = true;
        [SerializeField] bool showLabels = true;

        BulletLabSession session;
        SerializedObject serialized;
        Handle dragging;
        VisualElement bulletParameters;
        VisualElement treeParameters;
        double lastUpdate;
        float accumulator;

        [MenuItem("Tools/Bullet Lab")]
        public static void ShowWindow()
        {
            var window = GetWindow<BulletLabWindow>("Bullet Lab");
            window.minSize = new Vector2(820f, 420f);
        }

        Vector2 Direction
        {
            get
            {
                var toPlayer = playerPosition - origin;
                if (aimAtPlayer && toPlayer != Vector2.zero) return toPlayer.normalized;
                return ShotPattern.Rotate(angle);
            }
        }

        void OnEnable()
        {
            serialized = new SerializedObject(this);
            lastUpdate = EditorApplication.timeSinceStartup;
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EndSession();
        }

        void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) EndSession();
            RepaintAll();
        }

        void EndSession()
        {
            session?.Dispose();
            session = null;
        }

        void OnEditorUpdate()
        {
            var now = EditorApplication.timeSinceStartup;
            var elapsed = (float)(now - lastUpdate);
            lastUpdate = now;
            if (!EditorApplication.isPlaying || !BulletLabLauncher.IsLabPlay) return;

            if (session == null)
            {
                session = new BulletLabSession();
                accumulator = 0f;
                paused = false;
                RepaintAll();
                return;
            }
            if (paused || EditorApplication.isPaused) return;

            accumulator += elapsed * speed;
            var steps = 0;
            while (accumulator >= BattleWorld.DeltaTime && steps < MaxStepsPerUpdate)
            {
                accumulator -= BattleWorld.DeltaTime;
                Step();
                steps++;
            }
            if (steps == MaxStepsPerUpdate) accumulator = 0f;
            if (steps > 0) RepaintAll();
        }

        void Step()
        {
            if (autoFire && session.Frame % Mathf.Max(1, autoFireInterval) == 0) Fire();
            session.Step(playerPosition, origin, Direction);
        }

        bool CanFire => subject == Subject.Tree ? attackTree != null : bullet.Resolve(null).prefab != null;

        void Fire()
        {
            if (!CanFire) return;
            if (subject == Subject.Bullet) session.Fire(bullet, origin, Direction, Quaternion.Euler(0f, 0f, rotationOffset));
            else if (treeNode < 0) session.FireTree(attackTree, treeOverrides, origin, Direction);
            else session.FireNode(attackTree, treeOverrides, BulletLabTreeReader.NodeAt(attackTree, treeNode), origin, Direction);
        }

        // パラメータ欄は BT エディタの UI Toolkit 部品を使うため、IMGUI の欄と並べて組む
        void CreateGUI()
        {
            var styleSheet = BehaviorTree.BehaviorTreeGraphView.LoadStyleSheet();
            if (styleSheet != null) rootVisualElement.styleSheets.Add(styleSheet);

            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, flexGrow = 1 } };
            var panel = new ScrollView { style = { width = PanelWidth, flexShrink = 0 } };
            var config = serialized.FindProperty(nameof(bullet));
            panel.Add(Imgui(() =>
            {
                DrawLauncher();
                DrawSubject();
            }));
            bulletParameters = BehaviorTree.SubTreeOverridesField.Create(config.FindPropertyRelative(nameof(BulletConfig.overrides)),
                config.FindPropertyRelative(nameof(BulletConfig.behavior)), null, false);
            panel.Add(bulletParameters);
            treeParameters = BehaviorTree.SubTreeOverridesField.Create(serialized.FindProperty(nameof(treeOverrides)), serialized.FindProperty(nameof(attackTree)), null, false);
            panel.Add(treeParameters);
            panel.Add(Imgui(DrawPlaySettings));
            row.Add(panel);

            IMGUIContainer view = null;
            view = Imgui(() => DrawView(view.contentRect));
            view.style.flexGrow = 1;
            row.Add(view);
            rootVisualElement.Add(row);
        }

        IMGUIContainer Imgui(Action draw) => new(() =>
        {
            serialized.Update();
            draw();
            serialized.ApplyModifiedProperties();
        });

        void RepaintAll() => rootVisualElement.Query<IMGUIContainer>().ForEach(c => c.MarkDirtyRepaint());

        void DrawLauncher()
        {
            if (EditorApplication.isPlaying)
            {
                if (!BulletLabLauncher.IsLabPlay)
                {
                    EditorGUILayout.HelpBox("通常の Play 中です。実験室を使うには Play を止めてください。", MessageType.Warning);
                    return;
                }
                if (GUILayout.Button("実験室を終了", GUILayout.Height(24f))) EditorApplication.isPlaying = false;
                return;
            }

            EditorGUILayout.HelpBox("Global シーンだけを Play して弾を撃ちます。終了すると、開いていたシーンに戻ります。", MessageType.Info);
            if (GUILayout.Button("実験室を開始", GUILayout.Height(24f)))
            {
                serialized.ApplyModifiedProperties();
                BulletLabLauncher.Launch();
                GUIUtility.ExitGUI();
            }
        }

        void DrawSubject()
        {
            EditorGUILayout.Space();
            Property(nameof(subject), "撃つもの");
            bulletParameters.style.display = subject == Subject.Bullet ? DisplayStyle.Flex : DisplayStyle.None;
            treeParameters.style.display = subject == Subject.Tree ? DisplayStyle.Flex : DisplayStyle.None;
            if (subject == Subject.Bullet) DrawBulletSettings();
            else DrawTreeSettings();
        }

        void DrawBulletSettings()
        {
            Property(nameof(loadSource), "読み込み元");
            serialized.ApplyModifiedProperties();
            if (loadSource != null)
            {
                var entries = BulletLabTreeReader.Read(loadSource);
                var labels = new[] { "-" }.Concat(entries.Select(e => e.Label)).ToArray();
                var picked = EditorGUILayout.Popup("読み込む弾", 0, labels);
                if (picked > 0)
                {
                    Undo.RecordObject(this, "Load Bullet");
                    bullet = BulletLabTreeReader.Load(loadSource, entries[picked - 1].Index, null);
                    serialized.Update();
                }
            }

            var config = serialized.FindProperty(nameof(bullet));
            var preset = config.FindPropertyRelative(nameof(BulletConfig.preset));
            EditorGUILayout.PropertyField(preset, new GUIContent("見た目など (Preset)"));
            if (preset.objectReferenceValue == null)
            {
                EditorGUILayout.PropertyField(config.FindPropertyRelative(nameof(BulletConfig.prefab)));
                EditorGUILayout.PropertyField(config.FindPropertyRelative(nameof(BulletConfig.range)));
                EditorGUILayout.PropertyField(config.FindPropertyRelative(nameof(BulletConfig.lifetime)));
            }
            EditorGUILayout.PropertyField(config.FindPropertyRelative(nameof(BulletConfig.motion)).FindPropertyRelative(nameof(BtMotion.value)), new GUIContent("移動"), true);
            EditorGUILayout.PropertyField(config.FindPropertyRelative(nameof(BulletConfig.group)));
            EditorGUILayout.PropertyField(config.FindPropertyRelative(nameof(BulletConfig.behavior)), new GUIContent("弾のツリー"));
        }

        void DrawTreeSettings()
        {
            Property(nameof(attackTree), "ツリー");
            serialized.ApplyModifiedProperties();
            if (attackTree == null) return;
            var entries = BulletLabTreeReader.Read(attackTree);
            if (treeNode >= entries.Count) treeNode = -1;
            var labels = new[] { "ツリー全体" }.Concat(entries.Select(e => e.Label)).ToArray();
            var picked = EditorGUILayout.Popup("範囲", treeNode + 1, labels);
            if (picked != treeNode + 1)
            {
                Undo.RecordObject(this, "Lab Range");
                treeNode = picked - 1;
                serialized.Update();
            }
        }

        void DrawPlaySettings()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("発射", EditorStyles.boldLabel);
            Property(nameof(origin), "位置");
            Property(nameof(aimAtPlayer), "自機狙い");
            using (new EditorGUI.DisabledScope(aimAtPlayer))
            {
                EditorGUILayout.Slider(serialized.FindProperty(nameof(angle)), -180f, 360f, "角度");
            }
            Property(nameof(playerPosition), "自機の位置");
            Property(nameof(rotationOffset), "見た目の回転");
            Property(nameof(autoFire), "連射");
            using (new EditorGUI.DisabledScope(!autoFire)) Property(nameof(autoFireInterval), "連射間隔 (フレーム)");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("再生", EditorStyles.boldLabel);
            EditorGUILayout.Slider(serialized.FindProperty(nameof(speed)), 0.1f, 4f, "速度");
            Property(nameof(showTrail), "軌跡");
            Property(nameof(showLabels), "経過フレーム");
            serialized.ApplyModifiedProperties();

            using (new EditorGUI.DisabledScope(!CanFire || session == null))
            {
                if (GUILayout.Button("撃つ", GUILayout.Height(28f))) Fire();
            }
            using (new EditorGUI.DisabledScope(session == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(paused ? "再開" : "一時停止"))
                {
                    paused = !paused;
                    accumulator = 0f;
                    serialized.Update();
                }
                using (new EditorGUI.DisabledScope(!paused))
                {
                    if (GUILayout.Button("コマ送り")) Step();
                }
                if (GUILayout.Button("全消去")) session.Clear();
            }
            if (session != null) EditorGUILayout.LabelField($"弾数 {session.ActiveCount}   フレーム {session.Frame}");
        }

        void Property(string field, string label) =>
            EditorGUILayout.PropertyField(serialized.FindProperty(field), new GUIContent(label));

        void DrawView(Rect rect)
        {
            var halfHeight = GlobalScenePresenter.OrthographicSize;
            var halfWidth = halfHeight * GlobalScenePresenter.TargetAspect;
            var size = Mathf.Max(halfHeight, halfWidth * rect.height / Mathf.Max(1f, rect.width)) * ViewMargin;
            var pixelsPerUnit = rect.height * 0.5f / size;
            Vector2 ToGui(Vector2 world) => rect.center + new Vector2(world.x, -world.y) * pixelsPerUnit;
            Vector2 ToWorld(Vector2 gui) => new Vector2(gui.x - rect.center.x, rect.center.y - gui.y) / pixelsPerUnit;

            HandleInput(rect, ToGui, ToWorld);
            if (Event.current.type != EventType.Repaint) return;

            if (session != null) session.Draw(rect, size);
            else EditorGUI.DrawRect(rect, BulletLabSession.BackgroundColor);

            GUI.BeginClip(rect);
            Vector2 ToClip(Vector2 world) => ToGui(world) - rect.position;
            DrawFrame(ToClip(new Vector2(-halfWidth, halfHeight)), ToClip(new Vector2(halfWidth, -halfHeight)));
            if (session != null)
            {
                foreach (var trail in session.EndedTrails)
                {
                    if (showTrail) DrawTrail(trail, ToClip, new Color(0.6f, 0.6f, 0.6f, 0.5f));
                }
                foreach (var trail in session.ActiveTrails)
                {
                    if (showTrail) DrawTrail(trail, ToClip, new Color(0.4f, 0.9f, 1f, 0.8f));
                    if (showLabels) DrawLabel(ToClip(trail[^1]), $"{trail.Count}F");
                }
            }
            DrawHandles(ToClip);
            GUI.EndClip();
        }

        void HandleInput(Rect rect, Func<Vector2, Vector2> toGui, Func<Vector2, Vector2> toWorld)
        {
            var e = Event.current;
            var id = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when e.button == 0 && rect.Contains(e.mousePosition):
                    dragging = Pick(e.mousePosition, toGui);
                    if (dragging == Handle.None) return;
                    GUIUtility.hotControl = id;
                    GUIUtility.keyboardControl = 0;
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    Drag(toWorld(e.mousePosition));
                    serialized.Update();
                    e.Use();
                    RepaintAll();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    dragging = Handle.None;
                    e.Use();
                    break;
            }
        }

        Handle Pick(Vector2 mouse, Func<Vector2, Vector2> toGui)
        {
            var reach = HandleRadius * 2f;
            if (Vector2.Distance(mouse, toGui(origin + Direction * DirectionHandleLength)) <= reach) return Handle.Direction;
            if (Vector2.Distance(mouse, toGui(origin)) <= reach) return Handle.Origin;
            return Vector2.Distance(mouse, toGui(playerPosition)) <= reach ? Handle.Player : Handle.None;
        }

        void Drag(Vector2 world)
        {
            switch (dragging)
            {
                case Handle.Origin:
                    origin = world;
                    break;
                case Handle.Player:
                    playerPosition = world;
                    break;
                case Handle.Direction when world != origin:
                    aimAtPlayer = false;
                    angle = ShotPattern.Angle(world - origin);
                    break;
            }
        }

        static void DrawFrame(Vector2 min, Vector2 max)
        {
            Handles.color = new Color(1f, 1f, 1f, 0.6f);
            Handles.DrawAAPolyLine(2f, min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y), min);
        }

        static void DrawTrail(IReadOnlyList<Vector2> trail, Func<Vector2, Vector2> toClip, Color color)
        {
            if (trail.Count < 2) return;
            var points = new Vector3[trail.Count];
            for (var i = 0; i < points.Length; i++) points[i] = toClip(trail[i]);
            Handles.color = color;
            Handles.DrawAAPolyLine(2f, points);
        }

        static void DrawLabel(Vector2 position, string text) =>
            GUI.Label(new Rect(position + new Vector2(8f, -18f), new Vector2(200f, 18f)), text, EditorStyles.whiteMiniLabel);

        void DrawHandles(Func<Vector2, Vector2> toClip)
        {
            var from = toClip(origin);
            var to = toClip(origin + Direction * DirectionHandleLength);
            Handles.color = new Color(1f, 0.6f, 0.2f);
            Handles.DrawAAPolyLine(3f, from, to);
            Handles.DrawSolidDisc(from, Vector3.forward, HandleRadius);
            Handles.DrawWireDisc(to, Vector3.forward, HandleRadius);
            DrawLabel(from, "発射位置");

            var target = toClip(playerPosition);
            Handles.color = new Color(0.4f, 1f, 0.5f);
            Handles.DrawSolidDisc(target, Vector3.forward, HandleRadius);
            DrawLabel(target, "自機");
        }
    }

    // 実験室用の Play を始め、終わったら元のシーン構成に戻す
    static class BulletLabLauncher
    {
        const string GlobalScenePath = "Assets/Project/Scenes/Global.unity";
        const string StateKey = "BulletLab.SceneSetup";

        [Serializable]
        sealed class SavedScenes
        {
            public SceneSetup[] scenes;
        }

        public static bool IsLabPlay => !string.IsNullOrEmpty(SessionState.GetString(StateKey, ""));

        [InitializeOnLoadMethod]
        static void Register() => EditorApplication.update += RestoreScenesAfterPlay;

        public static void Launch()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var saved = new SavedScenes { scenes = EditorSceneManager.GetSceneManagerSetup() };
            SessionState.SetString(StateKey, JsonUtility.ToJson(saved));
            EditorSceneManager.OpenScene(GlobalScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        // 予約 (delayCall) はスクリプトの再読み込みで消えるため、毎回の更新で確かめる
        static void RestoreScenesAfterPlay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || !IsLabPlay) return;

            var json = SessionState.GetString(StateKey, "");
            SessionState.EraseString(StateKey);

            // 保存されていない新規シーンは復元できない
            var scenes = JsonUtility.FromJson<SavedScenes>(json).scenes.Where(s => !string.IsNullOrEmpty(s.path)).ToArray();
            if (scenes.Any(s => s.isActive && s.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(scenes);
        }
    }

    // Play 中の実験 1 回分。本番と同じ BattleWorld に弾を出す
    sealed class BulletLabSession : IDisposable
    {
        const int MaxEndedTrails = 20;

        public static readonly Color BackgroundColor = new(0.12f, 0.12f, 0.16f);

        readonly GameObject root;
        readonly Transform player;
        readonly EnemyAgent shooter;
        readonly List<BehaviorTreeRunner> runners = new();
        readonly List<CommonTreeAsset> nodeTrees = new();
        readonly Camera camera;
        readonly BattleWorld world;
        readonly BulletClearReceiver clearer;
        readonly Dictionary<BulletEntityPresenter, List<Vector2>> trails = new();
        readonly List<List<Vector2>> endedTrails = new();
        readonly List<BulletEntityPresenter> gone = new();
        readonly BattleContext context;
        RenderTexture texture;

        public BulletLabSession()
        {
            ScreenBoundsCache.Initialize(GlobalScenePresenter.OrthographicSize, GlobalScenePresenter.TargetAspect);

            root = new GameObject("BulletLab");
            player = new GameObject("BulletLabPlayer").transform;
            player.SetParent(root.transform, false);
            BattleTargets.Player = player;

            world = new BattleWorld(Environment.TickCount);
            context = new BattleContext(world);
            clearer = root.AddComponent<BulletClearReceiver>();
            clearer.BindBulletSystem(world.Services.Bullets);
            world.Services.Clearer = clearer;
            world.Services.Spawner = new EnemySpawner(world, root.AddComponent<EnemyTracker>(), EnemyPool.Create());

            var shooterObject = new GameObject("BulletLabShooter");
            shooterObject.transform.SetParent(root.transform, false);
            shooter = EnemyAgent.Attach(shooterObject, world, null);

            camera = new GameObject("BulletLabCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.localPosition = new Vector3(0f, 0f, -10f);
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
        }

        public int Frame => world.Frame;
        public int ActiveCount => world.Services.Bullets.ActiveCount;
        public IEnumerable<IReadOnlyList<Vector2>> ActiveTrails => trails.Values;
        public IReadOnlyList<IReadOnlyList<Vector2>> EndedTrails => endedTrails;

        public void Fire(BulletConfig config, Vector2 position, Vector2 direction, Quaternion rotation) =>
            Emitter.Spawn(context, config.Resolve(null), Vector2.zero, _ => position, direction, rotation, 0, 0);

        public void FireTree(BehaviorTreeAsset tree, IReadOnlyList<TreeParameter> overrides, Vector2 position, Vector2 direction)
        {
            PlaceShooter(position, direction);
            runners.Add(new BehaviorTreeRunner(tree, new BattleContext(world, shooter), overrides));
        }

        // ツリーの中の 1 ノードだけを、元のツリーのパラメータで撃つ
        public void FireNode(BehaviorTreeAsset source, IReadOnlyList<TreeParameter> overrides, BtNode node, Vector2 position, Vector2 direction)
        {
            var tree = ScriptableObject.CreateInstance<CommonTreeAsset>();
            tree.hideFlags = HideFlags.HideAndDontSave;
            tree.Root = node;
            tree.Parameters.AddRange(source.Parameters);
            nodeTrees.Add(tree);
            FireTree(tree, overrides, position, direction);
        }

        // 敵は左が正面
        void PlaceShooter(Vector2 position, Vector2 direction) =>
            shooter.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, ShotPattern.Angle(direction) - 180f));

        public void Step(Vector2 playerPosition, Vector2 shooterPosition, Vector2 shooterDirection)
        {
            player.position = playerPosition;
            PlaceShooter(shooterPosition, shooterDirection);
            foreach (var runner in runners) runner.Tick();
            runners.RemoveAll(runner => runner.IsFinished);
            world.Step();
            RecordTrails();
        }

        void RecordTrails()
        {
            var active = UnityEngine.Object.FindObjectsByType<BulletEntityPresenter>(FindObjectsSortMode.None);
            foreach (var bullet in active)
            {
                if (!trails.TryGetValue(bullet, out var trail)) trails[bullet] = trail = new List<Vector2>();
                trail.Add(bullet.transform.position);
            }

            gone.Clear();
            gone.AddRange(trails.Keys.Except(active));
            foreach (var bullet in gone)
            {
                endedTrails.Add(trails[bullet]);
                trails.Remove(bullet);
            }
            if (endedTrails.Count > MaxEndedTrails) endedTrails.RemoveRange(0, endedTrails.Count - MaxEndedTrails);
        }

        public void Clear()
        {
            StopTrees();
            clearer.ClearAllBullets();
            clearer.ClearAllEnemies();
            trails.Clear();
            endedTrails.Clear();
        }

        public void Draw(Rect rect, float orthographicSize)
        {
            var scale = EditorGUIUtility.pixelsPerPoint;
            var width = Mathf.Max(1, Mathf.RoundToInt(rect.width * scale));
            var height = Mathf.Max(1, Mathf.RoundToInt(rect.height * scale));
            if (texture == null || texture.width != width || texture.height != height)
            {
                ReleaseTexture();
                texture = new RenderTexture(width, height, 24);
                camera.targetTexture = texture;
            }
            camera.orthographicSize = orthographicSize;
            camera.Render();
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        void ReleaseTexture()
        {
            if (texture == null) return;
            if (camera != null) camera.targetTexture = null;
            texture.Release();
            UnityEngine.Object.DestroyImmediate(texture);
            texture = null;
        }

        void StopTrees()
        {
            foreach (var runner in runners) runner.Stop();
            runners.Clear();
            world.CancelScheduled(shooter);
        }

        public void Dispose()
        {
            StopTrees();
            world.Services.Bullets.Clear();
            world.Clear();
            ReleaseTexture();
            foreach (var tree in nodeTrees) UnityEngine.Object.DestroyImmediate(tree);
            if (BattleTargets.Player == player) BattleTargets.Player = null;
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }

    // ツリーの中の、弾を撃つノードの設定を読む
    static class BulletLabTreeReader
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public readonly struct Entry
        {
            public Entry(int index, string label)
            {
                Index = index;
                Label = label;
            }

            public int Index { get; }
            public string Label { get; }
        }

        public static List<Entry> Read(BehaviorTreeAsset tree)
        {
            var entries = new List<Entry>();
            foreach (var (node, config) in Collect(tree.Root))
            {
                var name = string.IsNullOrEmpty(node.Comment) ? ObjectNames.NicifyVariableName(node.GetType().Name) : node.Comment;
                entries.Add(new Entry(entries.Count, $"{name}: {config}"));
            }
            return entries;
        }

        // 実験室での編集が元のアセットに及ばないよう、アセットごと複製した中から取り出す
        public static BulletConfig Load(BehaviorTreeAsset tree, int index, IReadOnlyList<TreeParameter> overrides)
        {
            var copy = UnityEngine.Object.Instantiate(tree);
            try
            {
                var source = Collect(copy.Root)[index].Config;
                var config = source.Resolve(TreeScope.Enter(null, tree, overrides));
                // パラメータで決まる Prefab は Preset より優先されるため、Preset の値を写したうえで外す
                if (!string.IsNullOrEmpty(config.prefabParam)) config.preset = null;
                config.prefabParam = "";
                config.motion.param = "";
                return config;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        public static BtNode NodeAt(BehaviorTreeAsset tree, int index) => Collect(tree.Root)[index].Node;

        static List<(BtNode Node, BulletConfig Config)> Collect(BtNode root)
        {
            var result = new List<(BtNode, BulletConfig)>();
            Visit(root, result);
            return result;
        }

        static void Visit(BtNode node, List<(BtNode, BulletConfig)> result)
        {
            if (node == null) return;
            for (var type = node.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                foreach (var field in type.GetFields(Fields))
                {
                    if (field.FieldType != typeof(BulletConfig) || field.IsNotSerialized) continue;
                    if (field.GetValue(node) is BulletConfig config) result.Add((node, config));
                }
            }
            foreach (var child in node.Children) Visit(child, result);
        }
    }
}
