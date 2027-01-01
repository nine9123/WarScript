# Defines the function order_base.ws defines too; neither imports the other
# (see duplicate_across_files.ws).
fun base_name()
    return "duplicate"
end
print base_name()
# expect: duplicate
