# isolate
# A base that new does not see from its site (N, nested in the class deriving
# from it) is looked up from that class's scope, where the bases can form a
# cycle: a method no class has is a NameError, not a crash of the process.
class D : N
    class N : D
        fun found()
            return "N"
        end
    end
end
class Other
    fun missing()
    end
end
d = new D()
print d.found()   # expect: N
d.missing()   # expect-error: NameError: Method 'missing' with 0 args not found
