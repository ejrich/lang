import assert from "node:assert/strict";
import fs from "node:fs";

const libBytes = fs.readFileSync("test/tests/wasm32/bin/wasm32_lib.wasm");
let hostCalls = 0;
const { instance } = await WebAssembly.instantiate(libBytes, {
  env: {
    host_multiply: (a, b) => {
      hostCalls++;
      return a * b;
    },
  },
});

const e = instance.exports;
assert.equal(e.wasm_add(17, 25), 42);
assert.equal(e.wasm_increment(5), 15);
assert.equal(e.wasm_increment(7), 22);
assert.equal(e.wasm_call_host(6, 7), 43);
assert.equal(hostCalls, 1);

// Pointers in wasm32 are regular JS numbers (not BigInt!)
const bufPtr = e.wasm_get_buffer();
assert.equal(typeof bufPtr, "number");
assert.ok(bufPtr > 0);
new Uint8Array(e.memory.buffer).set([10, 20, 30, 40], bufPtr);
assert.equal(e.wasm_sum_buffer(4), 100);

// 32-bit size_of & TypeInfo verification
assert.equal(e.wasm_ptr_size(), 4);
assert.equal(e.wasm_any_size(), 8);
assert.equal(e.wasm_ptr_struct_size(), 12);
assert.equal(e.wasm_union_size(), 4);
assert.equal(e.wasm_type_info_ptr_size(), 4);
assert.equal(e.wasm_type_info_struct_size(), 12);
assert.equal(e.wasm_type_info_field_offset(0), 0); // tag: u8
assert.equal(e.wasm_type_info_field_offset(1), 4); // ptr: void* (4-byte aligned)
assert.equal(e.wasm_type_info_field_offset(2), 8); // value: u32

// Verify actual LLVM GEP struct layout in linear memory matches 32-bit offsets [0, 4, 8]
const sPtr = e.wasm_fill_ptr_struct(0x7F, 0x12345678, 0xCAFEBABE >>> 0);
assert.equal(typeof sPtr, "number");
const view = new DataView(e.memory.buffer);
assert.equal(view.getUint8(sPtr + 0), 0x7F);
assert.equal(view.getUint32(sPtr + 4, true), 0x12345678);
assert.equal(view.getUint32(sPtr + 8, true), 0xCAFEBABE >>> 0);

// u32 <-> void* pointer roundtrip and union
assert.equal(e.wasm_ptr_roundtrip(0x00012340) >>> 0, 0x00012340);
assert.equal(e.wasm_test_union(0x11223344) >>> 0, 0x11223344);

// Memory & heap intrinsics
const heapBase = e.test_heap_base();
assert.equal(typeof heapBase, "number");
assert.ok(heapBase > 0);

const initialPages = e.test_memory_size();
assert.ok(initialPages >= 1n);

const prevPages = e.test_memory_grow(2n);
assert.equal(prevPages, initialPages);
assert.equal(e.test_memory_size(), initialPages + 2n);

const grownPtr = e.test_grow_fill_copy();
assert.equal(typeof grownPtr, "number");
assert.ok(grownPtr > 0);
const grownMem = new Uint8Array(e.memory.buffer);
for (let i = 0; i < 96; i++) {
  assert.equal(grownMem[grownPtr + i], 0xCD);
}

// wasm_trap()
assert.throws(() => e.test_trap(), WebAssembly.RuntimeError);

// Bit & float math intrinsics
assert.equal(e.test_clz32(0x00100000), 11);
assert.equal(e.test_clz64(0x0000000000100000n), 43n);
assert.equal(e.test_ctz32(0x00100000), 20);
assert.equal(e.test_ctz64(0x0010000000000000n), 52n);
assert.equal(e.test_popcnt32(0xF0F0F0F0), 16);
assert.equal(e.test_popcnt64(0xF0F0F0F0F0F0F0F0n), 32n);
assert.equal(e.test_rotl32(0x80000001 >>> 0, 1) >>> 0, 0x00000003);
assert.equal(BigInt.asUintN(64, e.test_rotl64(0x8000000000000001n, 1n)), 3n);
assert.equal(e.test_rotr32(0x00000003, 1) >>> 0, 0x80000001 >>> 0);
assert.equal(BigInt.asUintN(64, e.test_rotr64(3n, 1n)), 0x8000000000000001n);
assert.equal(e.test_sqrt32(9.0), 3.0);
assert.equal(e.test_sqrt64(16.0), 4.0);
assert.equal(e.test_floor32(2.7), 2.0);
assert.equal(e.test_floor64(-2.3), -3.0);
assert.equal(e.test_ceil32(2.1), 3.0);
assert.equal(e.test_ceil64(-2.7), -2.0);
assert.equal(e.test_trunc32(-2.9), -2.0);
assert.equal(e.test_trunc64(2.9), 2.0);
assert.equal(e.test_nearest32(2.5), 2.0);
assert.equal(e.test_nearest64(3.5), 4.0);
assert.equal(e.test_min32(3.5, 1.5), 1.5);
assert.equal(e.test_min64(-1.0, 2.0), -1.0);
assert.equal(e.test_max32(3.5, 1.5), 3.5);
assert.equal(e.test_max64(-1.0, 2.0), 2.0);

console.log("wasm32 verification passed!");
