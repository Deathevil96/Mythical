using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent entry point — lives for the whole application lifetime (DontDestroyOnLoad).
/// Boots the game by additively loading the first gameplay scene, then owns scene-flow
/// transitions from then on (hub -&gt; biome -&gt; room, in later milestones). It knows only
/// about scene names, never about gameplay specifics.
///
/// SETUP: Place as the only object in Assets/Scenes/Core/Bootstrap.unity.
///        Bootstrap must be build index 0 so it's what actually runs on launch.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Boot")]
    [Tooltip("Scene additively loaded on startup — the hub in production, a test arena during development.")]
    [SerializeField] private string startingSceneName = "CombatTestArena";

    public string CurrentGameplayScene { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (string.IsNullOrEmpty(startingSceneName)) return;

        // If the target scene is already open (e.g. authoring with both scenes loaded
        // in the Editor), just adopt it instead of loading a duplicate.
        Scene existing = SceneManager.GetSceneByName(startingSceneName);
        if (existing.IsValid() && existing.isLoaded)
        {
            SceneManager.SetActiveScene(existing);
            CurrentGameplayScene = startingSceneName;
            return;
        }

        LoadGameplayScene(startingSceneName);
    }

    /// <summary>Unloads the current gameplay scene (if any) and additively loads a new one, making it active.</summary>
    public void LoadGameplayScene(string sceneName)
    {
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        if (!string.IsNullOrEmpty(CurrentGameplayScene) && CurrentGameplayScene != sceneName)
        {
            AsyncOperation unload = SceneManager.UnloadSceneAsync(CurrentGameplayScene);
            if (unload != null)
                yield return unload;
        }

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        yield return load;

        Scene loaded = SceneManager.GetSceneByName(sceneName);
        if (loaded.IsValid())
            SceneManager.SetActiveScene(loaded);

        CurrentGameplayScene = sceneName;
    }
}
