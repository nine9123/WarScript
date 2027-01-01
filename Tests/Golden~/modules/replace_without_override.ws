# A function overlapping an imported one is a duplicate unless it says that it
# replaces it (LANGUAGE.md section 8): an import may gain a function of any name.
import "replace_lib"
fun label(item)   # expect-compile-error: Function 'label' with 1 argument is already defined in 'replace_lib' at line 7; write 'override fun label' to replace it
    return "main " + item
end
