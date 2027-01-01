# `override` is special only directly before `fun`, `class` or `enum` at the
# start of a statement (LANGUAGE.md section 1): elsewhere it is a name like any
# other.
override = 1
override += 2
print override                      # expect: 3
override
fun next_line()
    return override + 1
end
print next_line()                   # expect: 4
fun override(override)
    return override * 2
end
print override(override: 5)         # expect: 10
class Box(override)
    fun get()
        return @override
    end
end
print new Box(7).get()              # expect: 7
loop override in 0..2
    print "i {override}"
end
# expect: i 0
# expect: i 1
