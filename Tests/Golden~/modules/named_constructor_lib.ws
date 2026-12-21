# Imported by named_constructor_import.ws: a class whose constructor takes
# named arguments, also from inside this file.
class Crate(label, weight)
end
sample = new Crate(weight: 1, label: "sample")
print sample.label                       # expect: sample
