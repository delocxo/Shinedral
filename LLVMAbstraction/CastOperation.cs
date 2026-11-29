namespace LLVMAbstraction;

record CastOperation(string operation)
{
    public override string ToString()
        => operation;
}

static class CastOperations
{
    public static readonly CastOperation Truncate = new("trunc");

    public static readonly CastOperation SignExtend = new("sext");
    public static readonly CastOperation ZeroExtend = new("zext");

    public static readonly CastOperation SignedToFloat = new("sitofp");
    public static readonly CastOperation UnsignedToFloat = new("uitofp");

    public static readonly CastOperation FloatToSigned = new("fptosi");
    public static readonly CastOperation FloatToUnsigned = new("fptoui");

    public static readonly CastOperation FloatExtend = new("fpext");
    public static readonly CastOperation FloatTruncate = new("fptrunc");

    public static readonly CastOperation PointerToInt = new("ptrtoint");
    public static readonly CastOperation IntToPointer = new("inttoptr");

    public static readonly CastOperation BitCast = new("bitcast");
}