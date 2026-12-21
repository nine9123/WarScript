# Named constructor arguments for a class defined in an import.
import "named_constructor_lib"
c = new Crate(weight: 7, label: "ore")
print c.label + " " + c.weight
# expect: sample
# expect: ore 7
