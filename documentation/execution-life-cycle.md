#   Execution life cycle

We will take a small Funk program and see how it gets executed.

```
let f(x) = x+3;

let g(y) = y+4;

f(6-5)
```

This will resolve to `4`.

##  Parsing

First this script will be parsed into an Abstract Syntax Tree (AST).

The AST represents the exact script.  For instance the addition and substraction operators aren't converted into functions yet.

Similarly, every modules the script imports will be parsed into AST.  In this case, no module is imported explicitly.  Some `sys` modules are imported implicitly.

##  Transformations

The runtime engine will then transform the function evaluation, i.e. the last line (`f(6-5)`) successively until no more transformations can be applied.  It will also do the same with things the function evaluation reference.

Function evaluation is a tree of function evaluations.  Different nodes can reference other trees (e.g. modules).  Each node has a *transformation level* associated to it and each transformation tries to bring it higher:

*   Abstract Syntax Tree (AST)
*   Unbound Type
*   Unbound Function
*   Contains parameters
*   Unevaluated Function
*   Symbolic Function
*   Primitive

The runtime engine stops once it reaches either *Symbolic Function* or *Primitive*.

This is done JIT so every function declaration that isn't used shouldn't be processed.

##  Example transformations

In the example above, we start with:

```
FUNCTION DECLARATION (AST(let f(x) = x+3))
FUNCTION DECLARATION (AST(let g(y) = y+4))

EVALUATION (AST(f(6-5)))
```

The engine starts transforming the function evaluation, i.e. the last line.

### Convert to core representation

The first transformation is to convert the AST into core representation:

```
FUNCTION DECLARATION (AST(let f(x) = x+3))
FUNCTION DECLARATION (AST(let g(y) = y+4))

EVALUATION (UNBOUND(f)())
```

Only the last line is converted for now.

### Binding function

The runtime engine then tries to bind the unbound function `f`.

It finds a `f` defines in the current context.  It converts to core representation as well and binds it:

```
FUNCTION DECLARATION (DECLARE(f, ['x'], sys.add(x, 3)))
FUNCTION DECLARATION (AST(let g(y) = y+4))

EVALUATION (BOUND(f)(substract(6,5)))
```

### Evaluate functions

It then recursively evaluate function starting with the `substract`:

```
FUNCTION DECLARATION (DECLARE(f, ['x'], sys.add(x, 3)))
FUNCTION DECLARATION (AST(let g(y) = y+4))

EVALUATION (BOUND(f)(1))
```

and then `f`:

```
FUNCTION DECLARATION (DECLARE(f, ['x'], sys.add(x, 3)))
FUNCTION DECLARATION (AST(let g(y) = y+4))

EVALUATION (sys.add(1, 3))
```

and finally the `add`:

```
FUNCTION DECLARATION (DECLARE(f, ['x'], sys.add(x, 3)))
FUNCTION DECLARATION (AST(let g(y) = y+4))

EVALUATION (4)
```

It then stops since it reached a *transformation level* of *primitive*.