#import standard
#import compiler

#run {
    assert(compile_file("static_lib.ol") == 0);

    add_source_file("static_consumer.ol");
}
