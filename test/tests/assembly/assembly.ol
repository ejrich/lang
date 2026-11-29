#import standard

main() {
    run_assembly_tests();
}

#run {
    run_assembly_tests();
}

run_assembly_tests() {
    test_gp_arithmetic();
    test_extended_registers();
    test_shifts_and_bitops();
    test_cmov_and_setcc();
    test_memory_addressing();
    test_sse();
    test_avx();
    test_avx512();
}

test_gp_arithmetic() {
    a: s64 = 10;
    b: s64 = 25;
    res: s64 = 0;

    // mov reg-reg, add reg-reg, add imm8, add imm32, sub imm8
    asm {
        in rax, a;
        in rcx, b;
        add rax, rcx;
        add rax, 5;
        add rax, 1000;
        sub rax, 40;
        out res, rax;
    }
    assert(res == 1000, "gp add/sub failed");

    // 3-operand imul with imm8 and imm32
    m1: s64 = 0;
    m2: s64 = 0;
    asm {
        in rcx, a;
        imul rax, rcx, 7;
        imul rdx, rcx, 300;
        out m1, rax;
        out m2, rdx;
    }
    assert(m1 == 70, "imul imm8 failed");
    assert(m2 == 3000, "imul imm32 failed");

    // inc, dec, neg, not, xor, or, and
    v: s64 = 5;
    asm {
        in rax, v;
        inc rax;
        inc rax;
        dec rax;
        neg rax;
        out v, rax;
    }
    assert(v == -6, "inc/dec/neg failed");
}

test_extended_registers() {
    a: s64 = 100;
    b: s64 = 23;
    res: s64 = 0;

    asm {
        in r8, a;
        in r9, b;
        add r8, r9;
        mov r10, r8;
        sub r10, 3;
        out res, r10;
    }
    assert(res == 120, "extended register r8-r10 failed");

    // Memory access via extended register [r8]
    mem_val: s64 = 42;
    out_val: s64 = 0;
    asm {
        in r8, &mem_val;
        mov r9, [r8];
        add r9, 8;
        mov [r8], r9;
        out out_val, r9;
    }
    assert(mem_val == 50, "extended register memory store failed");
    assert(out_val == 50, "extended register memory load failed");
}

test_shifts_and_bitops() {
    val: u64 = 1;
    shift_amt: u64 = 4;
    res: u64 = 0;

    // shl imm8, shl cl, shr imm8
    asm {
        in rax, val;
        in rcx, shift_amt;
        shl rax, 2;
        shl rax, cl;
        shr rax, 1;
        out res, rax;
    }
    assert(res == 32, "shl/shr failed");

    // 3-operand shld
    hi: u64 = 0x1;
    lo: u64 = 0xF000000000000000;
    shld_res: u64 = 0;
    asm {
        in rax, hi;
        in rdx, lo;
        shld rax, rdx, 4;
        out shld_res, rax;
    }
    assert(shld_res == 0x1F, "shld failed");

    // bsf, bsr, popcnt, bswap
    bits: u64 = 0x0000000000000108;
    first_bit: u64 = 0;
    last_bit: u64 = 0;
    pop: u64 = 0;
    asm {
        in rcx, bits;
        bsf rax, rcx;
        bsr rdx, rcx;
        popcnt r8, rcx;
        out first_bit, rax;
        out last_bit, rdx;
        out pop, r8;
    }
    assert(first_bit == 3, "bsf failed");
    assert(last_bit == 8, "bsr failed");
    assert(pop == 2, "popcnt failed");

    swapped: u32 = 0x12345678;
    asm {
        in eax, swapped;
        bswap eax;
        out swapped, eax;
    }
    assert(swapped == 0x78563412, "bswap failed");
}

test_cmov_and_setcc() {
    a: s64 = 10;
    b: s64 = 25;
    max_val: s64 = 0;
    is_lt: u8 = 0;

    asm {
        in rax, a;
        in rcx, b;
        cmp rax, rcx;
        cmovl rax, rcx;
        setl dl;
        out max_val, rax;
        out is_lt, dl;
    }
    assert(max_val == 25, "cmovl failed");
    assert(is_lt == 1, "setl failed");
}

test_memory_addressing() {
    // Test [rsp] (SIB 0x24) and [rbp] (mod=01 disp8=0)
    val: s64 = 12345;
    from_rsp: s64 = 0;
    from_rbp: s64 = 0;

    asm {
        in rax, val;
        push rax;
        mov rcx, [rsp];
        pop rax;
        out from_rsp, rcx;
    }
    assert(from_rsp == 12345, "[rsp] SIB addressing failed");

    asm {
        in rax, &val;
        push rbp;
        mov rbp, rax;
        mov rcx, [rbp];
        pop rbp;
        out from_rbp, rcx;
    }
    assert(from_rbp == 12345, "[rbp] disp8=0 addressing failed");
}

test_sse() {
    x: float64 = 9.0;
    y: float64 = 4.0;
    res: float64 = 0.0;

    asm {
        in xmm0, x;
        in xmm1, y;
        sqrtsd xmm0, xmm0;
        addsd xmm0, xmm1;
        mulsd xmm0, xmm1;
        out res, xmm0;
    }
    assert(res == 28.0, "SSE double math failed");

    // 32-bit float movss memory load/store (dword ptr)
    fx: float = 3.5;
    fy: float = 2.0;
    fres: float = 0.0;
    asm {
        in rax, &fx;
        in rcx, &fy;
        in rdx, &fres;
        movss xmm0, [rax];
        movss xmm1, [rcx];
        mulss xmm0, xmm1;
        movss [rdx], xmm0;
    }
    assert(fres == 7.0, "SSE float movss/mulss failed");

    // cvtsi2sd / cvttsd2si
    iv: s64 = 42;
    dv: float64 = 0.0;
    back: s64 = 0;
    asm {
        in rax, iv;
        cvtsi2sd xmm0, rax;
        out dv, xmm0;
    }
    assert(dv == 42.0, "cvtsi2sd failed");

    d_trunc: float64 = 19.75;
    asm {
        in xmm0, d_trunc;
        cvttsd2si rax, xmm0;
        out back, rax;
    }
    assert(back == 19, "cvttsd2si failed");

    // SSE4.1 roundsd (0F 3A + imm8)
    r_in: float64 = 3.7;
    r_out: float64 = 0.0;
    asm {
        in xmm0, r_in;
        roundsd xmm0, xmm0, 1;
        out r_out, xmm0;
    }
    assert(r_out == 3.0, "roundsd failed");
}

test_avx() {
    // VEX 3-operand scalar double (vaddsd, vmulsd)
    a: float64 = 6.0;
    b: float64 = 7.0;
    c: float64 = 2.0;
    res: float64 = 0.0;

    asm {
        in xmm0, a;
        in xmm1, b;
        in xmm2, c;
        vaddsd xmm3, xmm0, xmm1;
        vmulsd xmm4, xmm3, xmm2;
        vzeroupper;
        out res, xmm4;
    }
    assert(res == 26.0, "AVX vaddsd/vmulsd failed");
}

bool has_avx512() {
    leaf1_ecx: u32 = 0;
    asm {
        in eax, 1;
        push rbx;
        cpuid;
        pop rbx;
        out leaf1_ecx, ecx;
    }

    // Check OSXSAVE (ECX bit 27)
    if (leaf1_ecx & 0x08000000) == 0 return false;

    xcr0_eax: u32 = 0;
    asm {
        in ecx, 0;
        xgetbv;
        out xcr0_eax, eax;
    }

    // Check OS support for XMM (1), YMM (2), OPMASK (5), ZMM_Hi256 (6), Hi16_ZMM (7)
    if (xcr0_eax & 0xE6) != 0xE6 return false;

    leaf7_ebx: u32 = 0;
    asm {
        in eax, 7;
        in ecx, 0;
        push rbx;
        cpuid;
        mov r8d, ebx;
        pop rbx;
        out leaf7_ebx, r8d;
    }

    // Check AVX-512F (EBX bit 16)
    return (leaf7_ebx & 0x00010000) != 0;
}

test_avx512() {
    if !has_avx512() {
        print("AVX-512 not supported on this CPU, skipping\n");
        return;
    }
    print("Running AVX-512 tests\n");

    // 512-bit ZMM load, add, store (16 floats) + high EVEX registers (zmm17, zmm20, zmm25)
    a: Array<float>[16];
    b: Array<float>[16];
    c: Array<float>[16];
    each i in 0..15 {
        a[i] = cast(float, i + 1);
        b[i] = cast(float, (i + 1) * 10);
    }

    asm {
        in rax, a.data;
        in rcx, b.data;
        in rdx, c.data;
        vmovups zmm17, [rax];
        vmovups zmm25, [rcx];
        vaddps zmm20, zmm17, zmm25;
        vmovups [rdx], zmm20;
        vzeroupper;
    }

    each i in 0..15 {
        expected := cast(float, (i + 1) * 11);
        assert(c[i] == expected, "AVX-512 vaddps zmm failed");
    }

    // Opmask (k1-k3) instructions
    m1: u32 = 0x00FF;
    m2: u32 = 0x0F0F;
    m_out: u32 = 0;
    asm {
        in eax, m1;
        in ecx, m2;
        kmovw k1, eax;
        kmovw k2, ecx;
        kandw k3, k1, k2;
        kmovw edx, k3;
        out m_out, edx;
    }
    assert(m_out == 0x000F, "AVX-512 opmask kmovw/kandw failed");

    // Merge-masking {k1}: even lanes (0x5555) get a + b, odd lanes keep b
    merge_out: Array<float>[16];
    merge_mask: u32 = 0x5555;
    asm {
        in rax, a.data;
        in rcx, b.data;
        in rdx, merge_out.data;
        in r8d, merge_mask;
        kmovw k1, r8d;
        vmovups zmm17, [rax];
        vmovups zmm25, [rcx];
        vmovups zmm20, zmm25;
        vaddps zmm20 {k1}, zmm17, zmm25;
        vmovups [rdx], zmm20;
        vzeroupper;
    }
    each i in 0..15 {
        expected: float = cast(float, (i + 1) * 10);
        if i % 2 == 0 expected = cast(float, (i + 1) * 11);
        assert(merge_out[i] == expected, "AVX-512 merge-masking {k1} failed");
    }

    // Zero-masking {k1}{z}: lanes 0..7 (0x00FF) get a + b, lanes 8..15 become 0.0
    zero_out: Array<float>[16];
    zero_mask: u32 = 0x00FF;
    asm {
        in rax, a.data;
        in rcx, b.data;
        in rdx, zero_out.data;
        in r8d, zero_mask;
        kmovw k1, r8d;
        vmovups zmm17, [rax];
        vmovups zmm25, [rcx];
        vaddps zmm20 {k1}{z}, zmm17, zmm25;
        vmovups [rdx], zmm20;
        vzeroupper;
    }
    each i in 0..15 {
        expected: float = 0.0;
        if i < 8 expected = cast(float, (i + 1) * 11);
        assert(zero_out[i] == expected, "AVX-512 zero-masking {k1}{z} failed");
    }

    // Masked memory store: only first 4 lanes (0x000F) written to memory
    store_out: Array<float>[16];
    each i in 0..15 store_out[i] = -1.0;
    store_mask: u32 = 0x000F;
    asm {
        in rax, a.data;
        in rdx, store_out.data;
        in r8d, store_mask;
        kmovw k1, r8d;
        vmovups zmm20, [rax];
        vmovups [rdx] {k1}, zmm20;
        vzeroupper;
    }
    each i in 0..15 {
        expected: float = -1.0;
        if i < 4 expected = cast(float, i + 1);
        assert(store_out[i] == expected, "AVX-512 masked store {k1} failed");
    }
}
