#import standard
#import compiler
#import wasm

s32 host_multiply(s32 a, s32 b) #extern "env"

wasm_counter: s32 = 10;

struct Point {
    x: s32;
    y: s32;
}

rx_buffer: Array<u8>[256];
shared_point: Point;

s32 wasm_add(s32 a, s32 b) #export {
    return a + b;
}

s32 wasm_increment(s32 delta) #export {
    wasm_counter += delta;
    return wasm_counter;
}

s32 wasm_call_host(s32 a, s32 b) #export {
    return host_multiply(a, b) + 1;
}

u8* wasm_get_buffer() #export {
    return &rx_buffer[0];
}

u32 wasm_sum_buffer(u32 len) #export {
    sum: u32 = 0;
    each i in len {
        sum += rx_buffer[i];
    }
    return sum;
}

Point* wasm_set_point(s32 x, s32 y) #export {
    shared_point.x = x;
    shared_point.y = y;
    return &shared_point;
}

u32 wasm_point_size() #export {
    return size_of(Point);
}

// Memory & heap intrinsics
u64 test_memory_size() #export {
    return wasm_memory_size();
}

s64 test_memory_grow(s64 pages) #export {
    return wasm_memory_grow(pages);
}

void* test_heap_base() #export {
    return wasm_heap_base();
}

void* test_grow_fill_copy() #export {
    old_pages := wasm_memory_grow(1);
    if old_pages < 0 return null;

    base := cast(u8*, cast(u64, old_pages) * WASM_PAGE_SIZE);
    wasm_memory_fill(base, 0xAB, 64);
    wasm_memory_copy(base + 32, base, 64); // overlapping copy (memmove)
    return base;
}

test_trap() #export {
    wasm_trap();
}

// Bit manipulation intrinsics
u32 test_clz32(u32 v) #export { return wasm_clz32(v); }
u64 test_clz64(u64 v) #export { return wasm_clz64(v); }
u32 test_ctz32(u32 v) #export { return wasm_ctz32(v); }
u64 test_ctz64(u64 v) #export { return wasm_ctz64(v); }
u32 test_popcnt32(u32 v) #export { return wasm_popcnt32(v); }
u64 test_popcnt64(u64 v) #export { return wasm_popcnt64(v); }
u32 test_rotl32(u32 v, u32 s) #export { return wasm_rotl32(v, s); }
u64 test_rotl64(u64 v, u64 s) #export { return wasm_rotl64(v, s); }
u32 test_rotr32(u32 v, u32 s) #export { return wasm_rotr32(v, s); }
u64 test_rotr64(u64 v, u64 s) #export { return wasm_rotr64(v, s); }

// Float math intrinsics
float   test_sqrt32(float v) #export { return wasm_sqrt32(v); }
float64 test_sqrt64(float64 v) #export { return wasm_sqrt64(v); }
float   test_floor32(float v) #export { return wasm_floor32(v); }
float64 test_floor64(float64 v) #export { return wasm_floor64(v); }
float   test_ceil32(float v) #export { return wasm_ceil32(v); }
float64 test_ceil64(float64 v) #export { return wasm_ceil64(v); }
float   test_trunc32(float v) #export { return wasm_trunc32(v); }
float64 test_trunc64(float64 v) #export { return wasm_trunc64(v); }
float   test_nearest32(float v) #export { return wasm_nearest32(v); }
float64 test_nearest64(float64 v) #export { return wasm_nearest64(v); }
float   test_min32(float a, float b) #export { return wasm_min32(a, b); }
float64 test_min64(float64 a, float64 b) #export { return wasm_min64(a, b); }
float   test_max32(float a, float b) #export { return wasm_max32(a, b); }
float64 test_max64(float64 a, float64 b) #export { return wasm_max64(a, b); }

s32 explicit_only(s32 x) {
    return x * 3;
}

main() {
    assert(file_exists("./test/tests/wasm64/bin/wasm64_lib.wasm"));
    assert(file_exists("./test/tests/wasm64/bin/wasm64_explicit.wasm"));
    assert(execute_command("node test/tests/wasm64/verify.mjs", true) == 0);
}

#run {
    wasm_lib := create_target("wasm64_lib", OutputType.WasmLibrary);
    set_output_architecture(OutputArchitecture.Wasm64, wasm_lib);

    wasm_explicit := create_target("wasm64_explicit", OutputType.WasmLibrary);
    set_output_architecture(OutputArchitecture.Wasm64, wasm_explicit);
    add_export("explicit_only", wasm_explicit);
}
