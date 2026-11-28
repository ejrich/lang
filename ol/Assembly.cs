using System;
using System.Collections.Generic;
using static ol.InstructionArgument;

namespace ol;

public static class Assembly
{
    public static readonly Dictionary<string, RegisterDefinition> Registers = new()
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
        {"ymm15", new(RegisterType.AVX, 7, RegisterRexMode.Extended, size: 32)}
    };

    public static readonly Dictionary<string, InstructionDefinition[]> Instructions = new()
    {
        {"fcos",   new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFF} }},
        {"fld",    new InstructionDefinition[]{ new() {Opcode = 0xDD, Extension = 0, Value1 = Mem(8)} }},
        {"fld1",   new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xE8} }},
        {"fptan",  new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF2} }},
        {"fsin",   new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xFE} }},
        {"fst",    new InstructionDefinition[]{ new() {Opcode = 0xDD, Extension = 2, Value1 = Mem(8)} }},
        {"fstp",   new InstructionDefinition[]{ new() {Opcode = 0xDD, Extension = 3, Value1 = Mem(8)} }},
        {"fyl2x",  new InstructionDefinition[]{ new() {Opcode = 0xD9, Opcode2 = 0xF1} }},
        {"lock",   new InstructionDefinition[]{ new() {Opcode = 0xF0} }},
        {"mov",    new InstructionDefinition[]{
            new() {RexW = true, Opcode = 0xB8, Value1 = Reg(8, OperandEncoding.OpcodeAdd), Value2 = Imm(8)},
            new() {RexW = true, Opcode = 0x89, Value1 = RegMem(8), Value2 = Reg(8)}
        }},
        {"movsd",  new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x11, Value1 = Mem(8), Value2 = Reg(16, type: RegisterType.SSE)},
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = Reg(16, type: RegisterType.SSE), Value2 = RegMem(16, RegisterType.SSE, memSize: 8)}
        }},
        {"movss",  new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x11, Value1 = Mem(4), Value2 = Reg(16, type: RegisterType.SSE)},
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0x10, Value1 = Reg(16, type: RegisterType.SSE), Value2 = RegMem(16, RegisterType.SSE, memSize: 4)}
        }},
        {"movq",   new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.OperandSize66, RexW = true, Map = OpcodeMap.OF, Opcode = 0x6E, Value1 = Reg(16, type: RegisterType.SSE), Value2 = RegMem(8)}
        }},
        {"sqrtsd", new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepneF2, Map = OpcodeMap.OF, Opcode = 0x51, Value1 = Reg(16, type: RegisterType.SSE), Value2 = RegMem(16, RegisterType.SSE, memSize: 8)}
        }},
        {"xadd",   new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0xC0, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xC1, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Map = OpcodeMap.OF, Opcode = 0xC1, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xC1, Value1 = RegMem(8), Value2 = Reg(8)}
        }},
        {"cmpxchg", new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0xB0, Value1 = RegMem(1), Value2 = Reg(1)},
            new() {Prefix = LegacyPrefix.OperandSize66, Map = OpcodeMap.OF, Opcode = 0xB1, Value1 = RegMem(2), Value2 = Reg(2)},
            new() {Map = OpcodeMap.OF, Opcode = 0xB1, Value1 = RegMem(4), Value2 = Reg(4)},
            new() {RexW = true, Map = OpcodeMap.OF, Opcode = 0xB1, Value1 = RegMem(8), Value2 = Reg(8)}
        }},
        {"int3", new InstructionDefinition[]{
            new() {Opcode = 0xCC}
        }},
        {"popcnt", new InstructionDefinition[]{
            new() {Prefix = LegacyPrefix.RepF3, Map = OpcodeMap.OF, Opcode = 0xB8, Value1 = Reg(4), Value2 = RegMem(4)},
            new() {Prefix = LegacyPrefix.RepF3, RexW = true, Map = OpcodeMap.OF, Opcode = 0xB8, Value1 = Reg(8), Value2 = RegMem(8)}
        }},
        {"syscall", new InstructionDefinition[]{
            new() {Map = OpcodeMap.OF, Opcode = 0x05}
        }},
        // TODO Add more
    };
}

public enum RegisterType : byte
{
    General,
    SSE,
    AVX,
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
    public RegisterDefinition(RegisterType type = RegisterType.General, byte offset = 0, RegisterRexMode rexMode = RegisterRexMode.None, byte size = 8)
    {
        Type = type;
        Offset = offset;
        RexMode = rexMode;
        Size = size;
    }

    public RegisterType Type;
    public byte Offset;
    public RegisterRexMode RexMode;
    public byte Size;
}

public enum EncodingScheme : byte
{
    Legacy,
    Vex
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
