#import standard
#import compiler

#run {
    dir := get_compiler_working_directory();
    // #if os == OS.Windows {
    //     cmd := format_string(".\\ol\\bin\\Debug\\net10.0\\ol.exe %\\static_lib.ol", dir);
    // }
    // else {
    // }
    command := format_string("./ol/bin/Debug/net10.0/ol %/static_lib.ol", dir);
    exit_code := execute_command(command, true);
    default_free(command.data);
    assert(exit_code == 0);

    add_source_file("static_consumer.ol");
}
