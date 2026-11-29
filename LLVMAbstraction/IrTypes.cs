namespace LLVMAbstraction;

record IrType(string Name)
{
    public static readonly IrType Void = new("void");
    public static readonly IrType Bool = new("i1");

    public static readonly IrType Int8 = new("i8");
    public static readonly IrType Int16 = new("i16");
    public static readonly IrType Int32 = new("i32");
    public static readonly IrType Int64 = new("i64");

    public static readonly IrType Float32 = new("float");
    public static readonly IrType Float64 = new("double");

    public static readonly IrType Pointer = new("ptr");

    public override string ToString()
        => Name;
}