# A named call finds the import's function of that many arguments, as a
# positional one does, though this file has one with more parameters.
import "named_overload_lib"
fun area(width, height)
    return "rect {width},{height}"
end
fun square()
    return area(side: 5)
end
print area(2)
print area(side: 2)
print square()
print area(height: 3, width: 2)
# expect: square 2
# expect: square 2
# expect: square 5
# expect: rect 2,3
