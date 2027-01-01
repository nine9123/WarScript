# `original` is reserved (LANGUAGE.md section 1): nothing is declared with it.
fun f(original)   # expect-compile-error: 'original' is a reserved name: nothing can be declared with it
    return 1
end
