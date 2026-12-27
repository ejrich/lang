#import standard

#if os == OS.Windows {
    #library test_static "bin/test_static"
}
else {
    #library test_static "bin/libtest_static"
}

int static_mul(int a, int b) #extern test_static
int static_increment() #extern test_static
u32 static_struct_size() #extern test_static

int internal_helper(int v) {
    return v + 50;
}

// Cannot #run this because the library is static
main() {
    assert(internal_helper(5) == 55);
    assert(static_mul(2, 4) == 24);
    assert(static_increment() == 15);
    assert(static_increment() == 20);
    assert(static_struct_size() == 24);
}
