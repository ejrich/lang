using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using static ol.InstructionArgument;

namespace ol;

public static class Assembly
{
    public static readonly Dictionary<string, RegisterDefinition> Registers = new(192)
    {
        {"al",    new(size: 1)},
        {"cl",    new(offset: 1, size: 1)},
        {"dl",    new(offset: 2, size: 1)},
        {"bl",    new(offset: 3, size: 1)},
        {"ah",    new(offset: 4, rexMode: RegisterRexMode.Disallowed, size: 1)},
        {"ch",    new(offset: 5, rexMode: RegisterRexMode.Disallowed, size: 1)},
        {"dh",    new(offset: 6, rexMode: RegisterRexMode.Disallowed, size: 1)},
        {"bh",    new(offset: 7, rexMode: RegisterRexMode.Disallowed, size: 1)},
        {"spl",   new(offset: 4, rexMode: RegisterRexMode.Required, size: 1)},
        {"bpl",   new(offset: 5, rexMode: RegisterRexMode.Required, size: 1)},
        {"sil",   new(offset: 6, rexMode: RegisterRexMode.Required, size: 1)},
        {"dil",   new(offset: 7, rexMode: RegisterRexMode.Required, size: 1)},
        {"r8b",   new(rexMode: RegisterRexMode.Extended, size: 1)},
        {"r9b",   new(offset: 1, rexMode: RegisterRexMode.Extended, size: 1)},
        {"r10b",  new(offset: 2, rexMode: RegisterRexMode.Extended, size: 1)},
        {"r11b",  new(offset: 3, rexMode: RegisterRexMode.Extended, size: 1)},
        {"r12b",  new(offset: 4, rexMode: RegisterRexMode.Extended, size: 1)},
        {"r13b",  new(offset: 5, rexMode: RegisterRexMode.Extended, size: 1)},
        {"r14b",  new(offset: 6, rexMode: RegisterRexMode.Extended, size: 1)},
        {"r15b",  new(offset: 7, rexMode: RegisterRexMode.Extended, size: 1)},
        {"ax",    new(size: 2)},
        {"cx",    new(offset: 1, size: 2)},
        {"dx",    new(offset: 2, size: 2)},
        {"bx",    new(offset: 3, size: 2)},
        {"sp",    new(offset: 4, size: 2)},
        {"bp",    new(offset: 5, size: 2)},
        {"si",    new(offset: 6, size: 2)},
        {"di",    new(offset: 7, size: 2)},
        {"r8w",   new(rexMode: RegisterRexMode.Extended, size: 2)},
        {"r9w",   new(offset: 1, rexMode: RegisterRexMode.Extended, size: 2)},
        {"r10w",  new(offset: 2, rexMode: RegisterRexMode.Extended, size: 2)},
        {"r11w",  new(offset: 3, rexMode: RegisterRexMode.Extended, size: 2)},
        {"r12w",  new(offset: 4, rexMode: RegisterRexMode.Extended, size: 2)},
        {"r13w",  new(offset: 5, rexMode: RegisterRexMode.Extended, size: 2)},
        {"r14w",  new(offset: 6, rexMode: RegisterRexMode.Extended, size: 2)},
        {"r15w",  new(offset: 7, rexMode: RegisterRexMode.Extended, size: 2)},
        {"eax",   new(size: 4)},
        {"ecx",   new(offset: 1, size: 4)},
        {"edx",   new(offset: 2, size: 4)},
        {"ebx",   new(offset: 3, size: 4)},
        {"esp",   new(offset: 4, size: 4)},
        {"ebp",   new(offset: 5, size: 4)},
        {"esi",   new(offset: 6, size: 4)},
        {"edi",   new(offset: 7, size: 4)},
        {"r8d",   new(rexMode: RegisterRexMode.Extended, size: 4)},
        {"r9d",   new(offset: 1, rexMode: RegisterRexMode.Extended, size: 4)},
        {"r10d",  new(offset: 2, rexMode: RegisterRexMode.Extended, size: 4)},
        {"r11d",  new(offset: 3, rexMode: RegisterRexMode.Extended, size: 4)},
        {"r12d",  new(offset: 4, rexMode: RegisterRexMode.Extended, size: 4)},
        {"r13d",  new(offset: 5, rexMode: RegisterRexMode.Extended, size: 4)},
        {"r14d",  new(offset: 6, rexMode: RegisterRexMode.Extended, size: 4)},
        {"r15d",  new(offset: 7, rexMode: RegisterRexMode.Extended, size: 4)},
        {"rax",   new()},
        {"rcx",   new(offset: 1)},
        {"rdx",   new(offset: 2)},
        {"rbx",   new(offset: 3)},
        {"rsp",   new(offset: 4)},
        {"rbp",   new(offset: 5)},
        {"rsi",   new(offset: 6)},
        {"rdi",   new(offset: 7)},
        {"r8",    new(rexMode: RegisterRexMode.Extended)},
        {"r9",    new(offset: 1, rexMode: RegisterRexMode.Extended)},
        {"r10",   new(offset: 2, rexMode: RegisterRexMode.Extended)},
        {"r11",   new(offset: 3, rexMode: RegisterRexMode.Extended)},
        {"r12",   new(offset: 4, rexMode: RegisterRexMode.Extended)},
        {"r13",   new(offset: 5, rexMode: RegisterRexMode.Extended)},
        {"r14",   new(offset: 6, rexMode: RegisterRexMode.Extended)},
        {"r15",   new(offset: 7, rexMode: RegisterRexMode.Extended)},
        {"xmm0",  new(RegisterType.SSE, size: 16)},
        {"xmm1",  new(RegisterType.SSE, 1, size: 16)},
        {"xmm2",  new(RegisterType.SSE, 2, size: 16)},
        {"xmm3",  new(RegisterType.SSE, 3, size: 16)},
        {"xmm4",  new(RegisterType.SSE, 4, size: 16)},
        {"xmm5",  new(RegisterType.SSE, 5, size: 16)},
        {"xmm6",  new(RegisterType.SSE, 6, size: 16)},
        {"xmm7",  new(RegisterType.SSE, 7, size: 16)},
        {"xmm8",  new(RegisterType.SSE, 0, RegisterRexMode.Extended, size: 16)},
        {"xmm9",  new(RegisterType.SSE, 1, RegisterRexMode.Extended, size: 16)},
        {"xmm10", new(RegisterType.SSE, 2, RegisterRexMode.Extended, size: 16)},
        {"xmm11", new(RegisterType.SSE, 3, RegisterRexMode.Extended, size: 16)},
        {"xmm12", new(RegisterType.SSE, 4, RegisterRexMode.Extended, size: 16)},
        {"xmm13", new(RegisterType.SSE, 5, RegisterRexMode.Extended, size: 16)},
        {"xmm14", new(RegisterType.SSE, 6, RegisterRexMode.Extended, size: 16)},
        {"xmm15", new(RegisterType.SSE, 7, RegisterRexMode.Extended, size: 16)},
        {"xmm16", new(RegisterType.SSE, 0, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm17", new(RegisterType.SSE, 1, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm18", new(RegisterType.SSE, 2, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm19", new(RegisterType.SSE, 3, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm20", new(RegisterType.SSE, 4, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm21", new(RegisterType.SSE, 5, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm22", new(RegisterType.SSE, 6, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm23", new(RegisterType.SSE, 7, RegisterRexMode.None, size: 16, evexHigh: true)},
        {"xmm24", new(RegisterType.SSE, 0, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm25", new(RegisterType.SSE, 1, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm26", new(RegisterType.SSE, 2, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm27", new(RegisterType.SSE, 3, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm28", new(RegisterType.SSE, 4, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm29", new(RegisterType.SSE, 5, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm30", new(RegisterType.SSE, 6, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"xmm31", new(RegisterType.SSE, 7, RegisterRexMode.Extended, size: 16, evexHigh: true)},
        {"ymm0",  new(RegisterType.AVX, size: 32)},
        {"ymm1",  new(RegisterType.AVX, 1, size: 32)},
        {"ymm2",  new(RegisterType.AVX, 2, size: 32)},
        {"ymm3",  new(RegisterType.AVX, 3, size: 32)},
        {"ymm4",  new(RegisterType.AVX, 4, size: 32)},
        {"ymm5",  new(RegisterType.AVX, 5, size: 32)},
        {"ymm6",  new(RegisterType.AVX, 6, size: 32)},
        {"ymm7",  new(RegisterType.AVX, 7, size: 32)},
        {"ymm8",  new(RegisterType.AVX, 0, RegisterRexMode.Extended, size: 32)},
        {"ymm9",  new(RegisterType.AVX, 1, RegisterRexMode.Extended, size: 32)},
        {"ymm10", new(RegisterType.AVX, 2, RegisterRexMode.Extended, size: 32)},
        {"ymm11", new(RegisterType.AVX, 3, RegisterRexMode.Extended, size: 32)},
        {"ymm12", new(RegisterType.AVX, 4, RegisterRexMode.Extended, size: 32)},
        {"ymm13", new(RegisterType.AVX, 5, RegisterRexMode.Extended, size: 32)},
        {"ymm14", new(RegisterType.AVX, 6, RegisterRexMode.Extended, size: 32)},
        {"ymm15", new(RegisterType.AVX, 7, RegisterRexMode.Extended, size: 32)},
        {"ymm16", new(RegisterType.AVX, 0, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm17", new(RegisterType.AVX, 1, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm18", new(RegisterType.AVX, 2, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm19", new(RegisterType.AVX, 3, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm20", new(RegisterType.AVX, 4, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm21", new(RegisterType.AVX, 5, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm22", new(RegisterType.AVX, 6, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm23", new(RegisterType.AVX, 7, RegisterRexMode.None, size: 32, evexHigh: true)},
        {"ymm24", new(RegisterType.AVX, 0, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm25", new(RegisterType.AVX, 1, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm26", new(RegisterType.AVX, 2, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm27", new(RegisterType.AVX, 3, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm28", new(RegisterType.AVX, 4, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm29", new(RegisterType.AVX, 5, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm30", new(RegisterType.AVX, 6, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"ymm31", new(RegisterType.AVX, 7, RegisterRexMode.Extended, size: 32, evexHigh: true)},
        {"zmm0",  new(RegisterType.AVX512, 0, RegisterRexMode.None, size: 64)},
        {"zmm1",  new(RegisterType.AVX512, 1, RegisterRexMode.None, size: 64)},
        {"zmm2",  new(RegisterType.AVX512, 2, RegisterRexMode.None, size: 64)},
        {"zmm3",  new(RegisterType.AVX512, 3, RegisterRexMode.None, size: 64)},
        {"zmm4",  new(RegisterType.AVX512, 4, RegisterRexMode.None, size: 64)},
        {"zmm5",  new(RegisterType.AVX512, 5, RegisterRexMode.None, size: 64)},
        {"zmm6",  new(RegisterType.AVX512, 6, RegisterRexMode.None, size: 64)},
        {"zmm7",  new(RegisterType.AVX512, 7, RegisterRexMode.None, size: 64)},
        {"zmm8",  new(RegisterType.AVX512, 0, RegisterRexMode.Extended, size: 64)},
        {"zmm9",  new(RegisterType.AVX512, 1, RegisterRexMode.Extended, size: 64)},
        {"zmm10", new(RegisterType.AVX512, 2, RegisterRexMode.Extended, size: 64)},
        {"zmm11", new(RegisterType.AVX512, 3, RegisterRexMode.Extended, size: 64)},
        {"zmm12", new(RegisterType.AVX512, 4, RegisterRexMode.Extended, size: 64)},
        {"zmm13", new(RegisterType.AVX512, 5, RegisterRexMode.Extended, size: 64)},
        {"zmm14", new(RegisterType.AVX512, 6, RegisterRexMode.Extended, size: 64)},
        {"zmm15", new(RegisterType.AVX512, 7, RegisterRexMode.Extended, size: 64)},
        {"zmm16", new(RegisterType.AVX512, 0, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm17", new(RegisterType.AVX512, 1, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm18", new(RegisterType.AVX512, 2, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm19", new(RegisterType.AVX512, 3, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm20", new(RegisterType.AVX512, 4, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm21", new(RegisterType.AVX512, 5, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm22", new(RegisterType.AVX512, 6, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm23", new(RegisterType.AVX512, 7, RegisterRexMode.None, size: 64, evexHigh: true)},
        {"zmm24", new(RegisterType.AVX512, 0, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm25", new(RegisterType.AVX512, 1, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm26", new(RegisterType.AVX512, 2, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm27", new(RegisterType.AVX512, 3, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm28", new(RegisterType.AVX512, 4, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm29", new(RegisterType.AVX512, 5, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm30", new(RegisterType.AVX512, 6, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"zmm31", new(RegisterType.AVX512, 7, RegisterRexMode.Extended, size: 64, evexHigh: true)},
        {"k0",    new(RegisterType.Opmask, 0, size: 8)},
        {"k1",    new(RegisterType.Opmask, 1, size: 8)},
        {"k2",    new(RegisterType.Opmask, 2, size: 8)},
        {"k3",    new(RegisterType.Opmask, 3, size: 8)},
        {"k4",    new(RegisterType.Opmask, 4, size: 8)},
        {"k5",    new(RegisterType.Opmask, 5, size: 8)},
        {"k6",    new(RegisterType.Opmask, 6, size: 8)},
        {"k7",    new(RegisterType.Opmask, 7, size: 8)}
    };

    private static readonly ConcurrentDictionary<string, InstructionDefinition[]> _instructionCache = new();

    public static InstructionDefinition[] GetInstructions(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        if (_instructionCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var definitions = name[0] switch
        {
            'a' => GetInstructionsA(name),
            'b' => GetInstructionsB(name),
            'c' => GetInstructionsC(name),
            'd' => GetInstructionsD(name),
            'e' => GetInstructionsE(name),
            'f' => GetInstructionsF(name),
            'h' => GetInstructionsH(name),
            'i' => GetInstructionsI(name),
            'k' => GetInstructionsK(name),
            'l' => GetInstructionsL(name),
            'm' => GetInstructionsM(name),
            'n' => GetInstructionsN(name),
            'o' => GetInstructionsO(name),
            'p' => GetInstructionsP(name),
            'r' => GetInstructionsR(name),
            's' => GetInstructionsS(name),
            't' => GetInstructionsT(name),
            'u' => GetInstructionsU(name),
            'v' => GetInstructionsV(name),
            'w' => GetInstructionsW(name),
            'x' => GetInstructionsX(name),
            _ => null
        };

        if (definitions != null)
        {
            _instructionCache[name] = definitions;
        }

        return definitions;
    }

    private static readonly InstructionArgument XmmReg = Reg(16, OperandEncoding.Reg, RegisterType.SSE);
    private static readonly InstructionArgument XmmRM = Reg(16, OperandEncoding.RM, RegisterType.SSE);
    private static readonly InstructionArgument XmmVvvv = Reg(16, OperandEncoding.VexVvvv, RegisterType.SSE);
    private static readonly InstructionArgument XmmImm4 = Reg(16, OperandEncoding.Imm4Reg, RegisterType.SSE);
    private static readonly InstructionArgument XmmMem128 = RegMem(16, RegisterType.SSE, 16);
    private static readonly InstructionArgument XmmMem64 = RegMem(16, RegisterType.SSE, 8);
    private static readonly InstructionArgument XmmMem32 = RegMem(16, RegisterType.SSE, 4);

    private static readonly InstructionArgument YmmReg = Reg(32, OperandEncoding.Reg, RegisterType.AVX);
    private static readonly InstructionArgument YmmRM = Reg(32, OperandEncoding.RM, RegisterType.AVX);
    private static readonly InstructionArgument YmmVvvv = Reg(32, OperandEncoding.VexVvvv, RegisterType.AVX);
    private static readonly InstructionArgument YmmImm4 = Reg(32, OperandEncoding.Imm4Reg, RegisterType.AVX);
    private static readonly InstructionArgument YmmMem256 = RegMem(32, RegisterType.AVX, 32);

    private static readonly InstructionArgument ZmmReg = Reg(64, OperandEncoding.Reg, RegisterType.AVX512);
    private static readonly InstructionArgument ZmmRM = Reg(64, OperandEncoding.RM, RegisterType.AVX512);
    private static readonly InstructionArgument ZmmVvvv = Reg(64, OperandEncoding.VexVvvv, RegisterType.AVX512);
    private static readonly InstructionArgument ZmmMem512 = RegMem(64, RegisterType.AVX512, 64);

    private static readonly InstructionArgument KReg = Reg(8, OperandEncoding.Reg, RegisterType.Opmask);
    private static readonly InstructionArgument KRM = Reg(8, OperandEncoding.RM, RegisterType.Opmask);
    private static readonly InstructionArgument KVvvv = Reg(8, OperandEncoding.VexVvvv, RegisterType.Opmask);

    private static InstructionDefinition[] AluOps(byte rmRegOp, byte regRmOp, byte ext) => new InstructionDefinition[]
    {
        new() {Opcode = rmRegOp, Value1 = RegMem(1), Value2 = Reg(1)},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = (byte)(rmRegOp + 1), Value1 = RegMem(2), Value2 = Reg(2)},
        new() {Opcode = (byte)(rmRegOp + 1), Value1 = RegMem(4), Value2 = Reg(4)},
        new() {RexW = true, Opcode = (byte)(rmRegOp + 1), Value1 = RegMem(8), Value2 = Reg(8)},
        new() {Opcode = regRmOp, Value1 = Reg(1), Value2 = RegMem(1)},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = (byte)(regRmOp + 1), Value1 = Reg(2), Value2 = RegMem(2)},
        new() {Opcode = (byte)(regRmOp + 1), Value1 = Reg(4), Value2 = RegMem(4)},
        new() {RexW = true, Opcode = (byte)(regRmOp + 1), Value1 = Reg(8), Value2 = RegMem(8)},
        // Immediates ordered 64 -> 32 -> 16 -> 8 so untyped [reg] defaults to qword ptr, and imm8 before imm32/imm16
        new() {RexW = true, Opcode = 0x83, Extension = ext, Value1 = RegMem(8), Value2 = Imm(1, signed: true)},
        new() {RexW = true, Opcode = 0x81, Extension = ext, Value1 = RegMem(8), Value2 = Imm(4, signed: true)},
        new() {Opcode = 0x83, Extension = ext, Value1 = RegMem(4), Value2 = Imm(1, signed: true)},
        new() {Opcode = 0x81, Extension = ext, Value1 = RegMem(4), Value2 = Imm(4)},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x83, Extension = ext, Value1 = RegMem(2), Value2 = Imm(1, signed: true)},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x81, Extension = ext, Value1 = RegMem(2), Value2 = Imm(2)},
        new() {Opcode = 0x80, Extension = ext, Value1 = RegMem(1), Value2 = Imm(1)}
    };

    private static InstructionDefinition[] ShiftOps(byte ext) => new InstructionDefinition[]
    {
        new() {RexW = true, Opcode = 0xD3, Extension = ext, Value1 = RegMem(8), Value2 = Fixed("cl")},
        new() {Opcode = 0xD3, Extension = ext, Value1 = RegMem(4), Value2 = Fixed("cl")},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xD3, Extension = ext, Value1 = RegMem(2), Value2 = Fixed("cl")},
        new() {Opcode = 0xD2, Extension = ext, Value1 = RegMem(1), Value2 = Fixed("cl")},
        new() {RexW = true, Opcode = 0xC1, Extension = ext, Value1 = RegMem(8), Value2 = Imm(1)},
        new() {Opcode = 0xC1, Extension = ext, Value1 = RegMem(4), Value2 = Imm(1)},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xC1, Extension = ext, Value1 = RegMem(2), Value2 = Imm(1)},
        new() {Opcode = 0xC0, Extension = ext, Value1 = RegMem(1), Value2 = Imm(1)}
    };

    private static InstructionDefinition[] UnaryRmOps(byte op8, byte op, byte ext) => new InstructionDefinition[]
    {
        new() {RexW = true, Opcode = op, Extension = ext, Value1 = RegMem(8)},
        new() {Opcode = op, Extension = ext, Value1 = RegMem(4)},
        new() {Prefix = LegacyPrefix.OperandSize66, Opcode = op, Extension = ext, Value1 = RegMem(2)},
        new() {Opcode = op8, Extension = ext, Value1 = RegMem(1)}
    };

    private static InstructionDefinition[] BitTestOps(byte regOp, byte immExt) => new InstructionDefinition[]
    {
        new() {RexW = true, Map = OpcodeMap.OF, Opcode = regOp, Value1 = RegMem(8), Value2 = Reg(8)},
        new() {Map = OpcodeMap.OF, Opcode = regOp, Value1 = RegMem(4), Value2 = Reg(4)},
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = regOp, Value1 = RegMem(2), Value2 = Reg(2)},
        new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xBA, Extension = immExt, Value1 = RegMem(8), Value2 = Imm(1)},
        new() {Map = OpcodeMap.OF, Opcode = 0xBA, Extension = immExt, Value1 = RegMem(4), Value2 = Imm(1)},
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xBA, Extension = immExt, Value1 = RegMem(2), Value2 = Imm(1)}
    };

    private static InstructionDefinition[] BitScanOps(LegacyPrefix prefix, byte op) => new InstructionDefinition[]
    {
        new() {Prefix = prefix | LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = op, Value1 = Reg(2), Value2 = RegMem(2)},
        new() {Prefix = prefix, Map = OpcodeMap.OF, Opcode = op, Value1 = Reg(4), Value2 = RegMem(4)},
        new() {Prefix = prefix, RexW = true, Map = OpcodeMap.OF, Opcode = op, Value1 = Reg(8), Value2 = RegMem(8)}
    };

    private static InstructionDefinition[] DoubleShiftOps(byte immOp, byte clOp) => new InstructionDefinition[]
    {
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = immOp, Value1 = RegMem(2), Value2 = Reg(2), Value3 = Imm(1)},
        new() {Map = OpcodeMap.OF, Opcode = immOp, Value1 = RegMem(4), Value2 = Reg(4), Value3 = Imm(1)},
        new() {RexW = true, Map = OpcodeMap.OF, Opcode = immOp, Value1 = RegMem(8), Value2 = Reg(8), Value3 = Imm(1)},
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = clOp, Value1 = RegMem(2), Value2 = Reg(2), Value3 = Fixed("cl")},
        new() {Map = OpcodeMap.OF, Opcode = clOp, Value1 = RegMem(4), Value2 = Reg(4), Value3 = Fixed("cl")},
        new() {RexW = true, Map = OpcodeMap.OF, Opcode = clOp, Value1 = RegMem(8), Value2 = Reg(8), Value3 = Fixed("cl")}
    };

    private static InstructionDefinition[] CmovOps(byte op) => new InstructionDefinition[]
    {
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = op, Value1 = Reg(2), Value2 = RegMem(2)},
        new() {Map = OpcodeMap.OF, Opcode = op, Value1 = Reg(4), Value2 = RegMem(4)},
        new() {RexW = true, Map = OpcodeMap.OF, Opcode = op, Value1 = Reg(8), Value2 = RegMem(8)}
    };

    private static InstructionDefinition[] SetccOps(byte op) => new InstructionDefinition[]
    {
        new() {Map = OpcodeMap.OF, Opcode = op, Extension = 0, Value1 = RegMem(1)}
    };

    private static InstructionDefinition[] SseOps(LegacyPrefix prefix, byte op, byte memSize = 16, OpcodeMap map = OpcodeMap.OF) => new InstructionDefinition[]
    {
        new() {Prefix = prefix, Map = map, Opcode = op, Value1 = XmmReg, Value2 = RegMem(16, RegisterType.SSE, memSize)}
    };

    private static InstructionDefinition[] SseImmOps(LegacyPrefix prefix, byte op, byte memSize = 16, OpcodeMap map = OpcodeMap.OF) => new InstructionDefinition[]
    {
        new() {Prefix = prefix, Map = map, Opcode = op, Value1 = XmmReg, Value2 = RegMem(16, RegisterType.SSE, memSize), Value3 = Imm(1)}
    };

    private static InstructionDefinition[] SseShiftOps(byte regOp, byte immOp, byte immExt) => new InstructionDefinition[]
    {
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = regOp, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = immOp, Extension = immExt, Value1 = XmmRM, Value2 = Imm(1)}
    };

    private static InstructionDefinition[] SseMovePackedOps(LegacyPrefix prefix, byte loadOp, byte storeOp) => new InstructionDefinition[]
    {
        new() {Prefix = prefix, Map = OpcodeMap.OF, Opcode = loadOp, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Prefix = prefix, Map = OpcodeMap.OF, Opcode = storeOp, Value1 = Mem(16), Value2 = XmmReg}
    };

    private static InstructionDefinition[] VexMovePackedOps(LegacyPrefix prefix, byte loadOp, byte storeOp, bool evexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = OpcodeMap.OF, Opcode = loadOp, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = OpcodeMap.OF, Opcode = storeOp, Value1 = Mem(16), Value2 = XmmReg},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = OpcodeMap.OF, Opcode = loadOp, Value1 = YmmReg, Value2 = YmmMem256},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = OpcodeMap.OF, Opcode = storeOp, Value1 = Mem(32), Value2 = YmmReg},
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = OpcodeMap.OF, RexW = evexW, Opcode = loadOp, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = OpcodeMap.OF, RexW = evexW, Opcode = storeOp, Value1 = Mem(16), Value2 = XmmReg},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = OpcodeMap.OF, RexW = evexW, Opcode = loadOp, Value1 = YmmReg, Value2 = YmmMem256},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = OpcodeMap.OF, RexW = evexW, Opcode = storeOp, Value1 = Mem(32), Value2 = YmmReg},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = OpcodeMap.OF, RexW = evexW, Opcode = loadOp, Value1 = ZmmReg, Value2 = ZmmMem512},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = OpcodeMap.OF, RexW = evexW, Opcode = storeOp, Value1 = Mem(64), Value2 = ZmmReg}
    };

    private static InstructionDefinition[] EvexMovePackedOps(LegacyPrefix prefix, byte loadOp, byte storeOp, bool rexW) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = loadOp, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = storeOp, Value1 = Mem(16), Value2 = XmmReg},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = loadOp, Value1 = YmmReg, Value2 = YmmMem256},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = storeOp, Value1 = Mem(32), Value2 = YmmReg},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = loadOp, Value1 = ZmmReg, Value2 = ZmmMem512},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = storeOp, Value1 = Mem(64), Value2 = ZmmReg}
    };

    private static InstructionDefinition[] VexPackedOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF, bool rexW = false, bool evex = true, bool? evexW = null)
    {
        if (!evex)
        {
            return new InstructionDefinition[]
            {
                new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
                new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256}
            };
        }
        var ew = evexW ?? rexW;
        return new InstructionDefinition[]
        {
            new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
            new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = map, RexW = ew, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = map, RexW = ew, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = map, RexW = ew, Opcode = op, Value1 = ZmmReg, Value2 = ZmmVvvv, Value3 = ZmmMem512}
        };
    }

    private static InstructionDefinition[] EvexPackedOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = ZmmReg, Value2 = ZmmVvvv, Value3 = ZmmMem512}
    };

    private static InstructionDefinition[] EvexPackedImmOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF3A, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = ZmmReg, Value2 = ZmmVvvv, Value3 = ZmmMem512, Value4 = Imm(1)}
    };

    private static InstructionDefinition[] EvexUnaryPackedOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = YmmReg, Value2 = YmmMem256},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = ZmmReg, Value2 = ZmmMem512}
    };

    private static InstructionDefinition[] EvexCmpMaskOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF3A, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = KReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = KReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = map, RexW = rexW, Opcode = op, Value1 = KReg, Value2 = ZmmVvvv, Value3 = ZmmMem512, Value4 = Imm(1)}
    };

    private static InstructionDefinition[] VexPackedImmOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = map, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = map, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)}
    };

    private static InstructionDefinition[] VexScalarOps(LegacyPrefix prefix, byte op, byte memSize) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = OpcodeMap.OF, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(16, RegisterType.SSE, memSize)},
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = OpcodeMap.OF, RexW = memSize == 8, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(16, RegisterType.SSE, memSize)}
    };

    private static InstructionDefinition[] VexUnaryPackedOps(LegacyPrefix prefix, byte op, OpcodeMap map = OpcodeMap.OF, bool evexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = map, Opcode = op, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = map, Opcode = op, Value1 = YmmReg, Value2 = YmmMem256},
        new() {Scheme = EncodingScheme.Evex, Prefix = prefix, Map = map, RexW = evexW, Opcode = op, Value1 = XmmReg, Value2 = XmmMem128},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = prefix, Map = map, RexW = evexW, Opcode = op, Value1 = YmmReg, Value2 = YmmMem256},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = prefix, Map = map, RexW = evexW, Opcode = op, Value1 = ZmmReg, Value2 = ZmmMem512}
    };

    private static InstructionDefinition[] VexExtendOps(byte op, byte mem128, byte mem256) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = op, Value1 = XmmReg, Value2 = RegMem(16, RegisterType.SSE, mem128)},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = op, Value1 = YmmReg, Value2 = RegMem(16, RegisterType.SSE, mem256)}
    };

    private static InstructionDefinition[] VexIntShiftOps(byte regOp, byte immOp, byte immExt, bool evexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = regOp, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = regOp, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = XmmMem128},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, RexW = evexW, Opcode = regOp, Value1 = ZmmReg, Value2 = ZmmVvvv, Value3 = XmmMem128},
        new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = immOp, Extension = immExt, Value1 = XmmVvvv, Value2 = XmmRM, Value3 = Imm(1)},
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = immOp, Extension = immExt, Value1 = YmmVvvv, Value2 = YmmRM, Value3 = Imm(1)},
        new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, RexW = evexW, Opcode = immOp, Extension = immExt, Value1 = ZmmVvvv, Value2 = ZmmRM, Value3 = Imm(1)}
    };

    private static InstructionDefinition[] FmaOps(byte op, bool isDouble, bool isScalar = false) => isScalar
        ? new InstructionDefinition[]
        {
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = isDouble ? XmmMem64 : XmmMem32},
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = isDouble ? XmmMem64 : XmmMem32}
        }
        : new InstructionDefinition[]
        {
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = isDouble, Opcode = op, Value1 = ZmmReg, Value2 = ZmmVvvv, Value3 = ZmmMem512}
        };

    private static InstructionDefinition[] OpmaskBinOps(LegacyPrefix prefix, byte op, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = op, Value1 = KReg, Value2 = KVvvv, Value3 = KRM}
    };

    private static InstructionDefinition[] OpmaskUnaryOps(LegacyPrefix prefix, byte op, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = OpcodeMap.OF, RexW = rexW, Opcode = op, Value1 = KReg, Value2 = KRM}
    };

    private static InstructionDefinition[] OpmaskShiftOps(LegacyPrefix prefix, byte op, bool rexW = false) => new InstructionDefinition[]
    {
        new() {Scheme = EncodingScheme.Vex, Prefix = prefix, Map = OpcodeMap.OF3A, RexW = rexW, Opcode = op, Value1 = KReg, Value2 = KRM, Value3 = Imm(1)}
    };

    private static InstructionDefinition[] GetInstructionsA(string name) => name switch
    {
        "add" => AluOps(0x00, 0x02, 0),
        "adc" => AluOps(0x10, 0x12, 2),
        "and" => AluOps(0x20, 0x22, 4),
        "adcx" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0xF6, Value1 = Reg(4), Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF38, Opcode = 0xF6, Value1 = Reg(8), Value2 = RegMem(8)}
        },
        "adox" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF38, Opcode = 0xF6, Value1 = Reg(4), Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF38, Opcode = 0xF6, Value1 = Reg(8), Value2 = RegMem(8)}
        },
        "andn" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, Opcode = 0xF2, Value1 = Reg(4), Value2 = Reg(4, OperandEncoding.VexVvvv), Value3 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF2, Value1 = Reg(8), Value2 = Reg(8, OperandEncoding.VexVvvv), Value3 = RegMem(8)}
        },
        "addss"           => SseOps(LegacyPrefix.RepF3, 0x58, 4),
        "addsd"           => SseOps(LegacyPrefix.RepneF2, 0x58, 8),
        "addps"           => SseOps(LegacyPrefix.None, 0x58),
        "addpd"           => SseOps(LegacyPrefix.OperandSize66, 0x58),
        "addsubps"        => SseOps(LegacyPrefix.RepneF2, 0xD0),
        "addsubpd"        => SseOps(LegacyPrefix.OperandSize66, 0xD0),
        "andps"           => SseOps(LegacyPrefix.None, 0x54),
        "andpd"           => SseOps(LegacyPrefix.OperandSize66, 0x54),
        "andnps"          => SseOps(LegacyPrefix.None, 0x55),
        "andnpd"          => SseOps(LegacyPrefix.OperandSize66, 0x55),
        "aesimc"          => SseOps(LegacyPrefix.OperandSize66, 0xDB, 16, OpcodeMap.OF38),
        "aesenc"          => SseOps(LegacyPrefix.OperandSize66, 0xDC, 16, OpcodeMap.OF38),
        "aesenclast"      => SseOps(LegacyPrefix.OperandSize66, 0xDD, 16, OpcodeMap.OF38),
        "aesdec"          => SseOps(LegacyPrefix.OperandSize66, 0xDE, 16, OpcodeMap.OF38),
        "aesdeclast"      => SseOps(LegacyPrefix.OperandSize66, 0xDF, 16, OpcodeMap.OF38),
        "aeskeygenassist" => SseImmOps(LegacyPrefix.OperandSize66, 0xDF, 16, OpcodeMap.OF3A),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsB(string name) => name switch
    {
        "bswap" => new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0xC8, Value1 = Reg(4, OperandEncoding.OpcodeAdd)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xC8, Value1 = Reg(8, OperandEncoding.OpcodeAdd)}
        },
        "bt"  => BitTestOps(0xA3, 4),
        "bts" => BitTestOps(0xAB, 5),
        "btr" => BitTestOps(0xB3, 6),
        "btc" => BitTestOps(0xBB, 7),
        "bsf" => BitScanOps(LegacyPrefix.None, 0xBC),
        "bsr" => BitScanOps(LegacyPrefix.None, 0xBD),
        "bextr" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, Opcode = 0xF7, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Reg(4, OperandEncoding.VexVvvv)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF7, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Reg(8, OperandEncoding.VexVvvv)}
        },
        "blsi" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, Opcode = 0xF3, Extension = 3, Value1 = Reg(4, OperandEncoding.VexVvvv), Value2 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF3, Extension = 3, Value1 = Reg(8, OperandEncoding.VexVvvv), Value2 = RegMem(8)}
        },
        "blsmsk" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, Opcode = 0xF3, Extension = 2, Value1 = Reg(4, OperandEncoding.VexVvvv), Value2 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF3, Extension = 2, Value1 = Reg(8, OperandEncoding.VexVvvv), Value2 = RegMem(8)}
        },
        "blsr" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, Opcode = 0xF3, Extension = 1, Value1 = Reg(4, OperandEncoding.VexVvvv), Value2 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF3, Extension = 1, Value1 = Reg(8, OperandEncoding.VexVvvv), Value2 = RegMem(8)}
        },
        "bzhi" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, Opcode = 0xF5, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Reg(4, OperandEncoding.VexVvvv)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF5, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Reg(8, OperandEncoding.VexVvvv)}
        },
        "blendps"  => SseImmOps(LegacyPrefix.OperandSize66, 0x0C, 16, OpcodeMap.OF3A),
        "blendpd"  => SseImmOps(LegacyPrefix.OperandSize66, 0x0D, 16, OpcodeMap.OF3A),
        "blendvps" => SseOps(LegacyPrefix.OperandSize66, 0x14, 16, OpcodeMap.OF38),
        "blendvpd" => SseOps(LegacyPrefix.OperandSize66, 0x15, 16, OpcodeMap.OF38),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsC(string name) => name switch
    {
        "cmp" => AluOps(0x38, 0x3A, 7),
        "cmpxchg" => new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0xB0, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xB1, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Map = OpcodeMap.OF, Opcode = 0xB1, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xB1, Value1 = RegMem(8), Value2 = Reg(8)}
        },
        "cmpxchg8b"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 1, Value1 = Mem(8)} },
        "cmpxchg16b" => new InstructionDefinition[]{ new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 1, Value1 = Mem(16)} },
        "cbw"        => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x98} },
        "cwde"       => new InstructionDefinition[]{ new() {Opcode = 0x98} },
        "cdqe"       => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0x98} },
        "cwd"        => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x99} },
        "cdq"        => new InstructionDefinition[]{ new() {Opcode = 0x99} },
        "cqo"        => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0x99} },
        "cmovo"      => CmovOps(0x40),
        "cmovno"     => CmovOps(0x41),
        "cmovb" or "cmovc" or "cmovnae"  => CmovOps(0x42),
        "cmovae" or "cmovnb" or "cmovnc" => CmovOps(0x43),
        "cmove" or "cmovz"               => CmovOps(0x44),
        "cmovne" or "cmovnz"             => CmovOps(0x45),
        "cmovbe" or "cmovna"             => CmovOps(0x46),
        "cmova" or "cmovnbe"             => CmovOps(0x47),
        "cmovs"                          => CmovOps(0x48),
        "cmovns"                         => CmovOps(0x49),
        "cmovp" or "cmovpe"              => CmovOps(0x4A),
        "cmovnp" or "cmovpo"             => CmovOps(0x4B),
        "cmovl" or "cmovnge"             => CmovOps(0x4C),
        "cmovge" or "cmovnl"             => CmovOps(0x4D),
        "cmovle" or "cmovng"             => CmovOps(0x4E),
        "cmovg" or "cmovnle"             => CmovOps(0x4F),
        "cpuid"      => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xA2} },
        "clc"        => new InstructionDefinition[]{ new() {Opcode = 0xF8} },
        "cmc"        => new InstructionDefinition[]{ new() {Opcode = 0xF5} },
        "cld"        => new InstructionDefinition[]{ new() {Opcode = 0xFC} },
        "cli"        => new InstructionDefinition[]{ new() {Opcode = 0xFA} },
        "clts"       => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x06} },
        "cmpsb"      => new InstructionDefinition[]{ new() {Opcode = 0xA6} },
        "cmpsw"      => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xA7} },
        "cmpsq"      => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0xA7} },
        "clflush"    => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 7, Value1 = Mem(1)} },
        "clflushopt" => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 7, Value1 = Mem(1)} },
        "crc32" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, Opcode = 0xF0, Value1 = Reg(4), Value2 = RegMem(1)},
            new() {Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF38, Opcode = 0xF0, Value1 = Reg(8), Value2 = RegMem(1)},
            new() {Prefix = LegacyPrefix.OperandSize66 | LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, Opcode = 0xF1, Value1 = Reg(4), Value2 = RegMem(2)},
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, Opcode = 0xF1, Value1 = Reg(4), Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF38, Opcode = 0xF1, Value1 = Reg(8), Value2 = RegMem(8)}
        },
        "comiss"    => SseOps(LegacyPrefix.None, 0x2F, 4),
        "comisd"    => SseOps(LegacyPrefix.OperandSize66, 0x2F, 8),
        "cmpss"     => SseImmOps(LegacyPrefix.RepF3, 0xC2, 4),
        "cmpsd"     => SseImmOps(LegacyPrefix.RepneF2, 0xC2, 8),
        "cmpps"     => SseImmOps(LegacyPrefix.None, 0xC2),
        "cmppd"     => SseImmOps(LegacyPrefix.OperandSize66, 0xC2),
        "cvtss2sd"  => SseOps(LegacyPrefix.RepF3, 0x5A, 4),
        "cvtsd2ss"  => SseOps(LegacyPrefix.RepneF2, 0x5A, 8),
        "cvtps2pd"  => SseOps(LegacyPrefix.None, 0x5A, 8),
        "cvtpd2ps"  => SseOps(LegacyPrefix.OperandSize66, 0x5A, 16),
        "cvtdq2ps"  => SseOps(LegacyPrefix.None, 0x5B),
        "cvtdq2pd"  => SseOps(LegacyPrefix.RepF3, 0xE6, 8),
        "cvtps2dq"  => SseOps(LegacyPrefix.OperandSize66, 0x5B),
        "cvtpd2dq"  => SseOps(LegacyPrefix.RepneF2, 0xE6),
        "cvttps2dq" => SseOps(LegacyPrefix.RepF3, 0x5B),
        "cvttpd2dq" => SseOps(LegacyPrefix.OperandSize66, 0xE6),
        "cvtsi2ss" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = RegMem(8)}
        },
        "cvtsi2sd" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = RegMem(8)}
        },
        "cvtss2si" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(4), Value2 = XmmMem32},
            new() {Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(8), Value2 = XmmMem32}
        },
        "cvtsd2si" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(4), Value2 = XmmMem64},
            new() {Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(8), Value2 = XmmMem64}
        },
        "cvttss2si" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(4), Value2 = XmmMem32},
            new() {Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(8), Value2 = XmmMem32}
        },
        "cvttsd2si" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(4), Value2 = XmmMem64},
            new() {Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(8), Value2 = XmmMem64}
        },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsD(string name) => name switch
    {
        "dec"   => UnaryRmOps(0xFE, 0xFF, 1),
        "div"   => UnaryRmOps(0xF6, 0xF7, 6),
        "divss" => SseOps(LegacyPrefix.RepF3, 0x5E, 4),
        "divsd" => SseOps(LegacyPrefix.RepneF2, 0x5E, 8),
        "divps" => SseOps(LegacyPrefix.None, 0x5E),
        "divpd" => SseOps(LegacyPrefix.OperandSize66, 0x5E),
        "dpps"  => SseImmOps(LegacyPrefix.OperandSize66, 0x40, 16, OpcodeMap.OF3A),
        "dppd"  => SseImmOps(LegacyPrefix.OperandSize66, 0x41, 16, OpcodeMap.OF3A),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsE(string name) => name switch
    {
        "endbr64"   => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x1E, Opcode2 = 0xFA} },
        "extractps" => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x17, Value1 = RegMem(4), Value2 = XmmReg, Value3 = Imm(1)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsF(string name) => name switch
    {
        "fld"     => new InstructionDefinition[]{ new() {Opcode = 0xDD, Extension = 0, Value1 = Mem(8)} },
        "fst"     => new InstructionDefinition[]{ new() {Opcode = 0xDD, Extension = 2, Value1 = Mem(8)} },
        "fstp"    => new InstructionDefinition[]{ new() {Opcode = 0xDD, Extension = 3, Value1 = Mem(8)} },
        "fld1"    => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xE8} },
        "fldl2t"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xE9} },
        "fldl2e"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xEA} },
        "fldpi"   => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xEB} },
        "fldlg2"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xEC} },
        "fldln2"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xED} },
        "fldz"    => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xEE} },
        "fchs"    => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xE0} },
        "fabs"    => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xE1} },
        "f2xm1"   => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF0} },
        "fyl2x"   => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF1} },
        "fptan"   => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF2} },
        "fpatan"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF3} },
        "fprem1"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF5} },
        "fprem"   => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF8} },
        "fsqrt"   => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFA} },
        "fsincos" => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFB} },
        "frndint" => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFC} },
        "fscale"  => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFD} },
        "fsin"    => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFE} },
        "fcos"    => new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFF} },
        "faddp"   => new InstructionDefinition[]{ new() {Opcode = 0xDE, Opcode2 = 0xC1} },
        "fmulp"   => new InstructionDefinition[]{ new() {Opcode = 0xDE, Opcode2 = 0xC9} },
        "fsubp"   => new InstructionDefinition[]{ new() {Opcode = 0xDE, Opcode2 = 0xE9} },
        "fdivp"   => new InstructionDefinition[]{ new() {Opcode = 0xDE, Opcode2 = 0xF9} },
        "fninit"  => new InstructionDefinition[]{ new() {Opcode = 0xDB, Opcode2 = 0xE3} },
        "fwait"   => new InstructionDefinition[]{ new() {Opcode = 0x9B} },
        "fxsave"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 0, Value1 = Mem(8)} },
        "fxrstor" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 1, Value1 = Mem(8)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsH(string name) => name switch
    {
        "hlt"    => new InstructionDefinition[]{ new() {Opcode = 0xF4} },
        "haddps" => SseOps(LegacyPrefix.RepneF2, 0x7C),
        "haddpd" => SseOps(LegacyPrefix.OperandSize66, 0x7C),
        "hsubps" => SseOps(LegacyPrefix.RepneF2, 0x7D),
        "hsubpd" => SseOps(LegacyPrefix.OperandSize66, 0x7D),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsI(string name) => name switch
    {
        "inc"  => UnaryRmOps(0xFE, 0xFF, 0),
        "idiv" => UnaryRmOps(0xF6, 0xF7, 7),
        "imul" => new InstructionDefinition[]{
            // 1-operand
            new() {RexW = true, Opcode = 0xF7, Extension = 5, Value1 = RegMem(8)},
            new() {Opcode = 0xF7, Extension = 5, Value1 = RegMem(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xF7, Extension = 5, Value1 = RegMem(2)},
            new() {Opcode = 0xF6, Extension = 5, Value1 = RegMem(1)},
            // 2-operand
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xAF, Value1 = Reg(2), Value2 = RegMem(2)},
            new() {Map = OpcodeMap.OF, Opcode = 0xAF, Value1 = Reg(4), Value2 = RegMem(4)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xAF, Value1 = Reg(8), Value2 = RegMem(8)},
            // 3-operand
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x6B, Value1 = Reg(2), Value2 = RegMem(2), Value3 = Imm(1, signed: true)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x69, Value1 = Reg(2), Value2 = RegMem(2), Value3 = Imm(2, signed: true)},
            new() {Opcode = 0x6B, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Imm(1, signed: true)},
            new() {Opcode = 0x69, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Imm(4, signed: true)},
            new() {RexW = true, Opcode = 0x6B, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Imm(1, signed: true)},
            new() {RexW = true, Opcode = 0x69, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Imm(4, signed: true)}
        },
        "int"      => new InstructionDefinition[]{ new() {Opcode = 0xCD, Value1 = Imm(1)} },
        "int3"     => new InstructionDefinition[]{ new() {Opcode = 0xCC} },
        "invd"     => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x08} },
        "invlpg"   => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Extension = 7, Value1 = Mem(1)} },
        "in" => new InstructionDefinition[]{
            new() {Opcode = 0xE4, Value1 = Fixed("al"), Value2 = Imm(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xE5, Value1 = Fixed("ax"), Value2 = Imm(1)},
            new() {Opcode = 0xE5, Value1 = Fixed("eax"), Value2 = Imm(1)},
            new() {Opcode = 0xEC, Value1 = Fixed("al"), Value2 = Fixed("dx")},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xED, Value1 = Fixed("ax"), Value2 = Fixed("dx")},
            new() {Opcode = 0xED, Value1 = Fixed("eax"), Value2 = Fixed("dx")}
        },
        "insertps" => SseImmOps(LegacyPrefix.OperandSize66, 0x21, 4, OpcodeMap.OF3A),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsK(string name) => name switch
    {
        "kmovw" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x90, Value1 = KReg, Value2 = RegMem(8, RegisterType.Opmask, 2)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x91, Value1 = Mem(2), Value2 = KReg},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x92, Value1 = KReg, Value2 = Reg(4, OperandEncoding.RM)},
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x93, Value1 = Reg(4), Value2 = KRM}
        },
        "kmovb" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x90, Value1 = KReg, Value2 = RegMem(8, RegisterType.Opmask, 1)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x91, Value1 = Mem(1), Value2 = KReg},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x92, Value1 = KReg, Value2 = Reg(4, OperandEncoding.RM)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x93, Value1 = Reg(4), Value2 = KRM}
        },
        "kmovq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, RexW = true, Map = OpcodeMap.OF, Opcode = 0x90, Value1 = KReg, Value2 = RegMem(8, RegisterType.Opmask, 8)},
            new() {Scheme = EncodingScheme.Vex, RexW = true, Map = OpcodeMap.OF, Opcode = 0x91, Value1 = Mem(8), Value2 = KReg},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x92, Value1 = KReg, Value2 = Reg(8, OperandEncoding.RM)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x93, Value1 = Reg(8), Value2 = KRM}
        },
        "kmovd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x90, Value1 = KReg, Value2 = RegMem(8, RegisterType.Opmask, 4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x91, Value1 = Mem(4), Value2 = KReg},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x92, Value1 = KReg, Value2 = Reg(4, OperandEncoding.RM)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x93, Value1 = Reg(4), Value2 = KRM}
        },
        "kandw"    => OpmaskBinOps(LegacyPrefix.None, 0x41),
        "kandb"    => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x41),
        "kandq"    => OpmaskBinOps(LegacyPrefix.None, 0x41, rexW: true),
        "kandd"    => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x41, rexW: true),
        "kandnw"   => OpmaskBinOps(LegacyPrefix.None, 0x42),
        "kandnb"   => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x42),
        "kandnq"   => OpmaskBinOps(LegacyPrefix.None, 0x42, rexW: true),
        "kandnd"   => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x42, rexW: true),
        "korw"     => OpmaskBinOps(LegacyPrefix.None, 0x45),
        "korb"     => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x45),
        "korq"     => OpmaskBinOps(LegacyPrefix.None, 0x45, rexW: true),
        "kord"     => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x45, rexW: true),
        "kxnorw"   => OpmaskBinOps(LegacyPrefix.None, 0x46),
        "kxnorb"   => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x46),
        "kxnorq"   => OpmaskBinOps(LegacyPrefix.None, 0x46, rexW: true),
        "kxnord"   => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x46, rexW: true),
        "kxorw"    => OpmaskBinOps(LegacyPrefix.None, 0x47),
        "kxorb"    => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x47),
        "kxorq"    => OpmaskBinOps(LegacyPrefix.None, 0x47, rexW: true),
        "kxord"    => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x47, rexW: true),
        "kaddw"    => OpmaskBinOps(LegacyPrefix.None, 0x4A),
        "kaddb"    => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x4A),
        "kaddq"    => OpmaskBinOps(LegacyPrefix.None, 0x4A, rexW: true),
        "kaddd"    => OpmaskBinOps(LegacyPrefix.OperandSize66, 0x4A, rexW: true),
        "knotw"    => OpmaskUnaryOps(LegacyPrefix.None, 0x44),
        "knotb"    => OpmaskUnaryOps(LegacyPrefix.OperandSize66, 0x44),
        "knotq"    => OpmaskUnaryOps(LegacyPrefix.None, 0x44, rexW: true),
        "knotd"    => OpmaskUnaryOps(LegacyPrefix.OperandSize66, 0x44, rexW: true),
        "kortestw" => OpmaskUnaryOps(LegacyPrefix.None, 0x98),
        "kortestb" => OpmaskUnaryOps(LegacyPrefix.OperandSize66, 0x98),
        "kortestq" => OpmaskUnaryOps(LegacyPrefix.None, 0x98, rexW: true),
        "kortestd" => OpmaskUnaryOps(LegacyPrefix.OperandSize66, 0x98, rexW: true),
        "ktestw"   => OpmaskUnaryOps(LegacyPrefix.None, 0x99),
        "ktestb"   => OpmaskUnaryOps(LegacyPrefix.OperandSize66, 0x99),
        "ktestq"   => OpmaskUnaryOps(LegacyPrefix.None, 0x99, rexW: true),
        "ktestd"   => OpmaskUnaryOps(LegacyPrefix.OperandSize66, 0x99, rexW: true),
        "kshiftlw" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x32, rexW: true),
        "kshiftlb" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x32, rexW: false),
        "kshiftlq" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x33, rexW: true),
        "kshiftld" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x33, rexW: false),
        "kshiftrw" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x30, rexW: true),
        "kshiftrb" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x30, rexW: false),
        "kshiftrq" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x31, rexW: true),
        "kshiftrd" => OpmaskShiftOps(LegacyPrefix.OperandSize66, 0x31, rexW: false),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsL(string name) => name switch
    {
        "lea" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x8D, Value1 = Reg(2), Value2 = Mem(2)},
            new() {Opcode = 0x8D, Value1 = Reg(4), Value2 = Mem(4)},
            new() {RexW = true, Opcode = 0x8D, Value1 = Reg(8), Value2 = Mem(8)}
        },
        "lzcnt"   => BitScanOps(LegacyPrefix.RepF3, 0xBD),
        "lfence"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Opcode2 = 0xE8} },
        "lock"    => new InstructionDefinition[]{ new() {Opcode = 0xF0} },
        "lahf"    => new InstructionDefinition[]{ new() {Opcode = 0x9F} },
        "lodsb"   => new InstructionDefinition[]{ new() {Opcode = 0xAC} },
        "lodsw"   => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xAD} },
        "lodsd"   => new InstructionDefinition[]{ new() {Opcode = 0xAD} },
        "lodsq"   => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0xAD} },
        "lgdt"    => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Extension = 2, Value1 = Mem(8)} },
        "lidt"    => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Extension = 3, Value1 = Mem(8)} },
        "lldt"    => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x00, Extension = 2, Value1 = RegMem(2)} },
        "ltr"     => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x00, Extension = 3, Value1 = RegMem(2)} },
        "ldmxcsr" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 2, Value1 = Mem(4)} },
        "lddqu"   => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0xF0, Value1 = XmmReg, Value2 = Mem(16)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsM(string name) => name switch
    {
        // Note: ProgramRunner relies on mov[0] = mov r64, imm64, mov[1] = mov r/m64, r64,
        // mov[3] = mov r/m32, r32, mov[5] = mov r/m16, r16, mov[7] = mov r/m8, r8
        "mov" => new InstructionDefinition[]{
            new() {RexW = true, Opcode = 0xB8, Value1 = Reg(8, OperandEncoding.OpcodeAdd), Value2 = Imm(8)},
            new() {RexW = true, Opcode = 0x89, Value1 = RegMem(8), Value2 = Reg(8)},
            new() {RexW = true, Opcode = 0x8B, Value1 = Reg(8), Value2 = RegMem(8)},
            new() {Opcode = 0x89, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {Opcode = 0x8B, Value1 = Reg(4), Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x89, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x8B, Value1 = Reg(2), Value2 = RegMem(2)},
            new() {Opcode = 0x88, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Opcode = 0x8A, Value1 = Reg(1), Value2 = RegMem(1)},
            new() {Opcode = 0xB8, Value1 = Reg(4, OperandEncoding.OpcodeAdd), Value2 = Imm(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xB8, Value1 = Reg(2, OperandEncoding.OpcodeAdd), Value2 = Imm(2)},
            new() {Opcode = 0xB0, Value1 = Reg(1, OperandEncoding.OpcodeAdd), Value2 = Imm(1)},
            new() {RexW = true, Opcode = 0xC7, Extension = 0, Value1 = RegMem(8), Value2 = Imm(4, signed: true)},
            new() {Opcode = 0xC7, Extension = 0, Value1 = RegMem(4), Value2 = Imm(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xC7, Extension = 0, Value1 = RegMem(2), Value2 = Imm(2)},
            new() {Opcode = 0xC6, Extension = 0, Value1 = RegMem(1), Value2 = Imm(1)}
        },
        "movsx" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xBE, Value1 = Reg(2), Value2 = RegMem(1)},
            new() {Map = OpcodeMap.OF, Opcode = 0xBE, Value1 = Reg(4), Value2 = RegMem(1)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xBE, Value1 = Reg(8), Value2 = RegMem(1)},
            new() {Map = OpcodeMap.OF, Opcode = 0xBF, Value1 = Reg(4), Value2 = RegMem(2)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xBF, Value1 = Reg(8), Value2 = RegMem(2)}
        },
        "movsxd" => new InstructionDefinition[]{
            new() {RexW = true, Opcode = 0x63, Value1 = Reg(8), Value2 = RegMem(4)}
        },
        "movzx" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xB6, Value1 = Reg(2), Value2 = RegMem(1)},
            new() {Map = OpcodeMap.OF, Opcode = 0xB6, Value1 = Reg(4), Value2 = RegMem(1)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xB6, Value1 = Reg(8), Value2 = RegMem(1)},
            new() {Map = OpcodeMap.OF, Opcode = 0xB7, Value1 = Reg(4), Value2 = RegMem(2)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xB7, Value1 = Reg(8), Value2 = RegMem(2)}
        },
        "movbe" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0xF0, Value1 = Reg(2), Value2 = Mem(2)},
            new() {Map = OpcodeMap.OF38, Opcode = 0xF0, Value1 = Reg(4), Value2 = Mem(4)},
            new() {RexW = true, Map = OpcodeMap.OF38, Opcode = 0xF0, Value1 = Reg(8), Value2 = Mem(8)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0xF1, Value1 = Mem(2), Value2 = Reg(2)},
            new() {Map = OpcodeMap.OF38, Opcode = 0xF1, Value1 = Mem(4), Value2 = Reg(4)},
            new() {RexW = true, Map = OpcodeMap.OF38, Opcode = 0xF1, Value1 = Mem(8), Value2 = Reg(8)}
        },
        "mul"    => UnaryRmOps(0xF6, 0xF7, 4),
        "mulx" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, Opcode = 0xF6, Value1 = Reg(4), Value2 = Reg(4, OperandEncoding.VexVvvv), Value3 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF6, Value1 = Reg(8), Value2 = Reg(8, OperandEncoding.VexVvvv), Value3 = RegMem(8)}
        },
        "mfence" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Opcode2 = 0xF0} },
        "movsb"  => new InstructionDefinition[]{ new() {Opcode = 0xA4} },
        "movsw"  => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xA5} },
        "movsq"  => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0xA5} },
        // Note: ProgramRunner relies on movsd[0], movss[0], movq[0]
        "movsd" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x11, Value1 = Mem(8), Value2 = XmmReg},
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = XmmReg, Value2 = XmmMem64}
        },
        "movss" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x11, Value1 = Mem(4), Value2 = XmmReg},
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = XmmReg, Value2 = XmmMem32}
        },
        "movq" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x6E, Value1 = XmmReg, Value2 = RegMem(8)},
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x7E, Value1 = RegMem(8), Value2 = XmmReg},
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x7E, Value1 = XmmReg, Value2 = XmmMem64},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xD6, Value1 = Mem(8), Value2 = XmmReg}
        },
        "movd" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x6E, Value1 = XmmReg, Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x7E, Value1 = RegMem(4), Value2 = XmmReg}
        },
        "movaps"  => SseMovePackedOps(LegacyPrefix.None, 0x28, 0x29),
        "movups"  => SseMovePackedOps(LegacyPrefix.None, 0x10, 0x11),
        "movapd"  => SseMovePackedOps(LegacyPrefix.OperandSize66, 0x28, 0x29),
        "movupd"  => SseMovePackedOps(LegacyPrefix.OperandSize66, 0x10, 0x11),
        "movdqa"  => SseMovePackedOps(LegacyPrefix.OperandSize66, 0x6F, 0x7F),
        "movdqu"  => SseMovePackedOps(LegacyPrefix.RepF3, 0x6F, 0x7F),
        "movntps" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x2B, Value1 = Mem(16), Value2 = XmmReg} },
        "movntpd" => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x2B, Value1 = Mem(16), Value2 = XmmReg} },
        "movntdq" => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xE7, Value1 = Mem(16), Value2 = XmmReg} },
        "movhlps" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x12, Value1 = XmmReg, Value2 = XmmRM} },
        "movlhps" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x16, Value1 = XmmReg, Value2 = XmmRM} },
        "movmskps" => new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(4), Value2 = XmmRM},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(8), Value2 = XmmRM}
        },
        "movmskpd" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(4), Value2 = XmmRM},
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(8), Value2 = XmmRM}
        },
        "mulss" => SseOps(LegacyPrefix.RepF3, 0x59, 4),
        "mulsd" => SseOps(LegacyPrefix.RepneF2, 0x59, 8),
        "mulps" => SseOps(LegacyPrefix.None, 0x59),
        "mulpd" => SseOps(LegacyPrefix.OperandSize66, 0x59),
        "minss" => SseOps(LegacyPrefix.RepF3, 0x5D, 4),
        "minsd" => SseOps(LegacyPrefix.RepneF2, 0x5D, 8),
        "minps" => SseOps(LegacyPrefix.None, 0x5D),
        "minpd" => SseOps(LegacyPrefix.OperandSize66, 0x5D),
        "maxss" => SseOps(LegacyPrefix.RepF3, 0x5F, 4),
        "maxsd" => SseOps(LegacyPrefix.RepneF2, 0x5F, 8),
        "maxps" => SseOps(LegacyPrefix.None, 0x5F),
        "maxpd" => SseOps(LegacyPrefix.OperandSize66, 0x5F),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsN(string name) => name switch
    {
        "not" => UnaryRmOps(0xF6, 0xF7, 2),
        "neg" => UnaryRmOps(0xF6, 0xF7, 3),
        "nop" => new InstructionDefinition[]{ new() {Opcode = 0x90} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsO(string name) => name switch
    {
        "or" => AluOps(0x08, 0x0A, 1),
        "out" => new InstructionDefinition[]{
            new() {Opcode = 0xE6, Value1 = Imm(1), Value2 = Fixed("al")},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xE7, Value1 = Imm(1), Value2 = Fixed("ax")},
            new() {Opcode = 0xE7, Value1 = Imm(1), Value2 = Fixed("eax")},
            new() {Opcode = 0xEE, Value1 = Fixed("dx"), Value2 = Fixed("al")},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xEF, Value1 = Fixed("dx"), Value2 = Fixed("ax")},
            new() {Opcode = 0xEF, Value1 = Fixed("dx"), Value2 = Fixed("eax")}
        },
        "orps" => SseOps(LegacyPrefix.None, 0x56),
        "orpd" => SseOps(LegacyPrefix.OperandSize66, 0x56),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsP(string name) => name switch
    {
        "push" => new InstructionDefinition[]{
            new() {Opcode = 0x50, Value1 = Reg(8, OperandEncoding.OpcodeAdd)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x50, Value1 = Reg(2, OperandEncoding.OpcodeAdd)},
            new() {Opcode = 0xFF, Extension = 6, Value1 = Mem(8)},
            new() {Opcode = 0x6A, Value1 = Imm(1, signed: true)},
            new() {Opcode = 0x68, Value1 = Imm(4, signed: true)}
        },
        "pop" => new InstructionDefinition[]{
            new() {Opcode = 0x58, Value1 = Reg(8, OperandEncoding.OpcodeAdd)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x58, Value1 = Reg(2, OperandEncoding.OpcodeAdd)},
            new() {Opcode = 0x8F, Extension = 0, Value1 = Mem(8)}
        },
        "popcnt" => BitScanOps(LegacyPrefix.RepF3, 0xB8),
        "pdep" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, Opcode = 0xF5, Value1 = Reg(4), Value2 = Reg(4, OperandEncoding.VexVvvv), Value3 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF5, Value1 = Reg(8), Value2 = Reg(8, OperandEncoding.VexVvvv), Value3 = RegMem(8)}
        },
        "pext" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF38, Opcode = 0xF5, Value1 = Reg(4), Value2 = Reg(4, OperandEncoding.VexVvvv), Value3 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF5, Value1 = Reg(8), Value2 = Reg(8, OperandEncoding.VexVvvv), Value3 = RegMem(8)}
        },
        "pause"       => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.RepF3, Opcode = 0x90} },
        "pushfq"      => new InstructionDefinition[]{ new() {Opcode = 0x9C} },
        "popfq"       => new InstructionDefinition[]{ new() {Opcode = 0x9D} },
        "prefetchnta" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x18, Extension = 0, Value1 = Mem(1)} },
        "prefetcht0"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x18, Extension = 1, Value1 = Mem(1)} },
        "prefetcht1"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x18, Extension = 2, Value1 = Mem(1)} },
        "prefetcht2"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x18, Extension = 3, Value1 = Mem(1)} },
        "pclmulqdq"   => SseImmOps(LegacyPrefix.OperandSize66, 0x44, 16, OpcodeMap.OF3A),
        "pmovmskb" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xD7, Value1 = Reg(4), Value2 = XmmRM},
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0xD7, Value1 = Reg(8), Value2 = XmmRM}
        },
        "paddb"      => SseOps(LegacyPrefix.OperandSize66, 0xFC),
        "paddw"      => SseOps(LegacyPrefix.OperandSize66, 0xFD),
        "paddd"      => SseOps(LegacyPrefix.OperandSize66, 0xFE),
        "paddq"      => SseOps(LegacyPrefix.OperandSize66, 0xD4),
        "paddsb"     => SseOps(LegacyPrefix.OperandSize66, 0xEC),
        "paddsw"     => SseOps(LegacyPrefix.OperandSize66, 0xED),
        "paddusb"    => SseOps(LegacyPrefix.OperandSize66, 0xDC),
        "paddusw"    => SseOps(LegacyPrefix.OperandSize66, 0xDD),
        "psubb"      => SseOps(LegacyPrefix.OperandSize66, 0xF8),
        "psubw"      => SseOps(LegacyPrefix.OperandSize66, 0xF9),
        "psubd"      => SseOps(LegacyPrefix.OperandSize66, 0xFA),
        "psubq"      => SseOps(LegacyPrefix.OperandSize66, 0xFB),
        "psubsb"     => SseOps(LegacyPrefix.OperandSize66, 0xE8),
        "psubsw"     => SseOps(LegacyPrefix.OperandSize66, 0xE9),
        "psubusb"    => SseOps(LegacyPrefix.OperandSize66, 0xD8),
        "psubusw"    => SseOps(LegacyPrefix.OperandSize66, 0xD9),
        "pmullw"     => SseOps(LegacyPrefix.OperandSize66, 0xD5),
        "pmulhw"     => SseOps(LegacyPrefix.OperandSize66, 0xE5),
        "pmulhuw"    => SseOps(LegacyPrefix.OperandSize66, 0xE4),
        "pmuludq"    => SseOps(LegacyPrefix.OperandSize66, 0xF4),
        "pmaddwd"    => SseOps(LegacyPrefix.OperandSize66, 0xF5),
        "pmulld"     => SseOps(LegacyPrefix.OperandSize66, 0x40, 16, OpcodeMap.OF38),
        "pmuldq"     => SseOps(LegacyPrefix.OperandSize66, 0x28, 16, OpcodeMap.OF38),
        "pminub"     => SseOps(LegacyPrefix.OperandSize66, 0xDA),
        "pmaxub"     => SseOps(LegacyPrefix.OperandSize66, 0xDE),
        "pminsw"     => SseOps(LegacyPrefix.OperandSize66, 0xEA),
        "pmaxsw"     => SseOps(LegacyPrefix.OperandSize66, 0xEE),
        "pminsb"     => SseOps(LegacyPrefix.OperandSize66, 0x38, 16, OpcodeMap.OF38),
        "pmaxsb"     => SseOps(LegacyPrefix.OperandSize66, 0x3C, 16, OpcodeMap.OF38),
        "pminuw"     => SseOps(LegacyPrefix.OperandSize66, 0x3A, 16, OpcodeMap.OF38),
        "pmaxuw"     => SseOps(LegacyPrefix.OperandSize66, 0x3E, 16, OpcodeMap.OF38),
        "pminsd"     => SseOps(LegacyPrefix.OperandSize66, 0x39, 16, OpcodeMap.OF38),
        "pmaxsd"     => SseOps(LegacyPrefix.OperandSize66, 0x3D, 16, OpcodeMap.OF38),
        "pminud"     => SseOps(LegacyPrefix.OperandSize66, 0x3B, 16, OpcodeMap.OF38),
        "pmaxud"     => SseOps(LegacyPrefix.OperandSize66, 0x3F, 16, OpcodeMap.OF38),
        "pavgb"      => SseOps(LegacyPrefix.OperandSize66, 0xE0),
        "pavgw"      => SseOps(LegacyPrefix.OperandSize66, 0xE3),
        "psadbw"     => SseOps(LegacyPrefix.OperandSize66, 0xF6),
        "pabsb"      => SseOps(LegacyPrefix.OperandSize66, 0x1C, 16, OpcodeMap.OF38),
        "pabsw"      => SseOps(LegacyPrefix.OperandSize66, 0x1D, 16, OpcodeMap.OF38),
        "pabsd"      => SseOps(LegacyPrefix.OperandSize66, 0x1E, 16, OpcodeMap.OF38),
        "pand"       => SseOps(LegacyPrefix.OperandSize66, 0xDB),
        "pandn"      => SseOps(LegacyPrefix.OperandSize66, 0xDF),
        "por"        => SseOps(LegacyPrefix.OperandSize66, 0xEB),
        "pxor"       => SseOps(LegacyPrefix.OperandSize66, 0xEF),
        "pcmpeqb"    => SseOps(LegacyPrefix.OperandSize66, 0x74),
        "pcmpeqw"    => SseOps(LegacyPrefix.OperandSize66, 0x75),
        "pcmpeqd"    => SseOps(LegacyPrefix.OperandSize66, 0x76),
        "pcmpeqq"    => SseOps(LegacyPrefix.OperandSize66, 0x29, 16, OpcodeMap.OF38),
        "pcmpgtb"    => SseOps(LegacyPrefix.OperandSize66, 0x64),
        "pcmpgtw"    => SseOps(LegacyPrefix.OperandSize66, 0x65),
        "pcmpgtd"    => SseOps(LegacyPrefix.OperandSize66, 0x66),
        "pcmpgtq"    => SseOps(LegacyPrefix.OperandSize66, 0x37, 16, OpcodeMap.OF38),
        "ptest"      => SseOps(LegacyPrefix.OperandSize66, 0x17, 16, OpcodeMap.OF38),
        "psllw"      => SseShiftOps(0xF1, 0x71, 6),
        "pslld"      => SseShiftOps(0xF2, 0x72, 6),
        "psllq"      => SseShiftOps(0xF3, 0x73, 6),
        "psrlw"      => SseShiftOps(0xD1, 0x71, 2),
        "psrld"      => SseShiftOps(0xD2, 0x72, 2),
        "psrlq"      => SseShiftOps(0xD3, 0x73, 2),
        "psraw"      => SseShiftOps(0xE1, 0x71, 4),
        "psrad"      => SseShiftOps(0xE2, 0x72, 4),
        "pslldq"     => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x73, Extension = 7, Value1 = XmmRM, Value2 = Imm(1)} },
        "psrldq"     => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x73, Extension = 3, Value1 = XmmRM, Value2 = Imm(1)} },
        "pshufd"     => SseImmOps(LegacyPrefix.OperandSize66, 0x70),
        "pshufhw"    => SseImmOps(LegacyPrefix.RepF3, 0x70),
        "pshuflw"    => SseImmOps(LegacyPrefix.RepneF2, 0x70),
        "pshufb"     => SseOps(LegacyPrefix.OperandSize66, 0x00, 16, OpcodeMap.OF38),
        "punpcklbw"  => SseOps(LegacyPrefix.OperandSize66, 0x60),
        "punpcklwd"  => SseOps(LegacyPrefix.OperandSize66, 0x61),
        "punpckldq"  => SseOps(LegacyPrefix.OperandSize66, 0x62),
        "punpcklqdq" => SseOps(LegacyPrefix.OperandSize66, 0x6C),
        "punpckhbw"  => SseOps(LegacyPrefix.OperandSize66, 0x68),
        "punpckhwd"  => SseOps(LegacyPrefix.OperandSize66, 0x69),
        "punpckhdq"  => SseOps(LegacyPrefix.OperandSize66, 0x6A),
        "punpckhqdq" => SseOps(LegacyPrefix.OperandSize66, 0x6D),
        "packsswb"   => SseOps(LegacyPrefix.OperandSize66, 0x63),
        "packssdw"   => SseOps(LegacyPrefix.OperandSize66, 0x6B),
        "packuswb"   => SseOps(LegacyPrefix.OperandSize66, 0x67),
        "packusdw"   => SseOps(LegacyPrefix.OperandSize66, 0x2B, 16, OpcodeMap.OF38),
        "palignr"    => SseImmOps(LegacyPrefix.OperandSize66, 0x0F, 16, OpcodeMap.OF3A),
        "pblendw"    => SseImmOps(LegacyPrefix.OperandSize66, 0x0E, 16, OpcodeMap.OF3A),
        "pblendvb"   => SseOps(LegacyPrefix.OperandSize66, 0x10, 16, OpcodeMap.OF38),
        "pextrb" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x14, Value1 = RegMem(4, memSize: 1), Value2 = XmmReg, Value3 = Imm(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF3A, Opcode = 0x14, Value1 = RegMem(8, memSize: 1), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "pextrw" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC5, Value1 = Reg(4), Value2 = XmmRM, Value3 = Imm(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0xC5, Value1 = Reg(8), Value2 = XmmRM, Value3 = Imm(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x15, Value1 = Mem(2), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "pextrd" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x16, Value1 = RegMem(4), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "pextrq" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF3A, Opcode = 0x16, Value1 = RegMem(8), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "pinsrb" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x20, Value1 = XmmReg, Value2 = RegMem(4, memSize: 1), Value3 = Imm(1)}
        },
        "pinsrw" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC4, Value1 = XmmReg, Value2 = RegMem(4, memSize: 2), Value3 = Imm(1)}
        },
        "pinsrd" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x22, Value1 = XmmReg, Value2 = RegMem(4), Value3 = Imm(1)}
        },
        "pinsrq" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF3A, Opcode = 0x22, Value1 = XmmReg, Value2 = RegMem(8), Value3 = Imm(1)}
        },
        "pmovsxbw" => SseOps(LegacyPrefix.OperandSize66, 0x20, 8, OpcodeMap.OF38),
        "pmovsxbd" => SseOps(LegacyPrefix.OperandSize66, 0x21, 4, OpcodeMap.OF38),
        "pmovsxbq" => SseOps(LegacyPrefix.OperandSize66, 0x22, 2, OpcodeMap.OF38),
        "pmovsxwd" => SseOps(LegacyPrefix.OperandSize66, 0x23, 8, OpcodeMap.OF38),
        "pmovsxwq" => SseOps(LegacyPrefix.OperandSize66, 0x24, 4, OpcodeMap.OF38),
        "pmovsxdq" => SseOps(LegacyPrefix.OperandSize66, 0x25, 8, OpcodeMap.OF38),
        "pmovzxbw" => SseOps(LegacyPrefix.OperandSize66, 0x30, 8, OpcodeMap.OF38),
        "pmovzxbd" => SseOps(LegacyPrefix.OperandSize66, 0x31, 4, OpcodeMap.OF38),
        "pmovzxbq" => SseOps(LegacyPrefix.OperandSize66, 0x32, 2, OpcodeMap.OF38),
        "pmovzxwd" => SseOps(LegacyPrefix.OperandSize66, 0x33, 8, OpcodeMap.OF38),
        "pmovzxwq" => SseOps(LegacyPrefix.OperandSize66, 0x34, 4, OpcodeMap.OF38),
        "pmovzxdq" => SseOps(LegacyPrefix.OperandSize66, 0x35, 8, OpcodeMap.OF38),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsR(string name) => name switch
    {
        "rol" => ShiftOps(0),
        "ror" => ShiftOps(1),
        "rcl" => ShiftOps(2),
        "rcr" => ShiftOps(3),
        "rorx" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF3A, Opcode = 0xF0, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0xF0, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Imm(1)}
        },
        "ret"     => new InstructionDefinition[]{ new() {Opcode = 0xC3}, new() {Opcode = 0xC2, Value1 = Imm(2)} },
        "rdtsc"   => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x31} },
        "rdtscp"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Opcode2 = 0xF9} },
        "rdmsr"   => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x32} },
        "rdpmc"   => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x33} },
        "rep" or "repe" => new InstructionDefinition[]{ new() {Opcode = 0xF3} },
        "repne"   => new InstructionDefinition[]{ new() {Opcode = 0xF2} },
        "rdrand" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 6, Value1 = Reg(2, OperandEncoding.RM)},
            new() {Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 6, Value1 = Reg(4, OperandEncoding.RM)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 6, Value1 = Reg(8, OperandEncoding.RM)}
        },
        "rdseed" => new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 7, Value1 = Reg(2, OperandEncoding.RM)},
            new() {Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 7, Value1 = Reg(4, OperandEncoding.RM)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xC7, Extension = 7, Value1 = Reg(8, OperandEncoding.RM)}
        },
        "rcpss"   => SseOps(LegacyPrefix.RepF3, 0x53, 4),
        "rcpps"   => SseOps(LegacyPrefix.None, 0x53),
        "rsqrtss" => SseOps(LegacyPrefix.RepF3, 0x52, 4),
        "rsqrtps" => SseOps(LegacyPrefix.None, 0x52),
        "roundps" => SseImmOps(LegacyPrefix.OperandSize66, 0x08, 16, OpcodeMap.OF3A),
        "roundpd" => SseImmOps(LegacyPrefix.OperandSize66, 0x09, 16, OpcodeMap.OF3A),
        "roundss" => SseImmOps(LegacyPrefix.OperandSize66, 0x0A, 4, OpcodeMap.OF3A),
        "roundsd" => SseImmOps(LegacyPrefix.OperandSize66, 0x0B, 8, OpcodeMap.OF3A),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsS(string name) => name switch
    {
        "sbb" => AluOps(0x18, 0x1A, 3),
        "sub" => AluOps(0x28, 0x2A, 5),
        "shl" or "sal" => ShiftOps(4),
        "shr"  => ShiftOps(5),
        "sar"  => ShiftOps(7),
        "shld" => DoubleShiftOps(0xA4, 0xA5),
        "shrd" => DoubleShiftOps(0xAC, 0xAD),
        "sarx" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF38, Opcode = 0xF7, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Reg(4, OperandEncoding.VexVvvv)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF7, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Reg(8, OperandEncoding.VexVvvv)}
        },
        "shlx" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0xF7, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Reg(4, OperandEncoding.VexVvvv)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF7, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Reg(8, OperandEncoding.VexVvvv)}
        },
        "shrx" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, Opcode = 0xF7, Value1 = Reg(4), Value2 = RegMem(4), Value3 = Reg(4, OperandEncoding.VexVvvv)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF38, RexW = true, Opcode = 0xF7, Value1 = Reg(8), Value2 = RegMem(8), Value3 = Reg(8, OperandEncoding.VexVvvv)}
        },
        "seto"                         => SetccOps(0x90),
        "setno"                        => SetccOps(0x91),
        "setb" or "setc" or "setnae"   => SetccOps(0x92),
        "setae" or "setnb" or "setnc"  => SetccOps(0x93),
        "sete" or "setz"               => SetccOps(0x94),
        "setne" or "setnz"             => SetccOps(0x95),
        "setbe" or "setna"             => SetccOps(0x96),
        "seta" or "setnbe"             => SetccOps(0x97),
        "sets"                         => SetccOps(0x98),
        "setns"                        => SetccOps(0x99),
        "setp" or "setpe"              => SetccOps(0x9A),
        "setnp" or "setpo"             => SetccOps(0x9B),
        "setl" or "setnge"             => SetccOps(0x9C),
        "setge" or "setnl"             => SetccOps(0x9D),
        "setle" or "setng"             => SetccOps(0x9E),
        "setg" or "setnle"             => SetccOps(0x9F),
        "syscall"     => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x05} },
        "sysret"      => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x07} },
        "sfence"      => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Opcode2 = 0xF8} },
        "stc"         => new InstructionDefinition[]{ new() {Opcode = 0xF9} },
        "std"         => new InstructionDefinition[]{ new() {Opcode = 0xFD} },
        "sti"         => new InstructionDefinition[]{ new() {Opcode = 0xFB} },
        "sahf"        => new InstructionDefinition[]{ new() {Opcode = 0x9E} },
        "stosb"       => new InstructionDefinition[]{ new() {Opcode = 0xAA} },
        "stosw"       => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xAB} },
        "stosd"       => new InstructionDefinition[]{ new() {Opcode = 0xAB} },
        "stosq"       => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0xAB} },
        "scasb"       => new InstructionDefinition[]{ new() {Opcode = 0xAE} },
        "scasw"       => new InstructionDefinition[]{ new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xAF} },
        "scasd"       => new InstructionDefinition[]{ new() {Opcode = 0xAF} },
        "scasq"       => new InstructionDefinition[]{ new() {RexW = true, Opcode = 0xAF} },
        "swapgs"      => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Opcode2 = 0xF8} },
        "sgdt"        => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Extension = 0, Value1 = Mem(8)} },
        "sidt"        => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Extension = 1, Value1 = Mem(8)} },
        "sldt"        => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x00, Extension = 0, Value1 = RegMem(2)} },
        "str"         => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x00, Extension = 1, Value1 = RegMem(2)} },
        "stmxcsr"     => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 3, Value1 = Mem(4)} },
        "sha1rnds4"   => SseImmOps(LegacyPrefix.None, 0xCC, 16, OpcodeMap.OF3A),
        "sha1nexte"   => SseOps(LegacyPrefix.None, 0xC8, 16, OpcodeMap.OF38),
        "sha1msg1"    => SseOps(LegacyPrefix.None, 0xC9, 16, OpcodeMap.OF38),
        "sha1msg2"    => SseOps(LegacyPrefix.None, 0xCA, 16, OpcodeMap.OF38),
        "sha256rnds2" => SseOps(LegacyPrefix.None, 0xCB, 16, OpcodeMap.OF38),
        "sha256msg1"  => SseOps(LegacyPrefix.None, 0xCC, 16, OpcodeMap.OF38),
        "sha256msg2"  => SseOps(LegacyPrefix.None, 0xCD, 16, OpcodeMap.OF38),
        "subss"       => SseOps(LegacyPrefix.RepF3, 0x5C, 4),
        "subsd"       => SseOps(LegacyPrefix.RepneF2, 0x5C, 8),
        "subps"       => SseOps(LegacyPrefix.None, 0x5C),
        "subpd"       => SseOps(LegacyPrefix.OperandSize66, 0x5C),
        "sqrtss"      => SseOps(LegacyPrefix.RepF3, 0x51, 4),
        "sqrtsd"      => SseOps(LegacyPrefix.RepneF2, 0x51, 8),
        "sqrtps"      => SseOps(LegacyPrefix.None, 0x51),
        "sqrtpd"      => SseOps(LegacyPrefix.OperandSize66, 0x51),
        "shufps"      => SseImmOps(LegacyPrefix.None, 0xC6),
        "shufpd"      => SseImmOps(LegacyPrefix.OperandSize66, 0xC6),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsT(string name) => name switch
    {
        "test" => new InstructionDefinition[]{
            new() {Opcode = 0x84, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x85, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Opcode = 0x85, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {RexW = true, Opcode = 0x85, Value1 = RegMem(8), Value2 = Reg(8)},
            new() {RexW = true, Opcode = 0xF7, Extension = 0, Value1 = RegMem(8), Value2 = Imm(4, signed: true)},
            new() {Opcode = 0xF7, Extension = 0, Value1 = RegMem(4), Value2 = Imm(4)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0xF7, Extension = 0, Value1 = RegMem(2), Value2 = Imm(2)},
            new() {Opcode = 0xF6, Extension = 0, Value1 = RegMem(1), Value2 = Imm(1)}
        },
        "tzcnt" => BitScanOps(LegacyPrefix.RepF3, 0xBC),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsU(string name) => name switch
    {
        "ud2"      => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x0B} },
        "ucomiss"  => SseOps(LegacyPrefix.None, 0x2E, 4),
        "ucomisd"  => SseOps(LegacyPrefix.OperandSize66, 0x2E, 8),
        "unpcklps" => SseOps(LegacyPrefix.None, 0x14),
        "unpckhps" => SseOps(LegacyPrefix.None, 0x15),
        "unpcklpd" => SseOps(LegacyPrefix.OperandSize66, 0x14),
        "unpckhpd" => SseOps(LegacyPrefix.OperandSize66, 0x15),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsV(string name)
    {
        if (name.Length < 2) return null;
        return name[1] switch
        {
            'a' => GetInstructionsVA(name),
            'b' => GetInstructionsVB(name),
            'c' => GetInstructionsVC(name),
            'd' => GetInstructionsVD(name),
            'e' => GetInstructionsVE(name),
            'f' => GetInstructionsVF(name),
            'h' => GetInstructionsVH(name),
            'i' => GetInstructionsVI(name),
            'l' => GetInstructionsVL(name),
            'm' => GetInstructionsVM(name),
            'o' => GetInstructionsVO(name),
            'p' => GetInstructionsVP(name),
            'r' => GetInstructionsVR(name),
            's' => GetInstructionsVS(name),
            'u' => GetInstructionsVU(name),
            'x' => GetInstructionsVX(name),
            'z' => GetInstructionsVZ(name),
            _ => null
        };
    }

    private static InstructionDefinition[] GetInstructionsVA(string name) => name switch
    {
        "vaddss"           => VexScalarOps(LegacyPrefix.RepF3, 0x58, 4),
        "vaddsd"           => VexScalarOps(LegacyPrefix.RepneF2, 0x58, 8),
        "vaddps"           => VexPackedOps(LegacyPrefix.None, 0x58),
        "vaddpd"           => VexPackedOps(LegacyPrefix.OperandSize66, 0x58, evexW: true),
        "vaddsubps"        => VexPackedOps(LegacyPrefix.RepneF2, 0xD0, evex: false),
        "vaddsubpd"        => VexPackedOps(LegacyPrefix.OperandSize66, 0xD0, evex: false),
        "vandps"           => VexPackedOps(LegacyPrefix.None, 0x54),
        "vandpd"           => VexPackedOps(LegacyPrefix.OperandSize66, 0x54, evexW: true),
        "vandnps"          => VexPackedOps(LegacyPrefix.None, 0x55),
        "vandnpd"          => VexPackedOps(LegacyPrefix.OperandSize66, 0x55, evexW: true),
        "vaesimc"          => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0xDB, Value1 = XmmReg, Value2 = XmmMem128} },
        "vaesenc"          => VexPackedOps(LegacyPrefix.OperandSize66, 0xDC, OpcodeMap.OF38),
        "vaesenclast"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xDD, OpcodeMap.OF38),
        "vaesdec"          => VexPackedOps(LegacyPrefix.OperandSize66, 0xDE, OpcodeMap.OF38),
        "vaesdeclast"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xDF, OpcodeMap.OF38),
        "vaeskeygenassist" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0xDF, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVB(string name) => name switch
    {
        "vbroadcastss" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x18, Value1 = XmmReg, Value2 = XmmMem32},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x18, Value1 = YmmReg, Value2 = XmmMem32}
        },
        "vbroadcastsd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x19, Value1 = YmmReg, Value2 = XmmMem64}
        },
        "vblendps" => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x0C, OpcodeMap.OF3A),
        "vblendpd" => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x0D, OpcodeMap.OF3A),
        "vblendvps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x4A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = XmmImm4},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x4A, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = YmmImm4}
        },
        "vblendvpd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x4B, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = XmmImm4},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x4B, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = YmmImm4}
        },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVC(string name) => name switch
    {
        "vcomiss"   => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x2F, Value1 = XmmReg, Value2 = XmmMem32} },
        "vcomisd"   => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x2F, Value1 = XmmReg, Value2 = XmmMem64} },
        "vcmpss" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem32, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = KReg, Value2 = XmmVvvv, Value3 = XmmMem32, Value4 = Imm(1)}
        },
        "vcmpsd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem64, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, RexW = true, Opcode = 0xC2, Value1 = KReg, Value2 = XmmVvvv, Value3 = XmmMem64, Value4 = Imm(1)}
        },
        "vcmpps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = KReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = KReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = KReg, Value2 = ZmmVvvv, Value3 = ZmmMem512, Value4 = Imm(1)}
        },
        "vcmppd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC2, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, RexW = true, Opcode = 0xC2, Value1 = KReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, RexW = true, Opcode = 0xC2, Value1 = KReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, RexW = true, Opcode = 0xC2, Value1 = KReg, Value2 = ZmmVvvv, Value3 = ZmmMem512, Value4 = Imm(1)}
        },
        "vcompressps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x8A, Value1 = XmmMem128, Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x8A, Value1 = YmmMem256, Value2 = YmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x8A, Value1 = ZmmMem512, Value2 = ZmmReg}
        },
        "vcompresspd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x8A, Value1 = XmmMem128, Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x8A, Value1 = YmmMem256, Value2 = YmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x8A, Value1 = ZmmMem512, Value2 = ZmmReg}
        },
        "vcvtss2sd" => VexScalarOps(LegacyPrefix.RepF3, 0x5A, 4),
        "vcvtsd2ss" => VexScalarOps(LegacyPrefix.RepneF2, 0x5A, 8),
        "vcvtps2pd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x5A, Value1 = XmmReg, Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Map = OpcodeMap.OF, Opcode = 0x5A, Value1 = YmmReg, Value2 = XmmMem128}
        },
        "vcvtpd2ps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x5A, Value1 = XmmReg, Value2 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x5A, Value1 = XmmReg, Value2 = YmmMem256}
        },
        "vcvtdq2ps" => VexUnaryPackedOps(LegacyPrefix.None, 0x5B),
        "vcvtdq2pd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0xE6, Value1 = XmmReg, Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0xE6, Value1 = YmmReg, Value2 = XmmMem128}
        },
        "vcvtps2dq" => VexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x5B),
        "vcvtpd2dq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0xE6, Value1 = XmmReg, Value2 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0xE6, Value1 = XmmReg, Value2 = YmmMem256}
        },
        "vcvttps2dq" => VexUnaryPackedOps(LegacyPrefix.RepF3, 0x5B),
        "vcvttpd2dq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xE6, Value1 = XmmReg, Value2 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xE6, Value1 = XmmReg, Value2 = YmmMem256}
        },
        "vcvtsi2ss" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(8)}
        },
        "vcvtsi2sd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(8)}
        },
        "vcvtss2si" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(4), Value2 = XmmMem32},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(8), Value2 = XmmMem32}
        },
        "vcvtsd2si" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(4), Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2D, Value1 = Reg(8), Value2 = XmmMem64}
        },
        "vcvttss2si" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(4), Value2 = XmmMem32},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(8), Value2 = XmmMem32}
        },
        "vcvttsd2si" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(4), Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, RexW = true, Map = OpcodeMap.OF, Opcode = 0x2C, Value1 = Reg(8), Value2 = XmmMem64}
        },
        "vcvtph2ps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x13, Value1 = XmmReg, Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x13, Value1 = YmmReg, Value2 = XmmMem128}
        },
        "vcvtps2ph" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x1D, Value1 = XmmMem64, Value2 = XmmReg, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x1D, Value1 = XmmMem128, Value2 = YmmReg, Value3 = Imm(1)}
        },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVD(string name) => name switch
    {
        "vdivss" => VexScalarOps(LegacyPrefix.RepF3, 0x5E, 4),
        "vdivsd" => VexScalarOps(LegacyPrefix.RepneF2, 0x5E, 8),
        "vdivps" => VexPackedOps(LegacyPrefix.None, 0x5E),
        "vdivpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x5E, evexW: true),
        "vdpps"  => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x40, OpcodeMap.OF3A),
        "vdppd"  => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x41, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVE(string name) => name switch
    {
        "vextractf128" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x19, Value1 = XmmMem128, Value2 = YmmReg, Value3 = Imm(1)} },
        "vextracti128" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x39, Value1 = XmmMem128, Value2 = YmmReg, Value3 = Imm(1)} },
        "vextractps"   => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x17, Value1 = RegMem(4), Value2 = XmmReg, Value3 = Imm(1)} },
        "vexpandps"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x88, OpcodeMap.OF38, rexW: false),
        "vexpandpd"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x88, OpcodeMap.OF38, rexW: true),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVF(string name) => name switch
    {
        "vfmadd132ps"  => FmaOps(0x98, isDouble: false),
        "vfmadd213ps"  => FmaOps(0xA8, isDouble: false),
        "vfmadd231ps"  => FmaOps(0xB8, isDouble: false),
        "vfmadd132pd"  => FmaOps(0x98, isDouble: true),
        "vfmadd213pd"  => FmaOps(0xA8, isDouble: true),
        "vfmadd231pd"  => FmaOps(0xB8, isDouble: true),
        "vfmadd132ss"  => FmaOps(0x99, isDouble: false, isScalar: true),
        "vfmadd213ss"  => FmaOps(0xA9, isDouble: false, isScalar: true),
        "vfmadd231ss"  => FmaOps(0xB9, isDouble: false, isScalar: true),
        "vfmadd132sd"  => FmaOps(0x99, isDouble: true, isScalar: true),
        "vfmadd213sd"  => FmaOps(0xA9, isDouble: true, isScalar: true),
        "vfmadd231sd"  => FmaOps(0xB9, isDouble: true, isScalar: true),
        "vfmsub132ps"  => FmaOps(0x9A, isDouble: false),
        "vfmsub213ps"  => FmaOps(0xAA, isDouble: false),
        "vfmsub231ps"  => FmaOps(0xBA, isDouble: false),
        "vfmsub132pd"  => FmaOps(0x9A, isDouble: true),
        "vfmsub213pd"  => FmaOps(0xAA, isDouble: true),
        "vfmsub231pd"  => FmaOps(0xBA, isDouble: true),
        "vfnmadd132ps" => FmaOps(0x9C, isDouble: false),
        "vfnmadd213ps" => FmaOps(0xAC, isDouble: false),
        "vfnmadd231ps" => FmaOps(0xBC, isDouble: false),
        "vfnmadd132pd" => FmaOps(0x9C, isDouble: true),
        "vfnmadd213pd" => FmaOps(0xAC, isDouble: true),
        "vfnmadd231pd" => FmaOps(0xBC, isDouble: true),
        "vfnmsub132ps" => FmaOps(0x9E, isDouble: false),
        "vfnmsub213ps" => FmaOps(0xAE, isDouble: false),
        "vfnmsub231ps" => FmaOps(0xBE, isDouble: false),
        "vfnmsub132pd" => FmaOps(0x9E, isDouble: true),
        "vfnmsub213pd" => FmaOps(0xAE, isDouble: true),
        "vfnmsub231pd" => FmaOps(0xBE, isDouble: true),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVH(string name) => name switch
    {
        "vhaddps" => VexPackedOps(LegacyPrefix.RepneF2, 0x7C),
        "vhaddpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x7C),
        "vhsubps" => VexPackedOps(LegacyPrefix.RepneF2, 0x7D),
        "vhsubpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x7D),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVI(string name) => name switch
    {
        "vinsertf128" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x18, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)} },
        "vinserti128" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x38, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = XmmMem128, Value4 = Imm(1)} },
        "vinsertps"   => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x21, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem32, Value4 = Imm(1)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVL(string name) => name switch
    {
        "vlddqu" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0xF0, Value1 = XmmReg, Value2 = Mem(16)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0xF0, Value1 = YmmReg, Value2 = Mem(32)}
        },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVM(string name) => name switch
    {
        "vmovaps"   => VexMovePackedOps(LegacyPrefix.None, 0x28, 0x29),
        "vmovups"   => VexMovePackedOps(LegacyPrefix.None, 0x10, 0x11),
        "vmovapd"   => VexMovePackedOps(LegacyPrefix.OperandSize66, 0x28, 0x29, evexW: true),
        "vmovupd"   => VexMovePackedOps(LegacyPrefix.OperandSize66, 0x10, 0x11, evexW: true),
        "vmovdqa"   => VexMovePackedOps(LegacyPrefix.OperandSize66, 0x6F, 0x7F),
        "vmovdqu"   => VexMovePackedOps(LegacyPrefix.RepF3, 0x6F, 0x7F),
        "vmovdqa32" => EvexMovePackedOps(LegacyPrefix.OperandSize66, 0x6F, 0x7F, rexW: false),
        "vmovdqa64" => EvexMovePackedOps(LegacyPrefix.OperandSize66, 0x6F, 0x7F, rexW: true),
        "vmovdqu8"  => EvexMovePackedOps(LegacyPrefix.RepneF2, 0x6F, 0x7F, rexW: false),
        "vmovdqu16" => EvexMovePackedOps(LegacyPrefix.RepneF2, 0x6F, 0x7F, rexW: true),
        "vmovdqu32" => EvexMovePackedOps(LegacyPrefix.RepF3, 0x6F, 0x7F, rexW: false),
        "vmovdqu64" => EvexMovePackedOps(LegacyPrefix.RepF3, 0x6F, 0x7F, rexW: true),
        "vmovss" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = XmmReg, Value2 = Mem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x11, Value1 = Mem(4), Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmRM}
        },
        "vmovsd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = XmmReg, Value2 = Mem(8)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x11, Value1 = Mem(8), Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmRM}
        },
        "vmovd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x6E, Value1 = XmmReg, Value2 = RegMem(4)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x7E, Value1 = RegMem(4), Value2 = XmmReg}
        },
        "vmovq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x6E, Value1 = XmmReg, Value2 = RegMem(8)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x7E, Value1 = RegMem(8), Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x7E, Value1 = XmmReg, Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xD6, Value1 = Mem(8), Value2 = XmmReg}
        },
        "vmovhlps" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x12, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmRM} },
        "vmovlhps" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x16, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmRM} },
        "vmovntps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x2B, Value1 = Mem(16), Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Map = OpcodeMap.OF, Opcode = 0x2B, Value1 = Mem(32), Value2 = YmmReg}
        },
        "vmovntpd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x2B, Value1 = Mem(16), Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x2B, Value1 = Mem(32), Value2 = YmmReg}
        },
        "vmovntdq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xE7, Value1 = Mem(16), Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xE7, Value1 = Mem(32), Value2 = YmmReg}
        },
        "vmovmskps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(4), Value2 = XmmRM},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(4), Value2 = YmmRM}
        },
        "vmovmskpd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(4), Value2 = XmmRM},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x50, Value1 = Reg(4), Value2 = YmmRM}
        },
        "vmulss" => VexScalarOps(LegacyPrefix.RepF3, 0x59, 4),
        "vmulsd" => VexScalarOps(LegacyPrefix.RepneF2, 0x59, 8),
        "vmulps" => VexPackedOps(LegacyPrefix.None, 0x59),
        "vmulpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x59, evexW: true),
        "vminss" => VexScalarOps(LegacyPrefix.RepF3, 0x5D, 4),
        "vminsd" => VexScalarOps(LegacyPrefix.RepneF2, 0x5D, 8),
        "vminps" => VexPackedOps(LegacyPrefix.None, 0x5D),
        "vminpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x5D, evexW: true),
        "vmaxss" => VexScalarOps(LegacyPrefix.RepF3, 0x5F, 4),
        "vmaxsd" => VexScalarOps(LegacyPrefix.RepneF2, 0x5F, 8),
        "vmaxps" => VexPackedOps(LegacyPrefix.None, 0x5F),
        "vmaxpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x5F, evexW: true),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVO(string name) => name switch
    {
        "vorps" => VexPackedOps(LegacyPrefix.None, 0x56),
        "vorpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x56, evexW: true),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVP(string name) => name switch
    {
        "vpbroadcastb" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x78, Value1 = XmmReg, Value2 = RegMem(16, RegisterType.SSE, 1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x78, Value1 = YmmReg, Value2 = RegMem(16, RegisterType.SSE, 1)}
        },
        "vpbroadcastw" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x79, Value1 = XmmReg, Value2 = RegMem(16, RegisterType.SSE, 2)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x79, Value1 = YmmReg, Value2 = RegMem(16, RegisterType.SSE, 2)}
        },
        "vpbroadcastd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x58, Value1 = XmmReg, Value2 = XmmMem32},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x58, Value1 = YmmReg, Value2 = XmmMem32}
        },
        "vpbroadcastq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x59, Value1 = XmmReg, Value2 = XmmMem64},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x59, Value1 = YmmReg, Value2 = XmmMem64}
        },
        "vpermilps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x0C, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x0C, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x04, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x04, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vpermilpd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x0D, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x0D, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x05, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x05, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vperm2f128" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x06, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)} },
        "vperm2i128" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x46, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = Imm(1)} },
        "vpermd"     => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x36, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256} },
        "vpermps"    => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x16, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256} },
        "vpermq"     => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0x00, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)} },
        "vpermpd"    => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0x01, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)} },
        "vpclmulqdq" => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x44, OpcodeMap.OF3A),
        "vpmovmskb" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xD7, Value1 = Reg(4), Value2 = XmmRM},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xD7, Value1 = Reg(4), Value2 = YmmRM}
        },
        "vpaddb"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xFC),
        "vpaddw"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xFD),
        "vpaddd"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xFE),
        "vpaddq"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xD4),
        "vpaddsb"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xEC),
        "vpaddsw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xED),
        "vpaddusb"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xDC),
        "vpaddusw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xDD),
        "vpsubb"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xF8),
        "vpsubw"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xF9),
        "vpsubd"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xFA),
        "vpsubq"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xFB),
        "vpsubsb"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xE8),
        "vpsubsw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xE9),
        "vpsubusb"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xD8),
        "vpsubusw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xD9),
        "vpmullw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xD5),
        "vpmulhw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xE5),
        "vpmulhuw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xE4),
        "vpmuludq"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xF4),
        "vpmulld"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x40, OpcodeMap.OF38),
        "vpmuldq"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x28, OpcodeMap.OF38),
        "vpmaddwd"    => VexPackedOps(LegacyPrefix.OperandSize66, 0xF5),
        "vpmaddubsw"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x04, OpcodeMap.OF38),
        "vpmulhrsw"   => VexPackedOps(LegacyPrefix.OperandSize66, 0x0B, OpcodeMap.OF38),
        "vpavgb"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xE0),
        "vpavgw"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xE3),
        "vpsadbw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xF6),
        "vpabsb"      => VexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x1C, OpcodeMap.OF38),
        "vpabsw"      => VexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x1D, OpcodeMap.OF38),
        "vpabsd"      => VexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x1E, OpcodeMap.OF38),
        "vpsignb"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x08, OpcodeMap.OF38),
        "vpsignw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x09, OpcodeMap.OF38),
        "vpsignd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x0A, OpcodeMap.OF38),
        "vphaddw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x01, OpcodeMap.OF38),
        "vphaddd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x02, OpcodeMap.OF38),
        "vphaddsw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x03, OpcodeMap.OF38),
        "vphsubw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x05, OpcodeMap.OF38),
        "vphsubd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x06, OpcodeMap.OF38),
        "vphsubsw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x07, OpcodeMap.OF38),
        "vpand"       => VexPackedOps(LegacyPrefix.OperandSize66, 0xDB),
        "vpandn"      => VexPackedOps(LegacyPrefix.OperandSize66, 0xDF),
        "vpor"        => VexPackedOps(LegacyPrefix.OperandSize66, 0xEB),
        "vpxor"       => VexPackedOps(LegacyPrefix.OperandSize66, 0xEF),
        "vpcmpeqb"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x74),
        "vpcmpeqw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x75),
        "vpcmpeqd"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x76),
        "vpcmpeqq"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x29, OpcodeMap.OF38),
        "vpcmpgtb"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x64),
        "vpcmpgtw"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x65),
        "vpcmpgtd"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x66),
        "vpcmpgtq"    => VexPackedOps(LegacyPrefix.OperandSize66, 0x37, OpcodeMap.OF38),
        "vpminub"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xDA),
        "vpmaxub"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xDE),
        "vpminsw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xEA),
        "vpmaxsw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0xEE),
        "vpminsb"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x38, OpcodeMap.OF38),
        "vpmaxsb"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x3C, OpcodeMap.OF38),
        "vpminuw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x3A, OpcodeMap.OF38),
        "vpmaxuw"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x3E, OpcodeMap.OF38),
        "vpminsd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x39, OpcodeMap.OF38),
        "vpmaxsd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x3D, OpcodeMap.OF38),
        "vpminud"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x3B, OpcodeMap.OF38),
        "vpmaxud"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x3F, OpcodeMap.OF38),
        "vpsllw"      => VexIntShiftOps(0xF1, 0x71, 6),
        "vpslld"      => VexIntShiftOps(0xF2, 0x72, 6),
        "vpsllq"      => VexIntShiftOps(0xF3, 0x73, 6),
        "vpsrlw"      => VexIntShiftOps(0xD1, 0x71, 2),
        "vpsrld"      => VexIntShiftOps(0xD2, 0x72, 2),
        "vpsrlq"      => VexIntShiftOps(0xD3, 0x73, 2),
        "vpsraw"      => VexIntShiftOps(0xE1, 0x71, 4),
        "vpsrad"      => VexIntShiftOps(0xE2, 0x72, 4),
        "vpslldq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x73, Extension = 7, Value1 = XmmVvvv, Value2 = XmmRM, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x73, Extension = 7, Value1 = YmmVvvv, Value2 = YmmRM, Value3 = Imm(1)}
        },
        "vpsrldq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x73, Extension = 3, Value1 = XmmVvvv, Value2 = XmmRM, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x73, Extension = 3, Value1 = YmmVvvv, Value2 = YmmRM, Value3 = Imm(1)}
        },
        "vpsllvd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x47, OpcodeMap.OF38, rexW: false),
        "vpsllvq"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x47, OpcodeMap.OF38, rexW: true),
        "vpsrlvd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x45, OpcodeMap.OF38, rexW: false),
        "vpsrlvq"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x45, OpcodeMap.OF38, rexW: true),
        "vpsravd"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x46, OpcodeMap.OF38, rexW: false),
        "vpshufd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x70, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x70, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vpshufhw" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x70, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x70, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vpshuflw" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x70, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x70, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vpshufb"     => VexPackedOps(LegacyPrefix.OperandSize66, 0x00, OpcodeMap.OF38),
        "vptest"      => VexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x17, OpcodeMap.OF38),
        "vpunpcklbw"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x60),
        "vpunpcklwd"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x61),
        "vpunpckldq"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x62),
        "vpunpcklqdq" => VexPackedOps(LegacyPrefix.OperandSize66, 0x6C),
        "vpunpckhbw"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x68),
        "vpunpckhwd"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x69),
        "vpunpckhdq"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x6A),
        "vpunpckhqdq" => VexPackedOps(LegacyPrefix.OperandSize66, 0x6D),
        "vpacksswb"   => VexPackedOps(LegacyPrefix.OperandSize66, 0x63),
        "vpackssdw"   => VexPackedOps(LegacyPrefix.OperandSize66, 0x6B),
        "vpackuswb"   => VexPackedOps(LegacyPrefix.OperandSize66, 0x67),
        "vpackusdw"   => VexPackedOps(LegacyPrefix.OperandSize66, 0x2B, OpcodeMap.OF38),
        "vpalignr"    => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x0F, OpcodeMap.OF3A),
        "vpblendw"    => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x0E, OpcodeMap.OF3A),
        "vpblendd"    => VexPackedImmOps(LegacyPrefix.OperandSize66, 0x02, OpcodeMap.OF3A),
        "vpblendvb" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x4C, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem128, Value4 = XmmImm4},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x4C, Value1 = YmmReg, Value2 = YmmVvvv, Value3 = YmmMem256, Value4 = YmmImm4}
        },
        "vpextrb" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x14, Value1 = RegMem(4, memSize: 1), Value2 = XmmReg, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF3A, Opcode = 0x14, Value1 = RegMem(8, memSize: 1), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "vpextrw" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC5, Value1 = Reg(4), Value2 = XmmRM, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0xC5, Value1 = Reg(8), Value2 = XmmRM, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x15, Value1 = Mem(2), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "vpextrd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x16, Value1 = RegMem(4), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "vpextrq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF3A, Opcode = 0x16, Value1 = RegMem(8), Value2 = XmmReg, Value3 = Imm(1)}
        },
        "vpinsrb" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x20, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(4, memSize: 1), Value4 = Imm(1)}
        },
        "vpinsrw" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC4, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(4, memSize: 2), Value4 = Imm(1)}
        },
        "vpinsrd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x22, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(4), Value4 = Imm(1)}
        },
        "vpinsrq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF3A, Opcode = 0x22, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = RegMem(8), Value4 = Imm(1)}
        },
        "vpmovsxbw" => VexExtendOps(0x20, 8, 16),
        "vpmovsxbd" => VexExtendOps(0x21, 4, 8),
        "vpmovsxbq" => VexExtendOps(0x22, 2, 4),
        "vpmovsxwd" => VexExtendOps(0x23, 8, 16),
        "vpmovsxwq" => VexExtendOps(0x24, 4, 8),
        "vpmovsxdq" => VexExtendOps(0x25, 8, 16),
        "vpmovzxbw" => VexExtendOps(0x30, 8, 16),
        "vpmovzxbd" => VexExtendOps(0x31, 4, 8),
        "vpmovzxbq" => VexExtendOps(0x32, 2, 4),
        "vpmovzxwd" => VexExtendOps(0x33, 8, 16),
        "vpmovzxwq" => VexExtendOps(0x34, 4, 8),
        "vpmovzxdq" => VexExtendOps(0x35, 8, 16),
        // AVX-512 integer ops (EVEX)
        "vpandd"      => EvexPackedOps(LegacyPrefix.OperandSize66, 0xDB, OpcodeMap.OF, rexW: false),
        "vpandq"      => EvexPackedOps(LegacyPrefix.OperandSize66, 0xDB, OpcodeMap.OF, rexW: true),
        "vpandnd"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0xDF, OpcodeMap.OF, rexW: false),
        "vpandnq"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0xDF, OpcodeMap.OF, rexW: true),
        "vpord"       => EvexPackedOps(LegacyPrefix.OperandSize66, 0xEB, OpcodeMap.OF, rexW: false),
        "vporq"       => EvexPackedOps(LegacyPrefix.OperandSize66, 0xEB, OpcodeMap.OF, rexW: true),
        "vpxord"      => EvexPackedOps(LegacyPrefix.OperandSize66, 0xEF, OpcodeMap.OF, rexW: false),
        "vpxorq"      => EvexPackedOps(LegacyPrefix.OperandSize66, 0xEF, OpcodeMap.OF, rexW: true),
        "vpternlogd"  => EvexPackedImmOps(LegacyPrefix.OperandSize66, 0x25, OpcodeMap.OF3A, rexW: false),
        "vpternlogq"  => EvexPackedImmOps(LegacyPrefix.OperandSize66, 0x25, OpcodeMap.OF3A, rexW: true),
        "vpmullq"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0x40, OpcodeMap.OF38, rexW: true),
        "vpabsq"      => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x1F, OpcodeMap.OF38, rexW: true),
        "vpminsq"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0x39, OpcodeMap.OF38, rexW: true),
        "vpmaxsq"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0x3D, OpcodeMap.OF38, rexW: true),
        "vpminuq"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0x3B, OpcodeMap.OF38, rexW: true),
        "vpmaxuq"     => EvexPackedOps(LegacyPrefix.OperandSize66, 0x3F, OpcodeMap.OF38, rexW: true),
        "vpopcntb"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x54, OpcodeMap.OF38, rexW: false),
        "vpopcntw"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x54, OpcodeMap.OF38, rexW: true),
        "vpopcntd"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x55, OpcodeMap.OF38, rexW: false),
        "vpopcntq"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x55, OpcodeMap.OF38, rexW: true),
        "vplzcntd"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x44, OpcodeMap.OF38, rexW: false),
        "vplzcntq"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x44, OpcodeMap.OF38, rexW: true),
        "vpcmpd"      => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x1F, OpcodeMap.OF3A, rexW: false),
        "vpcmpq"      => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x1F, OpcodeMap.OF3A, rexW: true),
        "vpcmpud"     => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x1E, OpcodeMap.OF3A, rexW: false),
        "vpcmpuq"     => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x1E, OpcodeMap.OF3A, rexW: true),
        "vpcmpb"      => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x3F, OpcodeMap.OF3A, rexW: false),
        "vpcmpw"      => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x3F, OpcodeMap.OF3A, rexW: true),
        "vpcmpub"     => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x3E, OpcodeMap.OF3A, rexW: false),
        "vpcmpuw"     => EvexCmpMaskOps(LegacyPrefix.OperandSize66, 0x3E, OpcodeMap.OF3A, rexW: true),
        "vpcompressd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x8B, Value1 = XmmMem128, Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x8B, Value1 = YmmMem256, Value2 = YmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x8B, Value1 = ZmmMem512, Value2 = ZmmReg}
        },
        "vpcompressq" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x8B, Value1 = XmmMem128, Value2 = XmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x8B, Value1 = YmmMem256, Value2 = YmmReg},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x8B, Value1 = ZmmMem512, Value2 = ZmmReg}
        },
        "vpexpandd"   => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x89, OpcodeMap.OF38, rexW: false),
        "vpexpandq"   => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x89, OpcodeMap.OF38, rexW: true),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVR(string name) => name switch
    {
        "vrcpss"   => VexScalarOps(LegacyPrefix.RepF3, 0x53, 4),
        "vrcpps"   => VexUnaryPackedOps(LegacyPrefix.None, 0x53),
        "vrsqrtss" => VexScalarOps(LegacyPrefix.RepF3, 0x52, 4),
        "vrsqrtps" => VexUnaryPackedOps(LegacyPrefix.None, 0x52),
        "vroundss" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x0A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem32, Value4 = Imm(1)} },
        "vroundsd" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x0B, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem64, Value4 = Imm(1)} },
        "vroundps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x08, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x08, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vroundpd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x09, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Vex, Vex256 = true, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x09, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)}
        },
        "vrcp14ps"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x4C, OpcodeMap.OF38, rexW: false),
        "vrcp14pd"    => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x4C, OpcodeMap.OF38, rexW: true),
        "vrcp14ss"    => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x4D, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem32} },
        "vrcp14sd"    => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x4D, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem64} },
        "vrsqrt14ps"  => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x4E, OpcodeMap.OF38, rexW: false),
        "vrsqrt14pd"  => EvexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x4E, OpcodeMap.OF38, rexW: true),
        "vrsqrt14ss"  => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, Opcode = 0x4F, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem32} },
        "vrsqrt14sd"  => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF38, RexW = true, Opcode = 0x4F, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem64} },
        "vrndscaleps" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x08, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x08, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x08, Value1 = ZmmReg, Value2 = ZmmMem512, Value3 = Imm(1)}
        },
        "vrndscalepd" => new InstructionDefinition[]{
            new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0x09, Value1 = XmmReg, Value2 = XmmMem128, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L256, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0x09, Value1 = YmmReg, Value2 = YmmMem256, Value3 = Imm(1)},
            new() {Scheme = EncodingScheme.Evex, Length = VectorLength.L512, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0x09, Value1 = ZmmReg, Value2 = ZmmMem512, Value3 = Imm(1)}
        },
        "vrndscaless" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, Opcode = 0x0A, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem32, Value4 = Imm(1)} },
        "vrndscalesd" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Evex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF3A, RexW = true, Opcode = 0x0B, Value1 = XmmReg, Value2 = XmmVvvv, Value3 = XmmMem64, Value4 = Imm(1)} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVS(string name) => name switch
    {
        "vsubss"  => VexScalarOps(LegacyPrefix.RepF3, 0x5C, 4),
        "vsubsd"  => VexScalarOps(LegacyPrefix.RepneF2, 0x5C, 8),
        "vsubps"  => VexPackedOps(LegacyPrefix.None, 0x5C),
        "vsubpd"  => VexPackedOps(LegacyPrefix.OperandSize66, 0x5C, evexW: true),
        "vsqrtss" => VexScalarOps(LegacyPrefix.RepF3, 0x51, 4),
        "vsqrtsd" => VexScalarOps(LegacyPrefix.RepneF2, 0x51, 8),
        "vsqrtps" => VexUnaryPackedOps(LegacyPrefix.None, 0x51),
        "vsqrtpd" => VexUnaryPackedOps(LegacyPrefix.OperandSize66, 0x51, evexW: true),
        "vshufps" => VexPackedImmOps(LegacyPrefix.None, 0xC6),
        "vshufpd" => VexPackedImmOps(LegacyPrefix.OperandSize66, 0xC6),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVU(string name) => name switch
    {
        "vucomiss"  => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x2E, Value1 = XmmReg, Value2 = XmmMem32} },
        "vucomisd"  => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0x2E, Value1 = XmmReg, Value2 = XmmMem64} },
        "vunpcklps" => VexPackedOps(LegacyPrefix.None, 0x14),
        "vunpckhps" => VexPackedOps(LegacyPrefix.None, 0x15),
        "vunpcklpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x14),
        "vunpckhpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x15),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVX(string name) => name switch
    {
        "vxorps" => VexPackedOps(LegacyPrefix.None, 0x57),
        "vxorpd" => VexPackedOps(LegacyPrefix.OperandSize66, 0x57, evexW: true),
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsVZ(string name) => name switch
    {
        "vzeroupper" => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Map = OpcodeMap.OF, Opcode = 0x77} },
        "vzeroall"   => new InstructionDefinition[]{ new() {Scheme = EncodingScheme.Vex, Vex256 = true, Map = OpcodeMap.OF, Opcode = 0x77} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsW(string name) => name switch
    {
        "wait"   => new InstructionDefinition[]{ new() {Opcode = 0x9B} },
        "wbinvd" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x09} },
        "wrmsr"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x30} },
        _ => null
    };

    private static InstructionDefinition[] GetInstructionsX(string name) => name switch
    {
        "xor" => AluOps(0x30, 0x32, 6),
        "xchg" => new InstructionDefinition[]{
            new() {Opcode = 0x86, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Opcode = 0x86, Value1 = Reg(1), Value2 = Mem(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x87, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Prefix = LegacyPrefix.OperandSize66, Opcode = 0x87, Value1 = Reg(2), Value2 = Mem(2)},
            new() {Opcode = 0x87, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {Opcode = 0x87, Value1 = Reg(4), Value2 = Mem(4)},
            new() {RexW = true, Opcode = 0x87, Value1 = RegMem(8), Value2 = Reg(8)},
            new() {RexW = true, Opcode = 0x87, Value1 = Reg(8), Value2 = Mem(8)}
        },
        "xadd" => new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0xC0, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC1, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Map = OpcodeMap.OF, Opcode = 0xC1, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xC1, Value1 = RegMem(8), Value2 = Reg(8)}
        },
        "xgetbv" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0x01, Opcode2 = 0xD0} },
        "xlatb"  => new InstructionDefinition[]{ new() {Opcode = 0xD7} },
        "xsave"  => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 4, Value1 = Mem(8)} },
        "xrstor" => new InstructionDefinition[]{ new() {Map = OpcodeMap.OF, Opcode = 0xAE, Extension = 5, Value1 = Mem(8)} },
        "xorps"  => SseOps(LegacyPrefix.None, 0x57),
        "xorpd"  => SseOps(LegacyPrefix.OperandSize66, 0x57),
        _ => null
    };
}

public enum RegisterType : byte
{
    General,
    SSE,
    AVX,
    AVX512,
    Opmask,
    X87,
    Segment
}

public enum RegisterRexMode : byte
{
    None,
    Extended,
    Required,
    Disallowed
}

public class RegisterDefinition
{
    public RegisterDefinition(RegisterType type = RegisterType.General, byte offset = 0, RegisterRexMode rexMode = RegisterRexMode.None, byte size = 8, bool evexHigh = false)
    {
        Type = type;
        Offset = offset;
        RexMode = rexMode;
        Size = size;
        EvexHigh = evexHigh;
    }

    public RegisterType Type;
    public byte Offset;
    public RegisterRexMode RexMode;
    public byte Size;
    public bool EvexHigh;
}

public enum EncodingScheme : byte
{
    Legacy,
    Vex,
    Evex
}

public enum VectorLength : byte
{
    L128 = 0,
    L256 = 1,
    L512 = 2
}

[Flags]
public enum LegacyPrefix : byte
{
    None          = 0,
    OperandSize66 = 1 << 0,
    RepF3         = 1 << 1,
    RepneF2       = 1 << 2,
    LockF0        = 1 << 3
}

public enum OpcodeMap : byte
{
    None = 0,
    OF   = 1,
    OF38 = 2,
    OF3A = 3
}

public enum OperandKind : byte
{
    Register,
    Memory,
    RegMem,
    Immediate,
    FixedRegister
}

public enum OperandEncoding : byte
{
    None,
    RM,
    Reg,
    OpcodeAdd,
    VexVvvv,
    Immediate,
    Imm4Reg
}

public class InstructionDefinition
{
    public EncodingScheme Scheme = EncodingScheme.Legacy;
    public LegacyPrefix Prefix = LegacyPrefix.None;
    public OpcodeMap Map = OpcodeMap.None;
    public bool RexW;
    public bool Vex256;
    public VectorLength Length = VectorLength.L128;
    public byte Opcode;
    public byte? Opcode2;
    public byte? Extension;
    public InstructionArgument Value1;
    public InstructionArgument Value2;
    public InstructionArgument Value3;
    public InstructionArgument Value4;
}

public class InstructionArgument
{
    public OperandKind Kind;
    public OperandEncoding Encoding;
    public RegisterType Type;
    public byte Size;
    public byte MemorySize;
    public bool SignedImmediate;
    public string FixedRegister;

    public static InstructionArgument Reg(byte size = 8, OperandEncoding enc = OperandEncoding.Reg, RegisterType type = RegisterType.General) =>
        new() { Kind = OperandKind.Register, Encoding = enc, Type = type, Size = size, MemorySize = size };

    public static InstructionArgument Mem(byte memSize = 8) =>
        new() { Kind = OperandKind.Memory, Encoding = OperandEncoding.RM, Type = RegisterType.General, Size = 8, MemorySize = memSize };

    public static InstructionArgument RegMem(byte size = 8, RegisterType type = RegisterType.General, byte? memSize = null) =>
        new() { Kind = OperandKind.RegMem, Encoding = OperandEncoding.RM, Type = type, Size = size, MemorySize = memSize ?? size };

    public static InstructionArgument Imm(byte size, bool signed = false) =>
        new() { Kind = OperandKind.Immediate, Encoding = OperandEncoding.Immediate, Size = size, SignedImmediate = signed };

    public static InstructionArgument Fixed(string register, OperandEncoding enc = OperandEncoding.None) =>
        new() { Kind = OperandKind.FixedRegister, Encoding = enc, FixedRegister = register };
}
