# Imported by replace_named_arguments.ws.
fun price(item, count = 1)
    return "lib {item} {count}"
end

fun show()
    return price(item: "bow") + "; " + price("bow") + "; " + price(count: 3, item: "bow")
end
print price(item: "sword")
print show()
# expect: lib sword 1
# expect: lib bow 1; lib bow 1; lib bow 3
