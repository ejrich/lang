#import standard
#import compiler

app_mode := "initial";
app_port := 1000;
shared_flag := true;

main() {
    assert(app_mode == "default_mode");
    assert(app_port == 9000);
    assert(shared_flag == true);

    assert(execute_command("./test/tests/multi_target/bin/multi_target_worker", true) == 0);
    assert(execute_command("./test/tests/multi_target/bin/multi_target_alt", true) == 0);
    assert(execute_command("./test/tests/multi_target/bin/sub_prog", true) == 0);

    #if os == OS.Windows {
        assert(file_exists("./test/tests/multi_target/bin/multi_target_dll.dll"));
        assert(file_exists("./test/tests/multi_target/bin/multi_target_lib.lib"));
    }
    else {
        assert(file_exists("./test/tests/multi_target/bin/libmulti_target_dll.so"));
        assert(file_exists("./test/tests/multi_target/bin/libmulti_target_lib.a"));
    }
}

worker_main() {
    assert(app_mode == "worker_mode");
    assert(app_port == 9000);
    assert(shared_flag == true);
}

alt_main() {
    assert(app_mode == "alt_mode");
    assert(app_port == 7777);
    assert(shared_flag == false);
}

int public_function(int a, int b) {
    return a * b;
}

int public_static_function(int c, int d) {
    return c + d;
}

#run {
    mode_var := get_global_variable("app_mode");
    port_var := get_global_variable("app_port");
    flag_var := get_global_variable("shared_flag");

    // Set default values for all targets
    set_global_variable_value(mode_var, "\"default_mode\";");
    set_global_variable_value(port_var, "9000;");

    // Worker target: custom entry point by name, overrides app_mode only
    worker := create_target("multi_target_worker");
    set_entry_point("worker_main", worker);
    set_global_variable_value(mode_var, "\"worker_mode\";", worker);

    // Alt target: custom entry point by FunctionAst*, overrides all three globals
    alt := create_target("multi_target_alt");
    set_entry_point(get_function("alt_main"), alt);
    set_global_variable_value(mode_var, "\"alt_mode\";", alt);
    set_global_variable_value(port_var, "7777;", alt);
    set_global_variable_value(flag_var, "false;", alt);

    // Shared library target: exports public_function
    dll := create_target("multi_target_dll");
    set_output_type(OutputType.SharedLibrary, dll);
    add_export("public_function", dll);

    // Static library target: exports public_function
    lib := create_target("multi_target_lib");
    set_output_type(OutputType.StaticLibrary, lib);
    add_export("public_static_function", lib);

    // Subprocess compilation with explicit options & -V variable override
    vars: Array<string> = ["SUB_VAL=42"]
    opts: CompileOptions = {
        variables = vars;
    }
    assert(compile_file("sub_prog.ol", &opts) == 0);
}
