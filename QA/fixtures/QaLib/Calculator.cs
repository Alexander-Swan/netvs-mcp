namespace QaLib;

// FX-TESTS coverage target: Add and Concat are covered by QaTests; Unused never runs.
public static class Calculator
{
    public static int Add(int a, int b) => a + b; // QA:coveredLine

    public static string Concat(string a, string b) => a + b;

    public static int Unused(int a) // QA:uncoveredLine
    {
        if (a > 0)
        {
            return a * 3;
        }

        return -a;
    }
}
