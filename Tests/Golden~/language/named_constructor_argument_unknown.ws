# A named constructor argument must name a parameter of the class, as for a
# function call (named_argument_unknown.ws).
class Unit(team, hp)
end
u = new Unit(team: "Red", health: 10)   # expect-compile-error: Class 'Unit' has no parameter 'health'
