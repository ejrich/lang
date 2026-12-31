#import zstd
#import compiler
#import standard

main() {
    test_version_and_levels();
    test_simple_api();
    test_context_and_advanced_api();
    test_streaming_api();
    test_dictionary_api();
    test_errors();
}

test_version_and_levels() {
    version := ZSTD_versionNumber();
    version_str := convert_c_string(ZSTD_versionString());
    print("zstd version: % (%)\n", version, version_str);
    assert(version >= 10400);
    assert(version_str.length > 0);

    min_level := ZSTD_minCLevel();
    max_level := ZSTD_maxCLevel();
    default_level := ZSTD_defaultCLevel();
    assert(min_level < 0);
    assert(max_level >= 19);
    assert(default_level == ZSTD_CLEVEL_DEFAULT);
}

test_simple_api() {
    input := "Hello, Zstandard from ol! Repeating data to ensure compression works: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    src_size := cast(u64, input.length);

    bound := ZSTD_compressBound(src_size);
    assert(ZSTD_isError(bound) == 0);

    compressed := default_allocator(cast(s64, bound));
    defer default_free(compressed);

    compressed_size := ZSTD_compress(compressed, bound, input.data, src_size, ZSTD_defaultCLevel());
    assert(ZSTD_isError(compressed_size) == 0);
    assert(compressed_size < src_size);

    content_size := ZSTD_getFrameContentSize(compressed, compressed_size);
    assert(content_size == src_size);

    frame_size := ZSTD_findFrameCompressedSize(compressed, compressed_size);
    assert(frame_size == compressed_size);

    header: ZSTD_FrameHeader;
    hdr_res := ZSTD_getFrameHeader(&header, compressed, compressed_size);
    assert(hdr_res == 0);
    assert(header.frameContentSize == src_size);
    assert(header.frameType == ZSTD_FrameType_e.ZSTD_frame);

    decompressed := default_allocator(cast(s64, content_size));
    defer default_free(decompressed);

    decompressed_size := ZSTD_decompress(decompressed, content_size, compressed, compressed_size);
    assert(ZSTD_isError(decompressed_size) == 0);
    assert(decompressed_size == src_size);

    output: string = { length = cast(s64, decompressed_size); data = decompressed; }
    assert(output == input);
}

test_context_and_advanced_api() {
    input := "Testing explicit ZSTD_CCtx and ZSTD_DCtx with advanced parameters and checksum enabled! 012345678901234567890123456789";
    src_size := cast(u64, input.length);
    bound := ZSTD_compressBound(src_size);

    cctx := ZSTD_createCCtx();
    assert(cctx != null);
    defer ZSTD_freeCCtx(cctx);

    dctx := ZSTD_createDCtx();
    assert(dctx != null);
    defer ZSTD_freeDCtx(dctx);

    assert(ZSTD_sizeof_CCtx(cctx) > 0);
    assert(ZSTD_sizeof_DCtx(dctx) > 0);

    assert(ZSTD_isError(ZSTD_CCtx_setParameter(cctx, ZSTD_cParameter.ZSTD_c_compressionLevel, 5)) == 0);
    assert(ZSTD_isError(ZSTD_CCtx_setParameter(cctx, ZSTD_cParameter.ZSTD_c_checksumFlag, 1)) == 0);

    compressed := default_allocator(cast(s64, bound));
    defer default_free(compressed);

    compressed_size := ZSTD_compress2(cctx, compressed, bound, input.data, src_size);
    assert(ZSTD_isError(compressed_size) == 0);

    header: ZSTD_FrameHeader;
    assert(ZSTD_getFrameHeader(&header, compressed, compressed_size) == 0);
    assert(header.checksumFlag == 1);

    decompressed := default_allocator(cast(s64, src_size));
    defer default_free(decompressed);

    decompressed_size := ZSTD_decompressDCtx(dctx, decompressed, src_size, compressed, compressed_size);
    assert(ZSTD_isError(decompressed_size) == 0);
    assert(decompressed_size == src_size);

    output: string = { length = cast(s64, decompressed_size); data = decompressed; }
    assert(output == input);
}

test_streaming_api() {
    chunk1 := "First streaming chunk of data for zstd compression. ";
    chunk2 := "Second streaming chunk of data for zstd compression!";
    expected := "First streaming chunk of data for zstd compression. Second streaming chunk of data for zstd compression!";
    total_size := cast(u64, expected.length);

    assert(ZSTD_CStreamInSize() > 0);
    assert(ZSTD_CStreamOutSize() > 0);
    assert(ZSTD_DStreamInSize() > 0);
    assert(ZSTD_DStreamOutSize() > 0);

    cstream := ZSTD_createCStream();
    assert(cstream != null);
    defer ZSTD_freeCStream(cstream);

    dstream := ZSTD_createDStream();
    assert(dstream != null);
    defer ZSTD_freeDStream(dstream);

    bound := ZSTD_compressBound(total_size);
    compressed := default_allocator(cast(s64, bound));
    defer default_free(compressed);

    out_buf: ZSTD_outBuffer = { dst = compressed; size = bound; pos = 0; }
    in1: ZSTD_inBuffer = { src = chunk1.data; size = cast(u64, chunk1.length); pos = 0; }
    res := ZSTD_compressStream2(cstream, &out_buf, &in1, ZSTD_EndDirective.ZSTD_e_continue);
    assert(ZSTD_isError(res) == 0);
    assert(in1.pos == in1.size);

    in2: ZSTD_inBuffer = { src = chunk2.data; size = cast(u64, chunk2.length); pos = 0; }
    res = ZSTD_compressStream2(cstream, &out_buf, &in2, ZSTD_EndDirective.ZSTD_e_end);
    assert(res == 0);
    assert(in2.pos == in2.size);

    decompressed := default_allocator(cast(s64, total_size));
    defer default_free(decompressed);

    d_in: ZSTD_inBuffer = { src = compressed; size = out_buf.pos; pos = 0; }
    d_out: ZSTD_outBuffer = { dst = decompressed; size = total_size; pos = 0; }
    d_res := ZSTD_decompressStream(dstream, &d_out, &d_in);
    assert(d_res == 0);
    assert(d_out.pos == total_size);

    output: string = { length = cast(s64, d_out.pos); data = decompressed; }
    assert(output == expected);
}

test_dictionary_api() {
    dict := "common dictionary prefix and shared vocabulary for testing zstd dictionary compression";
    input := "common dictionary prefix with extra payload data for testing zstd dictionary compression!";
    src_size := cast(u64, input.length);
    dict_size := cast(u64, dict.length);

    cdict := ZSTD_createCDict(dict.data, dict_size, ZSTD_defaultCLevel());
    assert(cdict != null);
    defer ZSTD_freeCDict(cdict);

    ddict := ZSTD_createDDict(dict.data, dict_size);
    assert(ddict != null);
    defer ZSTD_freeDDict(ddict);

    cctx := ZSTD_createCCtx();
    assert(cctx != null);
    defer ZSTD_freeCCtx(cctx);

    dctx := ZSTD_createDCtx();
    assert(dctx != null);
    defer ZSTD_freeDCtx(dctx);

    bound := ZSTD_compressBound(src_size);
    compressed := default_allocator(cast(s64, bound));
    defer default_free(compressed);

    compressed_size := ZSTD_compress_usingCDict(cctx, compressed, bound, input.data, src_size, cdict);
    assert(ZSTD_isError(compressed_size) == 0);

    decompressed := default_allocator(cast(s64, src_size));
    defer default_free(decompressed);

    decompressed_size := ZSTD_decompress_usingDDict(dctx, decompressed, src_size, compressed, compressed_size, ddict);
    assert(ZSTD_isError(decompressed_size) == 0);
    assert(decompressed_size == src_size);

    output: string = { length = cast(s64, decompressed_size); data = decompressed; }
    assert(output == input);
}

test_errors() {
    input := "Some sample data to compress and fail decompression on a tiny buffer.";
    src_size := cast(u64, input.length);
    bound := ZSTD_compressBound(src_size);

    compressed := default_allocator(cast(s64, bound));
    defer default_free(compressed);

    compressed_size := ZSTD_compress(compressed, bound, input.data, src_size, ZSTD_defaultCLevel());
    assert(ZSTD_isError(compressed_size) == 0);

    tiny: CArray<u8>[1];
    err := ZSTD_decompress(&tiny[0], 1, compressed, compressed_size);
    assert(ZSTD_isError(err) != 0);

    code := ZSTD_getErrorCode(err);
    assert(code == ZSTD_ErrorCode.ZSTD_error_dstSize_tooSmall);

    err_name := convert_c_string(ZSTD_getErrorName(err));
    err_str := convert_c_string(ZSTD_getErrorString(code));
    assert(err_name.length > 0);
    assert(err_name == err_str);
}

#run {
    if os != OS.Windows {
        set_linker(LinkerType.Dynamic);
    }
    main();
}
