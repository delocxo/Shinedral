namespace LLVMAbstraction;

record ICmpPredicate(string predicate)
{
    public override string ToString()
        => predicate;
}

static class ICmpPredicates
{
    public static readonly ICmpPredicate Equal = new("eq");
    public static readonly ICmpPredicate NotEqual = new("ne");

    public static readonly ICmpPredicate SignedGreaterThan = new("sgt");
    public static readonly ICmpPredicate UnsignedGreaterThan = new("ugt");

    public static readonly ICmpPredicate SignedGreaterEquals = new("sge");
    public static readonly ICmpPredicate UnsignedGreaterEquals = new("uge");

    public static readonly ICmpPredicate SignedLessThan = new("slt");
    public static readonly ICmpPredicate UnsignedLessThan = new("ult");

    public static readonly ICmpPredicate SignedLessEquals = new("sle");
    public static readonly ICmpPredicate UnsignedLessEquals = new("ule");
}