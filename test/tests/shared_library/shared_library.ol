#import standard
#import compiler

#run {
    dir := get_compiler_working_directory();

    command := format_string("./ol/bin/Debug/net10.0/ol \"%/shared_lib.ol\"", dir);
    exit_code := execute_command(command, true);
    default_free(command.data);
    assert(exit_code == 0);

    if os != OS.Windows {
        set_linker(LinkerType.Dynamic);
    }

    add_source_file("shared_consumer.ol");
}
