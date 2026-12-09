using System;
using System.Collections.Generic;

public static class DialogueParser
{
    // 대본 형식
    //   # 주석
    //   [화자] 대사          → 화자가 있는 대사
    //   대사                 → 화자 없는 대사 (\n 으로 줄바꿈)
    //   @cut 이미지이름 ...   → 이후 대사들의 배경 컷 지정 (인트로 컷신 전용)
    //   @music 음악이름       → 인트로 배경음 지정 (인트로 컷신 전용)
    //   @if 조건 / @else / @end → 조건에 따라 갈라지는 구간 (MainIntro 컷씬 전용, 예: @if allcoins)
    //                            @if !조건 은 반대. 안에 @if를 또 넣을 수 있다.
    //                            조건을 모르는 곳(일반 대사)에서는 모든 조건이 거짓 → @else 쪽이 나온다.
    // 모르는 '@' 지시문은 무시하므로 일반 대사 파일에 써도 안전하다.
    public static DialogueLine[] Parse(string text) => Parse(text, null);

    // condition : '@if 이름'의 이름을 받아 참/거짓을 돌려준다. null이면 모든 조건이 거짓.
    public static DialogueLine[] Parse(string text, Func<string, bool> condition)
    {
        List<DialogueLine> result = new List<DialogueLine>();
        string cut = null;

        foreach (string activeRow in ActiveRows(text, condition))
        {
            string row = activeRow;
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
    public static string FindDirective(string text, string name) => FindDirective(text, name, null);

    // 조건 분기를 따른다: 고르지 않은 쪽(@if/@else)에 있는 지시문은 건너뛴다.
    public static string FindDirective(string text, string name, Func<string, bool> condition)
    {
        foreach (string row in ActiveRows(text, condition))
            if (row.StartsWith("@") && TryDirective(row, name, out string arg))
                return arg;
        return null;
    }

    // 주석·빈 줄과 '@if/@else/@end'를 걸러 내고, 조건에 맞는 쪽의 줄만 돌려준다.
    static IEnumerable<string> ActiveRows(string text, Func<string, bool> condition)
    {
        // 열린 @if마다 (바깥이 살아 있었는지, 이 @if의 조건이 참이었는지)
        var blocks = new Stack<(bool outerActive, bool taken)>();
        bool active = true;

        foreach (string raw in text.Split('\n'))
        {
            string row = raw.Trim();
            if (row.Length == 0 || row.StartsWith("#")) continue;

            if (row.StartsWith("@"))
            {
                if (TryDirective(row, "if", out string cond))
                {
                    bool taken = Check(cond, condition);
                    blocks.Push((active, taken));
                    active = active && taken;
                    continue;
                }
                if (TryDirective(row, "else", out _))
                {
                    if (blocks.Count > 0)
                    {
                        var b = blocks.Peek();
                        active = b.outerActive && !b.taken;
                    }
                    continue;
                }
                if (TryDirective(row, "end", out _))
                {
                    if (blocks.Count > 0) active = blocks.Pop().outerActive;
                    continue;
                }
            }

            if (active) yield return row;
        }
    }

    static bool Check(string cond, Func<string, bool> condition)
    {
        bool negate = cond.StartsWith("!");
        string name = negate ? cond.Substring(1).Trim() : cond.Trim();
        bool value = condition != null && name.Length > 0 && condition(name);
        return negate ? !value : value;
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
