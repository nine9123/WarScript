# Imported by named_method_import.ws: named arguments of methods of this
# file's own classes, in a function, at the top level and in a method.
class Mover()
  fun move(dx, dy)
    return "{dx},{dy}"
  end
  fun twice(other)
    return other.move(dy: 4, dx: 3)
  end
end
fun shift(m)
  return m.move(dy: 2, dx: 1)
end
m = new Mover()
print shift(m)                           # expect: 1,2
print m.move(dy: 6, dx: 5)               # expect: 5,6
print m.twice(m)                         # expect: 3,4
