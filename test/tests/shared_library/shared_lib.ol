#import compiler

struct SharedPoint {
    x: int;
    y: int;
    z: float64;
}

counter := 0;

int internal_helper(int v) {
    return v * 2;
}

int shared_add(int a, int b) #export {
    return internal_helper(a) + b;
}

float64 shared_scale(float64 x, float64 y) #export {
    return x * y + 1.5;
}

int shared_increment() #export {
    counter++;
    return counter;
}

u32 shared_struct_size() #export {
    return size_of(SharedPoint);
}

#run {
    set_output_type(OutputType.SharedLibrary);
    set_output_name("test_shared");
}
