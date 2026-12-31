#import standard

struct SortItem {
    key: int;
    order: int;
}

int compare_int_desc(int a, int b) {
    if a < b return 1;
    if a > b return -1;
    return 0;
}

int compare_sort_item(SortItem a, SortItem b) {
    return a.key - b.key;
}

assert_stable_items(Array<SortItem> array) {
    if array.length <= 1 return;
    each i in 0..array.length - 2 {
        assert(array[i].key <= array[i + 1].key, "Items not sorted by key");
        if array[i].key == array[i + 1].key {
            assert(array[i].order < array[i + 1].order, "Sort was not stable");
        }
    }
}

main() {
    test_edge_cases();
    test_default_sorts();
    test_custom_compare();
    test_stability();
    test_floats();
    test_strings();
    test_large();
    test_is_sorted();
    test_binary_search();

    print("All sorting tests passed\n");
}

test_edge_cases() {
    empty: Array<int>;
    sort(empty);
    insertion_sort(empty);
    heap_sort(empty);
    quick_sort(empty);
    merge_sort(empty);
    sort(empty, compare_int_desc);
    insertion_sort(empty, compare_int_desc);
    heap_sort(empty, compare_int_desc);
    quick_sort(empty, compare_int_desc);
    merge_sort(empty, compare_int_desc);

    single: Array<int> = [42]
    sort(single);
    assert(single[0] == 42);
    insertion_sort(single);
    assert(single[0] == 42);
    heap_sort(single);
    assert(single[0] == 42);
    quick_sort(single);
    assert(single[0] == 42);
    merge_sort(single);
    assert(single[0] == 42);

    two_a: Array<int> = [2, 1]
    insertion_sort(two_a);
    assert(two_a[0] == 1 && two_a[1] == 2);

    two_b: Array<int> = [2, 1]
    quick_sort(two_b);
    assert(two_b[0] == 1 && two_b[1] == 2);

    two_c: Array<int> = [2, 1]
    merge_sort(two_c);
    assert(two_c[0] == 1 && two_c[1] == 2);

    two_d: Array<int> = [2, 1]
    heap_sort(two_d);
    assert(two_d[0] == 1 && two_d[1] == 2);

    two_e: Array<int> = [2, 1]
    sort(two_e);
    assert(two_e[0] == 1 && two_e[1] == 2);

    dups_a: Array<int> = [5, 5, 5, 5, 5]
    insertion_sort(dups_a);
    assert(is_sorted(dups_a));

    dups_b: Array<int> = [5, 5, 5, 5, 5]
    quick_sort(dups_b);
    assert(is_sorted(dups_b));

    dups_c: Array<int> = [5, 5, 5, 5, 5]
    merge_sort(dups_c);
    assert(is_sorted(dups_c));

    dups_d: Array<int> = [5, 5, 5, 5, 5]
    heap_sort(dups_d);
    assert(is_sorted(dups_d));

    dups_e: Array<int> = [5, 5, 5, 5, 5]
    sort(dups_e);
    assert(is_sorted(dups_e));
}

test_default_sorts() {
    a: Array<int> = [9, -3, 5, 0, 5, -10, 2, 8, 1, 7, -3, 4]
    insertion_sort(a);
    assert(is_sorted(a));
    assert(a[0] == -10 && a[11] == 9);

    b: Array<int> = [9, -3, 5, 0, 5, -10, 2, 8, 1, 7, -3, 4]
    quick_sort(b);
    assert(is_sorted(b));
    assert(b[0] == -10 && b[11] == 9);

    c: Array<int> = [9, -3, 5, 0, 5, -10, 2, 8, 1, 7, -3, 4]
    merge_sort(c);
    assert(is_sorted(c));
    assert(c[0] == -10 && c[11] == 9);

    d: Array<int> = [9, -3, 5, 0, 5, -10, 2, 8, 1, 7, -3, 4]
    heap_sort(d);
    assert(is_sorted(d));
    assert(d[0] == -10 && d[11] == 9);

    e: Array<int> = [9, -3, 5, 0, 5, -10, 2, 8, 1, 7, -3, 4]
    sort(e);
    assert(is_sorted(e));
    assert(e[0] == -10 && e[11] == 9);

    // Reverse sorted
    rev_a: Array<int> = [10, 9, 8, 7, 6, 5, 4, 3, 2, 1]
    insertion_sort(rev_a);
    assert(is_sorted(rev_a));

    rev_b: Array<int> = [10, 9, 8, 7, 6, 5, 4, 3, 2, 1]
    quick_sort(rev_b);
    assert(is_sorted(rev_b));

    rev_c: Array<int> = [10, 9, 8, 7, 6, 5, 4, 3, 2, 1]
    merge_sort(rev_c);
    assert(is_sorted(rev_c));

    rev_d: Array<int> = [10, 9, 8, 7, 6, 5, 4, 3, 2, 1]
    heap_sort(rev_d);
    assert(is_sorted(rev_d));

    rev_e: Array<int> = [10, 9, 8, 7, 6, 5, 4, 3, 2, 1]
    sort(rev_e);
    assert(is_sorted(rev_e));
}

test_custom_compare() {
    a: Array<int> = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3]
    insertion_sort(a, compare_int_desc);
    assert(is_sorted(a, compare_int_desc));

    b: Array<int> = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3]
    quick_sort(b, compare_int_desc);
    assert(is_sorted(b, compare_int_desc));

    c: Array<int> = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3]
    merge_sort(c, compare_int_desc);
    assert(is_sorted(c, compare_int_desc));

    d: Array<int> = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3]
    heap_sort(d, compare_int_desc);
    assert(is_sorted(d, compare_int_desc));

    e: Array<int> = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3]
    sort(e, compare_int_desc);
    assert(is_sorted(e, compare_int_desc));
}

test_stability() {
    items_a: Array<SortItem>[6];
    items_a[0] = { key = 3; order = 0; }
    items_a[1] = { key = 1; order = 1; }
    items_a[2] = { key = 2; order = 2; }
    items_a[3] = { key = 1; order = 3; }
    items_a[4] = { key = 3; order = 4; }
    items_a[5] = { key = 2; order = 5; }

    insertion_sort(items_a, compare_sort_item);
    assert_stable_items(items_a);

    items_b: Array<SortItem>[6];
    items_b[0] = { key = 3; order = 0; }
    items_b[1] = { key = 1; order = 1; }
    items_b[2] = { key = 2; order = 2; }
    items_b[3] = { key = 1; order = 3; }
    items_b[4] = { key = 3; order = 4; }
    items_b[5] = { key = 2; order = 5; }

    merge_sort(items_b, compare_sort_item);
    assert_stable_items(items_b);

    items_c: Array<SortItem>[6];
    items_c[0] = { key = 3; order = 0; }
    items_c[1] = { key = 1; order = 1; }
    items_c[2] = { key = 2; order = 2; }
    items_c[3] = { key = 1; order = 3; }
    items_c[4] = { key = 3; order = 4; }
    items_c[5] = { key = 2; order = 5; }

    quick_sort(items_c, compare_sort_item);
    assert(is_sorted(items_c, compare_sort_item));

    items_d: Array<SortItem>[6];
    items_d[0] = { key = 3; order = 0; }
    items_d[1] = { key = 1; order = 1; }
    items_d[2] = { key = 2; order = 2; }
    items_d[3] = { key = 1; order = 3; }
    items_d[4] = { key = 3; order = 4; }
    items_d[5] = { key = 2; order = 5; }

    heap_sort(items_d, compare_sort_item);
    assert(is_sorted(items_d, compare_sort_item));

    items_e: Array<SortItem>[6];
    items_e[0] = { key = 3; order = 0; }
    items_e[1] = { key = 1; order = 1; }
    items_e[2] = { key = 2; order = 2; }
    items_e[3] = { key = 1; order = 3; }
    items_e[4] = { key = 3; order = 4; }
    items_e[5] = { key = 2; order = 5; }

    sort(items_e, compare_sort_item);
    assert(is_sorted(items_e, compare_sort_item));
}

test_floats() {
    a: Array<float> = [3.5, -1.25, 0.0, 2.75, -1.25, 10.5]
    insertion_sort(a);
    assert(is_sorted(a));

    b: Array<float> = [3.5, -1.25, 0.0, 2.75, -1.25, 10.5]
    quick_sort(b);
    assert(is_sorted(b));

    c: Array<float> = [3.5, -1.25, 0.0, 2.75, -1.25, 10.5]
    merge_sort(c);
    assert(is_sorted(c));

    d: Array<float> = [3.5, -1.25, 0.0, 2.75, -1.25, 10.5]
    heap_sort(d);
    assert(is_sorted(d));

    e: Array<float> = [3.5, -1.25, 0.0, 2.75, -1.25, 10.5]
    sort(e);
    assert(is_sorted(e));
}

test_strings() {
    a: Array<string> = ["pear", "apple", "orange", "banana", "apple"]
    insertion_sort(a, string_compare);
    assert(a[0] == "apple" && a[1] == "apple" && a[2] == "banana" && a[3] == "orange" && a[4] == "pear");

    b: Array<string> = ["pear", "apple", "orange", "banana", "apple"]
    quick_sort(b, string_compare);
    assert(b[0] == "apple" && b[1] == "apple" && b[2] == "banana" && b[3] == "orange" && b[4] == "pear");

    c: Array<string> = ["pear", "apple", "orange", "banana", "apple"]
    merge_sort(c, string_compare);
    assert(c[0] == "apple" && c[1] == "apple" && c[2] == "banana" && c[3] == "orange" && c[4] == "pear");

    d: Array<string> = ["pear", "apple", "orange", "banana", "apple"]
    heap_sort(d, string_compare);
    assert(d[0] == "apple" && d[1] == "apple" && d[2] == "banana" && d[3] == "orange" && d[4] == "pear");

    e: Array<string> = ["pear", "apple", "orange", "banana", "apple"]
    sort(e, string_compare);
    assert(e[0] == "apple" && e[1] == "apple" && e[2] == "banana" && e[3] == "orange" && e[4] == "pear");
}

test_large() {
    size := 100; #const
    a: Array<int>[size];
    b: Array<int>[size];
    c: Array<int>[size];
    d: Array<int>[size];
    e: Array<int>[size];
    f: Array<int>[size];

    each i in 0..size - 1 {
        val := (i * 37 + 13) % 53 - 26;
        a[i] = val;
        b[i] = val;
        c[i] = val;
        d[i] = val;
        e[i] = val;
        f[i] = val;
    }

    insertion_sort(a);
    quick_sort(b);
    merge_sort(c);
    heap_sort(d);
    sort(e);
    sort(f, compare_int_desc);

    assert(is_sorted(a));
    assert(is_sorted(b));
    assert(is_sorted(c));
    assert(is_sorted(d));
    assert(is_sorted(e));
    assert(is_sorted(f, compare_int_desc));

    each i in 0..size - 1 {
        assert(a[i] == b[i] && b[i] == c[i] && c[i] == d[i] && d[i] == e[i], "Sort results differ");
        assert(e[i] == f[size - 1 - i], "Descending sort mismatch");
    }
}

test_is_sorted() {
    empty: Array<int>;
    assert(is_sorted(empty));
    assert(is_sorted(empty, compare_int_desc));

    single: Array<int> = [7]
    assert(is_sorted(single));
    assert(is_sorted(single, compare_int_desc));

    asc: Array<int> = [1, 2, 2, 5, 9]
    assert(is_sorted(asc));
    assert(!is_sorted(asc, compare_int_desc));

    desc: Array<int> = [9, 5, 2, 2, 1]
    assert(!is_sorted(desc));
    assert(is_sorted(desc, compare_int_desc));

    unsorted: Array<int> = [1, 3, 2, 4]
    assert(!is_sorted(unsorted));
    assert(!is_sorted(unsorted, compare_int_desc));
}

test_binary_search() {
    empty: Array<int>;
    assert(binary_search(empty, 5) == -1);
    assert(binary_search(empty, 5, compare_int_desc) == -1);

    single: Array<int> = [10]
    assert(binary_search(single, 10) == 0);
    assert(binary_search(single, 5) == -1);
    assert(binary_search(single, 15) == -1);

    arr: Array<int> = [-10, -3, 0, 2, 5, 8, 12, 20]
    assert(binary_search(arr, -10) == 0);
    assert(binary_search(arr, 2) == 3);
    assert(binary_search(arr, 20) == 7);
    assert(binary_search(arr, -11) == -1);
    assert(binary_search(arr, 3) == -1);
    assert(binary_search(arr, 25) == -1);

    desc: Array<int> = [20, 12, 8, 5, 2, 0, -3, -10]
    assert(binary_search(desc, 20, compare_int_desc) == 0);
    assert(binary_search(desc, 5, compare_int_desc) == 3);
    assert(binary_search(desc, -10, compare_int_desc) == 7);
    assert(binary_search(desc, 21, compare_int_desc) == -1);
    assert(binary_search(desc, 4, compare_int_desc) == -1);
    assert(binary_search(desc, -11, compare_int_desc) == -1);

    words: Array<string> = ["apple", "banana", "orange", "pear"]
    assert(binary_search(words, "apple", string_compare) == 0);
    assert(binary_search(words, "orange", string_compare) == 2);
    assert(binary_search(words, "pear", string_compare) == 3);
    assert(binary_search(words, "grape", string_compare) == -1);
}

#run main();
