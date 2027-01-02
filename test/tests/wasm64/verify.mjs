import assert from "node:assert/strict";
import fs from "node:fs";

// 1. Test #export target with globals, structs, linear memory, size_of, #extern "env" import, and #wasm intrinsics
const libBytes = fs.readFileSync("test/tests/wasm64/bin/wasm64_lib.wasm");
let hostCalls = 0;
const { instance: lib } = await WebAssembly.instantiate(libBytes, {
  env: {
    host_multiply: (a, b) => {
      hostCalls++;
      return a * b;
    },
  },
});

const e = lib.exports;
assert.equal(e.wasm_add(17, 25), 42);
assert.equal(e.wasm_increment(5), 15);
assert.equal(e.wasm_increment(7), 22);
assert.equal(e.wasm_call_host(6, 7), 43);
assert.equal(hostCalls, 1);
assert.equal(e.wasm_point_size(), 8);

// Test writing into linear memory from JS and reading from Wasm (wasm64 pointers are BigInt)
const bufPtr = Number(e.wasm_get_buffer());
new Uint8Array(e.memory.buffer).set([10, 20, 30, 40], bufPtr);
assert.equal(e.wasm_sum_buffer(4), 100);

// Test struct returned by pointer from Wasm
const pointPtr = Number(e.wasm_set_point(123, -456));
const view = new DataView(e.memory.buffer);
assert.equal(view.getInt32(pointPtr + 0, true), 123);
assert.equal(view.getInt32(pointPtr + 4, true), -456);

// Test memory & heap intrinsics
const heapBase = e.test_heap_base();
assert.ok(heapBase > 0n);

const initialPages = e.test_memory_size();
assert.ok(initialPages >= 1n);

const prevPages = e.test_memory_grow(2n);
assert.equal(prevPages, initialPages);
assert.equal(e.test_memory_size(), initialPages + 2n);

const grownPtr = Number(e.test_grow_fill_copy());
assert.ok(grownPtr > 0);
const grownMem = new Uint8Array(e.memory.buffer);
for (let i = 0; i < 96; i++) {
  assert.equal(grownMem[grownPtr + i], 0xAB);
}

// Test wasm_trap()
assert.throws(() => e.test_trap(), WebAssembly.RuntimeError);

// Test bit manipulation intrinsics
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

// Test float math intrinsics
assert.equal(e.test_sqrt32(9.0), 3.0);
assert.equal(e.test_sqrt64(16.0), 4.0);
assert.equal(e.test_floor32(2.7), 2.0);
assert.equal(e.test_floor64(-2.3), -3.0);
assert.equal(e.test_ceil32(2.1), 3.0);
assert.equal(e.test_ceil64(-2.7), -2.0);
assert.equal(e.test_trunc32(-2.9), -2.0);
assert.equal(e.test_trunc64(2.9), 2.0);
assert.equal(e.test_nearest32(2.5), 2.0); // ties-to-even
assert.equal(e.test_nearest64(3.5), 4.0); // ties-to-even
assert.equal(e.test_min32(3.5, 1.5), 1.5);
assert.equal(e.test_min64(-1.0, 2.0), -1.0);
assert.equal(e.test_max32(3.5, 1.5), 3.5);
assert.equal(e.test_max64(-1.0, 2.0), 2.0);

// 2. Test explicit add_export target
const explicitBytes = fs.readFileSync("test/tests/wasm64/bin/wasm64_explicit.wasm");
const { instance: exp } = await WebAssembly.instantiate(explicitBytes, {});
assert.equal(exp.exports.explicit_only(14), 42);
assert.equal(exp.exports.wasm_add, undefined);

console.log("wasm64 + #wasm intrinsics verification passed!");
