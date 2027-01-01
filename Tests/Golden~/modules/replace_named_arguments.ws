# Named calls of a replaced function (LANGUAGE.md section 8): each argument
# reaches the parameter it names, and an omitted one takes the replacement's
# default, as in a positional call. The replacement may add parameters.
import "replace_named_lib"
override fun price(item, count = 5, note = "!")
    return "main {item} {count}{note}"
end
print price(note: "?", item: "axe")
# expect: main sword 5!
# expect: main bow 5!; main bow 5!; main bow 3!
# expect: main axe 5?
