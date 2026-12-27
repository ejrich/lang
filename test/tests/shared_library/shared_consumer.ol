#import standard

#if os == OS.Windows {
    #library test_shared "bin/test_shared"
}
else {
    #library test_shared "bin/libtest_shared"
}

int shared_add(int a, int b) #extern test_shared
float64 shared_scale(float64 x, float64 y) #extern test_shared
int shared_increment() #extern test_shared
u32 shared_struct_size() #extern test_shared

int internal_helper(int v) {
    return v + 100;
}

main() {
    assert(internal_helper(5) == 105);
    assert(shared_add(3, 4) == 10);
    assert(shared_scale(2.0, 3.0) == 7.5);
    assert(shared_increment() == 1);
    assert(shared_increment() == 2);
    assert(shared_struct_size() == 16);
}

#run main();
