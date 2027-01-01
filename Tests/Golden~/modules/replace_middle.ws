# An import that replaces a function of its own import (LANGUAGE.md section 8).
import "replace_lib"
override fun label(item)
    return "middle " + item
end
# expect: middle sword: 10
