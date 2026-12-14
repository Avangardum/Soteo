## C#

### Naming

| Object                                     | Naming               |
|--------------------------------------------|----------------------|
| Namespace                                  | `SomeNamespace`      |
| Non-interface type                         | `SomeType`           |
| Interface                                  | `ISomeInterface`     |
| Non-local constant / static readonly field | `SomeConstant`       |
| Private field                              | `_someField`         |
| Non-private field                          | `SomeField`          |
| Event                                      | `SomeEvent`          |
| Property                                   | `SomeProperty`       |
| Function that doesn't return Task          | `SomeFunction`       |
| Function that returns Task                 | `SomeFunctionAsync`  |
| Record primary constructor parameter       | `SomeParameter`      |
| Other parameter                            | `someParameter`      |
| Local variable / constant                  | `someVariable`       |
| Region                                     | `SomeRegion`         |
| Goto label                                 | `SomeGotoLabel`      |
| Tuple / anonymous type member              | `SomeMember`         |
| Generic type parameter                     | `TSomeTypeParameter` |

### Comments

Comments should be written in English.

Comments should be written using `//`, not `/* */`.

`//` should always be followed by a space.

If `//` is not in the beginning of a line, it should also be preceded by a space.

### Namespaces

Use file-scoped namespaces.

Namespaces should correspond to the folder structure (use automatic namespace adjustment in your IDE).

### Types

Types with the same name that differ only by number of generic parameters should be in the same file.

Extension classes located in the same namespace and assembly as types they extend should be in the same file as the
extended type.

Other non-nested types should be each in their own file.

Classes that are not meant to be inherited from, but are meant to be instantiated, should be sealed.

Classes that are not meant to be instantiated, but are meant to be inherited from, should be abstract.

Classes that are meant to be neither instantiated, nor inherited from, should be static.

Inside a constructor, when choosing between reading a parameter and reading a field, prefer reading a parameter.

When a type is instantiated using a parameterless constructor with property initializers, the parentheses
should be omitted.

### Delegates, events

Prefer using `Action`, `Func` or custom delegate types, avoid `Predicate`, `EventArgs`.

Event argument DTOs should follow one of the following patterns: *event* + Args (`UpdatingArgs`),
*sender* + *event* + Args (`DataSourceUpdatingArgs`).

Event handler method names should follow one of the following patterns: On + *event* (`OnUpdating`),
On + *sender* + *event* (`OnDataSourceUpdating`).

Events should not be nullable, they should be initialized with an empty delegate.

Events that are invoked before something happens should be named as verbs in present continuous (`DataSourceUpdating`).

Events that are invoked after something happens should be named as verbs in past simple (`DataSourceUpdated`).

### Functions, properties, indexers

Using the expression body style is allowed in the following situations:

- The body is one line long
- The body fully consists of a collection expression or a collection initializer (with optional .AsReadOnly())
  (in this case the `[]` or `{}` of the collection expression/initalizer should have the same indentation level as
  the signature)

```csharp
public IReadOnlyDictionary<int, string> GetNumberNames() => new Dictionary<int, string>
{
    [1] = "one",
    [2] = "two",
    [3] = "three"
}.AsReadOnly();
```

Do not mutate primary constructor arguments.

In `Task` returning functions, don't directly return a `Task` returned by another function.
Instead, await it and return its result.

Property getters/setters should not allocate memory or take significantly more time than a simple field access.

### Formatting

Indentation: 4 spaces.

There should be no space between a method name and its parameters.

In a `new` expression there should be no space between an object type and constructor arguments (`new Foo()`).

In a target-typed `new` expression there should be no space between `new` and constructor arguments (`new()`).

There should be a single space between `do`, `while`, `if`, `using`, `fixed` and following parentheses.

Use the Allman style for any block of `{}`, `()`, `[]` or `<>` spanning multiple lines.

```csharp
public class Foo
<
    TBar,
    TBaz,
    TQux
>
(
    TBar bar,
    TBaz baz,
    TQux qux
)
{
    private object[] _objects =
    [
        bar,
        baz,
        qux
    ];
}
```

Having a single newline between members of a type is always acceptable. However, it is possible to omit it if
both members occupy only 1 line each (including comments, attributes, initializers).

Don't use trailing commas.

In a comma-separated or semicolon-separated list, each delimiter should be followed by a space or a newline.

When doing a line break on an operator, the operator should be at the end of a line (except `.`, `?.`, !.`, `->`).

When having an inline block of `()`, `[]` or `<>`, there should be no space between
opening and closing symbols and content.

When having an inline block of `{}`, there should be a space between opening and closing braces and content, and also
a space between the braces and surrounding code. Empty blocks should have a single space between braces.

There should be a space or a newline between a binary/ternary operator and its operands (except `.`, `?.`, `!.`, `->`).

There should be no space between a unary operator and its operand.

`#region` directive and its content should have the same indentation level as surrounding code.

Other preprocessor directives should have zero indentation.

Goto labels should be indented one level less than surrounding code.

### Miscellaneous

Use `var` only when the type is explicitly named on the right-hand side.

Use target-typed `new` only when the type is explicitly named on the left-hand side.

When choosing between `var` and target-typed `new`, prefer `var`. (`var obj = new object();`)

Use explicit access modifiers where possible. The exception are interface members, they should be implicitly public.

Use modifiers in the following order: public, private, protected, internal, file, new, static, abstract, virtual,
sealed, readonly, override, extern, unsafe, volatile, async, required.

Declare type members in the following order:

- Static state (fields, auto-properties, auto-events) and constants
- Static constructor
- Instance state
- Instance constructors
- Finalizer
- Methods, computed properties, indexers, operators
- Nested types

Within a category primarily prefer locality and order members conceptually, such as by placing a low level method
definition after a high level method that calls it. Secondarily, sort from `public` to `private`.

Nullable reference types should be enabled everywhere. Generated code, where they are disabled by default, should
include the `#nullable enable` directive.

Where possible, use the `Required` extension method to assert that a value is not null instead of the null forgiving
operator `!`.

Avoid using special values like `0`, `-1`, `NaN`, `Guid.Empty`, `""` to encode a special meaning like
"nothing", "unknown", "invalid", "unchanged". Instead use `null` or a custom wrapper like `Delta`.

When receiving a value from an API that doesn't use nullable reference types (such as Godot), either check it for
null explicitly or add `.Reqired`.

When receving an error code from an API that returns them (such as Godot's `Error`), either check it explicitly
or use an extension method that throws an exception on an error (`.ShouldBeOk()` for Godot's `Error`).

Do not use `Debug.Assert` or `Trace.Assert`. Instead throw exceptions manually or use AwesomeAssertions.

## Files

| Object | Naming     |
|--------|------------|
| File   | `SomeFile` |

## Git

| Object      | Naming           |
|-------------|------------------|
| Repository  | `SomeRepository` |
| Branch      | `some-branch`    |

## JSON

| Object        | Naming         |
|---------------|----------------|
| Property name | `someProperty` |

Indentation: 4 spaces.

## XML, HTML, XAML

An inline self-closing tag should have no space before `/>`.

A tag should either occupy one line with all its attributes, or have each attribute on a separate line,
with the tag name and the closing angle bracket on its own line.

Indentation: 4 spaces.

## Units

The default units are: meter, degree, second and their derivatives.
Prefer using default units where practical. Don't specify default units in names. Specify non-default units in names.

## Testing

When using the XUnit's `[MemberData]` attribute, put the data member after the test and give it the same name
as the test with the `Data` suffix. If the data member is reused across multiple tests and can be given a descriptive
name, ignore this rule.

## Miscellaneous

Acronyms (including 2-letter ones) follow the same naming rules as if they were regular words
(`DbContext`, not `DbContext`).

When possible, format code to avoid line width exceeding 120 symbols.

Lines should have no trailing spaces.

All files should end with an empty line.

LF line endings should be used.

In special cases where fully following this convention would be impractical, it's possible to deviate from it.
Reasons for such a deviation should be documented in a comment, unless they are obvious from context.
