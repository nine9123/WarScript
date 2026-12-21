# Named arguments are matched by the compiler once the file is parsed, so the
# function may be defined below the call (before, a call above the function
# silently passed them in the order written).
print spawn(hp: 5, team: "Red")
print pair(b: 1)
print relay(y: 2, x: 1)
u = new Unit(3)
print u.scaled(factor: 2, offset: 1)

fun spawn(team, hp = 100)
    return "{team}/{hp}"
end

# A parameter given no argument is null, defaults or not.
fun pair(a, b)
    return "{a},{b}"
end

# A tail call is matched the same way.
fun relay(x, y)
    return pair(b: y, a: x)
end

class Unit(n)
    fun scaled(offset, factor)
        return @n * factor + offset
    end
end
# expect: Red/5
# expect: null,1
# expect: 1,2
# expect: 7
