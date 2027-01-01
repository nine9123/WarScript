# T3.10 (plan 5.8, PROP-12): one namespace for the module set, so two imports
# cannot both define a function with an overlapping arity. Only a file that
# imports the other may define it again (replace_import.ws).
import "order_base"
import "duplicate_lib"
# expect-compile-error: Function 'base_name' with 0 arguments is already defined in 'order_base'
