# Imported by replace_import.ws and replace_middle.ws, which replace some of
# these functions; on its own it runs its own.
fun price(item, count = 1)
    return 10 * count
end

fun label(item)
    return "lib " + item
end

fun describe(item)
    return label(item) + ": " + price(item)
end

class Shop(item)
    fun show()
        return label(@item) + " x2: " + price(@item, 2)
    end
end

fun apply(f)
    return f("sword")
end

print describe("sword")
# expect: lib sword: 10
