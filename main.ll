target triple = "x86_64-w64-windows-gnu"
declare void @llvm.va_start.p0(ptr)
declare void @llvm.va_end.p0(ptr)
declare ptr @malloc(i64)
declare ptr @calloc(i64, i64)
declare ptr @realloc(ptr, i64)
declare void @free(ptr)
declare ptr @memcpy(ptr, ptr, i64)
declare ptr @memmove(ptr, ptr, i64)
declare ptr @memset(ptr, i32, i64)
declare i32 @memcmp(ptr, ptr, i64)
declare ptr @memchr(ptr, i32, i64)
declare i32 @printf(ptr, ...)
%Array = type { ptr, i64, i64, i64 }
    @.str0 = private constant [3 x i8] c"%d\00"

define ptr @arrayCreate(i64 %p0) {
entry:
    %t0 = alloca i64
    %t1 = alloca i64
    %t2 = alloca ptr
    %t16 = alloca ptr
    store i64 %p0, ptr %t0
    store i64 2, ptr %t1
    %t3 = getelementptr %Array, ptr null, i64 1
    %t4 = ptrtoint ptr %t3 to i64
    %t5 = call ptr @malloc(i64 %t4)
    store ptr %t5, ptr %t2
    %t6 = load ptr, ptr %t2
    %t7 = icmp eq ptr %t6, null
    br i1 %t7, label %b1, label %b0
b1:
    ret ptr null
b0:
    %t8 = load ptr, ptr %t2
    %t9 = getelementptr %Array, ptr %t8, i32 0, i32 3
    %t10 = load i64, ptr %t0
    store i64 %t10, ptr %t9
    %t11 = load ptr, ptr %t2
    %t12 = getelementptr %Array, ptr %t11, i32 0, i32 1
    store i64 0, ptr %t12
    %t13 = load ptr, ptr %t2
    %t14 = getelementptr %Array, ptr %t13, i32 0, i32 2
    %t15 = load i64, ptr %t1
    store i64 %t15, ptr %t14
    %t17 = load i64, ptr %t0
    %t18 = load i64, ptr %t1
    %t19 = mul i64 %t17, %t18
    %t20 = call ptr @malloc(i64 %t19)
    store ptr %t20, ptr %t16
    %t21 = load ptr, ptr %t16
    %t22 = icmp eq ptr %t21, null
    br i1 %t22, label %b3, label %b2
b3:
    %t23 = load ptr, ptr %t2
    call void @free(ptr %t23)
    ret ptr null
b2:
    %t24 = load ptr, ptr %t2
    %t25 = getelementptr %Array, ptr %t24, i32 0, i32 0
    %t26 = load ptr, ptr %t16
    store ptr %t26, ptr %t25
    %t27 = load ptr, ptr %t2
    ret ptr %t27
}
define i1 @arrayAdd(ptr %p0, ptr %p1) {
entry:
    %t28 = alloca ptr
    %t29 = alloca ptr
    %t33 = alloca ptr
    store ptr %p0, ptr %t28
    store ptr %p1, ptr %t29
    %t30 = load ptr, ptr %t28
    %t31 = call i1 @arrayEnsureSize(ptr %t30)
    %t32 = xor i1 %t31, -1
    br i1 %t32, label %b5, label %b4
b5:
    ret i1 false
b4:
    %t34 = load ptr, ptr %t28
    %t35 = load ptr, ptr %t28
    %t36 = getelementptr %Array, ptr %t35, i32 0, i32 1
    %t37 = load i64, ptr %t36
    %t38 = call ptr @arrayGetDestAddress(ptr %t34, i64 %t37)
    store ptr %t38, ptr %t33
    %t39 = load ptr, ptr %t33
    %t40 = load ptr, ptr %t29
    %t41 = load ptr, ptr %t28
    %t42 = getelementptr %Array, ptr %t41, i32 0, i32 3
    %t43 = load i64, ptr %t42
    %t44 = call ptr @memcpy(ptr %t39, ptr %t40, i64 %t43)
    %t45 = load ptr, ptr %t28
    %t46 = getelementptr %Array, ptr %t45, i32 0, i32 1
    %t47 = load ptr, ptr %t28
    %t48 = getelementptr %Array, ptr %t47, i32 0, i32 1
    %t49 = load i64, ptr %t48
    %t50 = add i64 %t49, 1
    store i64 %t50, ptr %t46
    ret i1 true
}
define ptr @arrayGet(ptr %p0, i64 %p1) {
entry:
    %t51 = alloca ptr
    %t52 = alloca i64
    %t58 = alloca ptr
    store ptr %p0, ptr %t51
    store i64 %p1, ptr %t52
    %t53 = load i64, ptr %t52
    %t54 = load ptr, ptr %t51
    %t55 = getelementptr %Array, ptr %t54, i32 0, i32 1
    %t56 = load i64, ptr %t55
    %t57 = icmp uge i64 %t53, %t56
    br i1 %t57, label %b7, label %b6
b7:
    ret ptr null
b6:
    %t59 = load ptr, ptr %t51
    %t60 = load i64, ptr %t52
    %t61 = call ptr @arrayGetDestAddress(ptr %t59, i64 %t60)
    store ptr %t61, ptr %t58
    %t62 = load ptr, ptr %t58
    ret ptr %t62
}
define ptr @arrayGetDestAddress(ptr %p0, i64 %p1) {
entry:
    %t63 = alloca ptr
    %t64 = alloca i64
    %t65 = alloca ptr
    %t69 = alloca i64
    %t75 = alloca ptr
    store ptr %p0, ptr %t63
    store i64 %p1, ptr %t64
    %t66 = load ptr, ptr %t63
    %t67 = getelementptr %Array, ptr %t66, i32 0, i32 0
    %t68 = load ptr, ptr %t67
    store ptr %t68, ptr %t65
    %t70 = load i64, ptr %t64
    %t71 = load ptr, ptr %t63
    %t72 = getelementptr %Array, ptr %t71, i32 0, i32 3
    %t73 = load i64, ptr %t72
    %t74 = mul i64 %t70, %t73
    store i64 %t74, ptr %t69
    %t76 = load ptr, ptr %t65
    %t77 = load i64, ptr %t69
    %t78 = getelementptr i8, ptr %t76, i64 %t77
    store ptr %t78, ptr %t75
    %t79 = load ptr, ptr %t75
    ret ptr %t79
}
define i1 @arrayEnsureSize(ptr %p0) {
entry:
    %t80 = alloca ptr
    %t88 = alloca i64
    %t93 = alloca ptr
    store ptr %p0, ptr %t80
    %t81 = load ptr, ptr %t80
    %t82 = getelementptr %Array, ptr %t81, i32 0, i32 1
    %t83 = load i64, ptr %t82
    %t84 = load ptr, ptr %t80
    %t85 = getelementptr %Array, ptr %t84, i32 0, i32 2
    %t86 = load i64, ptr %t85
    %t87 = icmp uge i64 %t83, %t86
    br i1 %t87, label %b9, label %b8
b9:
    %t89 = load ptr, ptr %t80
    %t90 = getelementptr %Array, ptr %t89, i32 0, i32 2
    %t91 = load i64, ptr %t90
    %t92 = mul i64 %t91, 2
    store i64 %t92, ptr %t88
    %t94 = load ptr, ptr %t80
    %t95 = getelementptr %Array, ptr %t94, i32 0, i32 0
    %t96 = load ptr, ptr %t95
    %t97 = load i64, ptr %t88
    %t98 = load ptr, ptr %t80
    %t99 = getelementptr %Array, ptr %t98, i32 0, i32 3
    %t100 = load i64, ptr %t99
    %t101 = mul i64 %t97, %t100
    %t102 = call ptr @realloc(ptr %t96, i64 %t101)
    store ptr %t102, ptr %t93
    %t103 = load ptr, ptr %t93
    %t104 = icmp eq ptr %t103, null
    br i1 %t104, label %b11, label %b10
b11:
    ret i1 false
b10:
    %t105 = load ptr, ptr %t80
    %t106 = getelementptr %Array, ptr %t105, i32 0, i32 2
    %t107 = load i64, ptr %t88
    store i64 %t107, ptr %t106
    %t108 = load ptr, ptr %t80
    %t109 = getelementptr %Array, ptr %t108, i32 0, i32 0
    %t110 = load ptr, ptr %t93
    store ptr %t110, ptr %t109
    br label %b8
b8:
    ret i1 true
}
define void @arrayDestroy(ptr %p0) {
entry:
    %t111 = alloca ptr
    store ptr %p0, ptr %t111
    %t112 = load ptr, ptr %t111
    %t113 = getelementptr %Array, ptr %t112, i32 0, i32 0
    %t114 = load ptr, ptr %t113
    call void @free(ptr %t114)
    %t115 = load ptr, ptr %t111
    call void @free(ptr %t115)
    ret void
}
define i32 @main() {
entry:
    %t116 = alloca ptr
    %t121 = alloca i32
    %t123 = alloca i64
    %t117 = getelementptr i32, ptr null, i64 1
    %t118 = ptrtoint ptr %t117 to i64
    %t119 = call ptr @arrayCreate(i64 %t118)
    store ptr %t119, ptr %t116
    %t120 = load ptr, ptr %t116
    store i32 100, ptr %t121
    %t122 = call i1 @arrayAdd(ptr %t120, ptr %t121)
    store i64 0, ptr %t123
    br label %b14
b14:
    %t124 = load i64, ptr %t123
    %t125 = load ptr, ptr %t116
    %t126 = getelementptr %Array, ptr %t125, i32 0, i32 1
    %t127 = load i64, ptr %t126
    %t128 = icmp ult i64 %t124, %t127
    br i1 %t128, label %b12, label %b13
b12:
    %t129 = load ptr, ptr %t116
    %t130 = load i64, ptr %t123
    %t131 = call ptr @arrayGet(ptr %t129, i64 %t130)
    %t132 = load i32, ptr %t131
    %t133 = call i32(ptr, ...)@printf(ptr @.str0, i32 %t132)
    br label %b15
b15:
    %t134 = load i64, ptr %t123
    %t135 = add i64 %t134, 1
    store i64 %t135, ptr %t123
    %t136 = load i64, ptr %t123
    br label %b14
b13:
    %t137 = load ptr, ptr %t116
    call void @arrayDestroy(ptr %t137)
    ret i32 0
}

