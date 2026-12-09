using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FireStateSoundWatcher : MonoBehaviour
{
    readonly Dictionary<FireStateSound, bool> states = new();
    readonly List<FireStateSound> flames = new();
    AudioSource audioSource;
    bool baselineCaptured;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    static void Install(Scene scene, LoadSceneMode mode)
    {
        var flames = new List<FireStateSound>();
        foreach (GameObject root in scene.GetRootGameObjects())
            flames.AddRange(root.GetComponentsInChildren<FireStateSound>(true));
        if (flames.Count == 0) return;
        var owner = new GameObject("Fire State Audio");
        SceneManager.MoveGameObjectToScene(owner, scene);
        var watcher = owner.AddComponent<FireStateSoundWatcher>();
        foreach (FireStateSound flame in flames)
        {
            watcher.flames.Add(flame);
            watcher.states[flame] = flame.isActiveAndEnabled;
        }
    }

    void LateUpdate()
    {
        // Start callbacks establish initial fire states silently, including initially OFF flames.
        foreach (FireStateSound flame in flames)
        {
            if (flame == null) { states.Remove(flame); continue; }
            bool active = flame.isActiveAndEnabled;
            bool changed = states[flame] != active;
            states[flame] = active;
            if (baselineCaptured && changed)
                SHELLSFX8.PlayAttached(this, flame.ClipFor(active), flame.Volume, ref audioSource);
        }
        baselineCaptured = true;
    }
}
