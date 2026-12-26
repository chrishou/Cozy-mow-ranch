import re, sys

def strip(src):
    # char literals first ('a', '\n', '\'' etc.)
    out = []
    i = 0
    n = len(src)
    while i < n:
        ch = src[i]
        if ch == "'":
            j = i + 1
            if j < n and src[j] == '\\':
                j += 2
                while j < n and src[j] != "'":
                    j += 1
                j += 1
            else:
                j += 1
                while j < n and src[j] != "'":
                    j += 1
                j += 1
            out.append(' ')
            i = j
        elif ch == '"':
            if src.startswith('@"', i):
                j = i + 2
                while j < n:
                    if src[j] == '"':
                        if j + 1 < n and src[j + 1] == '"':
                            j += 2
                            continue
                        break
                    j += 1
                out.append('""')
                i = j + 1
            else:
                j = i + 1
                while j < n:
                    if src[j] == '\\':
                        j += 2
                        continue
                    if src[j] == '"':
                        break
                    j += 1
                out.append('""')
                i = j + 1
        elif ch == '/' and i + 1 < n and src[i + 1] == '/':
            j = src.find('\n', i)
            i = n if j < 0 else j
        elif ch == '/' and i + 1 < n and src[i + 1] == '*':
            j = src.find('*/', i + 2)
            i = n if j < 0 else j + 2
        else:
            out.append(ch)
            i += 1
    return ''.join(out)

ok = True
for path in sys.argv[1:]:
    s = strip(open(path, encoding='utf-8').read())
    for a, b in [('{', '}'), ('(', ')'), ('[', ']')]:
        ca, cb = s.count(a), s.count(b)
        if ca != cb:
            ok = False
            print(f'{path}: {a}{b} {ca}/{cb} MISMATCH')
    if ok:
        print(f'{path}: OK')
sys.exit(0 if ok else 1)
