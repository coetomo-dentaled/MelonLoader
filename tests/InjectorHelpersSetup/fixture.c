// MISSING: returns before its first call, so Il2CppInterop's scan finds nothing (issue #1258).
__asm__(
    ".globl il2cpp_object_get_virtual_method\n"
    "il2cpp_object_get_virtual_method: .byte 0xe9\n .long get_virtual_method - . - 4\n int3\n"
    "get_virtual_method:\n"
#ifdef MISSING
    " mov %rsi, %rax\n ret\n int3\n"
#endif
    " call get_generic_virtual_method\n ret\n int3\n"
    "get_generic_virtual_method: call get_method\n ret\n int3\n"
    "get_method: ret\n int3\n");
