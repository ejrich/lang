// WebAssembly intrinsics module

WASM_PAGE_SIZE: u64 = 65536; #const

// Memory & heap
u64   wasm_memory_size() #wasm
s64   wasm_memory_grow(s64 delta_pages) #wasm
void* wasm_heap_base() #wasm
      wasm_memory_copy(void* dst, void* src, u64 len) #wasm
      wasm_memory_fill(void* dst, u8 value, u64 len) #wasm

// Control / debug
      wasm_trap() #wasm

// Bit manipulation
u32 wasm_clz32(u32 value) #wasm
u64 wasm_clz64(u64 value) #wasm
u32 wasm_ctz32(u32 value) #wasm
u64 wasm_ctz64(u64 value) #wasm
u32 wasm_popcnt32(u32 value) #wasm
u64 wasm_popcnt64(u64 value) #wasm
u32 wasm_rotl32(u32 value, u32 shift) #wasm
u64 wasm_rotl64(u64 value, u64 shift) #wasm
u32 wasm_rotr32(u32 value, u32 shift) #wasm
u64 wasm_rotr64(u64 value, u64 shift) #wasm

// Float math
float   wasm_sqrt32(float value) #wasm
float64 wasm_sqrt64(float64 value) #wasm
float   wasm_floor32(float value) #wasm
float64 wasm_floor64(float64 value) #wasm
float   wasm_ceil32(float value) #wasm
float64 wasm_ceil64(float64 value) #wasm
float   wasm_trunc32(float value) #wasm
float64 wasm_trunc64(float64 value) #wasm
float   wasm_nearest32(float value) #wasm
float64 wasm_nearest64(float64 value) #wasm
float   wasm_min32(float a, float b) #wasm
float64 wasm_min64(float64 a, float64 b) #wasm
float   wasm_max32(float a, float b) #wasm
float64 wasm_max64(float64 a, float64 b) #wasm
