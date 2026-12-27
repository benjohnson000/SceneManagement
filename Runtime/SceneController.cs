using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace benjohnson.scenemanagement
{
    /// <summary>
    /// Responsible for loading/unloading any utility scenes: camera, objectPooling, etc.
    /// Responsible for transitioning to new environment scenes.
    /// </summary>
    public class SceneController : Singleton<SceneController>
    {
        [SerializeField] private TransitionInfoSO defaultTransition;

        [Header("Startup")]
        [Tooltip("Utility scenes to load at startup, before the first environment scene.")]
        [SerializeField] private string[] startupUtilityScenes;
        [Tooltip("Environment scene to load at startup, after the utility scenes.")]
        [SerializeField] private string startupEnvironmentScene;

        private string currentEnvironmentScene;
        private bool transitioning;

        /// <summary>
        /// Raised with the scene's name once a new environment scene has loaded and the transition has finished
        /// opening, i.e. when the player can first see it.
        /// </summary>
        public event System.Action<string> EnvironmentShown;

        /// <summary>The loaded environment scene, or null while none is (e.g. mid-switch).</summary>
        public string CurrentEnvironment => currentEnvironmentScene;

        /// <summary>True while an environment change (close, switch, open) is running.</summary>
        public bool IsTransitioning => transitioning;

        private void Start()
        {
            foreach (string utility in startupUtilityScenes)
                LoadUtility(utility);

            if (!string.IsNullOrEmpty(startupEnvironmentScene))
                LoadEnvironment(startupEnvironmentScene, startClosed: true);
        }

        /// <summary>
        /// Loads a utility scene additively if not already loaded.
        /// </summary>
        public void LoadUtility(string sceneName)
        {
            if (!SceneManager.GetSceneByName(sceneName).isLoaded)
                SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        }

        /// <summary>
        /// Unloads a utility scene if it's loaded and isn't the current environment scene.
        /// </summary>
        public void UnloadUtility(string sceneName)
        {
            if (sceneName == currentEnvironmentScene) return;
            if (!SceneManager.GetSceneByName(sceneName).isLoaded) return;

            SceneManager.UnloadSceneAsync(sceneName);
        }

        /// <summary>
        /// SHOULD BE CALLED WHEN CHANGING ENVIRONMENT SCENES, TRIGGERS TRANSITIONS
        /// Loads a new environment scene and unloads the current one if present.
        /// </summary>
        public void LoadEnvironment(string sceneName, TransitionInfoSO transitionInfo = null, bool startClosed = false)
        {
            if (transitioning) return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"SceneController: could not load scene '{sceneName}'. Is it in Build Settings?");
                return;
            }

            if (transitionInfo == null) transitionInfo = defaultTransition;
            StartCoroutine(TransitionToScene(sceneName, transitionInfo, startClosed, null));
        }

        /// <summary>
        /// LoadEnvironment helper method, triggers transition and switch scene coroutines
        /// </summary>
        private IEnumerator TransitionToScene(string sceneName, TransitionInfoSO transitionInfo, bool startClosed, IReadOnlyList<string> reloadUtilityScenes)
        {
            transitioning = true;
            try
            {
                yield return StartCoroutine(
                    TransitionController.instance.Transition(
                        transitionInfo,
                        SwitchEnvironmentScene(sceneName, reloadUtilityScenes),
                        startClosed
                    )
                );
            }
            finally
            {
                // Always release the lock, even if the transition or scene load fails
                transitioning = false;
            }

            if (currentEnvironmentScene == sceneName) EnvironmentShown?.Invoke(sceneName);
        }

        /// <summary>
        /// Should be called during scene transition, switches scene "while curtains are closed"
        /// </summary>
        private IEnumerator SwitchEnvironmentScene(string newScene, IReadOnlyList<string> reloadUtilityScenes)
        {
            // Unload current environment if it exists
            if (currentEnvironmentScene != null)
            {
                var unload = SceneManager.UnloadSceneAsync(currentEnvironmentScene);
                if (unload != null)
                {
                    while (!unload.isDone)
                        yield return null;
                }
                currentEnvironmentScene = null;
            }

            // Reloaded before the new environment, so its objects can find the fresh utility scene's on Awake.
            if (reloadUtilityScenes != null)
            {
                foreach (string utility in reloadUtilityScenes)
                {
                    if (string.IsNullOrEmpty(utility)) continue;
                    yield return ReloadUtilityScene(utility);
                }
            }

            // Load new environment scene
            var load = SceneManager.LoadSceneAsync(newScene, LoadSceneMode.Additive);
            if (load == null)
            {
                Debug.LogError($"SceneController: could not load scene '{newScene}'. Is it in Build Settings?");
                yield break;
            }

            while (!load.isDone)
                yield return null;

            currentEnvironmentScene = newScene;
        }

        /// <summary>Unloads a utility scene if it is loaded, then loads it again, waiting for both.</summary>
        private IEnumerator ReloadUtilityScene(string sceneName)
        {
            if (SceneManager.GetSceneByName(sceneName).isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(sceneName);
                if (unload != null)
                {
                    while (!unload.isDone)
                        yield return null;
                }
            }

            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (load == null)
            {
                Debug.LogError($"SceneController: could not reload scene '{sceneName}'. Is it in Build Settings?");
                yield break;
            }

            while (!load.isDone)
                yield return null;
        }
    }
}
