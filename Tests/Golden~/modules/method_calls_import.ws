# LANGUAGE.md section 8: a script and its imports share one namespace, so the
# script's constructors and methods (nested classes' too) call imported
# functions and create imported classes, also once it is loaded from bytecode.
import "replace_lib"
override fun label(item)
    return "main " + item
end
class Seller(item)
    text = describe(item)
    fun show()
        return describe(@item) + "; " + new Shop(@item).show()
    end
    class Helper
        fun help()
            return describe("bow")
        end
    end
end
s = new Seller("axe")
print s.text
print s.show()
h = s.new Helper()
print h.help()
# expect: main sword: 10
# expect: main axe: 10
# expect: main axe: 10; main axe x2: 20
# expect: main bow: 10
