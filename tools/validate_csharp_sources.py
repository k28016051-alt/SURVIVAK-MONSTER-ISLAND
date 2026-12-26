#!/usr/bin/env python3
"""Lightweight C# source integrity check. This is not a Unity compilation test."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
SOURCE_DIR = ROOT / "Assets"


def strip_comments_and_strings(source: str, path: Path) -> str:
    out = list(source)
    i = 0
    state = "code"
    verbatim = False
    quote = ""
    line = 1
    start_line = 1

    def blank(index: int) -> None:
        if out[index] != "\n":
            out[index] = " "

    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""

        if state == "code":
            if ch == "/" and nxt == "/":
                blank(i); blank(i + 1)
                i += 2
                state = "line_comment"
                continue
            if ch == "/" and nxt == "*":
                blank(i); blank(i + 1)
                i += 2
                state = "block_comment"
                start_line = line
                continue

            prefix = ""
            if source.startswith('$@"', i) or source.startswith('@$"', i):
                prefix = source[i:i + 3]
                verbatim = True
                quote = '"'
            elif source.startswith('@"', i):
                prefix = source[i:i + 2]
                verbatim = True
                quote = '"'
            elif source.startswith('$"', i):
                prefix = source[i:i + 2]
                verbatim = False
                quote = '"'
            elif ch == '"':
                prefix = '"'
                verbatim = False
                quote = '"'
            elif ch == "'":
                prefix = "'"
                verbatim = False
                quote = "'"

            if prefix:
                for j in range(i, i + len(prefix)):
                    blank(j)
                i += len(prefix)
                state = "string"
                start_line = line
                continue

        elif state == "line_comment":
            blank(i)
            if ch == "\n":
                state = "code"

        elif state == "block_comment":
            blank(i)
            if ch == "*" and nxt == "/":
                blank(i + 1)
                i += 2
                state = "code"
                continue

        elif state == "string":
            blank(i)
            if ch == "\n":
                line += 1
            if verbatim:
                if ch == '"' and nxt == '"':
                    blank(i + 1)
                    i += 2
                    continue
                if ch == quote:
                    state = "code"
            else:
                if ch == "\\":
                    if i + 1 < len(source):
                        blank(i + 1)
                        if source[i + 1] == "\n":
                            line += 1
                        i += 2
                        continue
                elif ch == quote:
                    state = "code"

        if ch == "\n":
            line += 1
        i += 1

    if state == "block_comment":
        raise ValueError(f"{path}: незакрытый комментарий, строка {start_line}")
    if state == "string":
        raise ValueError(f"{path}: незакрытая строка/символ, строка {start_line}")
    return "".join(out)


def check_file(path: Path) -> list[str]:
    errors = []
    source = path.read_text(encoding="utf-8-sig")
    code = strip_comments_and_strings(source, path)
    pairs = {")": "(", "]": "[", "}": "{"}
    opening = set(pairs.values())
    stack = []
    line = 1

    for ch in code:
        if ch in opening:
            stack.append((ch, line))
        elif ch in pairs:
            if not stack or stack[-1][0] != pairs[ch]:
                errors.append(f"{path}:{line}: лишний или неверно вложенный символ {ch}")
            else:
                stack.pop()
        if ch == "\n":
            line += 1

    for ch, open_line in stack:
        errors.append(f"{path}:{open_line}: не закрыт символ {ch}")
    return errors


def main() -> int:
    files = sorted(SOURCE_DIR.rglob("*.cs")) if SOURCE_DIR.exists() else []
    if not files:
        print("Не найдено C#-файлов в Assets.")
        return 1

    errors = []
    for path in files:
        errors.extend(check_file(path))

    if errors:
        print("\n".join(errors))
        return 1

    print(f"Проверено файлов: {len(files)}. Скобки и строки структурно сбалансированы.")
    print("Это статическая проверка исходников, не компиляция Unity и не игровой тест.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
