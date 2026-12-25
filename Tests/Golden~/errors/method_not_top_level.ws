# A top-level function is not a method: calling it on an instance whose class
# has no such method is a NameError.
fun helper(a)
    return "top-level"
end
class HasIt
    fun helper(a)
        return "method"
    end
end
class Base
end
class C : Base
end
print (new HasIt()).helper(1)   # expect: method
begin
    print (new C()).helper(1)
rescue err
    print err                   # expect: Method 'helper' with 1 args not found
end
(new C()).helper(1)   # expect-error: NameError: Method 'helper' with 1 args not found
