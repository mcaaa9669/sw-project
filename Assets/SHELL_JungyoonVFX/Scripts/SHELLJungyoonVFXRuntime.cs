using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public sealed class SHELLJungyoonVFXRuntime : MonoBehaviour
{
    private const string CorpsePrefabPath = "SHELL_JungyoonVFX/FX_CorpseSpawn";
    private const string SoulPrefabPath = "SHELL_JungyoonVFX/FX_SoulShift";
    private const string ForestLeavesPath = "SHELL_JungyoonVFX/FX_ForestLeaves";
    private const string LandingPath = "SHELL_JungyoonVFX/FX_LandingDust";
    private const string CheckpointPath = "SHELL_JungyoonVFX/FX_CheckpointPulse";
    private const string GearHitPath = "SHELL_JungyoonVFX/FX_GearHitForest";
    private const string SpikeHitPath = "SHELL_JungyoonVFX/FX_SpikeHitForest";
    private const string DeviceActivatePath = "SHELL_JungyoonVFX/FX_DeviceActivate";
    private const string IcicleHitPath = "SHELL_JungyoonVFX/FX_Stage02IcicleHit";
    private const string LaserSelectPath = "SHELL_JungyoonVFX/FX_Stage02LaserSelect";

    private static SHELLJungyoonVFXRuntime instance;
    private static GameObject corpsePrefab;
    private static GameObject soulPrefab;
    private static bool corpsePrefabChecked;
    private static bool soulPrefabChecked;
    private const string RespawnPath = "SHELL_JungyoonVFX/FX_RespawnForest";
    private static GameObject respawnPrefab;
    private const string Stage02RespawnPath = "SHELL_JungyoonVFX/FX_Stage02RespawnBlue";
    private static GameObject stage02RespawnPrefab;
    private static GameObject forestCorpsePrefab;
    private static GameObject landingPrefab;
    private static GameObject checkpointPrefab;
    private static GameObject gearHitPrefab;
    private static GameObject spikeHitPrefab;
    private static GameObject deviceActivatePrefab;
    private static GameObject icicleHitPrefab;
    private static GameObject laserSelectPrefab;

    private PlayerController player;
    private WorldType previousWorld;
    private bool worldInitialized;
    private bool returnEffectPending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRuntime()
    {
        if (instance != null)
            return;

        GameObject host = new GameObject("SHELL Jungyoon VFX (runtime)");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<SHELLJungyoonVFXRuntime>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BindScene();
        AddForestLeaves(SceneManager.GetActiveScene());
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        WorldStateManager.OnWorldChanged += OnWorldChanged;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        WorldStateManager.OnWorldChanged -= OnWorldChanged;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindScene();
        AddForestLeaves(scene);
    }

    private static void AddForestLeaves(Scene scene)
    {
        if (scene.name != "Stage01")
            return;

        foreach (SHELLForestLeaves leaves in FindObjectsByType<SHELLForestLeaves>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (leaves.gameObject.scene == scene)
                return;
        }

        GameObject prefab = Resources.Load<GameObject>(ForestLeavesPath);
        if (prefab != null && prefab.activeSelf &&
            prefab.TryGetComponent(out SHELLForestLeaves settings) && settings.CanPlay)
            SceneManager.MoveGameObjectToScene(Instantiate(prefab), scene);
    }

    private void BindScene()
    {
        returnEffectPending = false;
        player = FindFirstObjectByType<PlayerController>();
        WorldStateManager worldState = FindFirstObjectByType<WorldStateManager>();
        worldInitialized = worldState != null;
        if (worldInitialized)
            previousWorld = worldState.CurrentWorld;
    }

    private void OnWorldChanged(WorldType world)
    {
        if (!worldInitialized)
        {
            previousWorld = world;
            worldInitialized = true;
            return;
        }

        if (world == previousWorld)
            return;

        previousWorld = world;
        returnEffectPending = world == WorldType.Real;
        if (!returnEffectPending)
            PlaySoulShift();
    }

    private void LateUpdate()
    {
        if (!returnEffectPending)
            return;

        // Let the world-return listeners move the player to the checkpoint first.
        returnEffectPending = false;
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
        // Stage01 and Stage02 play their burst directly from Revive, including non-soul deaths.
        if (player != null && player.gameObject.scene.name is "Stage01" or "Stage02")
            return;
        PlaySoulShift();
    }

    private void PlaySoulShift()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (player == null || player.gameObject.scene.name == "Stage02")
            return;

        if (player.gameObject.scene.name == "Stage01")
            PlayBurst(RespawnPath, ref respawnPrefab, player.transform.position);
        else
            Spawn(SoulPrefabPath, ref soulPrefab, ref soulPrefabChecked, player.transform.position);
    }

    public static void PlayRespawn(PlayerController revivedPlayer)
    {
        if (revivedPlayer == null ||
            (revivedPlayer.gameObject.scene.name != "Stage01" && revivedPlayer.gameObject.scene.name != "Stage02"))
            return;

        Vector3 center = revivedPlayer.transform.position;
        SpriteRenderer body = revivedPlayer.GetComponent<SpriteRenderer>();
        if (body != null)
            center = body.bounds.center;

        GameObject burst = revivedPlayer.gameObject.scene.name == "Stage02"
            ? PlayBurst(Stage02RespawnPath, ref stage02RespawnPrefab, center)
            : PlayBurst(RespawnPath, ref respawnPrefab, center);
        if (burst == null)
            return;

        // Keep the brief mint shimmer visible above the cat, without a screen flash.
        if (body != null)
        {
            foreach (SpriteRenderer renderer in burst.GetComponentsInChildren<SpriteRenderer>())
            {
                renderer.sortingLayerID = body.sortingLayerID;
                renderer.sortingOrder = body.sortingOrder + 1;
            }
        }
    }

    public static void PlayCorpseSpawn(Vector3 position, bool playSound)
    {
        if (playSound)
            SHELLSoundAuto.PlayCorpseSpawn();
        // Stage01's death burst is emitted once from PlayerController.Die.
        if (SceneManager.GetActiveScene().name != "Stage01")
            Spawn(CorpsePrefabPath, ref corpsePrefab, ref corpsePrefabChecked, position);
    }

    public static void PlayLanding(Vector3 position, bool onGrass = false, bool walking = false, bool onStone = false)
    {
        GameObject burst = PlayBurst(LandingPath, ref landingPrefab, position);
        if (burst == null) return;

        if (onStone)
        {
            // Stone kicks up dust rather than the shared prefab's green grass blades.
            if (burst.TryGetComponent(out SHELLLandingGrass grass))
                grass.HideBlades();
            if (walking)
                burst.transform.localScale *= 0.48f;
            foreach (SpriteRenderer renderer in burst.GetComponentsInChildren<SpriteRenderer>())
            {
                Color color = renderer.color;
                // Counter the warm beige source pixels with a cool neutral tint.
                renderer.color = new Color(0.68f, 0.78f, 0.95f, color.a * (walking ? 0.55f : 0.78f));
            }
            return;
        }
        if (!onGrass) return;

        if (walking)
            burst.transform.localScale *= 0.58f;

        foreach (SpriteRenderer renderer in burst.GetComponentsInChildren<SpriteRenderer>())
        {
            Color color = renderer.color;
            renderer.color = new Color(color.r * 0.70f, color.g * 0.90f, color.b * 0.43f,
                color.a * (walking ? 0.72f : 1f));
        }
    }

    public static void PlayCheckpointPulse(Vector3 position) =>
        PlayBurst(CheckpointPath, ref checkpointPrefab, position);

    public static void PlayDeath(PlayerController victim, DeathType type)
    {
        if (victim == null || victim.gameObject.scene.name != "Stage01")
            return;

        PlayDeathBurst(victim, type);
    }

    public static void PlayShellBurn(Shell victim)
    {
        if (victim == null || victim.gameObject.scene.name != "Stage02") return;
        PlayDeathBurst(victim, DeathType.Fire);
    }

    static void PlayDeathBurst(Component victim, DeathType type)
    {
        SpriteRenderer body = victim.GetComponent<SpriteRenderer>()
            ?? victim.GetComponentInChildren<SpriteRenderer>();
        Vector3 center = body != null ? body.bounds.center : victim.transform.position;
        // The reused dust frames are bottom-weighted; raise their origin to surround the body.
        center += Vector3.up * 0.55f;
        GameObject burst;
        if (type == DeathType.saw)
            burst = PlayBurst(GearHitPath, ref gearHitPrefab, center);
        else if (type == DeathType.Spike)
            burst = PlayBurst(SpikeHitPath, ref spikeHitPrefab, center);
        else
            burst = PlayBurst("SHELL_JungyoonVFX/FX_CorpseSpawnForest", ref forestCorpsePrefab, center);

        if (burst == null)
            return;
        foreach (SpriteRenderer renderer in burst.GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.sortingLayerID = body != null ? body.sortingLayerID : 0;
            renderer.sortingOrder = Mathf.Max(1000, body != null ? body.sortingOrder + 1 : 1000);
        }
    }

    public static void PlayHazardImpact(Scene scene, DeathType type, Vector3 position)
    {
        bool isStage02 = scene.name == "Stage02";
        if (scene.name != "Stage01" && !isStage02)
            return;

        // Unparented so hiding the victim or freezing the hazard does not stop playback.
        if (type == DeathType.saw)
            PlayBurst(GearHitPath, ref gearHitPrefab, position);
        else if (type == DeathType.Spike)
            PlayBurst(SpikeHitPath, ref spikeHitPrefab, position);
        else if (isStage02 && type == DeathType.Icicle)
        {
            PlayBurst(IcicleHitPath, ref icicleHitPrefab, position);
            SHELLSoundAuto.PlayIcicleHit();
        }
    }

    public static void PlayLaserSelection(Scene scene, Vector3 position, LaserSignal.State selection)
    {
        if (scene.name != "Stage02" || selection is not (LaserSignal.State.Laser0 or LaserSignal.State.Laser1))
            return;

        // Laser0 is the amber lens in Stage02. Laser1 is the cyan lens.
        Color tint = selection == LaserSignal.State.Laser0
            ? new Color(1f, 0.72f, 0.38f)
            : new Color(0.45f, 0.9f, 1f);
        PlayBurst(LaserSelectPath, ref laserSelectPrefab, position, tint);
        SHELLSoundAuto.PlayLaserSelection();
    }

    public static void PlayDeviceActivation(Component device)
    {
        if (device.gameObject.scene.name != "Stage01")
            return;

        Renderer renderer = device.GetComponentInChildren<Renderer>();
        Vector3 center = renderer != null ? renderer.bounds.center : device.transform.position;
        PlayBurst(DeviceActivatePath, ref deviceActivatePrefab, center);
    }

private static GameObject PlayBurst(string path, ref GameObject prefab, Vector3 position, Color? tint = null)
    {
        if (prefab == null)
            prefab = Resources.Load<GameObject>(path);

if (prefab == null || !prefab.activeSelf ||
    !prefab.TryGetComponent(out SHELLVFXFramePlayer settings) || !settings.CanPlay)
    return null;

GameObject effect = Instantiate(prefab, position, Quaternion.identity);
if (tint.HasValue && effect.TryGetComponent(out SpriteRenderer renderer))
    renderer.color *= tint.Value;

return effect;
    }

    private static void Spawn(string resourcePath, ref GameObject prefab, ref bool checkedForPrefab, Vector3 position)
    {
        if (!checkedForPrefab)
        {
            prefab = Resources.Load<GameObject>(resourcePath);
            checkedForPrefab = true;
            if (prefab == null)
                Debug.LogWarning($"SHELL VFX prefab not found at Resources/{resourcePath}. Build it from the SHELL/Jungyoon VFX menu.");
        }

        if (prefab != null)
            Instantiate(prefab, position, Quaternion.identity);
    }
}
