using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace CarMatch
{
    // Dec 9 copy rule: player-facing lines stay calm and adult. No belittling
    // kid language and no easy-math parental gates.
    public static class CopyAudit
    {
        public static readonly string[] BannedPhrases =
        {
            "grown-up",
            "grown up",
            "grownup",
            "ask a grown",
            "ask your parent",
            "ask your mom",
            "ask your dad",
            "mom or dad",
            "mommy",
            "daddy",
            "for kids",
            "hey kids",
            "kiddo",
            "kiddie",
            "kiddies",
            "little one",
            "little ones"
        };

        static readonly Regex EasyMath = new Regex(
            @"\b\d{1,2}\s*[\+x×]\s*\d{1,2}\b",
            RegexOptions.CultureInvariant);

        static readonly Regex MathPrompt = new Regex(
            @"\b(what is|what's|solve|how much is)\b.{0,24}\d",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool ContainsBannedPhrase(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string low = text.ToLowerInvariant();
            for (int i = 0; i < BannedPhrases.Length; i++)
            {
                if (low.IndexOf(BannedPhrases[i], StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
        }

        public static bool LooksLikeEasyMathGate(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (EasyMath.IsMatch(text)) return true;
            if (MathPrompt.IsMatch(text)) return true;
            return false;
        }

        public static List<string> ExtractQuotedStrings(string source)
        {
            var found = new List<string>();
            if (string.IsNullOrEmpty(source)) return found;
            var sb = new StringBuilder();
            bool inString = false;
            bool escape = false;
            bool inLineComment = false;
            bool inBlockComment = false;
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                char n = i + 1 < source.Length ? source[i + 1] : '\0';
                if (inLineComment)
                {
                    if (c == '\n') inLineComment = false;
                    continue;
                }
                if (inBlockComment)
                {
                    if (c == '*' && n == '/')
                    {
                        inBlockComment = false;
                        i++;
                    }
                    continue;
                }
                if (!inString)
                {
                    if (c == '/' && n == '/')
                    {
                        inLineComment = true;
                        i++;
                        continue;
                    }
                    if (c == '/' && n == '*')
                    {
                        inBlockComment = true;
                        i++;
                        continue;
                    }
                    if (c == '"')
                    {
                        inString = true;
                        sb.Length = 0;
                    }
                    continue;
                }
                if (escape)
                {
                    sb.Append(c);
                    escape = false;
                    continue;
                }
                if (c == '\\')
                {
                    escape = true;
                    continue;
                }
                if (c == '"')
                {
                    inString = false;
                    found.Add(sb.ToString());
                    continue;
                }
                sb.Append(c);
            }
            return found;
        }

        public static List<string> HitsIn(string text)
        {
            var hits = new List<string>();
            if (ContainsBannedPhrase(text)) hits.Add("banned phrase: " + text);
            if (LooksLikeEasyMathGate(text)) hits.Add("easy-math gate: " + text);
            return hits;
        }
    }
}
