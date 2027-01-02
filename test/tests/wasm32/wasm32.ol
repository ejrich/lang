#import standard
#import compiler
#import wasm

s32 host_multiply(s32 a, s32 b) #extern "env"

wasm_counter: s32 = 10;

struct PtrStruct {
    tag: u8;
    ptr: void*;
    value: u32;
}

union PtrOrU32 {
    p: void*;
    v: u32;
}

rx_buffer: Array<u8>[256];
shared_ptr_struct: PtrStruct;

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

// 32-bit layout & pointer cast tests
u32 wasm_ptr_size() #export { return size_of(void*); }
u32 wasm_any_size() #export { return size_of(Any); }
u32 wasm_ptr_struct_size() #export { return size_of(PtrStruct); }
u32 wasm_union_size() #export { return size_of(PtrOrU32); }

u32 wasm_type_info_ptr_size() #export {
    info := type_of(void*);
    return info.size;
}

u32 wasm_type_info_struct_size() #export {
    info := cast(StructTypeInfo*, type_of(PtrStruct));
    return info.size;
}

u32 wasm_type_info_field_offset(u32 field_idx) #export {
    info := cast(StructTypeInfo*, type_of(PtrStruct));
    return info.fields[field_idx].offset;
}

PtrStruct* wasm_fill_ptr_struct(u8 tag, u32 addr, u32 value) #export {
    shared_ptr_struct.tag = tag;
    shared_ptr_struct.ptr = cast(void*, addr);
    shared_ptr_struct.value = value;
    return &shared_ptr_struct;
}

u32 wasm_ptr_roundtrip(u32 addr) #export {
    p := cast(void*, addr);
    return cast(u32, p);
}

u32 wasm_test_union(u32 v) #export {
    u: PtrOrU32;
    u.v = v;
    return u.v;
}

// Memory & heap intrinsics
u64 test_memory_size() #export { return wasm_memory_size(); }
s64 test_memory_grow(s64 pages) #export { return wasm_memory_grow(pages); }
void* test_heap_base() #export { return wasm_heap_base(); }

void* test_grow_fill_copy() #export {
    old_pages := wasm_memory_grow(1);
    if old_pages < 0 return null;

    base := cast(u8*, cast(u32, cast(u64, old_pages) * WASM_PAGE_SIZE));
    wasm_memory_fill(base, 0xCD, 64);
    wasm_memory_copy(base + 32, base, 64);
    return base;
}

test_trap() #export {
    wasm_trap();
}

// Bit & float math intrinsics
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

main() {
    // Verify native 64-bit target still sees 64-bit sizes in the same multi-target compilation
    assert(size_of(void*) == 8);
    assert(size_of(Any) == 16);
    assert(size_of(PtrStruct) == 24);
    assert(size_of(PtrOrU32) == 8);

    assert(file_exists("./test/tests/wasm32/bin/wasm32_lib.wasm"));
    assert(execute_command("node test/tests/wasm32/verify.mjs", true) == 0);
}

#run {
    wasm_lib := create_target("wasm32_lib", OutputType.WasmLibrary);
    set_output_architecture(OutputArchitecture.Wasm32, wasm_lib);
}
