namespace LLVMAbstraction;

record IrLabel(string Name)
{
    public override string ToString()
        => Name;
};