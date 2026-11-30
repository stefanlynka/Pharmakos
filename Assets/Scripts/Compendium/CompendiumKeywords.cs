using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// The compendium's keyword glossary, read from the same reminder text the in-game hover popups use
/// (<see cref="StaticEffectReminders"/>), so a reworded keyword updates both places.
/// </summary>
public static class CompendiumKeywords
{
    public struct Entry
    {
        public string Name;
        public string Description;
    }

    static readonly Regex Reminder = new Regex(@"^\s*<b>(.*?)</b>\s*(.*)$", RegexOptions.Singleline);

    public static IEnumerable<Entry> Entries()
    {
        foreach (string reminder in StaticEffectReminders.AllReminders())
        {
            Match match = Reminder.Match(reminder);
            if (match.Success)
                yield return new Entry { Name = match.Groups[1].Value, Description = match.Groups[2].Value.Trim() };
            else
                yield return new Entry { Name = reminder, Description = "" };
        }
    }
}
