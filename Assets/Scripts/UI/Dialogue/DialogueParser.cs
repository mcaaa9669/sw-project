using System.Collections.Generic;

public static class DialogueParser
{
    // 대본 형식
    //   # 주석
    //   [화자] 대사          → 화자가 있는 대사
    //   대사                 → 화자 없는 대사 (\n 으로 줄바꿈)
    //   @cut 이미지이름 ...   → 이후 대사들의 배경 컷 지정 (인트로 컷신 전용)
    //   @music 음악이름       → 인트로 배경음 지정 (인트로 컷신 전용)
    // 모르는 '@' 지시문은 무시하므로 일반 대사 파일에 써도 안전하다.
    public static DialogueLine[] Parse(string text)
    {
        List<DialogueLine> result = new List<DialogueLine>();
        string[] rows = text.Split('\n');
        string cut = null;

        foreach (string raw in rows)
        {
            string row = raw.Trim();
            if (row.Length == 0 || row.StartsWith("#")) continue;

            if (row.StartsWith("@"))
            {
                if (TryDirective(row, "cut", out string arg)) cut = arg;
                continue;
            }

            DialogueLine line = new DialogueLine();

            if (row.StartsWith("["))
            {
                int close = row.IndexOf(']');
                if (close > 0)
                {
                    line.speaker = row.Substring(1, close - 1).Trim();
                    row = row.Substring(close + 1).Trim();
                }
            }

            line.body = row.Replace("\\n", "\n");
            line.cut = cut;
            result.Add(line);
        }

        return result.ToArray();
    }

    // 대본에서 처음 나오는 '@name 값' 지시문의 값을 돌려준다. 없으면 null.
    public static string FindDirective(string text, string name)
    {
        foreach (string raw in text.Split('\n'))
        {
            string row = raw.Trim();
            if (row.StartsWith("@") && TryDirective(row, name, out string arg))
                return arg;
        }
        return null;
    }

    static bool TryDirective(string row, string name, out string arg)
    {
        string body = row.Substring(1).Trim();
        int space = body.IndexOfAny(new[] { ' ', '\t' });
        string key = space < 0 ? body : body.Substring(0, space);
        arg = space < 0 ? "" : body.Substring(space + 1).Trim();
        return string.Equals(key, name, System.StringComparison.OrdinalIgnoreCase);
    }
}
