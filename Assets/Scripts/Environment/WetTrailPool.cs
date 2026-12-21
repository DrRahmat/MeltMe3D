using UnityEngine;

namespace MeltMe.Environment
{
    /// <summary>
    /// Zero-GC pooled water puddle drops left behind by the melting ice cube.
    /// Optimized for 60 FPS on Android.
    /// </summary>
    public sealed class WetTrailPool : MonoBehaviour
    {
        public static WetTrailPool Instance { get; private set; }

        [SerializeField] private Material wetTrailMaterial;
        [SerializeField] private int poolSize = 64;
        [SerializeField] private float dropLifetime = 5.5f;

        private struct DropItem
        {
            public Transform transform;
            public Renderer renderer;
            public float age;
            public bool active;
        }

        private DropItem[] _pool;
        private int _cursor;
        private MaterialPropertyBlock _mpb;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _mpb = new MaterialPropertyBlock();

            if (wetTrailMaterial == null)
            {
                Shader s = Shader.Find("MeltMe/WetTrailURP");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
                wetTrailMaterial = new Material(s);
            }

            BuildPool();
        }

        private void BuildPool()
        {
            _pool = new DropItem[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = $"WetDrop_{i}";
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                Destroy(go.GetComponent<Collider>());

                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = wetTrailMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);

                _pool[i] = new DropItem
                {
                    transform = go.transform,
                    renderer = r,
                    age = 0f,
                    active = false
                };
            }
        }

        public void SpawnDrop(Vector3 worldPos, float scale)
        {
            if (_pool == null || _pool.Length == 0)
                return;

            ref DropItem item = ref _pool[_cursor];
            _cursor = (_cursor + 1) % _pool.Length;

            item.transform.position = new Vector3(worldPos.x, worldPos.y + 0.015f, worldPos.z);
            item.transform.localScale = new Vector3(scale, scale, 1f);
            item.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            item.age = 0f;
            item.active = true;
            item.transform.gameObject.SetActive(true);
            ApplyFade(item.renderer, 1f);
        }

        private void Update()
        {
            if (_pool == null)
                return;

            float dt = Time.deltaTime;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].active)
                    continue;

                _pool[i].age += dt;
                if (_pool[i].age >= dropLifetime)
                {
                    _pool[i].active = false;
                    _pool[i].transform.gameObject.SetActive(false);
                    continue;
                }

                float fade = 1f - (_pool[i].age / dropLifetime);
                ApplyFade(_pool[i].renderer, fade * fade);
            }
        }

        private void ApplyFade(Renderer r, float fade)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetFloat(FadeId, fade);
            r.SetPropertyBlock(_mpb);
        }
    }
}
