namespace LLVMAbstraction;

record FCmpPredicate(string predicate)
{
    public override string ToString()
        => predicate;
}

static class FCmpPredicates
{
    public static readonly FCmpPredicate Equal = new("oeq");
    public static readonly FCmpPredicate NotEqual = new("une");

    public static readonly FCmpPredicate GreaterThan = new("ogt");
    public static readonly FCmpPredicate GreaterEquals = new("oge");

    public static readonly FCmpPredicate LessThan = new("olt");
    public static readonly FCmpPredicate LessEquals = new("ole");
}