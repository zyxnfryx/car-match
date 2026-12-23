using System;

namespace CarMatch
{
    // Calm adult confirmation for privacy, restore, and other settings that leave
    // the play session. Hold, then a birth year. No lockout: a missed try can be
    // repeated, and Cancel always leaves the gate.
    public static class ParentalGate
    {
        public const float HoldSeconds = 3f;
        public const int AdultAge = 18;
        public const int MaxAge = 120;

        public const string Title = "Confirm to continue";
        public const string HoldPrompt = "Hold the button for three seconds.";
        public const string HoldButton = "Hold to Confirm";
        public const string YearPrompt = "Enter the year you were born.";
        public const string YearPlaceholder = "Year";
        public const string ContinueButton = "Continue";
        public const string CancelButton = "Cancel";
        public const string HoldIncomplete = "Keep holding until the bar fills.";
        public const string YearRejected = "That year does not confirm an adult. Try again.";
        public const string PrivacyTitle = "Privacy Policy";
        public const string RestoreTitle = "Restore Purchases";
        public const string PrivacyBody =
            "Lot Loop keeps progress, coins, and settings on this device. " +
            "A rewarded video may play when you choose Watch. " +
            "The game does not ask for a name, email, or precise location.";
        public const string RestoreOwned = "Purchases restored.";
        public const string RestoreNone = "No previous purchases were found.";
        public const string PrivacyButton = "Privacy Policy";
        public const string RestoreButton = "Restore Purchases";

        public enum Step
        {
            Hold,
            Year,
            Passed
        }

        public static bool HoldComplete(float heldSeconds)
        {
            return heldSeconds + 0.0001f >= HoldSeconds;
        }

        public static bool TryParseYear(string text, out int year)
        {
            year = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string trimmed = text.Trim();
            if (trimmed.Length != 4) return false;
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (trimmed[i] < '0' || trimmed[i] > '9') return false;
            }
            year = (trimmed[0] - '0') * 1000 + (trimmed[1] - '0') * 100
                + (trimmed[2] - '0') * 10 + (trimmed[3] - '0');
            return true;
        }

        public static bool IsAdultYear(int year, int currentYear)
        {
            if (currentYear < 2000 || currentYear > 2100) return false;
            int age = currentYear - year;
            return age >= AdultAge && age <= MaxAge;
        }

        public static bool AcceptYear(string text, int currentYear)
        {
            int year;
            if (!TryParseYear(text, out year)) return false;
            return IsAdultYear(year, currentYear);
        }

        public static bool ChildYearRejected(string text, int currentYear)
        {
            int year;
            if (!TryParseYear(text, out year)) return true;
            int age = currentYear - year;
            return age < AdultAge;
        }

        public static string[] UserFacingCopy()
        {
            return new[]
            {
                Title, HoldPrompt, HoldButton, YearPrompt, YearPlaceholder,
                ContinueButton, CancelButton, HoldIncomplete, YearRejected,
                PrivacyTitle, RestoreTitle, PrivacyBody, RestoreOwned, RestoreNone,
                PrivacyButton, RestoreButton
            };
        }
    }
}
