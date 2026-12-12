#   Execution life cycle

We will take a small Funk program and see how it gets executed.

```
let f(x)
{
    let g(y) = y+3;

    g(x);
}

let g(x) = x+4;

f(6-5);
```

You can see that `let g(x) = x+4;` is never used.

Here we ignore modules (e.g. the implicit `sys` modules).

This is explaining the execution life-cycle process conceptually, it isn't an exact render on how this is actually implemented.

##  Parsing

First the script is parsed into an Abstract Syntax Tree (AST).

The AST represents the exact script.  For instance, addition and substraction operators aren't converted into functions yet.

## Dynamic execution plan

A dynamic execution plan is then created.  This is a flat list of functions with the functions it can "see".

It is dynamic in the sense that it resolves just-in-time (JIT).  It starts as the whole script:

Entry Number|Parameters|Visible functions|Body
-|-|-|-
1|None|None|AST (let f(x){let g(y) = y+3;g(x);}let g(x) = x+4;f(6-5);)

From there, we will iterate to converge to a result for entry number 1.

##  First level functions

As the runtime tries to evaluate entry number 1, it will take apart the functions and convert the function evaluation to core representation:

Entry Number|Parameters|Visible functions|Body
-|-|-|-
1|None|{"f":2, "g":3}|UNBOUND("f")(substract(6, 5));
2|None|None|AST (let f(x){let g(y) = y+3;g(x);})
3|None|{"f":2}|AST (let g(x) = x+4;)

##  Binding functions

The next step is to bind the function `f`:

Entry Number|Parameters|Visible functions|Body
-|-|-|-
1|None|{"f":2, "g":3}|BOUND(2)(sys.substract(6, 5));
2|None|{"f":2, "g":4}|let f(x)=BOUND(4)(x);
3|None|{"f":2}|AST (let g(x) = x+4;)
4|None|{"f":2, "g":4}|let g(y) = sys.add(y, 3);

Binding finds the function name within the "visible functions" and binds it to corresponding entry.  Those found functions are converted into core representation.

##  Evaluation

Function evaluation 

Finally the functions can be evaluated

*   Abstract Syntax Tree (AST)
*   Unbound Type
*   Unbound Function
*   Contains parameters
*   Unevaluated Function
*   Symbolic Function
*   Primitive

The runtime engine stops once it reaches either *Symbolic Function* or *Primitive*.

This is done JIT so every function declaration that isn't used shouldn't be processed.
