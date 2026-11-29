target triple = "x86_64-w64-windows-gnu"
declare void @llvm.va_start.p0(ptr)
declare void @llvm.va_end.p0(ptr)
declare i32 @puts(ptr)
declare ptr @malloc(i64)
declare void @free(ptr)
declare ptr @memcpy(ptr, ptr, i64)
%Point = type { i32, i32 }
    @.str0 = private constant [10 x i8] c"Shinedral\00"
    @.str1 = private constant [26 x i8] c"All unerase tests passed!\00"

define i32 @twice(i32 %p0) {
entry:
    %t0 = alloca i32
    store i32 %p0, ptr %t0
    %t1 = load i32, ptr %t0
    %t2 = mul i32 %t1, 2
    ret i32 %t2
}
define i32 @read(ptr %p0) {
entry:
    %t3 = alloca ptr
    store ptr %p0, ptr %t3
    %t4 = load ptr, ptr %t3
    %t5 = load i32, ptr %t4
    ret i32 %t5
}
define i32 @main() {
entry:
    %t6 = alloca i32
    %t9 = alloca double
    %t12 = alloca i1
    %t16 = alloca i32
    %t19 = alloca i32
    %t20 = alloca ptr
    %t22 = alloca i32
    %t27 = alloca ptr
    %t28 = alloca ptr
    %t33 = alloca ptr
    %t34 = alloca ptr
    %t38 = alloca %Point
    %t41 = alloca %Point
    %t49 = alloca ptr
    %t50 = alloca ptr
    %t55 = alloca ptr
    %t64 = alloca %Point
    %t68 = alloca %Point
    store i32 42, ptr %t6
    %t7 = load i32, ptr %t6
    %t8 = icmp ne i32 %t7, 42
    br i1 %t8, label %b1, label %b0
b1:
    ret i32 1
b0:
    store double 0x40091EB851EB851F, ptr %t9
    %t10 = load double, ptr %t9
    %t11 = fcmp une double %t10, 0x40091EB851EB851F
    br i1 %t11, label %b3, label %b2
b3:
    ret i32 2
b2:
    store i1 true, ptr %t12
    %t13 = load i1, ptr %t12
    %t14 = xor i1 %t13, -1
    br i1 %t14, label %b5, label %b4
b5:
    ret i32 3
b4:
    %t15 = add i32 20, 22
    store i32 %t15, ptr %t16
    %t17 = call i32 @read(ptr %t16)
    %t18 = icmp ne i32 %t17, 42
    br i1 %t18, label %b7, label %b6
b7:
    ret i32 4
b6:
    store i32 42, ptr %t19
    %t21 = load i32, ptr %t19
    store i32 %t21, ptr %t22
    store ptr %t22, ptr %t20
    store i32 100, ptr %t19
    %t23 = load i32, ptr %t19
    %t24 = load ptr, ptr %t20
    %t25 = load i32, ptr %t24
    %t26 = icmp ne i32 %t25, 42
    br i1 %t26, label %b9, label %b8
b9:
    ret i32 5
b8:
    store ptr %t19, ptr %t28
    %t29 = load ptr, ptr %t28
    store ptr %t29, ptr %t27
    %t30 = load ptr, ptr %t27
    store i32 200, ptr %t30
    %t31 = load i32, ptr %t19
    %t32 = icmp ne i32 %t31, 200
    br i1 %t32, label %b11, label %b10
b11:
    ret i32 6
b10:
    store ptr @.str0, ptr %t34
    %t35 = load ptr, ptr %t34
    store ptr %t35, ptr %t33
    %t36 = load ptr, ptr %t33
    %t37 = call i32 @puts(ptr %t36)
    %t39 = insertvalue %Point zeroinitializer, i32 10, 0
    %t40 = insertvalue %Point %t39, i32 32, 1
    store %Point %t40, ptr %t41
    %t42 = load %Point, ptr %t41
    store %Point %t42, ptr %t38
    %t43 = getelementptr %Point, ptr %t38, i32 0, i32 0
    %t44 = load i32, ptr %t43
    %t45 = getelementptr %Point, ptr %t38, i32 0, i32 1
    %t46 = load i32, ptr %t45
    %t47 = add i32 %t44, %t46
    %t48 = icmp ne i32 %t47, 42
    br i1 %t48, label %b13, label %b12
b13:
    ret i32 7
b12:
    store ptr @twice, ptr %t50
    %t51 = load ptr, ptr %t50
    store ptr %t51, ptr %t49
    %t52 = load ptr, ptr %t49
    %t53 = call i32 %t52(i32 21)
    %t54 = icmp ne i32 %t53, 42
    br i1 %t54, label %b15, label %b14
b15:
    ret i32 8
b14:
    %t56 = getelementptr %Point, ptr null, i64 1
    %t57 = ptrtoint ptr %t56 to i64
    %t58 = call ptr @malloc(i64 %t57)
    store ptr %t58, ptr %t55
    %t59 = load ptr, ptr %t55
    %t60 = icmp eq ptr %t59, null
    br i1 %t60, label %b17, label %b16
b17:
    ret i32 9
b16:
    %t61 = load ptr, ptr %t55
    %t62 = insertvalue %Point zeroinitializer, i32 20, 0
    %t63 = insertvalue %Point %t62, i32 22, 1
    store %Point %t63, ptr %t64
    %t65 = getelementptr %Point, ptr null, i64 1
    %t66 = ptrtoint ptr %t65 to i64
    %t67 = call ptr @memcpy(ptr %t61, ptr %t64, i64 %t66)
    %t69 = load ptr, ptr %t55
    %t70 = load %Point, ptr %t69
    store %Point %t70, ptr %t68
    %t71 = load ptr, ptr %t55
    call void @free(ptr %t71)
    %t72 = getelementptr %Point, ptr %t68, i32 0, i32 0
    %t73 = load i32, ptr %t72
    %t74 = getelementptr %Point, ptr %t68, i32 0, i32 1
    %t75 = load i32, ptr %t74
    %t76 = add i32 %t73, %t75
    %t77 = icmp ne i32 %t76, 42
    br i1 %t77, label %b19, label %b18
b19:
    ret i32 10
b18:
    %t78 = call i32 @puts(ptr @.str1)
    ret i32 42
}

