# An override must replace a function of an imported file (LANGUAGE.md section
# 8): describe takes one argument there.
import "replace_lib"
override fun describe(item, count)   # expect-compile-error: Function 'describe' overrides nothing: no file imported here defines a function 'describe' taking 2 arguments
    return 7
end
