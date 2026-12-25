# obj.m(...) runs the class's own method, else an inherited one: a top-level
# function of the same name and arity never hides an inherited method (a native
# neither: inherited_method_native.ws).
fun move(dy, dx)
    return "top-level dx={dx} dy={dy}"
end

class P
    fun move(dx, dy)
        return "P dx={dx} dy={dy}"
    end
    fun scaled(n, factor = 2)
        return "P scaled {n * factor}"
    end
end
fun scaled(n)
    return "top-level scaled"
end

class D : P
    fun via_this()
        return this.move(1, 2)
    end
    fun by_name()
        return move(1, 2)
    end
end
class E : D
end

d = new D()
print d.move(dx: 1, dy: 2)     # expect: P dx=1 dy=2
print d.move(1, 2)             # expect: P dx=1 dy=2
print d.via_this()             # expect: P dx=1 dy=2
print d.scaled(4)              # expect: P scaled 8
print (new E()).move(1, 2)     # expect: P dx=1 dy=2
print (d as P).move(1, 2)      # expect: P dx=1 dy=2

# A call by bare name still finds the top-level function.
print d.by_name()              # expect: top-level dx=2 dy=1
print move(1, 2)               # expect: top-level dx=2 dy=1

# The first base that has it, depth-first; the class's own method wins.
class Q
    fun move(dx, dy)
        return "Q"
    end
    fun only_q()
        return "only Q"
    end
end
fun only_q()
    return "top-level only_q"
end
class M : D, Q
end
class O : P
    fun move(dx, dy)
        return "O"
    end
end
print (new M()).move(1, 2)     # expect: P dx=1 dy=2
print (new M()).only_q()       # expect: only Q
print (new O()).move(1, 2)     # expect: O

# A class nested in another does not get the outer class's methods.
class Outer
    class Inner : P
    end
    fun move(dx, dy)
        return "Outer"
    end
    fun make()
        return new Inner()
    end
end
print (new Outer()).make().move(1, 2)   # expect: P dx=1 dy=2
