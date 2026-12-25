# isolate
# Bases looked up from each class's scope can form a cycle (Outer.B, Outer.A)
# that new does not see from Inner, where A is Inner.A: a method no class has
# is a NameError, not a crash of the process.
class Outer
    class A : B
    end
    class B : A
    end
    class Inner
        class A
        end
        fun make()
            return new B()
        end
    end
    fun inner()
        return new Inner()
    end
end
class Other
    fun missing()
    end
end
b = (new Outer()).inner().make()
b.missing()   # expect-error: NameError: Method 'missing' with 0 args not found
