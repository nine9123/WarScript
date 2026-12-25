# A named call means the function (or method) that has every name as a
# parameter, whatever the order the functions of that name are declared in:
# first one taking that many arguments, then one with more parameters.
class Path()
    fun move(from, to)
        return "path {from},{to}"
    end
end
class Unit()
    fun move(dx)
        return "unit {dx}"
    end
end
print new Unit().move(dx: 3)
print new Path().move(to: 2, from: 1)

fun area(side)
    return "square {side}"
end
fun area(width, height)
    return "rect {width},{height}"
end
print area(side: 2)
print area(height: 3, width: 2)
print area(width: 4)
# expect: unit 3
# expect: path 1,2
# expect: square 2
# expect: rect 2,3
# expect: rect 4,null
