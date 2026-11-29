#import standard

main() {
    basics();

    string_compare();

    string_indexing();
}

basics() {
    a := "Hello sailor!";
    b := "Hello world!"; #const

    print("a: length = %, value = %\n", a.length, a);
    print("b: length = %, value = %\n", b.length, b.data);
}

string_compare() {
    a := "Hello world";
    b := "Hello world!";

    assert(!(a == b));
    assert(a != b);

    assert("123456" == "123456", "Numbers are not equal");
    assert("123456" != "123457", "Numbers are equal");

    print("Assertions passed\n");
}

string_indexing() {
    a := allocate_string("Hello world!");
    defer default_free(a.data);
    a[2] = 'e';

    print("%\n", a);
    assert(a == "Heelo world!");

    b: StringStruct = {foo = 12; bar = allocate_string("Hey what's up");}
    defer default_free(b.bar.data);
    b.bar[2] = 'e';

    print("%\n", b.bar);
    assert(b.bar == "Hee what's up");
}

struct StringStruct {
    foo: int;
    bar: string;
}

#run main();
