#!/usr/bin/env python3
"""The C# mistakes this tree has actually made, checked before a bundle rather than by a run.

Each check exists because it cost a CI cycle once:

1. `var x = new List<T>` followed by a line starting with `[` parses as an array creation that wants a size, so the whole
   project fails with CS0443 at a line that looks innocent. The type has to be written out for a collection expression.
2. A lambda parameter written `_` is a real variable, so `_ = SomethingAsync()` inside `_ => ...` assigns a Task to that
   parameter (CS0029). Name the parameter.
3. A record's primary-constructor parameter shadows the type of the same name inside the record body, so `Family.Delivery`
   inside `record X(Family? Family)` reads the parameter, not the enum. Qualify the type.
4. A static method named after a type it switches over shadows that type inside its own body, so `Family.Ai` in a method
   called `Family` is CS0119 "is a method, which is not valid in the given context". Name the method `FamilyName`.
5. A type used without its namespace is CS0103: `Color.FromArgb` needs `using Windows.UI;`, which is not implicit.
   Known limit: this check names three types rather than every type, so it catches the one that bit rather than the whole
   class. A general version needs the referenced assemblies and comment stripping; until then it is a tripwire, not a
   compiler.
6. A static class read as a value: `var m = CadenceTempoTokens.Motion;` is CS0723 at the declaration, CS0119 at the
   initialiser and CS0176 on every member read through the variable. A static class is a bag of constants, never a value.
7. Insights must not move (UI-INSIGHT-18). A negative cannot be proven by a picture - a still frame looks the same whether
   the screen was still or the animation had finished - so any motion API under Screens/Insights fails the gate instead.

Exit code 1 with the file, line and what to do. Run it from the repository root before cutting a bundle.
"""
import os
import re
import sys

SKIP = {"/obj", "/bin", "/.git", "/node_modules"}


def cs_files(root="."):
    for base, dirs, files in os.walk(root):
        if any(s in base for s in SKIP):
            continue
        for name in files:
            if name.endswith(".cs"):
                yield os.path.join(base, name)


def check_collection_expression(path, lines):
    problems = []
    for i, line in enumerate(lines[:-1]):
        stripped = line.strip()
        if re.search(r"=\s*new\s+(List|Dictionary|HashSet|Queue|Stack|SortedSet)<[^;]*>\s*$", stripped):
            if lines[i + 1].strip().startswith("["):
                problems.append((
                    path, i + 1,
                    "a collection expression after `new List<T>` parses as an array creation; write the type out "
                    "(`List<T> x = [ ... ];`)",
                ))
    return problems


def check_lambda_discard(path, lines):
    problems = []
    for i, line in enumerate(lines):
        if re.search(r"\+=\s*_\s*=>\s*_\s*=", line):
            problems.append((
                path, i + 1,
                "a lambda parameter named `_` is a real variable, so `_ = ...` assigns to it; name the parameter",
            ))
    return problems


SHADOWABLE = ("Family", "Origin", "EntryKind", "EntryStatus", "DayKind", "RangeKind", "ChartKind", "RecapKind")


def check_primary_constructor_shadowing(path, lines):
    """A record's primary-constructor parameter shadows the type of the same name inside the record body.

    `record LogFilterState(string Search = "", Family? Family = null)` makes `Family.Delivery` inside that record read the
    parameter, not the enum, which the compiler reports as CS9105 and CS1061 in the same breath. The check looks only
    inside the record's own body, because the same name used elsewhere in the file is fine.
    """
    problems = []
    i = 0
    while i < len(lines):
        line = lines[i]
        match = re.search(r"\brecord\s+\w+\s*\(", line)
        if not match:
            i += 1
            continue
        # The parameter list may span lines; collect until the depth returns to zero.
        depth = line.count("(") - line.count(")")
        params = line
        j = i
        while depth > 0 and j + 1 < len(lines):
            j += 1
            params += " " + lines[j]
            depth += lines[j].count("(") - lines[j].count(")")
        shadowed = set()
        for declared, name in re.findall(r"\b(\w+)\??\s+(\w+)\s*[=,)]", params):
            if declared == name and declared in SHADOWABLE:
                shadowed.add(declared)
        if not shadowed:
            i = j + 1
            continue
        # Walk the body from the declaration to the brace that closes it.
        depth = 0
        started = False
        k = j
        while k < len(lines):
            depth += lines[k].count("{") - lines[k].count("}")
            if "{" in lines[k]:
                started = True
            if started and depth <= 0:
                break
            for name in shadowed:
                for found in re.finditer(rf"(?<![.\w])({name})\.", lines[k]):
                    before = lines[k][: found.start()]
                    if before.rstrip().endswith("Contracts"):
                        continue
                    if re.search(rf"\b{name}\??\s+{name}\b", lines[k]):
                        continue
                    problems.append((
                        path, k + 1,
                        f"`{name}.` inside a record whose constructor parameter is also named {name} reads the parameter; "
                        f"write `Contracts.{name}.`",
                    ))
            k += 1
        i = max(j, k) + 1
    return problems


def check_method_shadows_its_type(path, lines):
    """4. A method whose name is also the name of a type it uses shadows that type inside its own body, so every
    `Family.Ai` in its switch is CS0119 "is a method, which is not valid in the given context". Cost run 50706308249."""
    problems = []
    signature = re.compile(r"^\s*(?:public|internal|private|protected)?\s*static\s+[\w<>?\[\], ]+?\s+(\w+)\s*\(")
    for i, line in enumerate(lines):
        match = signature.match(line)
        if not match:
            continue
        name = match.group(1)
        # The body runs to the next line that closes at the same indent as the signature.
        depth = 0
        started = False
        for k in range(i, min(i + 40, len(lines))):
            depth += lines[k].count("{") - lines[k].count("}")
            if "{" in lines[k]:
                started = True
            if started and depth <= 0:
                break
            # Only a bare name: `TempoPose.Legs.` inside a method called `Legs` is already qualified and is fine.
            if k > i and re.search(rf"(?<![.\w]){name}\s*\.", lines[k]):
                problems.append((
                    path, k + 1,
                    f"`{name}.` inside the method `{name}` reads the method, not the type (CS0119); rename the method, "
                    f"for example to `{name}Name`",
                ))
                break
    return problems


def check_missing_namespace_for_type(path, lines):
    """5. A type that lives in a namespace the file does not import reads as CS0103. `Color` is in `Windows.UI`, which is
    not implicit; run 50714024475 failed the whole solution on exactly that line."""
    needs = {"Color": "Windows.UI", "SolidColorBrush": "Microsoft.UI.Xaml.Media", "Ellipse": "Microsoft.UI.Xaml.Shapes"}
    text = "\n".join(lines)
    problems = []
    for type_name, namespace in needs.items():
        # Not preceded by a dot or a word character: `Windows.UI.Color.FromArgb` is already qualified.
        used = re.search(rf"(?<![.\w])(?:new {type_name}\s*\(|{type_name}\.From)", text)
        if used and f"using {namespace};" not in text:
            problems.append((path, text[:used.start()].count("\n") + 1,
                             f"`{type_name}` needs `using {namespace};`, which this file does not have"))
    return problems


def static_class_pairs():
    """(outer, nested) for every nested `static class` in the tree, which is what a qualified name can resolve to."""
    pairs = set()
    for path in cs_files():
        with open(path, encoding="utf-8-sig") as handle:
            text = handle.read()
        depth, stack = 0, {}
        for m in re.finditer(r"[{}]|\b(class|struct|record|interface|enum)\s+(\w+)", text):
            token = m.group(0)
            if token == "{":
                depth += 1
            elif token == "}":
                stack.pop(depth, None)
                depth -= 1
            else:
                kind, name = m.group(1), m.group(2)
                outer = stack.get(depth)
                if kind == "class" and re.search(r"\bstatic\s+$", text[max(0, m.start() - 40):m.start()]):
                    if outer:
                        pairs.add((outer, name))
                stack[depth + 1] = name
    return pairs


def check_static_class_used_as_value(path, lines, pairs):
    """6. A static class read as a value: `var m = CadenceTempoTokens.Motion;` is CS0723 at the declaration, CS0119 at the
    initialiser and CS0176 on every member read through the variable. Run 50731931735 failed the solution on it. Read the
    type by name at the point of use instead."""
    problems = []
    for i, line in enumerate(lines):
        if line.lstrip().startswith("//"):
            continue
        for m in re.finditer(r"\b(\w+)\.(\w+)\s*(?=[;,\)\]}]|$)", line):
            outer, inner = m.group(1), m.group(2)
            if (outer, inner) in pairs:
                problems.append((
                    path, i + 1,
                    f"`{outer}.{inner}` is a static class used as a value (CS0723, CS0119, CS0176); read "
                    f"`{outer}.{inner}.<member>` where it is used instead"))
    return problems


MOTION_APIS = (
    "Storyboard", "DoubleAnimation", "ColorAnimation", "PointAnimation", "CompositionAnimation",
    "ElementCompositionPreview", "BeginAnimation", "DispatcherQueueTimer", "DispatcherTimer",
    "CreateVector2KeyFrameAnimation", "StartAnimation",
)


def check_no_motion_in_insights(path, lines):
    """UI-INSIGHT-18: nothing on the Insights screens moves.

    The Mac's Insights are deliberately still - a chart that animates while a person is reading numbers is a chart that
    moves the thing they are reading. The claim is a negative, so a picture cannot prove it: a still frame looks the same
    whether the screen was still or the animation had finished. This check makes the negative enforceable instead, by
    failing the gate when any of the motion APIs appears in a file under Screens/Insights.

    Known limit: it covers the Insights screens' own sources, not a shared component they use and not WinUI's implicit
    theme transitions, so it is a guard against the screen animating itself rather than proof about every pixel.
    """
    normalised = path.replace(os.sep, "/")
    if "/Screens/Insights/" not in normalised:
        return []
    problems = []
    for i, line in enumerate(lines):
        stripped = line.strip()
        if stripped.startswith("//") or stripped.startswith("///"):
            continue
        for api in MOTION_APIS:
            if api in stripped:
                problems.append((
                    path, i + 1,
                    f"Insights must not move (UI-INSIGHT-18) and this names {api}; the Mac's Insights are still on purpose",
                ))
                break
    return problems


def main():
    problems = []
    pairs = static_class_pairs()
    for path in cs_files():
        with open(path, encoding="utf-8-sig") as handle:
            lines = handle.read().split("\n")
        problems += check_collection_expression(path, lines)
        problems += check_lambda_discard(path, lines)
        problems += check_primary_constructor_shadowing(path, lines)
        problems += check_method_shadows_its_type(path, lines)
        problems += check_missing_namespace_for_type(path, lines)
        problems += check_static_class_used_as_value(path, lines, pairs)
        problems += check_no_motion_in_insights(path, lines)
    for path, line, message in problems:
        print(f"{path}:{line}: {message}")
    if problems:
        print(f"\n{len(problems)} problem(s). Fix them before cutting a bundle; each one is a run.")
        return 1
    print("clean")
    return 0


if __name__ == "__main__":
    sys.exit(main())
