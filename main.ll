target triple = "x86_64-w64-windows-gnu"
declare void @llvm.va_start.p0(ptr)
declare void @llvm.va_end.p0(ptr)
declare i32 @puts(ptr)

define i32 @main() {
entry:
    %t0 = alloca i32
    %t1 = alloca i64
    store i32 100, ptr %t0
    %t2 = load i32, ptr %t0
    %t3 = sext i32 %t2 to i64
    store i64 %t3, ptr %t1
    ret i32 0
}

