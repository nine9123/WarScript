# LANGUAGE.md section 8: a function defined in a file replaces the one of the
# same name in a file it imports, directly or through another import, for the
# whole module set: this file, the imported file's functions, methods and
# top-level code (which runs first), and the imports between them.
import "replace_middle"
import "replace_lib"

override fun price(item, count = 1)
    return 7 * count
end

override fun label(item)
    return "main " + item
end

print describe("shield")
s = new Shop("bow")
print s.show()
print apply(fun(x) return label(x) end)
# expect: main sword: 7
# expect: main shield: 7
# expect: main bow x2: 14
# expect: main sword
