namespace Content.Client._Aquila.Guidebook.Helpers;

public static class GuidebookSearchHelper
{
    /// <summary>
    /// Нормализует текст в нижний регистр, заменяет "ё" на "е" и разбивает его на слова по всем не буквам и не цифрам.
    /// </summary>
    public static List<string> GetTokens(string text)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(text))
            return result;

        var normalized = text.ToLowerInvariant().Replace('ё', 'е');
        var start = -1;
        for (var i = 0; i < normalized.Length; i++)
        {
            if (char.IsLetterOrDigit(normalized[i]))
            {
                if (start < 0)
                    start = i;
            }
            else if (start >= 0)
            {
                result.Add(normalized.Substring(start, i - start));
                start = -1;
            }
        }

        if (start >= 0)
            result.Add(normalized.Substring(start));

        return result;
    }

    /// <summary>
    /// Проверяет, что каждый токен запроса совпадает с названием или ID гайда с учётом префиксов, словоформ и опечаток.
    /// </summary>
    public static bool Matches(IReadOnlyList<string> queryTokens, string title, string id)
    {
        if (queryTokens.Count == 0)
            return false;

        var titleTokens = GetTokens(title);
        var idTokens = GetTokens(id);
        var titleJoined = JoinTokens(titleTokens);
        var idJoined = JoinTokens(idTokens);

        for (var i = 0; i < queryTokens.Count; i++)
        {
            var query = queryTokens[i];
            if (MatchesAny(query, titleTokens, titleJoined))
                continue;
            if (MatchesAny(query, idTokens, idJoined))
                continue;

            return false;
        }

        return true;
    }

    private static string JoinTokens(List<string> tokens)
    {
        if (tokens.Count == 0)
            return string.Empty;
        if (tokens.Count == 1)
            return tokens[0];

        return string.Concat(tokens);
    }

    private static bool MatchesAny(string query, List<string> tokens, string joined)
    {
        for (var i = 0; i < tokens.Count; i++)
        {
            if (TokenMatches(query, tokens[i]))
                return true;
        }

        return TokenMatches(query, joined);
    }

    private static bool TokenMatches(string query, string target)
    {
        if (query == target)
            return true;

        if (target.StartsWith(query, StringComparison.Ordinal))
            return true;

        if (query.Length >= 2 && target.Contains(query, StringComparison.Ordinal))
            return true;

        if (target.Length >= 2 && query.StartsWith(target, StringComparison.Ordinal))
            return true;

        var minLength = Math.Min(query.Length, target.Length);
        if (minLength >= 3)
        {
            var common = 0;
            while (common < minLength && query[common] == target[common])
                common++;

            if (common >= 3 && common >= minLength - 2)
                return true;
        }

        return IsFuzzyMatch(query, target);
    }

    private static bool IsFuzzyMatch(string query, string target)
    {
        var threshold = query.Length <= 3 ? 0 : query.Length <= 8 ? 1 : 2;
        if (threshold == 0)
            return false;
        if (Math.Abs(query.Length - target.Length) > threshold)
            return false;

        var targetLength = target.Length;
        Span<int> previous = new int[0];
        Span<int> current = new int[0];
        if (targetLength <= 128)
        {
            previous = new int[targetLength + 1];
            current = new int[targetLength + 1];
        }
        else
        {
            previous = new int[targetLength + 1];
            current = new int[targetLength + 1];
        }

        for (var j = 0; j <= targetLength; j++)
            previous[j] = j;

        for (var i = 1; i <= query.Length; i++)
        {
            current[0] = i;
            var rowMin = current[0];
            for (var j = 1; j <= targetLength; j++)
            {
                var cost = query[i - 1] == target[j - 1] ? 0 : 1;
                var value = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                current[j] = value;
                if (value < rowMin)
                    rowMin = value;
            }

            if (rowMin > threshold)
                return false;

            var swap = previous;
            previous = current;
            current = swap;
        }

        return previous[targetLength] <= threshold;
    }
}
