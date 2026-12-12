#   Binding

Here we discuss how binding function works.

Let's take a general example:

```
let f(x) = x;

let g(x)
{
    let i(x) = x+3;
    let f(y)
    {
        let h(x) = x+4;

        h(x)+i(x);
    }
    let h(x) = x+5;

    f(x)+h(x);
}

let h(x) = x+6;

g(42)
```

There are a few binding rules.  A function name can be bound to functions defined...

1. above itself in its scope
1. above its parent function in its scope (and so on and so forth)
1. in a module defined in its scope or a parent scope

In the example above:

*   In the main scope, within `g(x)`, nothing has access to `let h(x) = 5` because it is defined after
*   Within `g(x)` definition and within its definition of `f(x)`, `i(x)` is visible because it's defined before `f(x)`

