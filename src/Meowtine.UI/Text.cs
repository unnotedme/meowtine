namespace Meowtine.UI;

public static class Text
{
    // Screen readers need the words "true" and "false".
    public static string YesNo(bool value) => value ? "true" : "false";

    // Plural(1, "habit") is "1 habit". Plural(2, "habit") is "2 habits".
    public static string Plural(int count, string word) => $"{count} {word}{(count == 1 ? "" : "s")}";
}
