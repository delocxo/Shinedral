namespace LLVMAbstraction;

record Initializer(string Name)
{
    public override string ToString()
        => Name;
}

static class Initializers
{
    public static readonly Initializer ZeroInitializer = new("zeroinitializer");
    public static readonly Initializer Undefined = new("undef");
    public static readonly Initializer Poison = new("poison");
    public static readonly Initializer Null = new("null");
}