namespace Meowtine.UI;

public static class Text
{
    // Screen readers need the words "true" and "false".
    public static string YesNo(bool value) => value ? "true" : "false";

    // 8:00 AM, the same everywhere in the app.
    public static string Clock(TimeOnly time) => time.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);

    // Plural(1, "habit") is "1 habit". Plural(2, "habit") is "2 habits".
    public static string Plural(int count, string word) => $"{count} {word}{(count == 1 ? "" : "s")}";
}
