# obj.m(...) looks for an inherited method in the base classes the instance was
# built with. new looks them up from where it is, so in Inner the base A of
# Outer.B is Inner.A: its constructor runs, (b as A) is that part, and its
# methods are the ones b has.
class Outer
    class A
        fun who()
            return "Outer.A"
        end
    end
    class B : A
    end
    class Inner
        class A
            tag = "Inner.A field"
            fun who()
                return "Inner.A"
            end
            fun only()
                return @tag
            end
        end
        fun make()
            return new B()
        end
    end
    fun make()
        return new B()
    end
    fun inner()
        return new Inner()
    end
end

b = (new Outer()).inner().make()
print (b as A).who()   # expect: Inner.A
print b.who()          # expect: Inner.A
print b.only()         # expect: Inner.A field

print (new Outer()).make().who()   # expect: Outer.A
