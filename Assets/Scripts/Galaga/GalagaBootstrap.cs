using UnityEngine;

namespace Galaga
{
    /// <summary>
    /// 배경/플레이어/스포너/매니저 오브젝트 생성 및 초기화
    /// </summary>
    public class GalagaBootstrap : MonoBehaviour
    {
        [SerializeField] private GalagaConfig config;
        [SerializeField] private bool manageCamera = true;
        [SerializeField] private float cameraOrthographicSize = 5.0f;

        private bool _built;

        private void Start()
        {
            Build();
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            BuildPrototype();
        }

        private void BuildPrototype()
        {
            GalagaConfig activeConfig = config != null
                ? config
                : ScriptableObject.CreateInstance<GalagaConfig>();

            Camera cam = ResolveCamera();

            // 전환 시 함께 정리되도록 투사체/적을 담을 컨테이너
            var projectilesRoot = new GameObject("Projectiles");
            projectilesRoot.transform.SetParent(transform, false);

            CreateBackground(activeConfig, cam);
            GalagaPlayerController player = CreatePlayer(activeConfig, cam);
            GalagaEnemySpawner spawner = CreateSpawner(projectilesRoot.transform);
            GalagaItemDropper dropper = CreateItemDropper();
            GalagaProjectilePool pool = CreateProjectilePool(activeConfig, projectilesRoot.transform);

            var managerGo = new GameObject("GalagaGameManager");
            managerGo.transform.SetParent(transform, false);
            var manager = managerGo.AddComponent<GalagaGameManager>();

            player.Initialize(activeConfig, manager, cam);
            spawner.Initialize(activeConfig, manager, projectilesRoot.transform);
            dropper.Initialize(activeConfig, manager, projectilesRoot.transform);
            manager.Configure(activeConfig, player, spawner, dropper, pool);

            manager.OnEnterGame();
        }

        private Camera ResolveCamera()
        {
            Camera cam = Camera.main;

            if (!manageCamera)
            {
                return cam;
            }

            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }

            cam.orthographic = true;
            cam.orthographicSize = cameraOrthographicSize;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.08f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            return cam;
        }

        private GalagaBackgroundScroller CreateBackground(GalagaConfig cfg, Camera cam)
        {
            var go = new GameObject("GalagaBackground");
            go.transform.SetParent(transform, false);
            go.transform.position = Vector3.zero;
            var scroller = go.AddComponent<GalagaBackgroundScroller>();

            if (cfg.backgroundTileSprite == null)
            {
                Debug.LogWarning("[Galaga] GalagaConfig.backgroundTileSprite가 비어 있습니다.");
                return scroller;
            }

            // 실제 화면에 보이는 영역 크기 (카메라 기준, 없으면 화면 비율로 계산)
            bool hasOrthoCam = cam != null && cam.orthographic;
            float worldHeight = (hasOrthoCam ? cam.orthographicSize : cameraOrthographicSize) * 2f;
            float aspect = hasOrthoCam ? cam.aspect : (float)Screen.width / Mathf.Max(1, Screen.height);
            float worldWidth = worldHeight * aspect;

            scroller.Initialize(cfg.backgroundScrollSpeed, cfg.backgroundTileSprite, worldWidth, worldHeight, -100);
            return scroller;
        }

        private GalagaPlayerController CreatePlayer(GalagaConfig cfg, Camera cam)
        {
            var go = new GameObject("GalagaPlayer");
            go.transform.SetParent(transform, true);
            go.transform.position = new Vector3(0f, cfg.playerY, 0f);

            SetupPlayerVisual(go, cfg);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = cfg.playerHitRadius;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.simulated = true;

            go.AddComponent<FlappyBird.Player.FlappyBirdPlayerDeathAnimator>();

            return go.AddComponent<GalagaPlayerController>();
        }

        /// <summary>
        /// playerSprite가 지정되면 Stage4 전용 정지 스프라이트를 우선 사용합니다.
        /// </summary>
        private static void SetupPlayerVisual(GameObject playerRoot, GalagaConfig cfg)
        {
            if (cfg.playerSprite != null)
            {
                var sr = playerRoot.AddComponent<SpriteRenderer>();
                sr.sprite = cfg.playerSprite;
                sr.color = Color.white;
                sr.sortingOrder = 8;
                return;
            }

            if (cfg.playerVisualPrefab != null)
            {
                var visual = Instantiate(cfg.playerVisualPrefab, playerRoot.transform);
                visual.name = cfg.playerVisualPrefab.name;
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                foreach (var sr in visual.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.sortingOrder = 8;
                }
                return;
            }

            Debug.LogWarning("[Galaga] GalagaConfig에 playerVisualPrefab 또는 playerSprite를 할당하세요.");
        }

        private GalagaEnemySpawner CreateSpawner(Transform container)
        {
            var go = new GameObject("GalagaEnemySpawner");
            go.transform.SetParent(transform, false);
            return go.AddComponent<GalagaEnemySpawner>();
        }

        private GalagaItemDropper CreateItemDropper()
        {
            var go = new GameObject("GalagaItemDropper");
            go.transform.SetParent(transform, false);
            return go.AddComponent<GalagaItemDropper>();
        }

        private GalagaProjectilePool CreateProjectilePool(GalagaConfig cfg, Transform activeParent)
        {
            var go = new GameObject("GalagaProjectilePool");
            go.transform.SetParent(transform, false);
            var pool = go.AddComponent<GalagaProjectilePool>();
            pool.Initialize(cfg, activeParent);
            return pool;
        }
    }
}
