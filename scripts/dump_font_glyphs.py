#!/usr/bin/env python3
"""导出字体文件中所有 glyph 的 Unicode 码点和名称，支持按关键词过滤。

用法:
    python3 scripts/dump_font_glyphs.py                              # 导出全部 glyph（默认 Regular 字体）
    python3 scripts/dump_font_glyphs.py sound_wave                   # 搜索含 "sound_wave" 的 glyph
    python3 scripts/dump_font_glyphs.py sound_wave Filled            # 搜 Regular 并搜 Filled 字体
    python3 scripts/dump_font_glyphs.py --font FluentSystemIcons-Filled.ttf  # 指定字体文件
"""

import sys
from pathlib import Path

from fontTools.ttLib import TTFont


def cp_to_str(cp: int) -> str:
    """将码点转换为 C# 字符串字面量格式。"""
    if cp <= 0xFFFF:
        return f"\\u{cp:04x}"
    else:
        return f"\\U{cp:08X}"


def dump_font(font_path: Path, keyword: str | None, verbose: bool) -> None:
    font = TTFont(font_path)
    cmap = font.getBestCmap()
    font_name = font_path.name

    print(f"  {font_name} ({len(cmap)} glyphs)")
    print(f"  {'─' * 50}")

    count = 0
    for cp in sorted(cmap):
        name = cmap[cp]
        if keyword and keyword.lower() not in name.lower():
            continue
        csharp = cp_to_str(cp)
        if verbose:
            print(f"  U+{cp:04X if cp <= 0xFFFF else cp:X}\t{csharp}\t{name}")
        else:
            print(f"  {csharp}  \t{name}")
        count += 1

    if keyword:
        print(f"  ── 共 {count} 条匹配 ──")
    print()


def main() -> None:
    fonts_dir = Path(__file__).resolve().parent.parent / "src" / "GUI" / "Assets" / "Fonts"
    keyword: str | None = None
    font_files: list[Path] = []

    args = sys.argv[1:]
    i = 0
    while i < len(args):
        if args[i] == "--font":
            i += 1
            font_files.append(fonts_dir / args[i])
        elif args[i] == "--verbose" or args[i] == "-v":
            pass  # verbose 模式无用，仅占位
        else:
            keyword = " ".join(args[i:])
            break
        i += 1

    if not font_files:
        font_files = [
            fonts_dir / "FluentSystemIcons-Regular.ttf",
        ]

    if keyword:
        print(f"搜索: \"{keyword}\"\n")

    for fp in font_files:
        if not fp.exists():
            print(f"[错误] 字体文件不存在: {fp}", file=sys.stderr)
            sys.exit(1)
        dump_font(fp, keyword, False)


if __name__ == "__main__":
    main()
