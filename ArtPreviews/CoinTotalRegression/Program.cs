using System;
using System.Collections.Generic;
public static class CoinSummary {
    public const int Stage01Coins = 7;
    public const int Stage02Coins = 4;
    public const int TotalCoins = Stage01Coins + Stage02Coins;
    static readonly HashSet<string> availableCoins = new()
    {
        "1-1", "1-2", "1-3", "1-4", "1-5", "1-6", "1-8",
        "2-1", "2-2", "2-3", "2-4"
    };
    public static bool IsCountedCoin(string id) => id != null && availableCoins.Contains(id);

}
public sealed class GameSave { public string[] coins; }
public static class SaveSession {
    public static GameSave Current;
    static readonly HashSet<string> unsavedCoins = new();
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

}
public static class Program {
 static void Check(bool value, string label) { if (!value) throw new Exception(label); Console.WriteLine("PASS " + label); }
 public static void Main() {
  SaveSession.Current = new GameSave { coins = new[] {"1-1","1-2","1-3","1-4","1-5","1-6","1-8","2-1","2-2","2-3","2-4"} };
  Check(CoinSummary.TotalCoins == 11 && SaveSession.CoinCount == 11, "all current coins meet ending total11");
  Check(SaveSession.StageCoinCount("Stage01") == 7, "Stage01 summary excludes Stage02 coins");
  Check(SaveSession.StageCoinCount("Stage02") == 4, "Stage02 count4");
  SaveSession.Current = new GameSave { coins = new[] {"1-7","1-1","1-1","unknown","2-2"} };
  Check(SaveSession.CoinCount == 2, "deleted old1-7 and duplicate/unknown IDs excluded");
  Check(SaveSession.CoinCount < CoinSummary.TotalCoins, "old record cannot prematurely unlock ending");
  SaveSession.Current = new GameSave { coins = null };
  Check(SaveSession.CoinCount == 0, "old save without coins safe");
  SaveSession.Current = null;
  Check(SaveSession.CoinCount == 0, "no selected slot safe");
 }
}
