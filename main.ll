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
%Array = type { ptr, i64, i64, i64, ptr }
    @.str0 = private constant [4 x i8] c"%d\0A\00"

define ptr @arrayCreate(i64 %p0, ptr %p1) {
entry:
    %t0 = alloca i64
    %t1 = alloca ptr
    %t2 = alloca i64
    %t3 = alloca ptr
    %t20 = alloca ptr
    store i64 %p0, ptr %t0
    store ptr %p1, ptr %t1
    store i64 2, ptr %t2
    %t4 = getelementptr %Array, ptr null, i64 1
    %t5 = ptrtoint ptr %t4 to i64
    %t6 = call ptr @malloc(i64 %t5)
    store ptr %t6, ptr %t3
    %t7 = load ptr, ptr %t3
    %t8 = icmp eq ptr %t7, null
    br i1 %t8, label %b1, label %b0
b1:
    ret ptr null
b0:
    %t9 = load ptr, ptr %t3
    %t10 = getelementptr %Array, ptr %t9, i32 0, i32 3
    %t11 = load i64, ptr %t0
    store i64 %t11, ptr %t10
    %t12 = load ptr, ptr %t3
    %t13 = getelementptr %Array, ptr %t12, i32 0, i32 1
    store i64 0, ptr %t13
    %t14 = load ptr, ptr %t3
    %t15 = getelementptr %Array, ptr %t14, i32 0, i32 2
    %t16 = load i64, ptr %t2
    store i64 %t16, ptr %t15
    %t17 = load ptr, ptr %t3
    %t18 = getelementptr %Array, ptr %t17, i32 0, i32 4
    %t19 = load ptr, ptr %t1
    store ptr %t19, ptr %t18
    %t21 = load i64, ptr %t0
    %t22 = load i64, ptr %t2
    %t23 = mul i64 %t21, %t22
    %t24 = call ptr @malloc(i64 %t23)
    store ptr %t24, ptr %t20
    %t25 = load ptr, ptr %t20
    %t26 = icmp eq ptr %t25, null
    br i1 %t26, label %b3, label %b2
b3:
    %t27 = load ptr, ptr %t3
    call void @free(ptr %t27)
    ret ptr null
b2:
    %t28 = load ptr, ptr %t3
    %t29 = getelementptr %Array, ptr %t28, i32 0, i32 0
    %t30 = load ptr, ptr %t20
    store ptr %t30, ptr %t29
    %t31 = load ptr, ptr %t3
    ret ptr %t31
}
define i1 @arrayAdd(ptr %p0, ptr %p1) {
entry:
    %t32 = alloca ptr
    %t33 = alloca ptr
    %t37 = alloca ptr
    store ptr %p0, ptr %t32
    store ptr %p1, ptr %t33
    %t34 = load ptr, ptr %t32
    %t35 = call i1 @arrayEnsureSize(ptr %t34)
    %t36 = xor i1 %t35, -1
    br i1 %t36, label %b5, label %b4
b5:
    ret i1 false
b4:
    %t38 = load ptr, ptr %t32
    %t39 = load ptr, ptr %t32
    %t40 = getelementptr %Array, ptr %t39, i32 0, i32 1
    %t41 = load i64, ptr %t40
    %t42 = call ptr @arrayGetDestAddress(ptr %t38, i64 %t41)
    store ptr %t42, ptr %t37
    %t43 = load ptr, ptr %t37
    %t44 = load ptr, ptr %t33
    %t45 = load ptr, ptr %t32
    %t46 = getelementptr %Array, ptr %t45, i32 0, i32 3
    %t47 = load i64, ptr %t46
    %t48 = call ptr @memcpy(ptr %t43, ptr %t44, i64 %t47)
    %t49 = load ptr, ptr %t32
    %t50 = getelementptr %Array, ptr %t49, i32 0, i32 1
    %t51 = load ptr, ptr %t32
    %t52 = getelementptr %Array, ptr %t51, i32 0, i32 1
    %t53 = load i64, ptr %t52
    %t54 = add i64 %t53, 1
    store i64 %t54, ptr %t50
    ret i1 true
}
define ptr @arrayGet(ptr %p0, i64 %p1) {
entry:
    %t55 = alloca ptr
    %t56 = alloca i64
    %t62 = alloca ptr
    store ptr %p0, ptr %t55
    store i64 %p1, ptr %t56
    %t57 = load i64, ptr %t56
    %t58 = load ptr, ptr %t55
    %t59 = getelementptr %Array, ptr %t58, i32 0, i32 1
    %t60 = load i64, ptr %t59
    %t61 = icmp uge i64 %t57, %t60
    br i1 %t61, label %b7, label %b6
b7:
    ret ptr null
b6:
    %t63 = load ptr, ptr %t55
    %t64 = load i64, ptr %t56
    %t65 = call ptr @arrayGetDestAddress(ptr %t63, i64 %t64)
    store ptr %t65, ptr %t62
    %t66 = load ptr, ptr %t62
    ret ptr %t66
}
define i1 @arraySet(ptr %p0, i64 %p1, ptr %p2) {
entry:
    %t67 = alloca ptr
    %t68 = alloca i64
    %t69 = alloca ptr
    %t75 = alloca ptr
    store ptr %p0, ptr %t67
    store i64 %p1, ptr %t68
    store ptr %p2, ptr %t69
    %t70 = load i64, ptr %t68
    %t71 = load ptr, ptr %t67
    %t72 = getelementptr %Array, ptr %t71, i32 0, i32 1
    %t73 = load i64, ptr %t72
    %t74 = icmp uge i64 %t70, %t73
    br i1 %t74, label %b9, label %b8
b9:
    ret i1 false
b8:
    %t76 = load ptr, ptr %t67
    %t77 = load i64, ptr %t68
    %t78 = call ptr @arrayGetDestAddress(ptr %t76, i64 %t77)
    store ptr %t78, ptr %t75
    %t79 = load ptr, ptr %t75
    %t80 = load ptr, ptr %t69
    %t81 = load ptr, ptr %t67
    %t82 = getelementptr %Array, ptr %t81, i32 0, i32 3
    %t83 = load i64, ptr %t82
    %t84 = call ptr @memcpy(ptr %t79, ptr %t80, i64 %t83)
    ret i1 true
}
define i64 @arrayIndexOf(ptr %p0, ptr %p1) {
entry:
    %t85 = alloca ptr
    %t86 = alloca ptr
    %t87 = alloca i64
    %t93 = alloca i1
    %t94 = alloca ptr
    %t102 = alloca i32
    store ptr %p0, ptr %t85
    store ptr %p1, ptr %t86
    store i64 0, ptr %t87
    br label %b12
b12:
    %t88 = load i64, ptr %t87
    %t89 = load ptr, ptr %t85
    %t90 = getelementptr %Array, ptr %t89, i32 0, i32 1
    %t91 = load i64, ptr %t90
    %t92 = icmp ult i64 %t88, %t91
    br i1 %t92, label %b10, label %b11
b10:
    store i1 false, ptr %t93
    %t95 = load ptr, ptr %t85
    %t96 = load i64, ptr %t87
    %t97 = call ptr @arrayGetDestAddress(ptr %t95, i64 %t96)
    store ptr %t97, ptr %t94
    %t98 = load ptr, ptr %t85
    %t99 = getelementptr %Array, ptr %t98, i32 0, i32 4
    %t100 = load ptr, ptr %t99
    %t101 = icmp eq ptr %t100, null
    br i1 %t101, label %b15, label %b16
b15:
    %t103 = load ptr, ptr %t86
    %t104 = load ptr, ptr %t94
    %t105 = load ptr, ptr %t85
    %t106 = getelementptr %Array, ptr %t105, i32 0, i32 3
    %t107 = load i64, ptr %t106
    %t108 = call i32 @memcmp(ptr %t103, ptr %t104, i64 %t107)
    store i32 %t108, ptr %t102
    %t109 = load i32, ptr %t102
    %t110 = icmp eq i32 %t109, 0
    store i1 %t110, ptr %t93
    %t111 = load i1, ptr %t93
    br label %b14
b16:
    %t112 = load ptr, ptr %t85
    %t113 = getelementptr %Array, ptr %t112, i32 0, i32 4
    %t114 = load ptr, ptr %t113
    %t115 = load ptr, ptr %t86
    %t116 = load ptr, ptr %t94
    %t117 = call i1 %t114(ptr %t115, ptr %t116)
    store i1 %t117, ptr %t93
    %t118 = load i1, ptr %t93
    br label %b14
b14:
    %t119 = load i1, ptr %t93
    br i1 %t119, label %b18, label %b17
b18:
    %t120 = load i64, ptr %t87
    ret i64 %t120
b17:
    br label %b13
b13:
    %t121 = load i64, ptr %t87
    %t122 = add i64 %t121, 1
    store i64 %t122, ptr %t87
    %t123 = load i64, ptr %t87
    br label %b12
b11:
    %t124 = sub i64 0, 1
    ret i64 %t124
}
define i1 @arrayContains(ptr %p0, ptr %p1) {
entry:
    %t125 = alloca ptr
    %t126 = alloca ptr
    store ptr %p0, ptr %t125
    store ptr %p1, ptr %t126
    %t127 = load ptr, ptr %t125
    %t128 = load ptr, ptr %t126
    %t129 = call i64 @arrayIndexOf(ptr %t127, ptr %t128)
    %t130 = sub i64 0, 1
    %t131 = icmp ne i64 %t129, %t130
    ret i1 %t131
}
define i1 @arrayRemoveAt(ptr %p0, i64 %p1) {
entry:
    %t132 = alloca ptr
    %t133 = alloca i64
    %t139 = alloca ptr
    %t143 = alloca ptr
    %t148 = alloca i64
    store ptr %p0, ptr %t132
    store i64 %p1, ptr %t133
    %t134 = load i64, ptr %t133
    %t135 = load ptr, ptr %t132
    %t136 = getelementptr %Array, ptr %t135, i32 0, i32 1
    %t137 = load i64, ptr %t136
    %t138 = icmp uge i64 %t134, %t137
    br i1 %t138, label %b20, label %b19
b20:
    ret i1 false
b19:
    %t140 = load ptr, ptr %t132
    %t141 = load i64, ptr %t133
    %t142 = call ptr @arrayGetDestAddress(ptr %t140, i64 %t141)
    store ptr %t142, ptr %t139
    %t144 = load ptr, ptr %t132
    %t145 = load i64, ptr %t133
    %t146 = add i64 %t145, 1
    %t147 = call ptr @arrayGetDestAddress(ptr %t144, i64 %t146)
    store ptr %t147, ptr %t143
    %t149 = load ptr, ptr %t132
    %t150 = getelementptr %Array, ptr %t149, i32 0, i32 1
    %t151 = load i64, ptr %t150
    %t152 = load i64, ptr %t133
    %t153 = sub i64 %t151, %t152
    %t154 = sub i64 %t153, 1
    %t155 = load ptr, ptr %t132
    %t156 = getelementptr %Array, ptr %t155, i32 0, i32 3
    %t157 = load i64, ptr %t156
    %t158 = mul i64 %t154, %t157
    store i64 %t158, ptr %t148
    %t159 = load i64, ptr %t148
    %t160 = icmp eq i64 %t159, 0
    br i1 %t160, label %b22, label %b21
b22:
    %t161 = load ptr, ptr %t132
    %t162 = getelementptr %Array, ptr %t161, i32 0, i32 1
    %t163 = load ptr, ptr %t132
    %t164 = getelementptr %Array, ptr %t163, i32 0, i32 1
    %t165 = load i64, ptr %t164
    %t166 = sub i64 %t165, 1
    store i64 %t166, ptr %t162
    ret i1 true
b21:
    %t167 = load ptr, ptr %t139
    %t168 = load ptr, ptr %t143
    %t169 = load i64, ptr %t148
    %t170 = call ptr @memmove(ptr %t167, ptr %t168, i64 %t169)
    %t171 = load ptr, ptr %t132
    %t172 = getelementptr %Array, ptr %t171, i32 0, i32 1
    %t173 = load ptr, ptr %t132
    %t174 = getelementptr %Array, ptr %t173, i32 0, i32 1
    %t175 = load i64, ptr %t174
    %t176 = sub i64 %t175, 1
    store i64 %t176, ptr %t172
    ret i1 true
}
define i1 @arrayRemove(ptr %p0, ptr %p1) {
entry:
    %t177 = alloca ptr
    %t178 = alloca ptr
    %t179 = alloca i64
    store ptr %p0, ptr %t177
    store ptr %p1, ptr %t178
    %t180 = load ptr, ptr %t177
    %t181 = load ptr, ptr %t178
    %t182 = call i64 @arrayIndexOf(ptr %t180, ptr %t181)
    store i64 %t182, ptr %t179
    %t183 = load i64, ptr %t179
    %t184 = sub i64 0, 1
    %t185 = icmp eq i64 %t183, %t184
    br i1 %t185, label %b24, label %b23
b24:
    ret i1 false
b23:
    %t186 = load ptr, ptr %t177
    %t187 = load i64, ptr %t179
    %t188 = call i1 @arrayRemoveAt(ptr %t186, i64 %t187)
    ret i1 %t188
}
define i1 @arrayReverse(ptr %p0) {
entry:
    %t189 = alloca ptr
    %t194 = alloca i64
    %t195 = alloca i64
    %t200 = alloca ptr
    store ptr %p0, ptr %t189
    %t190 = load ptr, ptr %t189
    %t191 = getelementptr %Array, ptr %t190, i32 0, i32 1
    %t192 = load i64, ptr %t191
    %t193 = icmp ult i64 %t192, 2
    br i1 %t193, label %b26, label %b25
b26:
    ret i1 true
b25:
    store i64 0, ptr %t194
    %t196 = load ptr, ptr %t189
    %t197 = getelementptr %Array, ptr %t196, i32 0, i32 1
    %t198 = load i64, ptr %t197
    %t199 = sub i64 %t198, 1
    store i64 %t199, ptr %t195
    %t201 = load ptr, ptr %t189
    %t202 = getelementptr %Array, ptr %t201, i32 0, i32 3
    %t203 = load i64, ptr %t202
    %t204 = call ptr @malloc(i64 %t203)
    store ptr %t204, ptr %t200
    %t205 = load ptr, ptr %t200
    %t206 = icmp eq ptr %t205, null
    br i1 %t206, label %b28, label %b27
b28:
    ret i1 false
b27:
    br label %b31
b31:
    %t207 = load i64, ptr %t194
    %t208 = load i64, ptr %t195
    %t209 = icmp ult i64 %t207, %t208
    br i1 %t209, label %b29, label %b30
b29:
    %t210 = load ptr, ptr %t200
    %t211 = load ptr, ptr %t189
    %t212 = load i64, ptr %t194
    %t213 = call ptr @arrayGetDestAddress(ptr %t211, i64 %t212)
    %t214 = load ptr, ptr %t189
    %t215 = getelementptr %Array, ptr %t214, i32 0, i32 3
    %t216 = load i64, ptr %t215
    %t217 = call ptr @memcpy(ptr %t210, ptr %t213, i64 %t216)
    %t218 = load ptr, ptr %t189
    %t219 = load i64, ptr %t194
    %t220 = load ptr, ptr %t189
    %t221 = load i64, ptr %t195
    %t222 = call ptr @arrayGetDestAddress(ptr %t220, i64 %t221)
    %t223 = call i1 @arraySet(ptr %t218, i64 %t219, ptr %t222)
    %t224 = load ptr, ptr %t189
    %t225 = load i64, ptr %t195
    %t226 = load ptr, ptr %t200
    %t227 = call i1 @arraySet(ptr %t224, i64 %t225, ptr %t226)
    %t228 = load i64, ptr %t194
    %t229 = add i64 %t228, 1
    store i64 %t229, ptr %t194
    %t230 = load i64, ptr %t194
    %t231 = load i64, ptr %t195
    %t232 = sub i64 %t231, 1
    store i64 %t232, ptr %t195
    %t233 = load i64, ptr %t195
    br label %b31
b30:
    %t234 = load ptr, ptr %t200
    call void @free(ptr %t234)
    ret i1 true
}
define ptr @arrayGetDestAddress(ptr %p0, i64 %p1) {
entry:
    %t235 = alloca ptr
    %t236 = alloca i64
    %t237 = alloca ptr
    %t241 = alloca i64
    %t247 = alloca ptr
    store ptr %p0, ptr %t235
    store i64 %p1, ptr %t236
    %t238 = load ptr, ptr %t235
    %t239 = getelementptr %Array, ptr %t238, i32 0, i32 0
    %t240 = load ptr, ptr %t239
    store ptr %t240, ptr %t237
    %t242 = load i64, ptr %t236
    %t243 = load ptr, ptr %t235
    %t244 = getelementptr %Array, ptr %t243, i32 0, i32 3
    %t245 = load i64, ptr %t244
    %t246 = mul i64 %t242, %t245
    store i64 %t246, ptr %t241
    %t248 = load ptr, ptr %t237
    %t249 = load i64, ptr %t241
    %t250 = getelementptr i8, ptr %t248, i64 %t249
    store ptr %t250, ptr %t247
    %t251 = load ptr, ptr %t247
    ret ptr %t251
}
define i1 @arrayEnsureSize(ptr %p0) {
entry:
    %t252 = alloca ptr
    %t260 = alloca i64
    %t265 = alloca ptr
    store ptr %p0, ptr %t252
    %t253 = load ptr, ptr %t252
    %t254 = getelementptr %Array, ptr %t253, i32 0, i32 1
    %t255 = load i64, ptr %t254
    %t256 = load ptr, ptr %t252
    %t257 = getelementptr %Array, ptr %t256, i32 0, i32 2
    %t258 = load i64, ptr %t257
    %t259 = icmp uge i64 %t255, %t258
    br i1 %t259, label %b33, label %b32
b33:
    %t261 = load ptr, ptr %t252
    %t262 = getelementptr %Array, ptr %t261, i32 0, i32 2
    %t263 = load i64, ptr %t262
    %t264 = mul i64 %t263, 2
    store i64 %t264, ptr %t260
    %t266 = load ptr, ptr %t252
    %t267 = getelementptr %Array, ptr %t266, i32 0, i32 0
    %t268 = load ptr, ptr %t267
    %t269 = load i64, ptr %t260
    %t270 = load ptr, ptr %t252
    %t271 = getelementptr %Array, ptr %t270, i32 0, i32 3
    %t272 = load i64, ptr %t271
    %t273 = mul i64 %t269, %t272
    %t274 = call ptr @realloc(ptr %t268, i64 %t273)
    store ptr %t274, ptr %t265
    %t275 = load ptr, ptr %t265
    %t276 = icmp eq ptr %t275, null
    br i1 %t276, label %b35, label %b34
b35:
    ret i1 false
b34:
    %t277 = load ptr, ptr %t252
    %t278 = getelementptr %Array, ptr %t277, i32 0, i32 2
    %t279 = load i64, ptr %t260
    store i64 %t279, ptr %t278
    %t280 = load ptr, ptr %t252
    %t281 = getelementptr %Array, ptr %t280, i32 0, i32 0
    %t282 = load ptr, ptr %t265
    store ptr %t282, ptr %t281
    br label %b32
b32:
    ret i1 true
}
define void @arrayDestroy(ptr %p0) {
entry:
    %t283 = alloca ptr
    store ptr %p0, ptr %t283
    %t284 = load ptr, ptr %t283
    %t285 = getelementptr %Array, ptr %t284, i32 0, i32 0
    %t286 = load ptr, ptr %t285
    call void @free(ptr %t286)
    %t287 = load ptr, ptr %t283
    call void @free(ptr %t287)
    ret void
}
define i32 @main() {
entry:
    %t288 = alloca ptr
    %t293 = alloca i32
    %t296 = alloca i32
    %t299 = alloca i32
    %t302 = alloca i32
    %t306 = alloca i64
    %t289 = getelementptr i32, ptr null, i64 1
    %t290 = ptrtoint ptr %t289 to i64
    %t291 = call ptr @arrayCreate(i64 %t290, ptr null)
    store ptr %t291, ptr %t288
    %t292 = load ptr, ptr %t288
    store i32 100, ptr %t293
    %t294 = call i1 @arrayAdd(ptr %t292, ptr %t293)
    %t295 = load ptr, ptr %t288
    store i32 25, ptr %t296
    %t297 = call i1 @arrayAdd(ptr %t295, ptr %t296)
    %t298 = load ptr, ptr %t288
    store i32 50, ptr %t299
    %t300 = call i1 @arrayAdd(ptr %t298, ptr %t299)
    %t301 = load ptr, ptr %t288
    store i32 75, ptr %t302
    %t303 = call i1 @arrayAdd(ptr %t301, ptr %t302)
    %t304 = load ptr, ptr %t288
    %t305 = call i1 @arrayReverse(ptr %t304)
    store i64 0, ptr %t306
    br label %b38
b38:
    %t307 = load i64, ptr %t306
    %t308 = load ptr, ptr %t288
    %t309 = getelementptr %Array, ptr %t308, i32 0, i32 1
    %t310 = load i64, ptr %t309
    %t311 = icmp ult i64 %t307, %t310
    br i1 %t311, label %b36, label %b37
b36:
    %t312 = load ptr, ptr %t288
    %t313 = load i64, ptr %t306
    %t314 = call ptr @arrayGet(ptr %t312, i64 %t313)
    %t315 = load i32, ptr %t314
    %t316 = call i32(ptr, ...)@printf(ptr @.str0, i32 %t315)
    br label %b39
b39:
    %t317 = load i64, ptr %t306
    %t318 = add i64 %t317, 1
    store i64 %t318, ptr %t306
    %t319 = load i64, ptr %t306
    br label %b38
b37:
    %t320 = load ptr, ptr %t288
    call void @arrayDestroy(ptr %t320)
    ret i32 0
}

