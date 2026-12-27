#import compiler

struct StaticPoint {
    a: s64;
    b: s64;
    c: int;
}

static_counter_val := 10;

int internal_helper(int v) {
    return v * 3;
}

int static_mul(int a, int b) #export {
    return internal_helper(a) * b;
}

int static_increment() #export {
    static_counter_val += 5;
    return static_counter_val;
}

u32 static_struct_size() #export {
    return size_of(StaticPoint);
}

#run {
    set_output_type(OutputType.StaticLibrary);
    set_output_name("test_static");
}
