using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EmployeePayroll.Domain.Common;

public static partial class SearchNormalizer
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();

    [GeneratedRegex(@"[^a-z0-9\s]")]
    private static partial Regex NonAlphanumericRegex();

    public static string NormalizeWhitespace(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return MultiWhitespaceRegex().Replace(input.Trim(), " ");
    }

    public static string ToConsonantSkeleton(string? word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return string.Empty;
        }

        var cleaned = NormalizeToAsciiLower(word);
        if (cleaned.Length == 0)
        {
            return string.Empty;
        }

        cleaned = cleaned
            .Replace("ph", "f", StringComparison.Ordinal)
            .Replace("kh", "k", StringComparison.Ordinal)
            .Replace("gh", "g", StringComparison.Ordinal)
            .Replace("ou", "u", StringComparison.Ordinal)
            .Replace("oo", "u", StringComparison.Ordinal)
            .Replace("ee", "i", StringComparison.Ordinal);

        // Collapse adjacent duplicate letters (e.g., muhammed -> muhamed, youssef -> yousef)
        var deduped = new StringBuilder(cleaned.Length);
        char prev = '\0';
        foreach (var ch in cleaned)
        {
            if (ch != prev)
            {
                deduped.Append(ch);
                prev = ch;
            }
        }

        var consonants = new StringBuilder(deduped.Length);
        for (var i = 0; i < deduped.Length; i++)
        {
            var ch = deduped[i];
            if (ch is 'a' or 'e' or 'i' or 'o' or 'u')
            {
                continue;
            }

            consonants.Append(ch);
        }

        return consonants.Length > 0 ? consonants.ToString() : deduped.ToString();
    }

    public static string ToSoundex(string? word)
    {
        var cleaned = NormalizeToAsciiLower(word);
        var lettersOnly = new StringBuilder(cleaned.Length);
        foreach (var ch in cleaned)
        {
            if (ch is >= 'a' and <= 'z')
            {
                lettersOnly.Append(ch);
            }
        }

        if (lettersOnly.Length == 0)
        {
            return string.Empty;
        }

        static char SoundexCode(char c) => c switch
        {
            'b' or 'f' or 'p' or 'v' => '1',
            'c' or 'g' or 'j' or 'k' or 'q' or 's' or 'x' or 'z' => '2',
            'd' or 't' => '3',
            'l' => '4',
            'm' or 'n' => '5',
            'r' => '6',
            _ => '0'
        };

        var sb = new StringBuilder(4);
        sb.Append(char.ToUpperInvariant(lettersOnly[0]));
        var prevCode = SoundexCode(lettersOnly[0]);

        for (var i = 1; i < lettersOnly.Length && sb.Length < 4; i++)
        {
            var code = SoundexCode(lettersOnly[i]);
            if (code != '0' && code != prevCode)
            {
                sb.Append(code);
            }

            if (lettersOnly[i] is not ('h' or 'w'))
            {
                prevCode = code;
            }
        }

        while (sb.Length < 4)
        {
            sb.Append('0');
        }

        return sb.ToString();
    }

    public static string BuildEmployeeSearchKey(
        string fullName,
        string email,
        string jobTitle,
        string department)
    {
        var normalizedName = NormalizeWhitespace(fullName).ToLowerInvariant();
        var tokens = normalizedName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var skeletons = tokens
            .Select(ToConsonantSkeleton)
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.Ordinal);

        var soundexCodes = tokens
            .Select(ToSoundex)
            .Where(s => s.Length == 4)
            .Distinct(StringComparer.Ordinal);

        var combined =
            $"{normalizedName} | {NormalizeWhitespace(email).ToLowerInvariant()} | " +
            $"{NormalizeWhitespace(jobTitle).ToLowerInvariant()} | {NormalizeWhitespace(department).ToLowerInvariant()} | " +
            $"|{string.Join("|", skeletons)}| |{string.Join("|", soundexCodes)}|";

        return combined.Length <= 600 ? combined : combined[..600];
    }

    public static int ComputeLevenshteinDistance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.Ordinal)) return 0;
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;

        var costs = new int[b.Length + 1];
        for (var j = 0; j < costs.Length; j++) costs[j] = j;

        for (var i = 1; i <= a.Length; i++)
        {
            costs[0] = i;
            var prevDiag = i - 1;
            for (var j = 1; j <= b.Length; j++)
            {
                var temp = costs[j];
                var subCost = a[i - 1] == b[j - 1] ? 0 : 1;
                costs[j] = Math.Min(Math.Min(costs[j] + 1, costs[j - 1] + 1), prevDiag + subCost);
                prevDiag = temp;
            }
        }

        return costs[b.Length];
    }

    public static double ComputeTrigramSimilarity(string a, string b)
    {
        var na = NormalizeToAsciiLower(a);
        var nb = NormalizeToAsciiLower(b);
        if (na.Length == 0 || nb.Length == 0) return 0;
        if (na == nb) return 1.0;

        static HashSet<string> Trigrams(string s)
        {
            var padded = $"  {s} ";
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i <= padded.Length - 3; i++)
            {
                set.Add(padded.Substring(i, 3));
            }

            return set;
        }

        var ta = Trigrams(na);
        var tb = Trigrams(nb);
        var intersection = ta.Count(tb.Contains);
        return (2.0 * intersection) / (ta.Count + tb.Count);
    }

    public static double ScoreEmployeeMatch(
        string normalizedQuery,
        string fullName,
        string email,
        string jobTitle,
        string department)
    {
        var qLower = normalizedQuery.ToLowerInvariant();
        var nameLower = fullName.ToLowerInvariant();

        if (nameLower.StartsWith(qLower, StringComparison.Ordinal)) return 1.0;
        if (nameLower.Contains(qLower, StringComparison.Ordinal)) return 0.92;
        if (email.Contains(qLower, StringComparison.OrdinalIgnoreCase)) return 0.88;
        if (jobTitle.Contains(qLower, StringComparison.OrdinalIgnoreCase) ||
            department.Contains(qLower, StringComparison.OrdinalIgnoreCase))
        {
            return 0.82;
        }

        var queryTokens = qLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var nameTokens = NormalizeWhitespace(nameLower).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (queryTokens.Length == 0 || nameTokens.Length == 0) return 0;

        double total = 0;
        foreach (var qTok in queryTokens)
        {
            var qSkel = ToConsonantSkeleton(qTok);
            var qSoundex = ToSoundex(qTok);
            double bestToken = 0;

            foreach (var nTok in nameTokens)
            {
                if (nTok.StartsWith(qTok, StringComparison.Ordinal))
                {
                    bestToken = Math.Max(bestToken, 0.90);
                    continue;
                }

                if (nTok.Contains(qTok, StringComparison.Ordinal))
                {
                    bestToken = Math.Max(bestToken, 0.84);
                    continue;
                }

                var nSkel = ToConsonantSkeleton(nTok);
                if (qSkel.Length > 0 && nSkel == qSkel)
                {
                    bestToken = Math.Max(bestToken, 0.80);
                    continue;
                }

                if (qSkel.Length >= 2 && nSkel.Contains(qSkel, StringComparison.Ordinal))
                {
                    bestToken = Math.Max(bestToken, 0.72);
                }

                if (qSoundex.Length == 4 && ToSoundex(nTok) == qSoundex)
                {
                    bestToken = Math.Max(bestToken, 0.68);
                }

                var dist = ComputeLevenshteinDistance(qTok, nTok);
                var maxLen = Math.Max(qTok.Length, nTok.Length);
                var levSim = maxLen == 0 ? 0 : 1.0 - (dist / (double)maxLen);
                var triSim = ComputeTrigramSimilarity(qTok, nTok);

                if (dist <= 2 && maxLen >= 4)
                {
                    bestToken = Math.Max(bestToken, Math.Max(levSim, triSim) * 0.75);
                }
                else
                {
                    bestToken = Math.Max(bestToken, triSim * 0.65);
                }
            }

            if (bestToken < 0.35)
            {
                return 0;
            }

            total += bestToken;
        }

        return total / queryTokens.Length;
    }

    private static string NormalizeToAsciiLower(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        var formD = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return NonAlphanumericRegex().Replace(sb.ToString(), string.Empty);
    }
}

