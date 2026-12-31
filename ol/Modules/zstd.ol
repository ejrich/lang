// Module for functions and types in the Zstandard (zstd) library

#if os == OS.Linux {
    #system_library zstd "zstd"
}
#if os == OS.Windows {
    #library zstd "lib/libzstd"
    #copy_to_output_directory "lib/libzstd.dll"
}

// Version constants
ZSTD_VERSION_MAJOR   := 1; #const
ZSTD_VERSION_MINOR   := 6; #const
ZSTD_VERSION_RELEASE := 0; #const
ZSTD_VERSION_NUMBER  := 10600; #const
ZSTD_VERSION_STRING  := "1.6.0"; #const

// Default compression level
ZSTD_CLEVEL_DEFAULT := 3; #const

// Magic numbers and limits
ZSTD_MAGICNUMBER: u32           = 0xFD2FB528; #const
ZSTD_MAGIC_DICTIONARY: u32      = 0xEC30A437; #const
ZSTD_MAGIC_SKIPPABLE_START: u32 = 0x184D2A50; #const
ZSTD_MAGIC_SKIPPABLE_MASK: u32  = 0xFFFFFFF0; #const

ZSTD_BLOCKSIZELOG_MAX := 17; #const
ZSTD_BLOCKSIZE_MAX    := 131072; #const

ZSTD_CONTENTSIZE_UNKNOWN: u64 = 0xFFFFFFFFFFFFFFFF; #const
ZSTD_CONTENTSIZE_ERROR: u64   = 0xFFFFFFFFFFFFFFFE; #const
ZSTD_MAX_INPUT_SIZE: u64      = 0xFF00FF00FF00FF00; #const

// Opaque structs
struct ZSTD_CCtx {}
struct ZSTD_DCtx {}
struct ZSTD_CDict {}
struct ZSTD_DDict {}

// Enums
enum ZSTD_ErrorCode : u32 {
    ZSTD_error_no_error                          = 0;
    ZSTD_error_GENERIC                           = 1;
    ZSTD_error_prefix_unknown                    = 10;
    ZSTD_error_version_unsupported               = 12;
    ZSTD_error_frameParameter_unsupported        = 14;
    ZSTD_error_frameParameter_windowTooLarge     = 16;
    ZSTD_error_corruption_detected               = 20;
    ZSTD_error_checksum_wrong                    = 22;
    ZSTD_error_literals_headerWrong              = 24;
    ZSTD_error_dictionary_corrupted              = 30;
    ZSTD_error_dictionary_wrong                  = 32;
    ZSTD_error_dictionaryCreation_failed         = 34;
    ZSTD_error_parameter_unsupported             = 40;
    ZSTD_error_parameter_combination_unsupported = 41;
    ZSTD_error_parameter_outOfBound              = 42;
    ZSTD_error_tableLog_tooLarge                 = 44;
    ZSTD_error_maxSymbolValue_tooLarge           = 46;
    ZSTD_error_maxSymbolValue_tooSmall           = 48;
    ZSTD_error_cannotProduce_uncompressedBlock   = 49;
    ZSTD_error_stabilityCondition_notRespected   = 50;
    ZSTD_error_stage_wrong                       = 60;
    ZSTD_error_init_missing                      = 62;
    ZSTD_error_memory_allocation                 = 64;
    ZSTD_error_workSpace_tooSmall                = 66;
    ZSTD_error_dstSize_tooSmall                  = 70;
    ZSTD_error_srcSize_wrong                     = 72;
    ZSTD_error_dstBuffer_null                    = 74;
    ZSTD_error_noForwardProgress_destFull        = 80;
    ZSTD_error_noForwardProgress_inputEmpty      = 82;
    ZSTD_error_frameIndex_tooLarge               = 100;
    ZSTD_error_seekableIO                        = 102;
    ZSTD_error_dstBuffer_wrong                   = 104;
    ZSTD_error_srcBuffer_wrong                   = 105;
    ZSTD_error_sequenceProducer_failed           = 106;
    ZSTD_error_externalSequences_invalid         = 107;
    ZSTD_error_maxCode                           = 120;
}

enum ZSTD_FrameType_e : u32 {
    ZSTD_frame          = 0;
    ZSTD_skippableFrame = 1;
}

enum ZSTD_strategy : u32 {
    ZSTD_fast     = 1;
    ZSTD_dfast    = 2;
    ZSTD_greedy   = 3;
    ZSTD_lazy     = 4;
    ZSTD_lazy2    = 5;
    ZSTD_btlazy2  = 6;
    ZSTD_btopt    = 7;
    ZSTD_btultra  = 8;
    ZSTD_btultra2 = 9;
}

enum ZSTD_cParameter : u32 {
    ZSTD_c_compressionLevel           = 100;
    ZSTD_c_windowLog                  = 101;
    ZSTD_c_hashLog                    = 102;
    ZSTD_c_chainLog                   = 103;
    ZSTD_c_searchLog                  = 104;
    ZSTD_c_minMatch                   = 105;
    ZSTD_c_targetLength               = 106;
    ZSTD_c_strategy                   = 107;
    ZSTD_c_targetCBlockSize           = 130;
    ZSTD_c_enableLongDistanceMatching = 160;
    ZSTD_c_ldmHashLog                 = 161;
    ZSTD_c_ldmMinMatch                = 162;
    ZSTD_c_ldmBucketSizeLog           = 163;
    ZSTD_c_ldmHashRateLog             = 164;
    ZSTD_c_contentSizeFlag            = 200;
    ZSTD_c_checksumFlag               = 201;
    ZSTD_c_dictIDFlag                 = 202;
    ZSTD_c_nbWorkers                  = 400;
    ZSTD_c_jobSize                    = 401;
    ZSTD_c_overlapLog                 = 402;
}

enum ZSTD_ResetDirective : u32 {
    ZSTD_reset_session_only           = 1;
    ZSTD_reset_parameters             = 2;
    ZSTD_reset_session_and_parameters = 3;
}

enum ZSTD_dParameter : u32 {
    ZSTD_d_windowLogMax = 100;
}

enum ZSTD_EndDirective : u32 {
    ZSTD_e_continue = 0;
    ZSTD_e_flush    = 1;
    ZSTD_e_end      = 2;
}

enum ZSTD_dictContentType_e : u32 {
    ZSTD_dct_auto       = 0;
    ZSTD_dct_rawContent = 1;
    ZSTD_dct_fullDict   = 2;
}

enum ZSTD_dictLoadMethod_e : u32 {
    ZSTD_dlm_byCopy = 0;
    ZSTD_dlm_byRef  = 1;
}

// Structs
struct ZSTD_FrameHeader {
    frameContentSize: u64;
    windowSize: u64;
    blockSizeMax: u32;
    frameType: ZSTD_FrameType_e;
    headerSize: u32;
    dictID: u32;
    checksumFlag: u32;
    _reserved1: u32;
    _reserved2: u32;
}

struct ZSTD_bounds {
    error: u64;
    lowerBound: s32;
    upperBound: s32;
}

struct ZSTD_inBuffer {
    src: void*;
    size: u64;
    pos: u64;
}

struct ZSTD_outBuffer {
    dst: void*;
    size: u64;
    pos: u64;
}

// Version functions
u32 ZSTD_versionNumber() #extern zstd
u8* ZSTD_versionString() #extern zstd

// Simple Core API
u64 ZSTD_compress(void* dst, u64 dstCapacity, void* src, u64 srcSize, s32 compressionLevel) #extern zstd
u64 ZSTD_decompress(void* dst, u64 dstCapacity, void* src, u64 compressedSize) #extern zstd

// Decompression helper functions
u64 ZSTD_getFrameContentSize(void* src, u64 srcSize) #extern zstd
u64 ZSTD_getDecompressedSize(void* src, u64 srcSize) #extern zstd
u64 ZSTD_findFrameCompressedSize(void* src, u64 srcSize) #extern zstd
u64 ZSTD_getFrameHeader(ZSTD_FrameHeader* zfhPtr, void* src, u64 srcSize) #extern zstd

// Compression helper functions
u64 ZSTD_compressBound(u64 srcSize) #extern zstd

// Error and level helper functions
u32 ZSTD_isError(u64 result) #extern zstd
ZSTD_ErrorCode ZSTD_getErrorCode(u64 functionResult) #extern zstd
u8* ZSTD_getErrorName(u64 result) #extern zstd
u8* ZSTD_getErrorString(ZSTD_ErrorCode code) #extern zstd
s32 ZSTD_minCLevel() #extern zstd
s32 ZSTD_maxCLevel() #extern zstd
s32 ZSTD_defaultCLevel() #extern zstd

// Explicit context API
ZSTD_CCtx* ZSTD_createCCtx() #extern zstd
u64 ZSTD_freeCCtx(ZSTD_CCtx* cctx) #extern zstd
u64 ZSTD_compressCCtx(ZSTD_CCtx* cctx, void* dst, u64 dstCapacity, void* src, u64 srcSize, s32 compressionLevel) #extern zstd

ZSTD_DCtx* ZSTD_createDCtx() #extern zstd
u64 ZSTD_freeDCtx(ZSTD_DCtx* dctx) #extern zstd
u64 ZSTD_decompressDCtx(ZSTD_DCtx* dctx, void* dst, u64 dstCapacity, void* src, u64 srcSize) #extern zstd

// Advanced compression API
ZSTD_bounds ZSTD_cParam_getBounds(ZSTD_cParameter cParam) #extern zstd
u64 ZSTD_CCtx_setParameter(ZSTD_CCtx* cctx, ZSTD_cParameter param, s32 value) #extern zstd
u64 ZSTD_CCtx_setPledgedSrcSize(ZSTD_CCtx* cctx, u64 pledgedSrcSize) #extern zstd
u64 ZSTD_CCtx_reset(ZSTD_CCtx* cctx, ZSTD_ResetDirective reset) #extern zstd
u64 ZSTD_compress2(ZSTD_CCtx* cctx, void* dst, u64 dstCapacity, void* src, u64 srcSize) #extern zstd

// Advanced decompression API
ZSTD_bounds ZSTD_dParam_getBounds(ZSTD_dParameter dParam) #extern zstd
u64 ZSTD_DCtx_setParameter(ZSTD_DCtx* dctx, ZSTD_dParameter param, s32 value) #extern zstd
u64 ZSTD_DCtx_reset(ZSTD_DCtx* dctx, ZSTD_ResetDirective reset) #extern zstd

// Streaming compression API
ZSTD_CCtx* ZSTD_createCStream() #extern zstd
u64 ZSTD_freeCStream(ZSTD_CCtx* zcs) #extern zstd
u64 ZSTD_compressStream2(ZSTD_CCtx* cctx, ZSTD_outBuffer* output, ZSTD_inBuffer* input, ZSTD_EndDirective endOp) #extern zstd
u64 ZSTD_CStreamInSize() #extern zstd
u64 ZSTD_CStreamOutSize() #extern zstd

// Legacy streaming compression API
u64 ZSTD_initCStream(ZSTD_CCtx* zcs, s32 compressionLevel) #extern zstd
u64 ZSTD_compressStream(ZSTD_CCtx* zcs, ZSTD_outBuffer* output, ZSTD_inBuffer* input) #extern zstd
u64 ZSTD_flushStream(ZSTD_CCtx* zcs, ZSTD_outBuffer* output) #extern zstd
u64 ZSTD_endStream(ZSTD_CCtx* zcs, ZSTD_outBuffer* output) #extern zstd

// Streaming decompression API
ZSTD_DCtx* ZSTD_createDStream() #extern zstd
u64 ZSTD_freeDStream(ZSTD_DCtx* zds) #extern zstd
u64 ZSTD_initDStream(ZSTD_DCtx* zds) #extern zstd
u64 ZSTD_decompressStream(ZSTD_DCtx* zds, ZSTD_outBuffer* output, ZSTD_inBuffer* input) #extern zstd
u64 ZSTD_DStreamInSize() #extern zstd
u64 ZSTD_DStreamOutSize() #extern zstd

// Simple dictionary API
u64 ZSTD_compress_usingDict(ZSTD_CCtx* ctx, void* dst, u64 dstCapacity, void* src, u64 srcSize, void* dict, u64 dictSize, s32 compressionLevel) #extern zstd
u64 ZSTD_decompress_usingDict(ZSTD_DCtx* dctx, void* dst, u64 dstCapacity, void* src, u64 srcSize, void* dict, u64 dictSize) #extern zstd

// Bulk processing dictionary API
ZSTD_CDict* ZSTD_createCDict(void* dictBuffer, u64 dictSize, s32 compressionLevel) #extern zstd
u64 ZSTD_freeCDict(ZSTD_CDict* cdict) #extern zstd
u64 ZSTD_compress_usingCDict(ZSTD_CCtx* cctx, void* dst, u64 dstCapacity, void* src, u64 srcSize, ZSTD_CDict* cdict) #extern zstd

ZSTD_DDict* ZSTD_createDDict(void* dictBuffer, u64 dictSize) #extern zstd
ZSTD_DDict* ZSTD_createDDict_byReference(void* dictBuffer, u64 dictSize) #extern zstd
u64 ZSTD_freeDDict(ZSTD_DDict* ddict) #extern zstd
u64 ZSTD_decompress_usingDDict(ZSTD_DCtx* dctx, void* dst, u64 dstCapacity, void* src, u64 srcSize, ZSTD_DDict* ddict) #extern zstd

// Dictionary helper functions
u32 ZSTD_getDictID_fromDict(void* dict, u64 dictSize) #extern zstd
u32 ZSTD_getDictID_fromCDict(ZSTD_CDict* cdict) #extern zstd
u32 ZSTD_getDictID_fromDDict(ZSTD_DDict* ddict) #extern zstd
u32 ZSTD_getDictID_fromFrame(void* src, u64 srcSize) #extern zstd

// Advanced dictionary and prefix API
u64 ZSTD_CCtx_loadDictionary(ZSTD_CCtx* cctx, void* dict, u64 dictSize) #extern zstd
u64 ZSTD_CCtx_loadDictionary_advanced(ZSTD_CCtx* cctx, void* dict, u64 dictSize, ZSTD_dictLoadMethod_e dictLoadMethod, ZSTD_dictContentType_e dictContentType) #extern zstd
u64 ZSTD_CCtx_refCDict(ZSTD_CCtx* cctx, ZSTD_CDict* cdict) #extern zstd
u64 ZSTD_CCtx_refPrefix(ZSTD_CCtx* cctx, void* prefix, u64 prefixSize) #extern zstd

u64 ZSTD_DCtx_loadDictionary(ZSTD_DCtx* dctx, void* dict, u64 dictSize) #extern zstd
u64 ZSTD_DCtx_loadDictionary_advanced(ZSTD_DCtx* dctx, void* dict, u64 dictSize, ZSTD_dictLoadMethod_e dictLoadMethod, ZSTD_dictContentType_e dictContentType) #extern zstd
u64 ZSTD_DCtx_refDDict(ZSTD_DCtx* dctx, ZSTD_DDict* ddict) #extern zstd
u64 ZSTD_DCtx_refPrefix(ZSTD_DCtx* dctx, void* prefix, u64 prefixSize) #extern zstd

// Memory management
u64 ZSTD_sizeof_CCtx(ZSTD_CCtx* cctx) #extern zstd
u64 ZSTD_sizeof_DCtx(ZSTD_DCtx* dctx) #extern zstd
u64 ZSTD_sizeof_CStream(ZSTD_CCtx* zcs) #extern zstd
u64 ZSTD_sizeof_DStream(ZSTD_DCtx* zds) #extern zstd
u64 ZSTD_sizeof_CDict(ZSTD_CDict* cdict) #extern zstd
u64 ZSTD_sizeof_DDict(ZSTD_DDict* ddict) #extern zstd
