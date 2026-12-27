namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>A number, or a placeholder such as <c>${fx.tpLine}</c> that becomes one when the call is sent.</summary>
internal readonly struct Number
{
    private Number(object value) => Value = value;

    public object Value { get; }

    public static implicit operator Number(int value) => new(value);

    public static implicit operator Number(long value) => new(value);

    public static implicit operator Number(double value) => new(value);

    public static implicit operator Number(string placeholder) => new(placeholder);
}
