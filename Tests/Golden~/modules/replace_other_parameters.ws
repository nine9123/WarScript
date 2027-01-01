# The parameters of a replacement start with those of the imported function
# (LANGUAGE.md section 8): price(count: 2, item: "bow") passes them by position.
import "replace_lib"
override fun price(count, item = 1)   # expect-compile-error: Function 'price' cannot replace the one in 'replace_lib' at line 3: its parameters must start with (item, count)
    return 7
end
