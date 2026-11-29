namespace LLVMAbstraction;

record IrFunction(string Name, IrType ReturnType, IrValue[] Parameters, bool IsVariadic = false)
{
    public IrValue GetArgument(int index)
    {
        if (index < 0 || index >= Parameters.Length)
            throw new IndexOutOfRangeException("Parameter index out of range");
        return Parameters[index];
    }
}
