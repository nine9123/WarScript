# The unknown-name check also applies to a function defined below the call.
print spawn(team: "Red", health: 10)   # expect-compile-error: Function 'spawn' has no parameter 'health'
fun spawn(team, hp)
    return team + " " + hp
end
