using System;
using System.Globalization;

namespace ComboAdventure
{
    // Public challenge parameters only. No player identifier, entitlement or run ID in the link.
    internal sealed class SocialChallenge
    {
        public const string Prefix = "combo-adventure://challenge/v1/";
        public readonly int Stage, Score;
        public readonly string Day;
        public string Link => Prefix + (Stage + 1).ToString(CultureInfo.InvariantCulture) + "/" +
            Score.ToString(CultureInfo.InvariantCulture) + (Day.Length == 0 ? "" : "/" + Day);

        public SocialChallenge(int stage, int score, string day)
        {
            Stage = stage;
            Score = score;
            Day = day ?? "";
        }
    }

    internal static class SocialChallengeExtensions
    {
        public static bool TryReadChallenge(this string text, out SocialChallenge challenge, bool fromClipboard = false)
        {
            challenge = null;
            if (string.IsNullOrEmpty(text) || text.Length > 512) return false;
            // Copied text contains a human-readable summary followed by a link on its own line.
            if (fromClipboard)
            {
                text = text.Trim();
                int index = text.LastIndexOf('\n');
                if (index >= 0) text = text.Substring(index + 1);
            }
            if (!text.StartsWith(SocialChallenge.Prefix, StringComparison.Ordinal)) return false;
            var fields = text.Substring(SocialChallenge.Prefix.Length).Split('/');
            var culture = CultureInfo.InvariantCulture;
            if ((fields.Length != 2 && fields.Length != 3) ||
                !int.TryParse(fields[0], NumberStyles.None, culture, out int stage) || stage < 1 || stage > 3 ||
                !int.TryParse(fields[1], NumberStyles.None, culture, out int score) || score < 0 || score > 99999999) return false;
            string day = fields.Length == 3 ? fields[2] : "";
            if (fields.Length == 3 && !DateTime.TryParseExact(day, "yyyy-MM-dd", culture, DateTimeStyles.None, out _))
                return false;
            var candidate = new SocialChallenge(stage - 1, score, day);
            if (candidate.Link != text) return false;
            challenge = candidate;
            return true;
        }
    }
}
