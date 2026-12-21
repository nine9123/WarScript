# Named arguments to a constructor, as for a function call: matched to the
# class's parameters by name, in any order; a parameter given no argument is
# null. The compiler matches them once the file is parsed, so the class may be
# defined below the `new` (unknown or repeated names:
# named_constructor_argument_unknown.ws, named_constructor_argument_twice.ws).
early = new Unit(hp: 5, team: "Red")
print early.describe()

class Unit(team, hp, name)
    fun describe()
        return "{@name}/{@team}/{@hp}"
    end
end

print new Unit(name: "Scout", team: "Blue", hp: 1).describe()
print new Unit(team: "Green").describe()
print new Unit("Gray", 3, "Tank").describe()

# The arguments are evaluated in parameter order, like a function call's.
fun note(text)
    print text
    return text
end
order = new Unit(name: note("c"), hp: note("b"), team: note("a"))

# A derived class's own parameters are named.
class Healer(team, hp, name, heal) : Unit(team, hp, name)
end
h = new Healer(heal: 4, name: "healer", team: "White")
print h.describe() + " +" + h.heal

# A nested class, through `obj.new` and `new` in a method.
class Factory()
    class Product(name, price)
    end
    fun make()
        return new Product(price: 2, name: "inner")
    end
end
f = new Factory
p = f.new Product(price: 9, name: "Widget")
print p.name + " " + p.price
q = f.make()
print q.name + " " + q.price

# expect: null/Red/5
# expect: Scout/Blue/1
# expect: null/Green/null
# expect: Tank/Gray/3
# expect: a
# expect: b
# expect: c
# expect: healer/White/null +4
# expect: Widget 9
# expect: inner 2
