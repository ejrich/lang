#import standard
#import compiler

#run {
    assert(compile_file("shared_lib.ol") == 0);

    if os != OS.Windows {
        set_linker(LinkerType.Dynamic);
    }

    add_source_file("shared_consumer.ol");
}
