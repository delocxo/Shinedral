# Shinedral
A statically typed, explicit, c-like programming language that compiles to textual llvm.

## A simple "Hello, World!" program in Shinedral
```
extern function puts(value: u8*) -> i32;

function main() -> i32 {
    puts("Hello, World!");
    return 0i32;
}
```

## Design of Shinedral
The language is very explicit, with zero implicit conversions.

Integer and floating point literals must be explicitly typed.

Bare numeric literals are not permitted.
```
0: illegal
0.0: illegal
0 i32: legal
0.0 i32: illegal
0 f32: illegal
0.0 f32: legal
```

There are also no arithmetic promotions.

You must account for that yourself by casting.
```
// say you want to add a i64 and a i32 and return a f64
cast(100i64 + cast(50i32, i64), f64)
```

Only functions, structs, and externs can be at the top level. 
They're also blocked from being at the local level

Everything else is not allowed at the global scope, only the local scope.

## README
The readme is work-in-progress, ill continue to add it to.
