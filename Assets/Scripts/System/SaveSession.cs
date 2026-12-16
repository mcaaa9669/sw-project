using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class GameSave
{
    public string id;
    public string stage;
    public string section;
    public string updatedAt;
    public string createdAt;
    public string[] coins;      // 모은 코인 ID 목록 (예: "1-3")
}

public static class SaveSession
{
    public const string FirstStage = "Stage01";
    public static GameSave Current { get; private set; }
    static GameSave pendingResume;
    // 저장 슬롯 없이 스테이지 씬을 바로 실행했을 때(에디터 테스트 등) 모은 코인
    static readonly HashSet<string> unsavedCoins = new HashSet<string>();
    static string SaveDirectory => Path.Combine(Application.persistentDataPath, "Saves");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        Current = null;
        pendingResume = null;
        unsavedCoins.Clear();
    }

    public static bool IsSaveStage(string sceneName)
    {
        return sceneName == FirstStage || sceneName == "Stage02" ||
            sceneName == "Stage03" || sceneName == "Ending";
    }

    public static GameSave Create()
    {
        return Write(Guid.NewGuid().ToString("N"), FirstStage, null, Array.Empty<string>());
    }

    public static int CoinCount => CountCoins(null);

    public static int StageCoinCount(string stage) =>
        CountCoins(stage == "Stage01" ? "1-" : stage == "Stage02" ? "2-" : null);

    static int CountCoins(string prefix)
    {
        IEnumerable<string> coins = Current != null
            ? Current.coins ?? Array.Empty<string>() : unsavedCoins;
        var unique = new HashSet<string>();
        foreach (string id in coins)
            if (CoinSummary.IsCountedCoin(id) &&
                (prefix == null || id.StartsWith(prefix, StringComparison.Ordinal)))
                unique.Add(id);
        return unique.Count;
    }

    public static bool HasCoin(string coinId)
    {
        if (string.IsNullOrEmpty(coinId)) return false;
        return Current != null
            ? Current.coins != null && Array.IndexOf(Current.coins, coinId) >= 0
            : unsavedCoins.Contains(coinId);
    }

    // 코인을 모은 것으로 기록하고 바로 저장한다. 저장 위치(스테이지·구간)는 그대로 둔다.
    // 처음 모은 코인이면 true.
    public static bool CollectCoin(string coinId)
    {
        if (string.IsNullOrEmpty(coinId) || HasCoin(coinId)) return false;

        if (Current == null)
        {
            unsavedCoins.Add(coinId);
            return true;
        }

        var coins = new List<string>(Current.coins ?? Array.Empty<string>()) { coinId };
        Current.coins = coins.ToArray();    // 파일 저장에 실패해도 이번 실행 동안은 모은 상태로 둔다
        try
        {
            Current = Write(Current.id, Current.stage, Current.section, Current.coins);
        }
        catch (Exception error) when (IsFileError(error))
        {
            Debug.LogError($"코인 수집을 저장할 수 없습니다. {error.Message}");
        }
        return true;
    }

    public static GameSave[] List()
    {
        Directory.CreateDirectory(SaveDirectory);
        var saves = new List<GameSave>();
        foreach (string file in Directory.EnumerateFiles(SaveDirectory, "*.json"))
        {
            try
            {
                saves.Add(Read(Path.GetFileNameWithoutExtension(file)));
            }
            catch (Exception error) when (IsFileError(error))
            {
                Debug.LogWarning($"저장 파일을 건너뛰었습니다. {file} ({error.Message})");
            }
        }

        saves.Sort((left, right) =>
        {
            int order = DateTimeOffset.Parse(right.updatedAt).CompareTo(DateTimeOffset.Parse(left.updatedAt));
            return order != 0 ? order : string.CompareOrdinal(right.id, left.id);
        });
        return saves.ToArray();
    }

    public static GameSave Read(string id)
    {
        string path = GetPath(id);
        string json = File.ReadAllText(path);
        var save = JsonUtility.FromJson<GameSave>(json);
        if (save == null || save.id != id || !IsSaveStage(save.stage) ||
            !DateTimeOffset.TryParse(save.updatedAt, out var updatedAt))
        {
            throw new InvalidDataException("저장 파일 형식이 올바르지 않습니다.");
        }

        // Older slots only have updatedAt. Use the file's creation time when available.
        if (!DateTimeOffset.TryParse(save.createdAt, out var createdAt))
        {
            var fileCreatedAt = File.GetCreationTimeUtc(path);
            createdAt = fileCreatedAt <= updatedAt.UtcDateTime
                ? new DateTimeOffset(fileCreatedAt) : updatedAt;
        }
        save.createdAt = createdAt.UtcDateTime.ToString("O");
        return save;
    }

    public static void Delete(string id)
    {
        File.Delete(GetPath(id));
        if (Current?.id == id)
            Current = null;
        if (pendingResume?.id == id)
            pendingResume = null;
    }

    public static void Select(GameSave save)
    {
        Current = save;
    }

    public static void PrepareResume(GameSave save)
    {
        pendingResume = save;
    }

    // Restart requests reuse the same one-shot spawn route without changing the selected save.
    public static void PrepareStageEntry(string stage, string section)
    {
        pendingResume = string.IsNullOrEmpty(section) ? null : new GameSave { stage = stage, section = section };
    }

    public static string ConsumeResumeSection(string stage)
    {
        if (pendingResume == null || pendingResume.stage != stage)
            return null;

        string section = pendingResume.section;
        pendingResume = null;
        return section;
    }

    // Save the scene and its entry section, without recording live gameplay state.
    public static void SaveAndExit(string stage, string section)
    {
        Current = Write(Current?.id ?? Guid.NewGuid().ToString("N"), stage, section);
    }

    public static void SaveProgress(string stage)
    {
        if (Current != null && IsSaveStage(stage))
            Current = Write(Current.id, stage);
    }

    public static bool IsFileError(Exception error)
    {
        return error is IOException || error is UnauthorizedAccessException || error is ArgumentException;
    }

    static GameSave Write(string id, string stage, string section = null, string[] coins = null)
    {
        // 코인을 따로 넘기지 않으면 같은 슬롯의 기존 기록을 이어받는다. (슬롯 없이 모은 코인은 새 슬롯에 담음)
        coins ??= Current != null
            ? (Current.id == id ? Current.coins : null)
            : (unsavedCoins.Count > 0 ? new List<string>(unsavedCoins).ToArray() : null);
        Directory.CreateDirectory(SaveDirectory);
        string path = GetPath(id);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string now = DateTime.UtcNow.ToString("O");
        var save = new GameSave
        {
            id = id, stage = stage, section = section, updatedAt = now,
            createdAt = Current?.id == id ? Current.createdAt ?? now : now,
            coins = coins ?? Array.Empty<string>()
        };
        try
        {
            File.WriteAllText(temp, JsonUtility.ToJson(save, true));
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
        finally
        {
            File.Delete(temp);
        }

        return save;
    }

    static string GetPath(string id)
    {
        if (!Guid.TryParseExact(id, "N", out _))
            throw new InvalidDataException("저장 슬롯 번호가 올바르지 않습니다.");

        return Path.Combine(SaveDirectory, id + ".json");
    }
}
