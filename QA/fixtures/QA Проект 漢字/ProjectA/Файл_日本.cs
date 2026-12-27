namespace ProjectA;

// FX-PATHS unicodeFile: non-ASCII file name inside a non-ASCII folder.
public static class Unicode
{
    public static string Text(int i)
    {
        var text = "Привет 日本語 " + i;
        return text; // QA:tpLine
    }
}
