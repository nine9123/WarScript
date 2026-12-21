# A named constructor argument may be given once, as for a function call
# (named_argument_twice.ws).
class Unit(team, hp)
end
u = new Unit(team: "Red", hp: 10, team: "Blue")   # expect-compile-error: Argument 'team' is given twice
