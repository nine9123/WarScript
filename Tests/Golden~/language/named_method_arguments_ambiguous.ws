# Neither method takes one argument, and both have the name: which one the
# call means depends on the class of the instance, known only at run time.
class Pair()
    fun put(a, b)
    end
end
class Triple()
    fun put(a, b, c)
    end
end
t = new Triple()
t.put(a: 1)   # expect-compile-error: Method 'put' is ambiguous
