# Named arguments of a method, in the import defining its class and here.
import "named_method_lib"
print shift(new Mover())
print m.move(dy: 8, dx: 7)
# expect: 1,2
# expect: 5,6
# expect: 3,4
# expect: 1,2
# expect: 7,8
