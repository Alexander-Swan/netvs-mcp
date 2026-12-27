// FX-CPP: native C++ target. Used for language detection, the native build path and native-debugging limits.
#include <cstdio>

static int Twice(int value)
{
    return value * 2;
}

int main()
{
    int total = 0;
    for (int i = 0; i < 5; ++i)
    {
        total += Twice(i); // QA:cppLine
    }
    std::printf("total=%d\n", total);
    return 0;
}
