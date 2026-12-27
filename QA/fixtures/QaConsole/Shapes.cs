namespace QaConsole;

public interface /*QA:interfaceLine,interfaceColumn*/IShape
{
    double Area();
}

public sealed class Circle(double radius) : IShape
{
    public double Area() => Math.PI * radius * radius;
}

public sealed class Square(double side) : IShape
{
    public double Area() => side * side;
}
