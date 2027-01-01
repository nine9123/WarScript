# A replacement must take every number of arguments the imported function does
# (LANGUAGE.md section 8): price(item) and price(item, count) are both called.
import "replace_lib"
fun price(item)   # expect-compile-error: Function 'price' with 1 argument is already defined in 'replace_lib' at line 3: a function replacing it must also take 1 to 2 arguments
    return 7
end
