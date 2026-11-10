namespace PixeLadder.EasyTransition
{
    using System.Collections;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;

    /// <summary>
    /// A singleton manager that controls the entire scene transition process.
    /// </summary>
    [DisallowMultipleComponent]
    public class SceneTransitioner : MonoBehaviour
    {
        public static SceneTransitioner Instance;

        [Header("Configuration")]
        [Tooltip("The screen-covering Image prefab used for transitions.")]
        [SerializeField] private Image transitionImagePrefab;

        [Tooltip("The default transition effect to use if none is provided in the LoadScene call.")]
        [SerializeField] private TransitionEffect defaultTransition;
        [SerializeField] private TransitionEffect secondTransition;
        // --- Private State ---
        private Image transitionImageInstance;
        private bool isTransitioning = false;
        private GameObject _player;
        private GameObject _activeSceneRoot;
        private string _lastTargetId = "";

        public string LastTargetId => _lastTargetId;
        public GameObject ActiveSceneRoot => _activeSceneRoot;

        public void SetActiveSceneRoot(GameObject root)
        {
            if (root == null) return;
            if (_activeSceneRoot != null && _activeSceneRoot != root)
                _activeSceneRoot.SetActive(false);
            root.SetActive(true);
            _activeSceneRoot = root;
        }
        // Cache shader property ID for performance
        private static readonly int RectSizeID = Shader.PropertyToID("_RectSize");

        public static event System.Action OnSceneLoaded;

        private void Awake()
        {
            _player = GameObject.FindWithTag("Player");
            if (Instance == null)
            {
                Instance = this;
                //DontDestroyOnLoad(gameObject);
                Initialize();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Initialize()
        {
            // Create a dedicated, persistent canvas for the transition UI.
            GameObject canvasGO = new GameObject("TransitionCanvas", typeof(ExcludeFromSave));
            canvasGO.transform.SetParent(this.transform);

            var transitionCanvas = canvasGO.AddComponent<Canvas>();
            transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            transitionCanvas.sortingOrder = 999;

            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            transitionImageInstance = Instantiate(transitionImagePrefab, canvasGO.transform);

            // Ensure the image stretches to fill the screen
            RectTransform rectT = transitionImageInstance.rectTransform;
            rectT.anchorMin = Vector2.zero;
            rectT.anchorMax = Vector2.one;
            rectT.sizeDelta = Vector2.zero;
            rectT.anchoredPosition = Vector2.zero;

            transitionImageInstance.gameObject.SetActive(false);
        }

        /// <summary>
        /// The main public method to start a scene transition.
        /// </summary>
        /// <param name="sceneName">The name of the scene to load.</param>
        /// <param name="effect">The TransitionEffect ScriptableObject defining the visuals.</param>
        public void LoadScene(Transform placeToTransition, TransitionEffect effect = null, System.Action onComplete = null)
        {
            if (isTransitioning)
            {
                Debug.LogWarning("SceneTransitioner: Transition already in progress.");
                return;
            }

            var effectToUse = effect ?? defaultTransition;

            if (effectToUse == null)
            {
                Debug.LogError("SceneTransitioner: No transition effect specified and no default is set.", this);
                return;
            }

            StartCoroutine(TransitionRoutine(placeToTransition, effectToUse, secondTransition, onComplete));
        }
        public void TeleportPlayer(Transform target)
        {
            if (target == null) return;
            var section = target.GetComponent<SceneTransitionTarget>();
            _lastTargetId = section != null ? section.TargetId : "";
            if (section != null) SetActiveSceneRoot(section.SceneRoot);
            if (_player == null)
                _player = GameObject.FindWithTag("Player");
            if (_player != null)
            {
                var cc = _player.GetComponent<CharacterController>();
                bool wasEnabled = cc != null && cc.enabled;
                if (cc != null) cc.enabled = false;
                _player.transform.position = target.position;
                _player.transform.rotation = target.rotation;
                if (cc != null) cc.enabled = wasEnabled;
            }
        }

        private IEnumerator TransitionRoutine(
    Transform placeToTransition,
    TransitionEffect effect,
    TransitionEffect secondEffect,
    System.Action onComplete = null)
        {
            isTransitioning = true;
            GameAudio.PlayUI(Sfx.TransitionOut, 0.55f);

            transitionImageInstance.gameObject.SetActive(true);

            Material material1 = new Material(effect.transitionMaterial);

            Rect rect = transitionImageInstance.rectTransform.rect;
            material1.SetVector(RectSizeID, new Vector4(rect.width, rect.height, 0, 0));

            effect.SetEffectProperties(material1);

            transitionImageInstance.material = material1;

            Image secondImage = Instantiate(transitionImageInstance, transitionImageInstance.transform.parent);

            Material material2 = new Material(secondEffect.transitionMaterial);

            material2.SetVector(RectSizeID, new Vector4(rect.width, rect.height, 0, 0));

            secondEffect.SetEffectProperties(material2);

            secondImage.material = material2;

            Coroutine c1 = StartCoroutine(effect.AnimateOut(transitionImageInstance));
            Coroutine c2 = StartCoroutine(secondEffect.AnimateOut(secondImage));

            yield return c1;
            yield return c2;

            if (_player == null)
                _player = GameObject.FindWithTag("Player");

            var targetSection = placeToTransition.GetComponent<SceneTransitionTarget>();
            _lastTargetId = targetSection != null ? targetSection.TargetId : "";
            var nextSceneRoot = targetSection != null ? targetSection.SceneRoot : null;

            if (nextSceneRoot != null && nextSceneRoot != _activeSceneRoot)
            {
                if (_activeSceneRoot != null)
                    _activeSceneRoot.SetActive(false);

                nextSceneRoot.SetActive(true);
                _activeSceneRoot = nextSceneRoot;
            }

            if (_player != null)
            {
                Debug.Log($"[SceneTransitioner] Movendo jogador para {placeToTransition.position}.");
                var cc = _player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                _player.transform.position = placeToTransition.position;
                _player.transform.rotation = placeToTransition.rotation;
                if (cc != null) cc.enabled = true;
            }

            OnSceneLoaded?.Invoke();
            GameAudio.PlayUI(Sfx.TransitionIn, 0.5f);

            Coroutine c3 = StartCoroutine(effect.AnimateIn(transitionImageInstance));
            Coroutine c4 = StartCoroutine(secondEffect.AnimateIn(secondImage));

            yield return c3;
            yield return c4;

            transitionImageInstance.gameObject.SetActive(false);

            Destroy(secondImage.gameObject);

            Destroy(material1);
            Destroy(material2);

            isTransitioning = false;

            onComplete?.Invoke();
        }
    }
}
