# modes: source
# An inherited method named like a native is the one obj.m(...) runs. Defining
# it logs a line (a second one when loaded from bytecode, hence the mode).
# expect: Shadowing native function 'abs'
class P
    fun abs(n)
        return "P abs {n}"
    end
end
class D : P
end
assert (new D()).abs(-1) == "P abs -1"
assert abs(-1) == 1
